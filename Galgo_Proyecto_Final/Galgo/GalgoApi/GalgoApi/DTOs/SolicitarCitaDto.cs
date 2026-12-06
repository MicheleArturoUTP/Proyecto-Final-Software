using System.ComponentModel.DataAnnotations;
using GalgoApi.Modelos;

namespace GalgoApi.DTOs
{
    public class SolicitarCitaDto
    {
        [Required(ErrorMessage = "El campo Marca es obligatorio.")]
        [StringLength(40, MinimumLength = 2, ErrorMessage = "La marca debe tener entre 2 y 40 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_MARCA)]
        public string Marca { get; set; } = string.Empty;

        [Required(ErrorMessage = "El campo Placa es obligatorio.")]
        [StringLength(12, ErrorMessage = "La placa no puede exceder 12 caracteres.")]
        [RegularExpression(Patrones.PLACA, ErrorMessage = Patrones.MENSAJE_PLACA)]
        public string Placa { get; set; } = string.Empty;

        [Required(ErrorMessage = "El campo Color es obligatorio.")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "El color debe tener entre 2 y 30 caracteres.")]
        [RegularExpression(Patrones.SOLO_LETRAS, ErrorMessage = Patrones.MENSAJE_COLOR)]
        public string Color { get; set; } = string.Empty;

        [Required(ErrorMessage = "El tipo de cita es obligatorio.")]
        [AllowedValues(Cita.TIPO_REVISION, Cita.TIPO_REPARACION, Cita.TIPO_ADICIONALES, ErrorMessage = "El tipo debe ser revision, reparacion o adicionales.")]
        public string Tipo { get; set; } = string.Empty;

        // Los servicios son opcionales. Cada nombre se valida en el servicio (no hay anotación por elemento).
        [MaxLength(20, ErrorMessage = "No se pueden elegir más de 20 servicios.")]
        public List<string> Servicios { get; set; } = new();

        // Nullable a propósito: así [Required] detecta cuando no se envía.
        [Required(ErrorMessage = "La fecha es obligatoria.")]
        public DateOnly? Fecha { get; set; }

        [Required(ErrorMessage = "La hora es obligatoria.")]
        [RegularExpression(@"^([01]\d|2[0-3]):00$", ErrorMessage = "La hora debe ser en punto, p. ej. 09:00.")]
        public string Hora { get; set; } = string.Empty;

        [Required(ErrorMessage = "La descripción es obligatoria.")]
        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string Descripcion { get; set; } = string.Empty;
    }
}
