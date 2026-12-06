using System.ComponentModel.DataAnnotations;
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
    [Route("api/citas")]
    [Authorize]
    public class ControladorCitas : ControllerBase
    {
        private readonly IServicioCitas _servicio;

        public ControladorCitas(IServicioCitas servicio)
        {
            _servicio = servicio;
        }

        // Id del usuario autenticado, tomado del token (nunca de lo que envía el navegador).
        private int UsuarioId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : 0;

        // GET /api/citas/horas?fecha=2026-11-25
        [HttpGet("horas")]
        [Authorize(Roles = Usuario.ROL_CLIENTE)]
        [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IReadOnlyList<string>>> ObtenerHoras(
            [FromQuery][Required(ErrorMessage = "La fecha es obligatoria.")] DateOnly? fecha)
        {
            return Ok(await _servicio.ObtenerHorasDisponiblesAsync(fecha!.Value));
        }

        // GET /api/citas            -> todas
        // GET /api/citas?estado=Pendiente
        [HttpGet]
        [Authorize(Roles = Usuario.PERSONAL)]
        [ProducesResponseType<IReadOnlyList<CitaDto>>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<IReadOnlyList<CitaDto>>> ObtenerTodas([FromQuery] string? estado)
        {
            try
            {
                return Ok(await _servicio.ObtenerTodasAsync(estado));
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // El estado del filtro no existe.
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }

        [HttpGet("mias")]
        [Authorize(Roles = Usuario.ROL_CLIENTE)]
        [ProducesResponseType<IReadOnlyList<CitaDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<CitaDto>>> ObtenerMias()
        {
            return Ok(await _servicio.ObtenerMiasAsync(UsuarioId));
        }

        // El personal ve cualquier cita; el cliente solo las suyas.
        [HttpGet("{id:int}")]
        [ProducesResponseType<CitaDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CitaDto>> ObtenerPorId(int id)
        {
            var cita = await _servicio.ObtenerPorIdAsync(id, UsuarioId, !User.IsInRole(Usuario.ROL_CLIENTE));
            return cita is null ? NotFound() : Ok(cita);
        }

        [HttpPost]
        [Authorize(Roles = Usuario.ROL_CLIENTE)]
        [ProducesResponseType<CitaDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CitaDto>> Solicitar(SolicitarCitaDto dto)
        {
            try
            {
                var creada = await _servicio.SolicitarAsync(UsuarioId, dto);

                // 201 Created con el encabezado Location apuntando a GET /api/citas/{id}.
                return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // Fecha pasada, domingo, hora fuera de horario, servicio que no corresponde al tipo...
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // Esa hora ya fue tomada, o la placa pertenece a otro cliente.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        // Aprobar una cita es cambiar su estado a "Confirmada".
        [HttpPut("{id:int}/estado")]
        [Authorize(Roles = Usuario.GESTIONAN_CITAS)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CambiarEstado(int id, CambiarEstadoDto dto)
        {
            try
            {
                bool actualizado = await _servicio.CambiarEstadoAsync(id, dto);
                return actualizado ? NoContent() : NotFound();
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // El estado indicado no existe.
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // Reactivar una cita cancelada cuya hora ya fue tomada.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }
    }
}
