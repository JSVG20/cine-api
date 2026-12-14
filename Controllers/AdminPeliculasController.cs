using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Security;
using TaskManagerAPI.Services;

namespace TaskManagerAPI.Controllers;

[ApiController]
[Route("api/admin/peliculas")]
[Authorize(Policy = Politicas.Admin)]
public class AdminPeliculasController : ControllerBase
{
    private readonly IAdminPeliculasService _peliculas;

    public AdminPeliculasController(IAdminPeliculasService peliculas)
    {
        _peliculas = peliculas;
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await _peliculas.ListarAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id, CancellationToken ct)
    {
        var p = await _peliculas.ObtenerAsync(id, ct);
        return p is null ? NotFound(new { message = "Película no encontrada." }) : Ok(p);
    }

    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] PeliculaGuardarDto dto, CancellationToken ct)
    {
        var r = await _peliculas.CrearAsync(dto, ct);
        return r.Status switch
        {
            GuardarPeliculaStatus.TituloDuplicado => Conflict(new { message = "Ya existe una película con ese título." }),
            _ => CreatedAtAction(nameof(Obtener), new { id = r.Pelicula!.Id }, r.Pelicula)
        };
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] PeliculaGuardarDto dto, CancellationToken ct)
    {
        var r = await _peliculas.ActualizarAsync(id, dto, ct);
        return r.Status switch
        {
            GuardarPeliculaStatus.NoEncontrada => NotFound(new { message = "Película no encontrada." }),
            GuardarPeliculaStatus.TituloDuplicado => Conflict(new { message = "Ya existe una película con ese título." }),
            _ => Ok(r.Pelicula)
        };
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct) =>
        await _peliculas.EliminarAsync(id, ct)
            ? NoContent()
            : NotFound(new { message = "Película no encontrada." });
}