using System.Globalization;

namespace TaskManagerAPI.Services.Interfaces
{
    public record ResultadoPago(bool Aprobado, string Referencia, string? Mensaje = null);
    public interface IPasarelaPago
    {
        Task<ResultadoPago> CobrarAsync(decimal monto, Guid usuarioId, CancellationToken ct = default);
    }
}
