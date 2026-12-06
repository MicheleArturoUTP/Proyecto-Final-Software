using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioReportes
    {
        Task<byte[]> GenerarDiarioAsync(DateOnly fecha);
        Task<byte[]> GenerarMensualAsync(DateOnly primerDiaDelMes);
        Task<ResumenReporteDto> ResumirDiarioAsync(DateOnly fecha);
        Task<ResumenReporteDto> ResumirMensualAsync(DateOnly primerDiaDelMes);
    }
}
