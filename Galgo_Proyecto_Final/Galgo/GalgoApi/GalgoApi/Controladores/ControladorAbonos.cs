using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    [ApiController]
    [Route("api/abonos")]
    [Authorize(Roles = Usuario.PERSONAL)]
    public class ControladorAbonos : ControllerBase
    {
        private readonly IServicioAbonos _servicio;

        public ControladorAbonos(IServicioAbonos servicio)
        {
            _servicio = servicio;
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType<AbonoDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AbonoDto>> ObtenerPorId(int id)
        {
            var abono = await _servicio.ObtenerPorIdAsync(id);
            return abono is null ? NotFound() : Ok(abono);
        }

        // El personal pide un abono al cliente para comprar una refacción o insumo.
        [HttpPost]
        [Authorize(Roles = Usuario.SOLICITAN_ABONOS)]
        [ProducesResponseType<AbonoDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AbonoDto>> Solicitar(SolicitarAbonoDto dto)
        {
            try
            {
                var creado = await _servicio.SolicitarAsync(dto);
                return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.Id }, creado);
            }
            catch (ExcepcionSolicitudInvalida ex)
            {
                // La cita no existe o el abono es mayor al costo del artículo.
                return Problem(title: "Solicitud inválida", detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
            catch (ExcepcionConflicto ex)
            {
                // La cita no está aprobada o ya tiene factura.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        // Caja o el maestro registran que el cliente ya pagó el abono.
        [HttpPut("{id:int}/recibir")]
        [Authorize(Roles = Usuario.COBRAN_ABONOS)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Recibir(int id)
        {
            try
            {
                bool registrado = await _servicio.RecibirAsync(id);
                return registrado ? NoContent() : NotFound();
            }
            catch (ExcepcionConflicto ex)
            {
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        // El cliente decidió comprar la pieza él mismo (o se devuelve el dinero).
        [HttpPut("{id:int}/anular")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Anular(int id)
        {
            // Un abono ya recibido solo lo anulan caja o el maestro.
            bool puedeAnularRecibido = User.IsInRole(Usuario.ROL_ADMIN) || User.IsInRole(Usuario.ROL_CAJA);

            try
            {
                bool anulado = await _servicio.AnularAsync(id, puedeAnularRecibido);
                return anulado ? NoContent() : NotFound();
            }
            catch (ExcepcionAccesoDenegado ex)
            {
                // Es un problema de permisos (403), no de estado de los datos (409).
                return Problem(title: "Acceso denegado", detail: ex.Message, statusCode: StatusCodes.Status403Forbidden);
            }
            catch (ExcepcionConflicto ex)
            {
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }
    }
}
