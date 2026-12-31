using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services
{
    public class PasarelaPagoSimulada : IPasarelaPago
    {
        public Task<ResultadoPago> CobrarAsync(decimal monto, Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(new ResultadoPago(true, "SIM- " + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()));
    }
}
