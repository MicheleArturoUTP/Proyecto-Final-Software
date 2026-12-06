using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    public class GuardarItemFacturaDto
    {
        [Required(ErrorMessage = "La descripción de cada línea es obligatoria.")]
        [StringLength(200, ErrorMessage = "La descripción no puede exceder 200 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000.")]
        public int Cantidad { get; set; }

        [Range(0, 99999.99, ErrorMessage = "El precio debe estar entre 0 y 99,999.99.")]
        public decimal Precio { get; set; }
    }
}
