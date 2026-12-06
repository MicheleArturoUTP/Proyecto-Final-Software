namespace GalgoApi.DTOs
{
    // Expresiones regulares que usan los DTO para validar datos.
    public static class Patrones
    {
        public const string CORREO = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        // Teléfono de Panamá: exactamente 8 dígitos, con "+507" opcional al inicio.
        // Se permiten espacios, guiones y paréntesis (ej. "6534-1294" o "+507 6534 1294"); hasta 20 caracteres escritos.
        public const string TELEFONO = @"^(?=.{8,20}$)(?:\+[\s\-()]*5[\s\-()]*0[\s\-()]*7(?=(?:\D*\d){8}\D*$)|(?=(?:\D*\d){8}\D*$))[0-9\-\s()]+$";

        // Placa: 2 a 12 caracteres (letras, números, guiones o espacios).
        public const string PLACA = @"^[A-Za-z0-9][A-Za-z0-9\- ]{0,10}[A-Za-z0-9]$";

        // Nombres, apellidos, marca y color: solo letras (con tildes y ñ), espacios, guiones o apóstrofos.
        public const string SOLO_LETRAS = @"^\p{L}(?:[\p{L}'\- ]*\p{L})?$";

        public const string MENSAJE_CORREO = "Escriba un correo válido.";
        public const string MENSAJE_TELEFONO = "El teléfono debe tener exactamente 8 dígitos, sin contar el +507 opcional ni los espacios o guiones (por ejemplo 6123-4567 o +507 6123 4567).";
        public const string MENSAJE_PLACA = "La placa debe tener entre 2 y 12 caracteres (letras sin tilde, números, guiones o espacios).";
        public const string MENSAJE_NOMBRE = "El nombre solo puede tener letras (y espacios, guiones o apóstrofos entre ellas).";
        public const string MENSAJE_APELLIDO = "El apellido solo puede tener letras (y espacios, guiones o apóstrofos entre ellas).";
        public const string MENSAJE_MARCA = "La marca solo puede tener letras (y espacios o guiones entre ellas), sin números.";
        public const string MENSAJE_COLOR = "El color solo puede tener letras (y espacios o guiones entre ellas), sin números.";
    }
}
