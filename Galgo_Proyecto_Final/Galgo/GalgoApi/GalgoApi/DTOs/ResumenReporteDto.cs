namespace GalgoApi.DTOs
{
    // Resumen de un día o de un mes. Usa la misma consulta (y la misma regla de qué citas entran) que el CSV.
    public record ResumenReporteDto(int TotalCitas, int Completadas, decimal TotalFacturado);
}
