using System.ComponentModel.DataAnnotations;
using GalgoApi.Modelos;

namespace GalgoApi.DTOs
{
    // El maestro crea un usuario del personal y le asigna su rol (sus actividades).
    public class CrearUsuarioDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_NOMBRE)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 60 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_APELLIDO)]
        public string Apellido { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres.")]
        [RegularExpression(Patrones.CORREO, ErrorMessage = Patrones.MENSAJE_CORREO)]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(Patrones.TELEFONO, ErrorMessage = Patrones.MENSAJE_TELEFONO)]
        public string Telefono { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es obligatorio.")]
        [AllowedValues(Usuario.ROL_RECEPCION, Usuario.ROL_MECANICO, Usuario.ROL_CAJA, ErrorMessage = "El rol debe ser recepcion, mecanico o caja.")]
        public string Rol { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 100 caracteres.")]
        public string Clave { get; set; } = string.Empty;
    }
}
