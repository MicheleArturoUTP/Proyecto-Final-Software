using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    public class InicioSesionDto
    {
        [Required(ErrorMessage = "El correo es obligatorio.")]
        [StringLength(150, ErrorMessage = "El correo no puede exceder 150 caracteres.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [StringLength(100, ErrorMessage = "La contraseña no puede exceder 100 caracteres.")]
        public string Clave { get; set; } = string.Empty;
    }
}
