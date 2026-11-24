using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Controllers;

// La cartelera es publica: cualquiera puede verla sin iniciar sesion.
[ApiController]
[Route("api/[controller]")]
public class PeliculasController : ControllerBase
{
    private const int DiasVisibles = 7;

    private readonly CineDbContext _db;

    public PeliculasController(CineDbContext db)
    {
        _db = db;
    }

    // GET /api/peliculas?estado=EnCartelera|Proximamente&genero=Comedia&q=pipo
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] string? estado, [FromQuery] string? genero, [FromQuery] string? q, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(estado) && !EstadoPelicula.EsValido(estado))
            return BadRequest(new { message = "Estado no válido. Usa EnCartelera o Proximamente." });

        var query = _db.Peliculas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(estado))
            query = query.Where(p => p.Estado == estado);

        if (!string.IsNullOrWhiteSpace(genero))
            query = query.Where(p => p.Generos.Contains(genero));

        if (!string.IsNullOrWhiteSpace(q))
        {
            var patron = $"%{EscaparLike(q.Trim())}%";
            query = query.Where(p => EF.Functions.ILike(p.Titulo, patron));
        }

        var peliculas = await query.ToListAsync(ct);

        // En cartelera: las mas recientes primero. Proximamente: la que estrena antes primero.
        var lista = peliculas
            .OrderBy(p => p.Estado)
            .ThenByDescending(p => p.Estado == EstadoPelicula.EnCartelera ? p.FechaEstreno.DayNumber : -p.FechaEstreno.DayNumber)
            .Select(p => new PeliculaResumenDto(
                p.Id, p.Titulo, p.Generos, p.DuracionMin, p.Clasificacion, p.Estado,
                p.FechaEstreno, p.ColorA, p.ColorB, p.PosterUrl));

        return Ok(lista);
    }

    // GET /api/peliculas/3  (incluye las funciones de los proximos 7 dias)
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var p = await _db.Peliculas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null)
            return NotFound(new { message = "Película no encontrada." });

        var ahora = Hora.Ahora();
        var limite = ahora.Date.AddDays(DiasVisibles);

        var funciones = await _db.Funciones.AsNoTracking()
            .Where(f => f.PeliculaId == id && f.Inicio > ahora && f.Inicio < limite)
            .OrderBy(f => f.Inicio)
            .Select(f => new FuncionDto(f.Id, f.Sala.Sede.Nombre, f.Sala.Nombre, f.Formato, f.Idioma, f.Inicio, f.Precio))
            .ToListAsync(ct);

        return Ok(new PeliculaDetalleDto(
            p.Id, p.Titulo, p.Sinopsis, p.Generos, p.DuracionMin, p.Clasificacion, p.Estado,
            p.FechaEstreno, p.Director, p.Reparto, p.ColorA, p.ColorB, p.PosterUrl, funciones));
    }

    // Para que "%" y "_" escritos por el usuario se busquen como texto normal en el ILIKE.
    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}