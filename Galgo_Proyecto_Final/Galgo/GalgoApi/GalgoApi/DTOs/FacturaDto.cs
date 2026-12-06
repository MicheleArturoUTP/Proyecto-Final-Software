namespace GalgoApi.DTOs
{
    public record FacturaDto(
        int Id,
        string Numero,
        int CitaId,
        string CodigoCita,
        ClienteResumenDto Cliente,
        string Vehiculo,
        DateOnly Fecha,
        IReadOnlyList<ItemFacturaDto> Items,
        decimal Subtotal,
        decimal Itbms,
        decimal Total,
        DateTime? EnvioSolicitado,
        DateTime? EnviadaFecha,
        // Abonos ya pagados por el cliente, lo abonado en total y lo que falta por pagar (Total - TotalAbonado).
        IReadOnlyList<AbonoDto> Abonos,
        decimal TotalAbonado,
        decimal Saldo);
}
