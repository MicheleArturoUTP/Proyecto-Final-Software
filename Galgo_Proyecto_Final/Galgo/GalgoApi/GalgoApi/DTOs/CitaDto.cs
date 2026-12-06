namespace GalgoApi.DTOs
{
    public record CitaDto(
        int Id,
        string Codigo,
        ClienteResumenDto Cliente,
        string Marca,
        string Placa,
        string Color,
        string Tipo,
        IReadOnlyList<string> Servicios,
        DateOnly Fecha,
        string Hora,
        string Descripcion,
        string Estado,
        string Nota,
        FacturaResumenDto? Factura,
        IReadOnlyList<AbonoDto> Abonos);
}
