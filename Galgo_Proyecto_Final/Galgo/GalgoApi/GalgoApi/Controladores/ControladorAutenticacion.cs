using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GalgoApi.Controladores
{
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    [EnableRateLimiting("auth")]   // Máximo de solicitudes por minuto y por IP (ver Program.cs)
    public class ControladorAutenticacion : ControllerBase
    {
        private readonly IServicioAutenticacion _servicio;

        public ControladorAutenticacion(IServicioAutenticacion servicio)
        {
            _servicio = servicio;
        }

        [HttpPost("registro")]
        [ProducesResponseType<SesionDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<SesionDto>> Registrar(RegistroDto dto)
        {
            try
            {
                var sesion = await _servicio.RegistrarAsync(dto);
                return Created("/api/perfil", sesion);
            }
            catch (ExcepcionConflicto ex)
            {
                // Ya existe una cuenta con ese correo o ese teléfono.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        [HttpPost("login")]
        [ProducesResponseType<SesionDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
        public async Task<ActionResult<SesionDto>> IniciarSesion(InicioSesionDto dto)
        {
            var sesion = await _servicio.IniciarSesionAsync(dto);

            // Mensaje genérico: no revela si el correo existe.
            return sesion is null
                ? Problem(title: "No autorizado", detail: "Correo o contraseña incorrectos.", statusCode: StatusCodes.Status401Unauthorized)
                : Ok(sesion);
        }
    }
}
