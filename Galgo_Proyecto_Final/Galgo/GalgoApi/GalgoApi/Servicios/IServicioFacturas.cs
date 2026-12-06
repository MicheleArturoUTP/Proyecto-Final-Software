using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioFacturas
    {
        Task<FacturaDto> CrearAsync(CrearFacturaDto dto);
        Task<IReadOnlyList<FacturaDto>> ObtenerTodasAsync();
        Task<IReadOnlyList<FacturaDto>> ObtenerMiasAsync(int clienteId);
        Task<FacturaDto?> ObtenerPorIdAsync(int id, int usuarioId, bool esPersonal);
        Task<bool> SolicitarEnvioAsync(int id, int clienteId);
        Task<bool> EnviarAsync(int id);
    }
}
