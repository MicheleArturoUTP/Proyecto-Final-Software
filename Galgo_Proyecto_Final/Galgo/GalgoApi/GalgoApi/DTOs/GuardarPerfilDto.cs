using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    // Datos que el cliente puede cambiar de su perfil (el correo no se puede cambiar).
    public class GuardarPerfilDto
    {
        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_NOMBRE)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El apellido es obligatorio.")]
        [StringLength(60, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 60 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_APELLIDO)]
        public string Apellido { get; set; } = string.Empty;

        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres.")]
        [RegularExpression(Patrones.CORREO, ErrorMessage = Patrones.MENSAJE_CORREO)]
        public string? Correo { get; set; }

        [Required(ErrorMessage = "El teléfono es obligatorio.")]
        [RegularExpression(Patrones.TELEFONO, ErrorMessage = Patrones.MENSAJE_TELEFONO)]
        public string Telefono { get; set; } = string.Empty;
    }
}
