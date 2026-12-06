using Microsoft.EntityFrameworkCore;
using GalgoApi.Datos;
using GalgoApi.DTOs;
using GalgoApi.Modelos;

namespace GalgoApi.Servicios
{
    public class ServicioAutenticacion : IServicioAutenticacion
    {
        // Costo del hash BCrypt: cada +1 duplica el tiempo de cálculo (y el de un ataque de fuerza bruta).
        private const int COSTO_BCRYPT = 12;

        // Hash de relleno: así la respuesta tarda lo mismo aunque el correo no exista.
        private static readonly string HASH_DE_RELLENO = BCrypt.Net.BCrypt.EnhancedHashPassword("relleno-no-es-una-clave", COSTO_BCRYPT);

        private readonly ContextoGalgo _contexto;
        private readonly IServicioToken _tokens;
        private readonly IConfiguration _configuracion;
        private readonly ILogger<ServicioAutenticacion> _registro;
        private readonly IHostEnvironment _entorno;

        public ServicioAutenticacion(ContextoGalgo contexto, IServicioToken tokens, IConfiguration configuracion, ILogger<ServicioAutenticacion> registro, IHostEnvironment entorno)
        {
            _entorno = entorno;
            _contexto = contexto;
            _tokens = tokens;
            _configuracion = configuracion;
            _registro = registro;
        }

        public async Task<SesionDto> RegistrarAsync(RegistroDto dto)
        {
            string correo = Usuario.NormalizarCorreo(dto.Correo);
            string telefono = Usuario.NormalizarTelefono(dto.Telefono);

            // 409: no pueden existir dos cuentas con el mismo correo ni con el mismo teléfono.
            await ValidadorUsuarios.ValidarDatosUnicosAsync(_contexto, correo, telefono, 0);

            // El rol siempre es cliente: nadie puede crearse como administrador desde el registro.
            var usuario = new Usuario
            {
                Rol = Usuario.ROL_CLIENTE,
                Nombre = dto.Nombre.Trim(),
                Apellido = dto.Apellido.Trim(),
                Correo = correo,
                Telefono = telefono,
                ClaveHash = BCrypt.Net.BCrypt.EnhancedHashPassword(dto.Clave, COSTO_BCRYPT)
            };

            _contexto.Usuarios.Add(usuario);
            await ValidadorUsuarios.GuardarAsync(_contexto);   // Aquí SQL Server asigna el Id

            return new SesionDto(_tokens.Generar(usuario), ConvertirADto(usuario));
        }

        // Devuelve null si el correo o la contraseña no coinciden (el controlador responde 401).
        public async Task<SesionDto?> IniciarSesionAsync(InicioSesionDto dto)
        {
            string correo = Usuario.NormalizarCorreo(dto.Correo);

            var usuario = await _contexto.Usuarios
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Correo == correo);

            // Se verifica siempre (aunque el correo no exista) y el resultado es el mismo en ambos casos.
            bool claveCorrecta = BCrypt.Net.BCrypt.EnhancedVerify(dto.Clave, usuario?.ClaveHash ?? HASH_DE_RELLENO);

            if (usuario is null || !claveCorrecta)
            {
                return null;
            }

            return new SesionDto(_tokens.Generar(usuario), ConvertirADto(usuario));
        }

        // Crea el administrador inicial la primera vez que arranca la API.
        public async Task AsegurarAdministradorAsync()
        {
            if (await _contexto.Usuarios.AnyAsync(u => u.Rol == Usuario.ROL_ADMIN))
            {
                return;
            }

            string correo = _configuracion["AdminInicial:Correo"] ?? string.Empty;
            string clave = _configuracion["AdminInicial:Clave"] ?? string.Empty;

            if (string.IsNullOrWhiteSpace(correo) || clave.Length < 8)
            {
                _registro.LogWarning(
                    "No existe ningún administrador y falta la sección AdminInicial (Correo y Clave de 8 o más caracteres). " +
                    "Defínala con user-secrets o variables de entorno para poder entrar al panel.");
                return;
            }

            // Fuera de desarrollo no se acepta una clave corta como la de los ejemplos (Admin123).
            if (!_entorno.IsDevelopment() && clave.Length < 12)
            {
                _registro.LogWarning(
                    "AdminInicial:Clave debe tener al menos 12 caracteres fuera de Development. No se creó el administrador.");
                return;
            }

            // Si el correo ya lo usa otra cuenta, se avisa en el registro y la API sigue arrancando.
            string correoNormalizado = Usuario.NormalizarCorreo(correo);
            if (await _contexto.Usuarios.AnyAsync(u => u.Correo == correoNormalizado))
            {
                _registro.LogWarning(
                    "No se creó el administrador inicial: el correo {Correo} ya pertenece a otra cuenta. Cambie AdminInicial:Correo.", correoNormalizado);
                return;
            }

            _contexto.Usuarios.Add(new Usuario
            {
                Rol = Usuario.ROL_ADMIN,
                Nombre = (_configuracion["AdminInicial:Nombre"] ?? "Encargado").Trim(),
                Apellido = (_configuracion["AdminInicial:Apellido"] ?? "Galgo").Trim(),
                Correo = correoNormalizado,
                ClaveHash = BCrypt.Net.BCrypt.EnhancedHashPassword(clave, COSTO_BCRYPT)
            });
            await _contexto.SaveChangesAsync();

            _registro.LogInformation("Administrador inicial creado: {Correo}", correoNormalizado);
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
