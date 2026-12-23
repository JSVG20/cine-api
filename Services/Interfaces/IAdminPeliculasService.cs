using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public enum GuardarPeliculaStatus { Ok, NoEncontrada, TituloDuplicado }

public record GuardarPeliculaResult(GuardarPeliculaStatus Status, PeliculaAdminDto? Pelicula = null);

public interface IAdminPeliculasService
{
    Task<IReadOnlyList<PeliculaAdminDto>> ListarAsync(CancellationToken ct = default);
    Task<PeliculaAdminDto?> ObtenerAsync(int id, CancellationToken ct = default);
    Task<GuardarPeliculaResult> CrearAsync(PeliculaGuardarDto dto, CancellationToken ct = default);
    Task<GuardarPeliculaResult> ActualizarAsync(int id, PeliculaGuardarDto dto, CancellationToken ct = default);
    Task<bool> EliminarAsync(int id, CancellationToken ct = default);
}