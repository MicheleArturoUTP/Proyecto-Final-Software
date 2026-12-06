namespace GalgoApi.DTOs
{
    public record UsuarioDto(int Id, string Rol, string Nombre, string Apellido, string Correo, string? Telefono);
}
