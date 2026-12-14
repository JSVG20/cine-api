using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Security;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/admin/usuarios")]
[Authorize(Policy = Politicas.Admin)]
public class AdminUsuariosController : ControllerBase
{
    private readonly IAdminUsuariosService _usuarios;

    public AdminUsuariosController(IAdminUsuariosService usuarios)
    {
        _usuarios = usuarios;
    }

    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? q, CancellationToken ct) =>
        Ok(await _usuarios.ListarAsync(q, ct));

    [HttpPut("{id:guid}/rol")]
    public async Task<IActionResult> CambiarRol(Guid id, [FromBody] CambiarRolDto dto, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
            return Unauthorized();

        var r = await _usuarios.CambiarRolAsync(actorId, id, dto.Role, ct);
        return r.Status switch
        {
            CambiarRolStatus.RolInvalido => BadRequest(new { message = "Rol no válido. Usa Cliente o Admin." }),
            CambiarRolStatus.NoPuedesCambiarTuRol => BadRequest(new { message = "No puedes cambiar tu propio rol." }),
            CambiarRolStatus.NoEncontrado => NotFound(new { message = "Usuario no encontrado." }),
            CambiarRolStatus.UltimoAdmin => Conflict(new { message = "Debe quedar al menos un administrador." }),
         _ => Ok(r.Usuario)
        };
    }
}
