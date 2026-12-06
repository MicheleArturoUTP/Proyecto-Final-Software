using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    public class CambiarEstadoDto
    {
        [Required(ErrorMessage = "El estado es obligatorio.")]
        [StringLength(20, ErrorMessage = "El estado no puede exceder 20 caracteres.")]
        public string Estado { get; set; } = string.Empty;

        // Si no se envía (null) se conserva la nota actual; si se envía vacía, se borra.
        [StringLength(300, ErrorMessage = "La nota no puede exceder 300 caracteres.")]
        public string? Nota { get; set; }
    }
}
