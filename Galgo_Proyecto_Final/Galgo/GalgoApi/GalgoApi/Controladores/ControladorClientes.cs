using GalgoApi.DTOs;
using GalgoApi.Excepciones;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    [ApiController]
    [Route("api/clientes")]
    [Authorize(Roles = Usuario.GESTIONAN_CLIENTES)]
    public class ControladorClientes : ControllerBase
    {
        private readonly IServicioClientes _servicio;

        public ControladorClientes(IServicioClientes servicio)
        {
            _servicio = servicio;
        }

        [HttpGet]
        [ProducesResponseType<IReadOnlyList<ClienteDto>>(StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<ClienteDto>>> ObtenerTodos()
        {
            return Ok(await _servicio.ObtenerTodosAsync());
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType<ClienteDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ClienteDto>> ObtenerPorId(int id)
        {
            var cliente = await _servicio.ObtenerPorIdAsync(id);
            return cliente is null ? NotFound() : Ok(cliente);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Actualizar(int id, GuardarClienteDto dto)
        {
            try
            {
                bool actualizado = await _servicio.ActualizarAsync(id, dto);
                return actualizado ? NoContent() : NotFound();
            }
            catch (ExcepcionConflicto ex)
            {
                // El correo o el teléfono ya pertenecen a otra cuenta.
                return Problem(title: "Conflicto", detail: ex.Message, statusCode: StatusCodes.Status409Conflict);
            }
        }

        // Elimina al cliente y, por ON DELETE CASCADE, sus vehículos, citas y facturas. Solo el maestro.
        [HttpDelete("{id:int}")]
        [Authorize(Roles = Usuario.ROL_ADMIN)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Eliminar(int id)
        {
            bool eliminado = await _servicio.EliminarAsync(id);
            return eliminado ? NoContent() : NotFound();
        }
    }
}
