using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    // Correo al que el administrador envía un mensaje de prueba para comprobar la configuración SMTP.
    public class PruebaCorreoDto
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres.")]
        [RegularExpression(Patrones.CORREO, ErrorMessage = Patrones.MENSAJE_CORREO)]
        public string Correo { get; set; } = string.Empty;
    }
}
