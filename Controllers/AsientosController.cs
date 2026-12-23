using System.Runtime.CompilerServices;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/funciones/{funcionId:int}/asientos")]
[Authorize]
public class AsientosController : ControllerBase
{
    private readonly IAsientosService _asientos;

    public AsientosController(IAsientosService asientos)
    {
        _asientos = asientos;
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(int funcionId, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();
        return Responder(await _asientos.ObtenerMapaAsync(funcionId, usuarioId, ct));
    }

    [HttpPut]
    public async Task<IActionResult> Retener(int funcionId, [FromBody] RetenerAsientosDto dto, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();
        return Responder(await _asientos.RetenerAsync(funcionId, usuarioId, dto, ct));
    }

    [HttpDelete]
    public async Task<IActionResult> Liberar(int funcionId, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();
        return Responder(await _asientos.LiberarAsync(funcionId, usuarioId, ct));
    }

    private bool TryUsuarioId(out Guid usuarioId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out usuarioId);

    private IActionResult Responder(AsientosResult r) => r.Status switch
    {
        AsientosStatus.FuncionNoEncontrada => NotFound(new { message = "Funcion no encontrada." }),
        AsientosStatus.FuncionNoDisponible => BadRequest(new { message = r.Mensaje }),
        AsientosStatus.Invalido => BadRequest(new { message = r.Mensaje }),
        AsientosStatus.Conflicto => Conflict(new { message = r.Mensaje, mapa = r.Mapa }),
        _ => Ok(r.Mapa)
    };

    }
