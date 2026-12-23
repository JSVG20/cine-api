using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

internal sealed record FuncionInfo(
    int Id, int PeliculaId, string Pelicula, string EstadoPelicula, string Sede, string Sala,
    string Formato, string Idioma, DateTime Inicio, decimal Precio);

public class AsientosService : IAsientosService
{
    private readonly CineDbContext _db;
    private readonly CineOpciones _cine;

    public AsientosService(CineDbContext db, CineOpciones cine)
    {
        _db = db;
        _cine = cine;
    }

    public async Task<AsientosResult> ObtenerMapaAsync(int funcionId, Guid usuarioId, CancellationToken ct = default)
    {
        var funcion = await CargarFuncionAsync(funcionId, ct);
        if (funcion is null) return new AsientosResult(AsientosStatus.FuncionNoEncontrada);

        return new AsientosResult(AsientosStatus.Ok, await ConstruirMapaAsync(funcion, usuarioId, ct));
    }

    public async Task<AsientosResult> RetenerAsync(int funcionId, Guid usuarioId, RetenerAsientosDto dto, CancellationToken ct = default)
    {
        var cfg = _cine.Asientos;
        if (dto.Asientos is null || dto.Asientos.Any(a => a is null))
            return new AsientosResult(AsientosStatus.Invalido, Mensaje: "Elige al menos un asiento.");

        var pedidos = dto.Asientos.Distinct().ToList();

        if (pedidos.Count == 0)
            return new AsientosResult(AsientosStatus.Invalido, Mensaje: "Elige al menos un asiento.");
        if (pedidos.Count != dto.Asientos.Count)
            return new AsientosResult(AsientosStatus.Invalido, Mensaje: "Hay asientos repetidos.");
        if (pedidos.Count > cfg.MaxPorCompra)
            return new AsientosResult(AsientosStatus.Invalido, Mensaje: $"Puedes elegir hasta {cfg.MaxPorCompra} asientos.");
        if (pedidos.Any(a => a.Fila < 0 || a.Fila >= cfg.Filas || a.Columna < 0 || a.Columna >= cfg.Columnas))
            return new AsientosResult(AsientosStatus.Invalido, Mensaje: "Hay un asiento que no existe en esta sala.");

        var funcion = await CargarFuncionAsync(funcionId, ct);
        if (funcion is null) return new AsientosResult(AsientosStatus.FuncionNoEncontrada);
        if (funcion.EstadoPelicula != EstadoPelicula.EnCartelera || funcion.Inicio <= Hora.Ahora())
            return new AsientosResult(AsientosStatus.FuncionNoDisponible, Mensaje: "Esta función ya no está disponible.");

        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(cfg.MinutosRetencion);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        await _db.AsientosFuncion
            .Where(a => a.FuncionId == funcionId
                        && a.Estado == EstadoAsiento.Retenido
                        && (a.UsuarioId == usuarioId || a.ExpiraEn <= ahora))
            .ExecuteDeleteAsync(ct);

        foreach (var pos in pedidos)
        {
            _db.AsientosFuncion.Add(new AsientoFuncion
            {
                FuncionId = funcionId,
                UsuarioId = usuarioId,
                Fila = pos.Fila,
                Columna = pos.Columna,
                Estado = EstadoAsiento.Retenido,
                ExpiraEn = expira,
                CreadoEn = ahora
            });
        }

        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await tx.RollbackAsync(ct);
            return new AsientosResult(
                AsientosStatus.Conflicto,
                await ConstruirMapaAsync(funcion, usuarioId, ct),
                "Alguno de los asientos acaba de ser tomado por otra persona. Elige otros.");
        }

        return new AsientosResult(AsientosStatus.Ok, await ConstruirMapaAsync(funcion, usuarioId, ct));
    }

    public async Task<AsientosResult> LiberarAsync(int funcionId, Guid usuarioId, CancellationToken ct = default)
    {
        var funcion = await CargarFuncionAsync(funcionId, ct);
        if (funcion is null) return new AsientosResult(AsientosStatus.FuncionNoEncontrada);

        await _db.AsientosFuncion
            .Where(a => a.FuncionId == funcionId && a.UsuarioId == usuarioId && a.Estado == EstadoAsiento.Retenido)
            .ExecuteDeleteAsync(ct);

        return new AsientosResult(AsientosStatus.Ok, await ConstruirMapaAsync(funcion, usuarioId, ct));
    }

    private Task<FuncionInfo?> CargarFuncionAsync(int funcionId, CancellationToken ct) =>
        _db.Funciones.AsNoTracking()
            .Where(f => f.Id == funcionId)
            .Select(f => new FuncionInfo(
                f.Id, f.PeliculaId, f.Pelicula.Titulo, f.Pelicula.Estado, f.Sala.Sede.Nombre, f.Sala.Nombre,
                f.Formato, f.Idioma, f.Inicio, f.Precio))
            .FirstOrDefaultAsync(ct);

    private async Task<MapaAsientosDto> ConstruirMapaAsync(FuncionInfo funcion, Guid usuarioId, CancellationToken ct)
    {
        var ahora = DateTime.UtcNow;

        var activos = await _db.AsientosFuncion.AsNoTracking()
            .Where(a => a.FuncionId == funcion.Id && (a.ExpiraEn == null || a.ExpiraEn > ahora))
            .ToListAsync(ct);

        var mios = activos
            .Where(a => a.UsuarioId == usuarioId && a.Estado == EstadoAsiento.Retenido)
            .ToList();

        var ocupados = activos
            .Except(mios)
            .Select(a => new AsientoPosDto(a.Fila, a.Columna))
            .ToList();

        var cfg = _cine.Asientos;

        return new MapaAsientosDto(
            funcion.Id, funcion.PeliculaId, funcion.Pelicula, funcion.Sede, funcion.Sala, funcion.Formato, funcion.Idioma,
            funcion.Inicio, funcion.Precio, cfg.Filas, cfg.Columnas, cfg.MaxPorCompra, cfg.MinutosRetencion,
            ocupados,
            mios.Select(a => new AsientoPosDto(a.Fila, a.Columna)).ToList(),
            mios.Count > 0 ? mios.Max(a => a.ExpiraEn) : null);
    }
}