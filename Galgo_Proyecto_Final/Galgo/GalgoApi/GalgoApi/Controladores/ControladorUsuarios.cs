using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    // Solo el maestro (admin) crea y administra al personal y le asigna su rol.
    [ApiController]
    [Route("api/usuarios")]
    [Authorize(Roles = Usuario.ROL_ADMIN)]
    public class ControladorUsuarios : ControllerBase
    {
        private readonly IServicioUsuarios _servicio;

        public ControladorUsuarios(IServicioUsuarios servicio)
        {
            _servicio = servicio;
        }

        [HttpGet]
        [ProducesResponseType<IReadOnlyList<UsuarioDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<UsuarioDto>>> ObtenerPersonal()
        {
            return Ok(await _servicio.ObtenerPersonalAsync());
        }

        [HttpPost]
        [ProducesResponseType<UsuarioDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<UsuarioDto>> Crear(CrearUsuarioDto dto)
        {
            try
            {
                var creado = await _servicio.CrearAsync(dto);
                return Created($"/api/usuarios/{creado.Id}", creado);
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // El correo o el teléfono ya pertenecen a otra cuenta.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Actualizar(int id, GuardarUsuarioDto dto)
        {
            try
            {
                bool actualizado = await _servicio.ActualizarAsync(id, dto);
                return actualizado ? NoContent() : NotFound();
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Eliminar(int id)
        {
            bool eliminado = await _servicio.EliminarAsync(id);
            return eliminado ? NoContent() : NotFound();
        }
    }
}
