using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    public class ServicioFacturas : IServicioFacturas
    {
        private readonly ContextoGalgo _contexto;
        private readonly IServicioCorreo _correo;

        public ServicioFacturas(ContextoGalgo contexto, IServicioCorreo correo)
        {
            _contexto = contexto;
            _correo = correo;
        }

        public async Task<IReadOnlyList<FacturaDto>> ObtenerTodasAsync()
        {
            var facturas = await ConsultaConDatos()
                .OrderByDescending(f => f.Id)
                .ToListAsync();

            return facturas.Select(ConvertirADto).ToList();
        }

        public async Task<IReadOnlyList<FacturaDto>> ObtenerMiasAsync(int clienteId)
        {
            // Solo las facturas de citas del cliente del token.
            var facturas = await ConsultaConDatos()
                .Where(f => f.Cita.Vehiculo.ClienteId == clienteId)
                .OrderByDescending(f => f.Id)
                .ToListAsync();

            return facturas.Select(ConvertirADto).ToList();
        }

        public async Task<FacturaDto?> ObtenerPorIdAsync(int id, int usuarioId, bool esPersonal)
        {
            var consulta = ConsultaConDatos().Where(f => f.Id == id);

            // Un cliente solo puede ver sus propias facturas; si es de otro, responde como si no existiera.
            if (!esPersonal)
            {
                consulta = consulta.Where(f => f.Cita.Vehiculo.ClienteId == usuarioId);
            }

            var factura = await consulta.FirstOrDefaultAsync();
            return factura is null ? null : ConvertirADto(factura);
        }

        public async Task<FacturaDto> CrearAsync(CrearFacturaDto dto)
        {
            var cita = await ValidarReglasDeNegocioAsync(dto);

            var factura = new Factura
            {
                CitaId = cita.Id,
                Fecha = DateOnly.FromDateTime(Cita.AhoraEnTaller()),   // Fecha del taller (Panamá), no la del servidor
                AplicaItbms = dto.AplicaItbms
            };
            CopiarDatos(dto, factura, cita);

            // Los totales los calcula el servidor, nunca el navegador.
            factura.CalcularTotales();

            // 400: sin líneas, o con todas en cero, no hay nada que cobrar.
            if (factura.Subtotal <= 0)
            {
                throw new ExcepcionSolicitudInvalida("La factura debe tener al menos una línea y un total mayor que cero.");
            }

            _contexto.Facturas.Add(factura);
            await GuardarCambiosAsync(cita);   // Aquí SQL Server asigna el Id y el número FAC-0001

            // Se vuelve a consultar para incluir el número, el cliente y el vehículo.
            return ConvertirADto(await ConsultaConDatos().FirstAsync(f => f.Id == factura.Id));
        }

        public async Task<bool> SolicitarEnvioAsync(int id, int clienteId)
        {
            var factura = await _contexto.Facturas
                .FirstOrDefaultAsync(f => f.Id == id && f.Cita.Vehiculo.ClienteId == clienteId);

            if (factura is null)
            {
                return false;
            }

            factura.EnvioSolicitado = Cita.AhoraEnTaller();
            await _contexto.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EnviarAsync(int id)
        {
            var factura = await _contexto.Facturas
                .Include(f => f.FacturaItems)
                .Include(f => f.Cita).ThenInclude(c => c.Vehiculo).ThenInclude(v => v.Cliente)
                .Include(f => f.Cita).ThenInclude(c => c.Abonos)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (factura is null)
            {
                return false;
            }

            // Primero se envía el correo: si falla (ExcepcionServicioNoDisponible), no se marca como enviada.
            await _correo.EnviarAsync(
                factura.Cita.Vehiculo.Cliente.Correo,
                FacturaCorreoPlantilla.Asunto(factura),
                FacturaCorreoPlantilla.Texto(factura),
                FacturaCorreoPlantilla.Html(factura));

            factura.EnviadaFecha = Cita.AhoraEnTaller();
            await _contexto.SaveChangesAsync();
            return true;
        }

        // ───────── Métodos privados de apoyo ─────────

        private IQueryable<Factura> ConsultaConDatos()
        {
            return _contexto.Facturas
                .AsNoTracking()
                .Include(f => f.FacturaItems)
                .Include(f => f.Cita).ThenInclude(c => c.Vehiculo).ThenInclude(v => v.Cliente)
                .Include(f => f.Cita).ThenInclude(c => c.Abonos);
        }

        // Valida los datos que necesitan consultar la base de datos. Devuelve la cita a facturar.
        private async Task<Cita> ValidarReglasDeNegocioAsync(CrearFacturaDto dto)
        {
            // 400: la cita indicada debe existir.
            var cita = await _contexto.Citas
                .Include(c => c.Abonos)
                .FirstOrDefaultAsync(c => c.Id == dto.CitaId);
            if (cita is null)
            {
                throw new ExcepcionSolicitudInvalida($"La cita con Id {dto.CitaId} no existe.");
            }

            // 400: ninguna línea puede tener la descripción en blanco.
            if (dto.Items.Any(i => string.IsNullOrWhiteSpace(i.Descripcion)))
            {
                throw new ExcepcionSolicitudInvalida("La descripción de cada línea es obligatoria.");
            }

            // 409: solo se factura una cita aprobada y no cancelada, y una sola vez.
            if (!cita.PuedeFacturarse)
            {
                throw new ExcepcionConflicto(
                    $"No se puede facturar la cita {cita.Codigo} porque está en estado '{cita.Estado}'. Apruébela primero.");
            }

            bool yaTieneFactura = await _contexto.Facturas.AnyAsync(f => f.CitaId == cita.Id);
            if (yaTieneFactura)
            {
                throw new ExcepcionConflicto($"La cita {cita.Codigo} ya tiene una factura.");
            }

            // 409: un abono sin cobrar cambiaría el saldo de una factura ya emitida. Primero se cobra o se anula.
            if (cita.Abonos.Any(a => a.Estado == Abono.ESTADO_SOLICITADO))
            {
                throw new ExcepcionConflicto(
                    $"La cita {cita.Codigo} tiene abonos pendientes de pago. Registre el pago o anule el abono antes de facturar.");
            }

            return cita;
        }

        // Guarda los cambios y convierte los errores de SQL Server en errores del negocio.
        private async Task GuardarCambiosAsync(Cita cita)
        {
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresSql.EsDuplicado(ex))
            {
                // 2601 / 2627: violación del índice único UQ_Facturas_Cita.
                throw new ExcepcionConflicto($"La cita {cita.Codigo} ya tiene una factura.");
            }
            catch (DbUpdateException ex) when (ErroresSql.EsRestriccion(ex))
            {
                // 547: violación de la llave foránea FK_Facturas_Citas.
                throw new ExcepcionSolicitudInvalida($"La cita con Id {cita.Id} no existe.");
            }
        }

        // Copia las líneas enviadas y agrega una línea por cada artículo comprado con abono recibido.
        private static void CopiarDatos(CrearFacturaDto dto, Factura factura, Cita cita)
        {
            foreach (var item in dto.Items)
            {
                // Se usa el precio que dejó el taller (el sitio propone el de lista).
                factura.FacturaItems.Add(new FacturaItem
                {
                    Descripcion = item.Descripcion.Trim(),
                    Cantidad = item.Cantidad,
                    Precio = Math.Round(item.Precio, 2, MidpointRounding.AwayFromZero)
                });
            }

            foreach (var abono in cita.Abonos.Where(a => a.Estado == Abono.ESTADO_RECIBIDO).OrderBy(a => a.Id))
            {
                factura.FacturaItems.Add(new FacturaItem
                {
                    Descripcion = abono.DescripcionFactura,
                    Cantidad = abono.Cantidad,
                    Precio = abono.PrecioUnitario
                });
            }
        }

        private static FacturaDto ConvertirADto(Factura factura) => new(
            factura.Id,
            factura.Numero,
            factura.CitaId,
            factura.Cita.Codigo,
            new ClienteResumenDto(factura.Cita.Vehiculo.Cliente.Id, factura.Cita.Vehiculo.Cliente.Nombre, factura.Cita.Vehiculo.Cliente.Apellido,
                factura.Cita.Vehiculo.Cliente.Correo, factura.Cita.Vehiculo.Cliente.Telefono),
            factura.Cita.Vehiculo.Descripcion,
            factura.Fecha,
            factura.FacturaItems
                .OrderBy(i => i.Id)
                .Select(i => new ItemFacturaDto(i.Descripcion, i.Cantidad, i.Precio))
                .ToList(),
            factura.Subtotal,
            factura.Itbms,
            factura.Total,
            factura.EnvioSolicitado,
            factura.EnviadaFecha,
            // Solo los abonos que el cliente ya pagó: se muestran en la factura y se descuentan del total.
            factura.Cita.Abonos
                .Where(a => a.Estado == Abono.ESTADO_RECIBIDO)
                .OrderBy(a => a.Id)
                .Select(ServicioAbonos.ConvertirADto)
                .ToList(),
            factura.Cita.TotalAbonado,
            factura.Total - factura.Cita.TotalAbonado);

    }
}
