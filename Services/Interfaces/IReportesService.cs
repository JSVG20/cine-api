using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services.Interfaces
{
    public interface IReportesService
    {
        Task<ReporteVentasDto> VentasAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
    }
}
