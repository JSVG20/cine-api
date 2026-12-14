using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

public class PeliculasService : IPeliculasService
{
    private const int DiasVisibles = 7;

    private readonly CineDbContext _db;
    private readonly CineOpciones _cine;

    public PeliculasService(CineDbContext db, CineOpciones cine)
    {
        _db = db;
        _cine = cine;
    }

    public async Task<IReadOnlyList<PeliculaResumenDto>> ListarAsync(string? estado, string? genero, string? q, CancellationToken ct = default)
    {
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

        return peliculas
            .OrderBy(p => p.Estado)
            .ThenByDescending(p => p.Estado == EstadoPelicula.EnCartelera ? p.FechaEstreno.DayNumber : -p.FechaEstreno.DayNumber)
            .Select(p => new PeliculaResumenDto(
                p.Id, p.Titulo, p.Generos, p.DuracionMin, p.Clasificacion, p.Estado,
                p.FechaEstreno, p.ColorA, p.ColorB, p.PosterUrl))
            .ToList();
    }

    public async Task<PeliculaDetalleDto?> ObtenerDetalleAsync(int id, CancellationToken ct = default)
    {
        var p = await _db.Peliculas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return null;

        var ahora = Hora.Ahora();
        var limite = ahora.Date.AddDays(_cine.Funciones.DiasProgramados);

        var funciones = await _db.Funciones.AsNoTracking()
            .Where(f => f.PeliculaId == id && f.Inicio > ahora && f.Inicio < limite)
            .OrderBy(f => f.Inicio)
            .Select(f => new FuncionDto(f.Id, f.Sala.Sede.Nombre, f.Sala.Nombre, f.Formato, f.Idioma, f.Inicio, f.Precio))
            .ToListAsync(ct);

        return new PeliculaDetalleDto(
            p.Id, p.Titulo, p.Sinopsis, p.Generos, p.DuracionMin, p.Clasificacion, p.Estado,
            p.FechaEstreno, p.Director, p.Reparto, p.ColorA, p.ColorB, p.PosterUrl, funciones);
    }

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}