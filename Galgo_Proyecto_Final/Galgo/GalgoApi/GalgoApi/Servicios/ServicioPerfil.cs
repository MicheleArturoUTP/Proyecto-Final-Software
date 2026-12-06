using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    public class ServicioPerfil : IServicioPerfil
    {
        private readonly ContextoGalgo _contexto;

        public ServicioPerfil(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        public async Task<UsuarioDto?> ObtenerAsync(int usuarioId)
        {
            var usuario = await _contexto.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == usuarioId);

            return usuario is null ? null : ConvertirADto(usuario);
        }

        public async Task<bool> ActualizarAsync(int usuarioId, GuardarPerfilDto dto)
        {
            var usuario = await _contexto.Usuarios.FindAsync(usuarioId);
            if (usuario is null)
            {
                return false;
            }

            // 400: el correo no se cambia desde el perfil. Si el sitio envía uno distinto, se rechaza.
            if (dto.Correo is not null && Usuario.NormalizarCorreo(dto.Correo) != usuario.Correo)
            {
                throw new ExcepcionSolicitudInvalida("El correo de la cuenta no se puede cambiar desde el perfil.");
            }

            // 409: el teléfono no puede pertenecer a otra cuenta.
            string telefono = Usuario.NormalizarTelefono(dto.Telefono);
            await ValidadorUsuarios.ValidarDatosUnicosAsync(_contexto, usuario.Correo, telefono, usuario.Id);

            usuario.Nombre = dto.Nombre.Trim();
            usuario.Apellido = dto.Apellido.Trim();
            usuario.Telefono = telefono;
            await ValidadorUsuarios.GuardarAsync(_contexto);   // EF detecta qué cambió y genera el UPDATE
            return true;
        }

        // ───────── Métodos privados de apoyo ─────────

        private static UsuarioDto ConvertirADto(Usuario usuario) => new(
            usuario.Id,
            usuario.Rol,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Correo,
            usuario.Telefono);
    }
}
