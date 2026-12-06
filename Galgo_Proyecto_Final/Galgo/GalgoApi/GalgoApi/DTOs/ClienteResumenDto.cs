namespace GalgoApi.DTOs
{
    // Datos del cliente que van dentro de una cita o una factura.
    public record ClienteResumenDto(int Id, string Nombre, string Apellido, string Correo, string? Telefono);
}
