using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs
{
    public record AsientoPosDto(int Fila, int Columna);
    
    public class RetenerAsientosDto
    {
        [Required(ErrorMessage = "Elige al menos un asiento.")]
        public List<AsientoPosDto> Asientos { get; set; } = new();
    }

    public record MapaAsientosDto(
        int FuncionId,
        int PeliculaId,
        string Pelicula,
        string Sede,
        string Sala,
        string Formato,
        string Idioma,
        DateTime Inicio,
        decimal Precio,
        int Filas,
        int Columnas,
        int MaxPorCompra,
        int MinutosRetencion,
        List<AsientoPosDto> Ocupados,
        List<AsientoPosDto> Mios,
        DateTime? ExpiraEn); 
}
