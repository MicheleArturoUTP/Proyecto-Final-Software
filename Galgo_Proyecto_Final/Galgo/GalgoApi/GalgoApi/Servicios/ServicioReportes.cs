using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    // Reportes del taller: una sola consulta para el CSV y para el resumen en pantalla.
    // Entra una cita si su fecha cae en el rango o si se facturó dentro del rango.
    public class ServicioReportes : IServicioReportes
    {
        private static readonly string[] CABECERA =
        {
            "Código", "Fecha", "Hora", "Cliente", "Teléfono", "Correo", "Marca", "Placa", "Color",
            "Tipo", "Servicios", "Estado", "Nota", "Factura", "Total factura (B/.)"
        };

        // Una fila del reporte (una cita con su cliente, servicios y factura).
        private sealed record FilaReporte(
            string Codigo, DateOnly Fecha, TimeOnly Hora, string Cliente, string? Telefono, string Correo,
            string Marca, string Placa, string Color, string Tipo, string Servicios, string Estado, string Nota,
            string? Factura, decimal? TotalFactura);

        private readonly ContextoGalgo _contexto;

        public ServicioReportes(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        public async Task<byte[]> GenerarDiarioAsync(DateOnly fecha)
        {
            return ConstruirCsv(await ObtenerFilasAsync(fecha, fecha.AddDays(1)));
        }

        public async Task<byte[]> GenerarMensualAsync(DateOnly primerDiaDelMes)
        {
            return ConstruirCsv(await ObtenerFilasAsync(primerDiaDelMes, primerDiaDelMes.AddMonths(1)));
        }

        public async Task<ResumenReporteDto> ResumirDiarioAsync(DateOnly fecha)
        {
            return Resumir(await ObtenerFilasAsync(fecha, fecha.AddDays(1)));
        }

        public async Task<ResumenReporteDto> ResumirMensualAsync(DateOnly primerDiaDelMes)
        {
            return Resumir(await ObtenerFilasAsync(primerDiaDelMes, primerDiaDelMes.AddMonths(1)));
        }

        // ───────── Métodos privados de apoyo ─────────

        // Citas con fecha desde (incluida) hasta (excluida), o facturadas dentro de ese rango.
        private async Task<List<FilaReporte>> ObtenerFilasAsync(DateOnly desde, DateOnly hasta)
        {
            var citas = await _contexto.Citas
                .AsNoTracking()
                .Include(c => c.Vehiculo).ThenInclude(v => v.Cliente)
                .Include(c => c.CitaServicios)
                .Include(c => c.Factura)
                .Where(c => (c.Fecha >= desde && c.Fecha < hasta)
                         || (c.Factura != null && c.Factura.Fecha >= desde && c.Factura.Fecha < hasta))
                .OrderBy(c => c.Fecha).ThenBy(c => c.Hora)
                .ToListAsync();

            return citas.Select(c => new FilaReporte(
                c.Codigo, c.Fecha, c.Hora,
                c.Vehiculo.Cliente.Nombre + " " + c.Vehiculo.Cliente.Apellido, c.Vehiculo.Cliente.Telefono, c.Vehiculo.Cliente.Correo,
                c.Vehiculo.Marca, c.Vehiculo.Placa, c.Vehiculo.Color,
                c.Tipo switch
                {
                    Cita.TIPO_REVISION => "Revisión",
                    Cita.TIPO_REPARACION => "Reparación",
                    Cita.TIPO_ADICIONALES => "Servicios adicionales",
                    _ => c.Tipo
                },
                string.Join("; ", c.CitaServicios.OrderBy(s => s.Id).Select(s => s.Servicio)),
                c.Estado, c.Nota,
                c.Factura?.Numero, c.Factura?.Total)).ToList();
        }

        private static ResumenReporteDto Resumir(List<FilaReporte> filas)
        {
            return new ResumenReporteDto(
                filas.Count,
                filas.Count(r => r.Estado == Cita.ESTADO_COMPLETADA),
                filas.Sum(r => r.TotalFactura ?? 0m));
        }

        private static byte[] ConstruirCsv(List<FilaReporte> filas)
        {
            var lineas = new List<string[]> { CABECERA };

            foreach (var r in filas)
            {
                lineas.Add(new[]
                {
                    r.Codigo, r.Fecha.ToString("yyyy-MM-dd"), r.Hora.ToString("HH:mm"), r.Cliente, r.Telefono ?? "",
                    r.Correo, r.Marca, r.Placa, r.Color, r.Tipo, r.Servicios, r.Estado, r.Nota,
                    r.Factura ?? "", r.TotalFactura is null ? "" : FormatearImporte(r.TotalFactura.Value)
                });
            }

            // Resumen: total de citas, completadas, cantidad por estado y total facturado.
            var resumen = Resumir(filas);
            lineas.Add(Array.Empty<string>());
            lineas.Add(new[] { "Resumen" });
            lineas.Add(new[] { "Total de citas", resumen.TotalCitas.ToString(CultureInfo.InvariantCulture) });
            lineas.Add(new[] { "Completadas", resumen.Completadas.ToString(CultureInfo.InvariantCulture) });

            foreach (string estado in Cita.ESTADOS)
            {
                int cantidad = filas.Count(r => r.Estado == estado);
                lineas.Add(new[] { "  " + estado, cantidad.ToString(CultureInfo.InvariantCulture) });
            }

            lineas.Add(new[] { "Total facturado (B/.)", FormatearImporte(resumen.TotalFacturado) });

            return ConvertirACsv(lineas);
        }

        private static string FormatearImporte(decimal valor) => valor.ToString("F2", CultureInfo.InvariantCulture);

        // Cada valor va entre comillas; el BOM hace que Excel muestre bien las tildes.
        private static byte[] ConvertirACsv(IEnumerable<string[]> lineas)
        {
            var csv = new StringBuilder();

            foreach (var linea in lineas)
            {
                csv.Append(string.Join(",", linea.Select(FormatearCelda)));
                csv.Append("\r\n");
            }

            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
                .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
                .ToArray();
        }

        private static string FormatearCelda(string valor)
        {
            // Si un texto empieza con = + - @, se le pone una comilla para que Excel no lo tome como fórmula.
            if (valor.Length > 0 && "=+-@\t\r".Contains(valor[0]))
            {
                valor = "'" + valor;
            }

            return "\"" + valor.Replace("\"", "\"\"") + "\"";
        }
    }
}
