using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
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
            _ => Ok(result.Response)
        };
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);
        if (result == null)
            return Unauthorized(new { message = "Email o contraseña incorrectos." });

        return Ok(result);
    }

    // Perfil del usuario autenticado. El frontend lo usa para comprobar que el token sigue siendo valido.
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