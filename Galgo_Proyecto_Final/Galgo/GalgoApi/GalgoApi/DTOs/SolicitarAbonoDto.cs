using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    // El personal pide un abono al cliente para que el taller compre una refacción o insumo.
    public class SolicitarAbonoDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe indicar una cita válida.")]
        public int CitaId { get; set; }

        [Required(ErrorMessage = "El artículo es obligatorio.")]
        [StringLength(170, ErrorMessage = "El artículo no puede exceder 170 caracteres.")]
        public string Articulo { get; set; } = string.Empty;

        [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000.")]
        public int Cantidad { get; set; }

        [Range(0.01, 99999.99, ErrorMessage = "El precio unitario debe estar entre 0.01 y 99,999.99.")]
        public decimal PrecioUnitario { get; set; }

        // Lo que el cliente abona ahora. No puede ser mayor al costo del artículo (se valida en el servicio).
        [Range(0.01, 99999.99, ErrorMessage = "El abono debe estar entre 0.01 y 99,999.99.")]
        public decimal Monto { get; set; }
    }
}
