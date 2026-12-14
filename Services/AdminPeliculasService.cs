using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

public class AdminPeliculasService : IAdminPeliculasService
{
    private readonly CineDbContext _db;
    private readonly CineOpciones _cine;

    public AdminPeliculasService(CineDbContext db, CineOpciones cine)
    {
        _db = db;
        _cine = cine;
    }

    public async Task<IReadOnlyList<PeliculaAdminDto>> ListarAsync(CancellationToken ct = default)
    {
        var ahora = Hora.Ahora();

        var lista = await _db.Peliculas.AsNoTracking()
            .Select(p => new
            {
                Pelicula = p,
                Proximas = p.Funciones.Count(f => f.Inicio > ahora)
            })
            .ToListAsync(ct);

        return lista
            .OrderBy(x => x.Pelicula.Estado)
            .ThenByDescending(x => x.Pelicula.FechaEstreno.DayNumber)
            .Select(x => ToDto(x.Pelicula, x.Proximas))
            .ToList();
    }

    public async Task<PeliculaAdminDto?> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var p = await _db.Peliculas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return p is null ? null : ToDto(p, await ContarProximasAsync(id, ct));
    }

    public async Task<GuardarPeliculaResult> CrearAsync(PeliculaGuardarDto dto, CancellationToken ct = default)
    {
        var titulo = dto.Titulo.Trim();
        if (await TituloExisteAsync(titulo, null, ct))
            return new GuardarPeliculaResult(GuardarPeliculaStatus.TituloDuplicado);

        var p = new Pelicula();
        Aplicar(p, dto);
        await _db.SaveChangesAsync(ct);

        await GenerarFuncionesAsync(p.Id, ct);
        return new GuardarPeliculaResult(GuardarPeliculaStatus.Ok, ToDto(p, await ContarProximasAsync(p.Id, ct)));
    }

    public async Task<GuardarPeliculaResult> ActualizarAsync(int id, PeliculaGuardarDto dto, CancellationToken ct = default)
    {
        var p = await _db.Peliculas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null)
            return new GuardarPeliculaResult(GuardarPeliculaStatus.NoEncontrada);

        if (await TituloExisteAsync(dto.Titulo.Trim(), id, ct))
            return new GuardarPeliculaResult(GuardarPeliculaStatus.TituloDuplicado);

        Aplicar(p, dto);
        await _db.SaveChangesAsync(ct);

        await GenerarFuncionesAsync(id, ct);
        return new GuardarPeliculaResult(GuardarPeliculaStatus.Ok, ToDto(p, await ContarProximasAsync(id, ct)));
    }

    public async Task<bool> EliminarAsync(int id, CancellationToken ct = default)
    {
        var p = await _db.Peliculas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (p is null) return false;

        _db.Peliculas.Remove(p);
        await _db.SaveChangesAsync(ct);
        return true;
    }
    private async Task GenerarFuncionesAsync(int peliculaId, CancellationToken ct)
    {
        try
        {
            await GeneradorFunciones.GenerarAsync(_db, _cine.Funciones, peliculaId, ct);
        }
        catch (DbUpdateException)
        {
            
        }
    }

    private Task<bool> TituloExisteAsync(string titulo, int? exceptoId, CancellationToken ct)
    {
        var minusculas = titulo.ToLower();
        return _db.Peliculas.AnyAsync(p => p.Titulo.ToLower() == minusculas && (exceptoId == null || p.Id != exceptoId), ct);
    }

    private Task<int> ContarProximasAsync(int peliculaId, CancellationToken ct)
    {
        var ahora = Hora.Ahora();
        return _db.Funciones.CountAsync(f => f.PeliculaId == peliculaId && f.Inicio > ahora, ct);
    }

    private static void Aplicar(Pelicula p, PeliculaGuardarDto dto)
    {
        p.Titulo = dto.Titulo.Trim();
        p.Sinopsis = dto.Sinopsis.Trim();
        p.Generos = dto.Generos.Distinct().ToList();
        p.DuracionMin = dto.DuracionMin;
        p.Clasificacion = dto.Clasificacion;
        p.Estado = dto.Estado;
        p.FechaEstreno = dto.FechaEstreno!.Value;
        p.Director = dto.Director.Trim();
        p.Reparto = dto.Reparto.Select(r => r.Trim()).Where(r => r.Length > 0).ToList();
        p.ColorA = dto.ColorA;
        p.ColorB = dto.ColorB;
        p.PosterUrl = string.IsNullOrWhiteSpace(dto.PosterUrl) ? null : dto.PosterUrl.Trim();
    }

    private static PeliculaAdminDto ToDto(Pelicula p, int funcionesProximas) => new(
        p.Id, p.Titulo, p.Sinopsis, p.Generos, p.DuracionMin, p.Clasificacion, p.Estado,
        p.FechaEstreno, p.Director, p.Reparto, p.ColorA, p.ColorB, p.PosterUrl, funcionesProximas);
}