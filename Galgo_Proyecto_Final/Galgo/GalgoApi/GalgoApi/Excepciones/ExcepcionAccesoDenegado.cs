namespace GalgoApi.Excepciones
{
    // El rol del usuario no permite esta operación. Se responde 403.
    public class ExcepcionAccesoDenegado : Exception
    {
        public ExcepcionAccesoDenegado(string mensaje) : base(mensaje)
        {
        }
    }
}
