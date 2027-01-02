using Microsoft.EntityFrameworkCore;
using System.Globalization;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Services.Interfaces;

namespace TaskManagerAPI.Services
{
    public class ReportesService : IReportesService
    {
        private readonly CineDbContext _db;
        public ReportesService(CineDbContext db)
        {
            _db = db;
        }

        public async Task<ReporteVentasDto> VentasAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        {
            var desdeUtc = Hora.AUtc(desde.ToDateTime(TimeOnly.MinValue));
            var hastaUtc = Hora.AUtc(hasta.AddDays(1).ToDateTime(TimeOnly.MinValue));

            var filas = await _db.Compras.AsNoTracking()
                .Where(c => c.CreadoEn >= desdeUtc && c.CreadoEn < hastaUtc)
                .Select(c => new { c.Pelicula, c.Sede, c.CreadoEn, c.Cantidad, c.Total })
                .ToListAsync(ct);

            var compras = filas.Count;
            var total = filas.Sum(f => f.Total);

            var resumen = new ResumenVentasDto(
                compras,
                filas.Sum(f => f.Cantidad),
                total,
                compras == 0 ? 0 : Math.Round(total / compras, 2));

            var porPelicula = Agrupar(filas.Select(f => (f.Pelicula, f.Cantidad, f.Total)));
            var porSede = Agrupar(filas.Select(f => (f.Sede, f.Cantidad, f.Total)));

            var porDiaReal = filas
                .GroupBy(f => Hora.ALocal(f.CreadoEn).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                .ToDictionary(
                    g => g.Key,
                    g => new VentaDiaDto(
                        g.Key,
                        g.Count(),
                        g.Sum(x => x.Cantidad),
                        g.Sum(x => x.Total)));

            var porDia = new List<VentaDiaDto>();
            for (var dia = desde; dia <= hasta; dia = dia.AddDays(1))
            {
                var clave = dia.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                porDia.Add(porDiaReal.TryGetValue(clave, out var v)
                    ? v
                    : new VentaDiaDto(clave, 0, 0, 0));
            }

            return new ReporteVentasDto(
                desde.ToString("yyyy-MM-dd"),
                hasta.ToString("yyyy-MM-dd"),
                resumen,
                porPelicula,
                porSede,
                porDia);
        }

        private static List<VentaItemDto> Agrupar(IEnumerable<(string Nombre, int Cantidad, decimal Total)> filas) =>
        filas
            .GroupBy(f => f.Nombre)
            .Select(g => new VentaItemDto(g.Key, g.Count(), g.Sum(x => x.Cantidad), g.Sum(x => x.Total)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Nombre)
            .ToList();
    }
}