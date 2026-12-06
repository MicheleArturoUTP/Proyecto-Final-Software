namespace GalgoApi.Excepciones
{
    // La operación choca con los datos actuales (correo repetido, hora tomada...). Se responde 409.
    public class ExcepcionConflicto : Exception
    {
        public ExcepcionConflicto(string mensaje) : base(mensaje)
        {
        }
    }
}
