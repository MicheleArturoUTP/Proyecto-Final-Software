using GalgoApi.DTOs;

namespace GalgoApi.Servicios
{
    public interface IServicioAbonos
    {
        Task<AbonoDto> SolicitarAsync(SolicitarAbonoDto dto);
        Task<AbonoDto?> ObtenerPorIdAsync(int id);
        Task<bool> RecibirAsync(int id);
        Task<bool> AnularAsync(int id, bool puedeAnularRecibido);
    }
}
