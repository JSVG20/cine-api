using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Controllers
{
    [ApiController]
    [Route("api")]
    [Authorize]
    public class ComprasController : ControllerBase
    {
        private readonly IComprasService _compras;
        public ComprasController(IComprasService compras)
        {
            _compras = compras;
        }

        [HttpPost("funciones/{funcionId:int}/compras")]
        public async Task<IActionResult> Comprar(int funcionId, CancellationToken ct)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)) return Unauthorized();
            var r = await _compras.ComprarAsync(funcionId, usuarioId, ct);
            return r.Status switch
            {
                ComprasStatus.FuncionNoDisponible => NotFound(new { message = "Funcion no encontrada." }),
                ComprasStatus.FuncionNoEncontrada => BadRequest(new { message = r.Mensaje }),
                ComprasStatus.SinReserva => Conflict(new { message = r.Mensaje }),
                ComprasStatus.PagoRechazado => StatusCode(StatusCodes.Status402PaymentRequired, new { message = r.Mensaje}),
                _ => Ok(r.Compra)
            };
        }

        [HttpGet("compras")]
        public async Task<IActionResult> Mias(CancellationToken ct)
        {
            if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var usuarioId)) return Unauthorized();
            return Ok(await _compras.ListarAsync(usuarioId, ct));
        }
    }
}
