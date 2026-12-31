using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services.Interfaces
{
public enum ComprasStatus {  Ok, FuncionNoEncontrada, FuncionNoDisponible, SinReserva, PagoRechazado }

    public record ComprasResult(ComprasStatus Status, CompraDto? Compra = null, string? Mensaje = null);
    public interface IComprasService
    {
        Task<ComprasResult> ComprarAsync(int funcionId, Guid usuarioId, CancellationToken ct = default);
        Task<List<CompraDto>> ListarAsync(Guid usuarioId, CancellationToken ct = default);
    }
}
