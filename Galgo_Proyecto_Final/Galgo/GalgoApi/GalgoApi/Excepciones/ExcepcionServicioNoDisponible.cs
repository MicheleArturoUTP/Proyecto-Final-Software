namespace GalgoApi.Excepciones
{
    // El servidor de correo no está configurado o no responde. Se responde 503.
    public class ExcepcionServicioNoDisponible : Exception
    {
        public ExcepcionServicioNoDisponible(string mensaje) : base(mensaje)
        {
        }
    }
}
