using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public interface IPeliculasService
{
    Task<IReadOnlyList<PeliculaResumenDto>> ListarAsync(string? estado, string? genero, string? q, CancellationToken ct = default);
    Task<PeliculaDetalleDto?> ObtenerDetalleAsync(int id, CancellationToken ct = default);
}