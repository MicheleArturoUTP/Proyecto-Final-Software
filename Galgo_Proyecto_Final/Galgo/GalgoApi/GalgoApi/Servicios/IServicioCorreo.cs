namespace GalgoApi.Servicios
{
    public interface IServicioCorreo
    {
        // cuerpo es el texto plano; html es opcional (si se indica, el correo lleva las dos versiones).
        Task EnviarAsync(string destino, string asunto, string cuerpo, string? html = null);
    }
}
