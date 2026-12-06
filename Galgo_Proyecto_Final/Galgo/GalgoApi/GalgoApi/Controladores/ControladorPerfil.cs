using System.Security.Claims;
using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    [ApiController]
    [Route("api/perfil")]
    [Authorize(Roles = Usuario.ROL_CLIENTE)]
    public class ControladorPerfil : ControllerBase
    {
        private readonly IServicioPerfil _servicio;

        public ControladorPerfil(IServicioPerfil servicio)
        {
            _servicio = servicio;
        }

        // Id del usuario autenticado, tomado del token (nunca de lo que envía el navegador).
        private int UsuarioId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : 0;

        [HttpGet]
        [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<UsuarioDto>> Obtener()
        {
            var perfil = await _servicio.ObtenerAsync(UsuarioId);

            // Token válido pero la cuenta ya no existe (la eliminó el administrador): la sesión ya no sirve.
            return perfil is null
                ? Problem(title: "No autorizado", detail: "La cuenta ya no existe.", statusCode: StatusCodes.Status401Unauthorized)
                : Ok(perfil);
        }

        [HttpPut]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Actualizar(GuardarPerfilDto dto)
        {
            try
            {
                bool actualizado = await _servicio.ActualizarAsync(UsuarioId, dto);
                return actualizado
                    ? NoContent()
                    : Problem(title: "No autorizado", detail: "La cuenta ya no existe.", statusCode: StatusCodes.Status401Unauthorized);
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // Intentó cambiar el correo desde el perfil.
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // El teléfono ya pertenece a otra cuenta.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }
    }
}
