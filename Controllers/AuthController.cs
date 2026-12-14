using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Options;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly CineOpciones _cine;

    public AuthController(IAuthService authService, CineOpciones cine)
    {
        _authService = authService;
        _cine = cine;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(dto);
        return result.Status switch
        {
            RegisterStatus.EmailDuplicado => Conflict(new { message = "Ya existe una cuenta con ese email." }),
            RegisterStatus.CedulaDuplicada => Conflict(new { message = "Ya existe una cuenta con esa cédula." }),
            RegisterStatus.DemasiadoPronto => StatusCode(StatusCodes.Status429TooManyRequests,
                new { message = $"Ya enviamos un código a ese correo. Espera {result.EsperaSegundos} segundos para pedir otro." }),
            RegisterStatus.ErrorCorreo => StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { message = "No pudimos enviar el correo de confirmación. Inténtalo de nuevo en unos minutos." }),
            _ => Ok(result.Response)
        };
    }

    [HttpPost("verify-email")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> VerifyEmail([FromBody] VerificarEmailDto dto)
    {
        var result = await _authService.VerificarEmailAsync(dto);
        return result.Status switch
        {
            VerificarStatus.DemasiadosIntentos => BadRequest(new { message = "Demasiados intentos fallidos. Pide un código nuevo.", code = "CODIGO_BLOQUEADO" }),
            VerificarStatus.CodigoInvalido => BadRequest(new { message = "El código es incorrecto o ya venció.", code = "CODIGO_INVALIDO" }),
            _ => Ok(result.Response)
        };
    }

    [HttpPost("resend-code")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResendCode([FromBody] ReenviarCodigoDto dto)
    {
        await _authService.ReenviarCodigoAsync(dto.Email);
        return Ok(new
        {
            message = "Si el correo está pendiente de confirmar, te enviamos un código nuevo.",
            segundosParaReenviar = _cine.Verificacion.SegundosEntreEnvios
        });
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);
        return result.Status switch
        {
            LoginStatus.Invalido => Unauthorized(new { message = "Email o contraseña incorrectos." }),
            LoginStatus.EmailNoVerificado => StatusCode(StatusCodes.Status403Forbidden,
                new { message = "Debes confirmar tu correo antes de iniciar sesión.", code = "EMAIL_NO_VERIFICADO", email = dto.Email.Trim().ToLowerInvariant() }),
            _ => Ok(result.Response)
        };
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return Unauthorized();

        var profile = await _authService.GetProfileAsync(id);
        return profile is null ? Unauthorized() : Ok(profile);
    }
}