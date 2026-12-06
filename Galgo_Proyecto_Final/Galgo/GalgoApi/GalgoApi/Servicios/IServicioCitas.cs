using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioCitas
    {
        Task<IReadOnlyList<string>> ObtenerHorasDisponiblesAsync(DateOnly fecha);
        Task<IReadOnlyList<CitaDto>> ObtenerTodasAsync(string? estado);
        Task<IReadOnlyList<CitaDto>> ObtenerMiasAsync(int clienteId);
        Task<CitaDto?> ObtenerPorIdAsync(int id, int usuarioId, bool esPersonal);
        Task<CitaDto> SolicitarAsync(int clienteId, SolicitarCitaDto dto);
        Task<bool> CambiarEstadoAsync(int id, CambiarEstadoDto dto);
    }
}
