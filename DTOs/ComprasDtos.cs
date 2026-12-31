using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace TaskManagerAPI.DTOs
{
    public record CompraDto(
        int Id,
        string Codigo,
        string Pelicula,
        string Sede,
        string Sala,
        string Formato,
        string Idioma,
        DateTime Inicio,
        string Asientos,
        int Cantidad,
        decimal Total,
        DateTime CreadoEn,
        bool Vigente
        );

}
