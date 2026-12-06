using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    // Abonos para comprar refacciones: Solicitado -> Recibido (se descuenta en la factura) o Anulado.
    public class ServicioAbonos : IServicioAbonos
    {
        private readonly ContextoGalgo _contexto;

        public ServicioAbonos(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        public async Task<AbonoDto> SolicitarAsync(SolicitarAbonoDto dto)
        {
            var cita = await ValidarReglasDeNegocioAsync(dto);

            var abono = new Abono
            {
                CitaId = cita.Id,
                Articulo = dto.Articulo.Trim(),
                Cantidad = dto.Cantidad,
                PrecioUnitario = Math.Round(dto.PrecioUnitario, 2, MidpointRounding.AwayFromZero),
                Monto = Math.Round(dto.Monto, 2, MidpointRounding.AwayFromZero),
                Estado = Abono.ESTADO_SOLICITADO,
                SolicitadoEn = Cita.AhoraEnTaller()
            };

            _contexto.Abonos.Add(abono);
            await GuardarCambiosAsync(cita);

            return ConvertirADto(abono);
        }

        public async Task<AbonoDto?> ObtenerPorIdAsync(int id)
        {
            var abono = await _contexto.Abonos.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            return abono is null ? null : ConvertirADto(abono);
        }

        // El cliente ya pagó el abono (lo registra caja o el maestro).
        public async Task<bool> RecibirAsync(int id)
        {
            var abono = await _contexto.Abonos.Include(a => a.Cita).ThenInclude(c => c.Factura).FirstOrDefaultAsync(a => a.Id == id);
            if (abono is null)
            {
                return false;
            }

            if (abono.Estado != Abono.ESTADO_SOLICITADO)
            {
                throw new ExcepcionConflicto($"El abono está en estado '{abono.Estado}': solo se puede recibir uno que esté 'Solicitado'.");
            }

            // Con la factura emitida el saldo ya no puede cambiar.
            if (abono.Cita.Factura is not null)
            {
                throw new ExcepcionConflicto($"No se puede registrar el pago: la cita {abono.Cita.Codigo} ya tiene la factura {abono.Cita.Factura.Numero}.");
            }

            abono.Estado = Abono.ESTADO_RECIBIDO;
            abono.RecibidoEn = Cita.AhoraEnTaller();
            await _contexto.SaveChangesAsync();
            return true;
        }

        // Anula el abono. Si ya estaba recibido, solo caja o el maestro pueden hacerlo.
        public async Task<bool> AnularAsync(int id, bool puedeAnularRecibido)
        {
            var abono = await _contexto.Abonos.Include(a => a.Cita).ThenInclude(c => c.Factura).FirstOrDefaultAsync(a => a.Id == id);
            if (abono is null)
            {
                return false;
            }

            if (abono.Estado == Abono.ESTADO_ANULADO)
            {
                throw new ExcepcionConflicto("El abono ya está anulado.");
            }

            // Con la factura emitida el abono ya forma parte de lo que ve el cliente: no se puede quitar.
            if (abono.Cita.Factura is not null)
            {
                throw new ExcepcionConflicto($"No se puede anular: la cita {abono.Cita.Codigo} ya tiene la factura {abono.Cita.Factura.Numero}.");
            }

            if (abono.Estado == Abono.ESTADO_RECIBIDO && !puedeAnularRecibido)
            {
                throw new ExcepcionAccesoDenegado("Solo caja o el maestro pueden anular un abono que ya fue recibido.");
            }

            abono.Estado = Abono.ESTADO_ANULADO;
            await _contexto.SaveChangesAsync();
            return true;
        }

        // ───────── Métodos privados de apoyo ─────────

        // Reglas que las anotaciones del DTO no pueden comprobar. Devuelve la cita del abono.
        private async Task<Cita> ValidarReglasDeNegocioAsync(SolicitarAbonoDto dto)
        {
            // 400: la cita debe existir.
            var cita = await _contexto.Citas.Include(c => c.Factura).FirstOrDefaultAsync(c => c.Id == dto.CitaId);
            if (cita is null)
            {
                throw new ExcepcionSolicitudInvalida($"La cita con Id {dto.CitaId} no existe.");
            }

            if (string.IsNullOrWhiteSpace(dto.Articulo))
            {
                throw new ExcepcionSolicitudInvalida("El artículo es obligatorio.");
            }

            // 400: el abono no puede ser mayor al costo del artículo.
            decimal costo = Math.Round(dto.PrecioUnitario, 2, MidpointRounding.AwayFromZero) * dto.Cantidad;
            if (Math.Round(dto.Monto, 2, MidpointRounding.AwayFromZero) > costo)
            {
                throw new ExcepcionSolicitudInvalida($"El abono no puede ser mayor al costo del artículo (B/. {costo:F2}).");
            }

            // 409: la cita debe estar aprobada y sin factura.
            if (!cita.PuedeFacturarse)
            {
                throw new ExcepcionConflicto($"No se puede pedir un abono para la cita {cita.Codigo} porque está en estado '{cita.Estado}'. Apruébela primero.");
            }

            if (cita.Factura is not null)
            {
                throw new ExcepcionConflicto($"La cita {cita.Codigo} ya tiene la factura {cita.Factura.Numero}: no se pueden pedir más abonos.");
            }

            return cita;
        }

        private async Task GuardarCambiosAsync(Cita cita)
        {
            try
            {
                await _contexto.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ErroresSql.EsRestriccion(ex))
            {
                // 547: llave foránea o restricción CHECK.
                throw new ExcepcionSolicitudInvalida("No se pudo registrar el abono: revise la cita y los montos.");
            }
        }

        // Mismo formato de abono para citas y facturas.
        public static AbonoDto ConvertirADto(Abono abono) => new(
            abono.Id,
            abono.CitaId,
            abono.Articulo,
            abono.Cantidad,
            abono.PrecioUnitario,
            abono.Monto,
            abono.Estado,
            abono.SolicitadoEn,
            abono.RecibidoEn);
    }
}
