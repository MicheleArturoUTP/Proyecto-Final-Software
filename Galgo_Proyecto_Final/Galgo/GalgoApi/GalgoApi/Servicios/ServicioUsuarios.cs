using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    // El maestro crea y edita al personal (recepción, mecánico, caja) y le asigna su rol.
    public class ServicioUsuarios : IServicioUsuarios
    {
        // Mismo costo que ServicioAutenticacion.
        private const int COSTO_BCRYPT = 12;

        private readonly ContextoGalgo _contexto;

        public ServicioUsuarios(ContextoGalgo contexto)
        {
            _contexto = contexto;
        }

        // Devuelve todo el personal, incluido el maestro (que se muestra pero no se edita).
        public async Task<IReadOnlyList<UsuarioDto>> ObtenerPersonalAsync()
        {
            return await _contexto.Usuarios
                .AsNoTracking()
                .Where(u => u.Rol != Usuario.ROL_CLIENTE)
                .OrderBy(u => u.Rol != Usuario.ROL_ADMIN)   // El maestro primero
                .ThenBy(u => u.Apellido)
                .ThenBy(u => u.Nombre)
                .Select(u => new UsuarioDto(u.Id, u.Rol, u.Nombre, u.Apellido, u.Correo, u.Telefono))
                .ToListAsync();
        }

        public async Task<UsuarioDto> CrearAsync(CrearUsuarioDto dto)
        {
            string correo = Usuario.NormalizarCorreo(dto.Correo);
            string telefono = Usuario.NormalizarTelefono(dto.Telefono);

            ValidarRol(dto.Rol);
            await ValidadorUsuarios.ValidarDatosUnicosAsync(_contexto, correo, telefono, 0);

            var usuario = new Usuario
            {
                Rol = dto.Rol,
                Nombre = dto.Nombre.Trim(),
                Apellido = dto.Apellido.Trim(),
                Correo = correo,
                Telefono = telefono,
                ClaveHash = BCrypt.Net.BCrypt.EnhancedHashPassword(dto.Clave, COSTO_BCRYPT)
            };

            _contexto.Usuarios.Add(usuario);
            await ValidadorUsuarios.GuardarAsync(_contexto);

            return ConvertirADto(usuario);
        }

        public async Task<bool> ActualizarAsync(int id, GuardarUsuarioDto dto)
        {
            var usuario = await BuscarPersonalAsync(id);
            if (usuario is null)
            {
                return false;
            }

            string correo = Usuario.NormalizarCorreo(dto.Correo);
            string telefono = Usuario.NormalizarTelefono(dto.Telefono);

            ValidarRol(dto.Rol);

            // 400: la contraseña es opcional al editar, pero si se escribe debe tener entre 8 y 100 caracteres.
            string? clave = string.IsNullOrWhiteSpace(dto.Clave) ? null : dto.Clave;
            if (clave is not null && clave.Length < 8)
            {
                throw new ExcepcionSolicitudInvalida("La contraseña debe tener entre 8 y 100 caracteres.");
            }

            await ValidadorUsuarios.ValidarDatosUnicosAsync(_contexto, correo, telefono, id);

            usuario.Rol = dto.Rol;
            usuario.Nombre = dto.Nombre.Trim();
            usuario.Apellido = dto.Apellido.Trim();
            usuario.Correo = correo;
            usuario.Telefono = telefono;
            if (clave is not null)
            {
                usuario.ClaveHash = BCrypt.Net.BCrypt.EnhancedHashPassword(clave, COSTO_BCRYPT);
            }

            await ValidadorUsuarios.GuardarAsync(_contexto);
            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var usuario = await BuscarPersonalAsync(id);
            if (usuario is null)
            {
                return false;
            }

            _contexto.Usuarios.Remove(usuario);
            await _contexto.SaveChangesAsync();
            return true;
        }

        // ───────── Métodos privados de apoyo ─────────

        // Solo personal con rol asignable: el maestro y los clientes responden como si no existieran (404).
        private async Task<Usuario?> BuscarPersonalAsync(int id)
        {
            string[] roles = Usuario.ROLES_ASIGNABLES.ToArray();
            return await _contexto.Usuarios.FirstOrDefaultAsync(u => u.Id == id && roles.Contains(u.Rol));
        }

        private static void ValidarRol(string rol)
        {
            if (!Usuario.ROLES_ASIGNABLES.Contains(rol))
            {
                throw new ExcepcionSolicitudInvalida("El rol debe ser recepcion, mecanico o caja.");
            }
        }

        private static UsuarioDto ConvertirADto(Usuario usuario) => new(
            usuario.Id,
            usuario.Rol,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Correo,
            usuario.Telefono);
    }
}
