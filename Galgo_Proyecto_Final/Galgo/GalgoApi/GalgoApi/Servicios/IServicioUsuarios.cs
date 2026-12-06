using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioUsuarios
    {
        Task<IReadOnlyList<UsuarioDto>> ObtenerPersonalAsync();
        Task<UsuarioDto> CrearAsync(CrearUsuarioDto dto);
        Task<bool> ActualizarAsync(int id, GuardarUsuarioDto dto);
        Task<bool> EliminarAsync(int id);
    }
}
