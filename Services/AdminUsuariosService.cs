using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

public class AdminUsuariosService : IAdminUsuariosService
{
    private readonly CineDbContext _db;
    private readonly CineOpciones _cine;
    private readonly ILogger<AdminUsuariosService> _log;

    public AdminUsuariosService(CineDbContext db, CineOpciones cine, ILogger<AdminUsuariosService> log)
    {
        _db = db;
        _cine = cine;
        _log = log;
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(string? q, CancellationToken ct = default)
    {
        var query = _db.Usuarios.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var patron = $"%{EscaparLike(q.Trim())}%";
            query = query.Where(u =>
                EF.Functions.ILike(u.Nombre, patron) ||
                EF.Functions.ILike(u.Apellido, patron) ||
                EF.Functions.ILike(u.Email, patron));
        }

        var usuarios = await query
            .OrderByDescending(u => u.CreatedAt)
            .Take(_cine.Admin.MaximoResultadosUsuarios)
            .ToListAsync(ct);

        return usuarios.Select(ToDto).ToList();
    }

    public async Task<CambiarRolResult> CambiarRolAsync(Guid actorId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!Roles.EsValido(rol))
            return new CambiarRolResult(CambiarRolStatus.RolInvalido);

        if (actorId == usuarioId)
            return new CambiarRolResult(CambiarRolStatus.NoPuedesCambiarTuRol);

        var usuario = await _db.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId, ct);
        if (usuario is null)
            return new CambiarRolResult(CambiarRolStatus.NoEncontrado);

        if (usuario.Role == rol)
            return new CambiarRolResult(CambiarRolStatus.Ok, ToDto(usuario));

        if (usuario.Role == Roles.Admin && await _db.Usuarios.CountAsync(u => u.Role == Roles.Admin, ct) <= 1)
            return new CambiarRolResult(CambiarRolStatus.UltimoAdmin);

        var anterior = usuario.Role;
        usuario.Role = rol;
        await _db.SaveChangesAsync(ct);

        _log.LogWarning("Cambio de rol: admin {Actor} cambio a {Usuario} ({Email}) de {Anterior} a {Nuevo}",
            actorId, usuario.Id, usuario.Email, anterior, rol);

        return new CambiarRolResult(CambiarRolStatus.Ok, ToDto(usuario));
    }

    private static UsuarioAdminDto ToDto(User u) =>
        new(u.Id, u.Nombre, u.Apellido, u.Email, u.Celular, u.Ciudad, u.Role, u.CreatedAt);

    private static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}