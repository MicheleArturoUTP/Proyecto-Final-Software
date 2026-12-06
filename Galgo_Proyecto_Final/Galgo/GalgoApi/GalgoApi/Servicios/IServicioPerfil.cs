using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioPerfil
    {
        Task<UsuarioDto?> ObtenerAsync(int usuarioId);
        Task<bool> ActualizarAsync(int usuarioId, GuardarPerfilDto dto);
    }
}
