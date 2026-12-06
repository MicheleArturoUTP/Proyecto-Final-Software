using System.ComponentModel.DataAnnotations;

namespace GalgoApi.DTOs
{
    // Líneas de la factura que envía el taller. Los totales y las líneas de abonos los calcula el servidor.
    public class CrearFacturaDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe indicar una cita válida.")]
        public int CitaId { get; set; }

        public bool AplicaItbms { get; set; }

        [MaxLength(50, ErrorMessage = "La factura no puede tener más de 50 líneas.")]
        public List<GuardarItemFacturaDto> Items { get; set; } = new();
    }
}
