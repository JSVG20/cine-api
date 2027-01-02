using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services;

public class ComprasService : IComprasService
{
    private readonly CineDbContext _db;
    private readonly IPasarelaPago _pasarela;
    private readonly CineOpciones _cine;
    private readonly ICorreoService _correo;
    private readonly ILogger<ComprasService> _log;

    public ComprasService(CineDbContext db, IPasarelaPago pasarela, CineOpciones cine, ICorreoService correo, ILogger<ComprasService> log)
    {
        _db = db;
        _pasarela = pasarela;
        _cine = cine;
        _correo = correo;
        _log = log;
    }

    public async Task<ComprasResult> ComprarAsync(int funcionId, Guid usuarioId, CancellationToken ct = default)
    {
        var funcion = await _db.Funciones.AsNoTracking()
            .Where(f => f.Id == funcionId)
            .Select(f => new FuncionInfo(
                f.Id, f.PeliculaId, f.Pelicula.Titulo, f.Pelicula.Estado, f.Sala.Sede.Nombre, f.Sala.Nombre,
                f.Formato, f.Idioma, f.Inicio, f.Precio))
            .FirstOrDefaultAsync(ct);

        if (funcion is null) return new ComprasResult(ComprasStatus.FuncionNoEncontrada);
        if (funcion.EstadoPelicula != EstadoPelicula.EnCartelera || funcion.Inicio <= Hora.Ahora())
            return new ComprasResult(ComprasStatus.FuncionNoDisponible, Mensaje: "Esta función ya no está disponible.");

        var ahora = DateTime.UtcNow;

        var reservados = await _db.AsientosFuncion.AsNoTracking()
            .Where(a => a.FuncionId == funcionId
                        && a.UsuarioId == usuarioId
                        && a.Estado == EstadoAsiento.Retenido
                        && a.ExpiraEn > ahora)
            .OrderBy(a => a.Fila).ThenBy(a => a.Columna)
            .ToListAsync(ct);

        if (reservados.Count == 0)
            return new ComprasResult(ComprasStatus.SinReserva, Mensaje: "No tienes asientos reservados o tu reserva venció. Elígelos otra vez.");
        var afiche = await _db.Peliculas.AsNoTracking()
            .Where(p => p.Id == funcion.PeliculaId)
            .Select(p => new { p.PosterUrl, p.ColorA, p.ColorB })
            .FirstAsync(ct);
        var ids = reservados.Select(a => a.Id).ToList();
        var total = funcion.Precio * reservados.Count;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var vigentes = DateTime.UtcNow;
        var actualizados = await _db.AsientosFuncion
            .Where(a => ids.Contains(a.Id) && a.Estado == EstadoAsiento.Retenido && a.ExpiraEn > vigentes)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.Estado, EstadoAsiento.Vendido)
                .SetProperty(a => a.ExpiraEn, (DateTime?)null), ct);

        if (actualizados != ids.Count)
        {
            await tx.RollbackAsync(ct);
            return new ComprasResult(ComprasStatus.SinReserva, Mensaje: "Tu reserva venció. Elige tus asientos otra vez.");
        }

        var cobro = await _pasarela.CobrarAsync(total, usuarioId, ct);
        if (!cobro.Aprobado)
        {
            await tx.RollbackAsync(ct);
            return new ComprasResult(ComprasStatus.PagoRechazado, Mensaje: cobro.Mensaje ?? "El pago fue rechazado.");
        }

        var compra = new Compra
        {
            UsuarioId = usuarioId,
            FuncionId = funcion.Id,
            Codigo = NuevoCodigo(),
            Pelicula = funcion.Pelicula,
            Sede = funcion.Sede,
            Sala = funcion.Sala,
            Formato = funcion.Formato,
            Idioma = funcion.Idioma,
            Inicio = funcion.Inicio,
            Asientos = string.Join(", ", reservados.Select(a => $"{(char)('A' + a.Fila)}{a.Columna + 1}")),
            Cantidad = reservados.Count,
            PrecioUnitario = funcion.Precio,
            Total = total,
            ReferenciaPago = cobro.Referencia,
            CreadoEn = DateTime.UtcNow,
            PosterUrl = afiche.PosterUrl,
            ColorA = afiche.ColorA,
            ColorB = afiche.ColorB,
        };

        _db.Compras.Add(compra);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var dto = ADto(compra, Hora.Ahora());
        await NotificarAsync(usuarioId, dto, ct);

        return new ComprasResult(ComprasStatus.Ok, dto);
    }

    private async Task NotificarAsync(Guid usuarioId, CompraDto compra, CancellationToken ct)
    {
        try
        {
            var usuario = await _db.Usuarios.AsNoTracking()
                .Where(u => u.Id == usuarioId)
                .Select(u => new { u.Email, u.Nombre })
                .FirstOrDefaultAsync(ct);

            if (usuario is null) return;

            await _correo.EnviarConfirmacionCompraAsync(usuario.Email, usuario.Nombre, compra, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "No se pudo enviar el correo de la compra {Codigo}.", compra.Codigo);
        }
    }

    public async Task<List<CompraDto>> ListarAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var ahora = Hora.Ahora();

        var compras = await _db.Compras.AsNoTracking()
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.CreadoEn)
            .ToListAsync(ct);

        return compras.Select(c => ADto(c, ahora)).ToList();
    }

    private string NuevoCodigo() =>
        $"{_cine.Pagos.PrefijoCodigo}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(4))}";

    private static CompraDto ADto(Compra c, DateTime ahora) => new(
        c.Id, c.Codigo, c.Pelicula, c.Sede, c.Sala, c.Formato, c.Idioma, c.Inicio,
                c.Asientos, c.Cantidad, c.Total, c.CreadoEn, c.Inicio > ahora, c.PosterUrl, c.ColorA, c.ColorB);
}