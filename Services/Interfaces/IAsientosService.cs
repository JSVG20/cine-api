using System;
using System.Collections.Generic;
using System.Text;
using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services
{
    public enum AsientosStatus { Ok, FuncionNoEncontrada, FuncionNoDisponible, Invalido, Conflicto }

    public record AsientosResult(AsientosStatus Status, MapaAsientosDto? Mapa = null, string? Mensaje = null);
    public interface IAsientosService
    {
        Task<AsientosResult> ObtenerMapaAsync(int funcionId, Guid usuarioId, CancellationToken ct = default);
        Task<AsientosResult> RetenerAsync(int funcionId, Guid usuarioId, RetenerAsientosDto dto, CancellationToken ct = default);
        Task<AsientosResult> LiberarAsync(int funcionId, Guid usuarioId, CancellationToken ct = default);
    }
}
