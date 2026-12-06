namespace GalgoApi.DTOs
{
    // Solicitud de abono para comprar una refacción o insumo. Va dentro de la cita y de la factura.
    public record AbonoDto(
        int Id,
        int CitaId,
        string Articulo,
        int Cantidad,
        decimal PrecioUnitario,
        decimal Monto,
        string Estado,
        DateTime SolicitadoEn,
        DateTime? RecibidoEn);
}
