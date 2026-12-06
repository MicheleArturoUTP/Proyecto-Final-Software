using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioAutenticacion
    {
        Task<SesionDto> RegistrarAsync(RegistroDto dto);
        Task<SesionDto?> IniciarSesionAsync(InicioSesionDto dto);
        Task AsegurarAdministradorAsync();
    }
}
