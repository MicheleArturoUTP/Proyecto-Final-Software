using System.ComponentModel.DataAnnotations;
using System.Globalization;
using GalgoApi.DTOs;
using GalgoApi.Modelos;
using GalgoApi.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalgoApi.Controladores
{
    [ApiController]
    [Route("api/reportes")]
    [Authorize(Roles = Usuario.VEN_REPORTES)]
    public class ControladorReportes : ControllerBase
    {
        private const string TIPO_CSV = "text/csv; charset=utf-8";

        private readonly IServicioReportes _servicio;

        public ControladorReportes(IServicioReportes servicio)
        {
            _servicio = servicio;
        }

        // GET /api/reportes/diario?fecha=2026-11-25
        [HttpGet("diario")]
        [Produces("text/csv")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Diario([FromQuery][Required(ErrorMessage = "La fecha es obligatoria.")] DateOnly? fecha)
        {
            if (!EsFechaRazonable(fecha!.Value))
            {
                return FechaInvalida();
            }

            byte[] csv = await _servicio.GenerarDiarioAsync(fecha!.Value);
            return File(csv, TIPO_CSV, $"reporte-diario-{fecha.Value:yyyy-MM-dd}.csv");
        }

        // GET /api/reportes/mensual?mes=2026-11
        [HttpGet("mensual")]
        [Produces("text/csv")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Mensual([FromQuery][Required(ErrorMessage = "El mes es obligatorio.")] string? mes)
        {
            if (!TryLeerMes(mes, out var primerDia))
            {
                return MesInvalido();
            }

            byte[] csv = await _servicio.GenerarMensualAsync(primerDia);
            return File(csv, TIPO_CSV, $"reporte-mensual-{primerDia:yyyy-MM}.csv");
        }

        // GET /api/reportes/resumen/diario?fecha=2026-11-25   (lo que se ve en pantalla; mismas reglas que el CSV)
        [HttpGet("resumen/diario")]
        [ProducesResponseType<ResumenReporteDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ResumenReporteDto>> ResumenDiario([FromQuery][Required(ErrorMessage = "La fecha es obligatoria.")] DateOnly? fecha)
        {
            if (!EsFechaRazonable(fecha!.Value))
            {
                return FechaInvalida();
            }

            return Ok(await _servicio.ResumirDiarioAsync(fecha.Value));
        }

        // GET /api/reportes/resumen/mensual?mes=2026-11
        [HttpGet("resumen/mensual")]
        [ProducesResponseType<ResumenReporteDto>(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ResumenReporteDto>> ResumenMensual([FromQuery][Required(ErrorMessage = "El mes es obligatorio.")] string? mes)
        {
            if (!TryLeerMes(mes, out var primerDia))
            {
                return MesInvalido();
            }

            return Ok(await _servicio.ResumirMensualAsync(primerDia));
        }

        // Solo se aceptan fechas entre los años 2000 y 2100 (evita errores con fechas extremas como 9999-12-31).
        private static bool EsFechaRazonable(DateOnly fecha)
        {
            return fecha.Year >= 2000 && fecha.Year <= 2100;
        }

        // El mes llega como AAAA-MM; se convierte al primer día de ese mes.
        private static bool TryLeerMes(string? mes, out DateOnly primerDia)
        {
            return DateOnly.TryParseExact(mes + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out primerDia)
                && EsFechaRazonable(primerDia);
        }

        private ActionResult FechaInvalida()
        {
            return Problem(title: "Solicitud inválida", detail: "La fecha debe estar entre los años 2000 y 2100.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        private ActionResult MesInvalido()
        {
            return Problem(title: "Solicitud inválida", detail: "El mes debe tener el formato AAAA-MM, entre los años 2000 y 2100, por ejemplo 2026-11.",
                statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
