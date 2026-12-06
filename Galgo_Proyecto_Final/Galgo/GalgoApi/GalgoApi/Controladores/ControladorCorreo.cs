using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    // Herramienta del maestro para comprobar que la configuración SMTP funciona (se prueba desde Swagger).
    [ApiController]
    [Route("api/correo")]
    [Authorize(Roles = Usuario.ROL_ADMIN)]
    public class ControladorCorreo : ControllerBase
    {
        private readonly IServicioCorreo _correo;

        public ControladorCorreo(IServicioCorreo correo)
        {
            _correo = correo;
        }

        // POST /api/correo/prueba   { "correo": "alguien@correo.com" }
        [HttpPost("prueba")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> Probar(PruebaCorreoDto dto)
        {
            try
            {
                await _correo.EnviarAsync(
                    dto.Correo.Trim(),
                    "Prueba de correo - Servicios Galgo",
                    "Si recibes este mensaje, el envío de correos de Servicios Galgo funciona correctamente.");
                return NoContent();
            }
            catch (ExcepcionServicioNoDisponible ex)
            {
                // Sin configurar o el servidor SMTP no respondió: el mensaje dice qué revisar.
                return Problem(title: "Servicio no disponible", detail: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
    }
}
