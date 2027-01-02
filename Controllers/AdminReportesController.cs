using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.Data;
using TaskManagerAPI.Options;
using TaskManagerAPI.Security;
using TaskManagerAPI.Services;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/admin/reportes")]
[Authorize(Policy = Politicas.Admin)]
public class AdminReportesController : ControllerBase
{
    private readonly IReportesService _reportes;
    private readonly CineOpciones _cine;

    public AdminReportesController(IReportesService reportes, CineOpciones cine)
    {
        _reportes = reportes;
        _cine = cine;
    }

    [HttpGet("ventas")]
    public async Task<IActionResult> Ventas([FromQuery] DateOnly? desde, [FromQuery] DateOnly? hasta, CancellationToken ct)
    {
        var fin = hasta ?? DateOnly.FromDateTime(Hora.Hoy());
        var inicio = desde ?? fin.AddDays(1 - _cine.Admin.DiasReportePorDefecto);

        if (inicio > fin)
            return BadRequest(new { message = "La fecha inicial no puede ser posterior a la final." });

        var dias = fin.DayNumber - inicio.DayNumber + 1;
        if (dias > _cine.Admin.MaximoDiasReporte)
            return BadRequest(new { message = $"El rango no puede pasar de {_cine.Admin.MaximoDiasReporte} días." });

        return Ok(await _reportes.VentasAsync(inicio, fin, ct));
    }
}