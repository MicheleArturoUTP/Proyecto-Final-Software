using System.Security.Claims;
using System.Text;
using GalgoApi.Modelos;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GalgoApi.Servicios
{
    // Crea el token JWT con el id y el rol del usuario.
    public class ServicioToken : IServicioToken
    {
        private readonly IConfiguration _configuracion;

        public ServicioToken(IConfiguration configuracion)
        {
            _configuracion = configuracion;
        }

        public string Generar(Usuario usuario)
        {
            string clave = _configuracion["Jwt:Clave"]!;   // Program.cs comprueba al arrancar que existe
            int minutosExpiracion = _configuracion.GetValue<int>("Jwt:MinutosExpiracion", 480);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Role, usuario.Rol)
                }),
                Issuer = _configuracion["Jwt:Emisor"],
                Audience = _configuracion["Jwt:Audiencia"],
                Expires = DateTime.UtcNow.AddMinutes(minutosExpiracion),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
                    SecurityAlgorithms.HmacSha256)
            };

            return new JsonWebTokenHandler().CreateToken(descriptor);
        }
    }
}
