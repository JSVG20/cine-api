using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public enum CambiarRolStatus { Ok, NoEncontrado, RolInvalido, NoPuedesCambiarTuRol, UltimoAdmin }

public record CambiarRolResult(CambiarRolStatus Status, UsuarioAdminDto? Usuario = null);

public interface IAdminUsuariosService
{
    Task<IReadOnlyList<UsuarioAdminDto>> ListarAsync(string? q, CancellationToken ct = default);
    Task<CambiarRolResult> CambiarRolAsync(Guid actorId, Guid usuarioId, string rol, CancellationToken ct = default);
}