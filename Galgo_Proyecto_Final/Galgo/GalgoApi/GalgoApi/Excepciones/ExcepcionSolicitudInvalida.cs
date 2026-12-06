namespace GalgoApi.Excepciones
{
    // Los datos no cumplen una regla del negocio (cita inexistente, fecha pasada...). Se responde 400.
    public class ExcepcionSolicitudInvalida : Exception
    {
        public ExcepcionSolicitudInvalida(string mensaje) : base(mensaje)
        {
        }
    }
}
