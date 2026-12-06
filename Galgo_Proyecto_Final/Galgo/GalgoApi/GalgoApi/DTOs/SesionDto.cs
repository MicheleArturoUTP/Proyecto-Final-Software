namespace GalgoApi.DTOs
{
    // Respuesta de registro e inicio de sesión: el token JWT y los datos del usuario.
    public record SesionDto(string Token, UsuarioDto Usuario);
}
