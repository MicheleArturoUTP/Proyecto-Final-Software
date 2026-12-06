using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    public interface IServicioToken
    {
        string Generar(Usuario usuario);
    }
}
