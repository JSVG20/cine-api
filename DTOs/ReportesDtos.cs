namespace TaskManagerAPI.DTOs
{
    public record ResumenVentasDto(int Compras, int Entradas, decimal Total, decimal Promedio);

    public record VentaItemDto(string Nombre, int Compras, int Entradas, decimal Total);

    public record VentaDiaDto(string dia, int compras, int Entradas, decimal Total);
    public record ReporteVentasDto
    (
       string Desde,
       string Hasta,
       ResumenVentasDto Resumen,
       List<VentaItemDto> PorPelicula,
       List<VentaItemDto> PorSede,
       List<VentaDiaDto> PorDia);
}
