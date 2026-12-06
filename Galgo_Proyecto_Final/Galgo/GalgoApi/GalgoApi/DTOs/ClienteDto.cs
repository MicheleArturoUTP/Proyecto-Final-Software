namespace GalgoApi.DTOs
{
    // Fila de la lista de clientes del panel (incluye cuántas citas tiene).
    public record ClienteDto(int Id, string Rol, string Nombre, string Apellido, string Correo, string? Telefono, int TotalCitas);
}
