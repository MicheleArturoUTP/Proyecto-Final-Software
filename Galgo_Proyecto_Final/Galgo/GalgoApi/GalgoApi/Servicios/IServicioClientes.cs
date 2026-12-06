using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioClientes
    {
        Task<IReadOnlyList<ClienteDto>> ObtenerTodosAsync();
        Task<ClienteDto?> ObtenerPorIdAsync(int id);
        Task<bool> ActualizarAsync(int id, GuardarClienteDto dto);
        Task<bool> EliminarAsync(int id);
    }
}
