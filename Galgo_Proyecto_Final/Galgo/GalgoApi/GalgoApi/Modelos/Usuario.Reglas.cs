namespace GalgoApi.Modelos
{
    public partial class Usuario
    {
        // Roles posibles de un usuario (se usan también en [Authorize(Roles = ...)]).
        public const string ROL_CLIENTE = "cliente";
        public const string ROL_ADMIN = "admin";            // Usuario maestro: todos los permisos y crea al personal
        public const string ROL_RECEPCION = "recepcion";
        public const string ROL_MECANICO = "mecanico";
        public const string ROL_CAJA = "caja";

        // Roles que el maestro puede asignar al crear o editar personal. El maestro (admin) no se crea desde el sitio.
        public static readonly IReadOnlyList<string> ROLES_ASIGNABLES = new[] { ROL_RECEPCION, ROL_MECANICO, ROL_CAJA };

        // Qué roles pueden hacer cada actividad (el maestro está en todos).
        public const string PERSONAL = ROL_ADMIN + "," + ROL_RECEPCION + "," + ROL_MECANICO + "," + ROL_CAJA;   // entra al panel y ve citas
        public const string GESTIONAN_CITAS = ROL_ADMIN + "," + ROL_RECEPCION + "," + ROL_MECANICO;             // aprobar, estado y nota
        public const string GESTIONAN_CLIENTES = ROL_ADMIN + "," + ROL_RECEPCION;                               // ver y editar clientes
        public const string SOLICITAN_ABONOS = ROL_ADMIN + "," + ROL_RECEPCION + "," + ROL_MECANICO;            // pedir abono por una refacción
        public const string COBRAN_ABONOS = ROL_ADMIN + "," + ROL_CAJA;                                         // registrar el abono recibido
        public const string VEN_FACTURAS = ROL_ADMIN + "," + ROL_RECEPCION + "," + ROL_CAJA;
        public const string FACTURAN = ROL_ADMIN + "," + ROL_CAJA;                                              // crear y enviar facturas
        public const string VEN_REPORTES = ROL_ADMIN + "," + ROL_CAJA;

        public string NombreCompleto
        {
            get { return $"{Nombre} {Apellido}"; }
        }

        // El correo se guarda sin espacios y en minúsculas.
        public static string NormalizarCorreo(string correo)
        {
            return correo.Trim().ToLowerInvariant();
        }

        // El teléfono se guarda solo con sus 8 dígitos: sin espacios, guiones ni el "+507",
        // para que el mismo número escrito de otra forma no se duplique.
        public static string NormalizarTelefono(string telefono)
        {
            string limpio = telefono.Trim();
            string digitos = new string(limpio.Where(char.IsAsciiDigit).ToArray());
            bool conPrefijo = limpio.StartsWith('+') && digitos.StartsWith("507");
            return conPrefijo ? digitos[3..] : digitos;
        }
    }
}
