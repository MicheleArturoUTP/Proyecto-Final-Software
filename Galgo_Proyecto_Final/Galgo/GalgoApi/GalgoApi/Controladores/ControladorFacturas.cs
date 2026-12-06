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
    [Route("api/facturas")]
    [Authorize]
    public class ControladorFacturas : ControllerBase
    {
        private readonly IServicioFacturas _servicio;

        public ControladorFacturas(IServicioFacturas servicio)
        {
            _servicio = servicio;
        }

        // Id del usuario autenticado, tomado del token (nunca de lo que envía el navegador).
        private int UsuarioId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : 0;

        [HttpGet]
        [Authorize(Roles = Usuario.VEN_FACTURAS)]
        [ProducesResponseType<IReadOnlyList<FacturaDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<FacturaDto>>> ObtenerTodas()
        {
            return Ok(await _servicio.ObtenerTodasAsync());
        }

        [HttpGet("mias")]
        [Authorize(Roles = Usuario.ROL_CLIENTE)]
        [ProducesResponseType<IReadOnlyList<FacturaDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<FacturaDto>>> ObtenerMias()
        {
            return Ok(await _servicio.ObtenerMiasAsync(UsuarioId));
        }

        // El personal con permiso ve cualquier factura; el cliente solo las suyas.
        [HttpGet("{id:int}")]
        [Authorize(Roles = Usuario.ROL_CLIENTE + "," + Usuario.VEN_FACTURAS)]
        [ProducesResponseType<FacturaDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<FacturaDto>> ObtenerPorId(int id)
        {
            var factura = await _servicio.ObtenerPorIdAsync(id, UsuarioId, !User.IsInRole(Usuario.ROL_CLIENTE));
            return factura is null ? NotFound() : Ok(factura);
        }

        [HttpPost]
        [Authorize(Roles = Usuario.FACTURAN)]
        [ProducesResponseType<FacturaDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<FacturaDto>> Crear(CrearFacturaDto dto)
        {
            try
            {
                var creada = await _servicio.CrearAsync(dto);

                // 201 Created con el encabezado Location apuntando a GET /api/facturas/{id}.
                return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // La cita indicada no existe.
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // La cita no está aprobada o ya tiene factura.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        // El cliente pide que la factura le llegue por correo; el panel lo muestra como "Cliente pidió envío".
        [HttpPost("{id:int}/solicitar-envio")]
        [Authorize(Roles = Usuario.ROL_CLIENTE)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SolicitarEnvio(int id)
        {
            bool registrado = await _servicio.SolicitarEnvioAsync(id, UsuarioId);
            return registrado ? NoContent() : NotFound();
        }

        // Caja o el maestro envían la factura al correo del cliente.
        [HttpPost("{id:int}/enviar")]
        [Authorize(Roles = Usuario.FACTURAN)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        public async Task<IActionResult> Enviar(int id)
        {
            try
            {
                bool enviada = await _servicio.EnviarAsync(id);
                return enviada ? NoContent() : NotFound();
            }
            catch (ExcepcionServicioNoDisponible ex)
            {
                // El correo no está configurado o el servidor SMTP no respondió.
                return Problem(title: "Servicio no disponible", detail: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
    }
}
