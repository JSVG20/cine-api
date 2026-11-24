namespace TaskManagerAPI.DTOs;

public record PeliculaResumenDto(
    int Id,
    string Titulo,
    List<string> Generos,
    int DuracionMin,
    string Clasificacion,
    string Estado,
    DateOnly FechaEstreno,
    string ColorA,
    string ColorB,
    string? PosterUrl);

public record FuncionDto(
    int Id,
    string Sede,
    string Sala,
    string Formato,
    string Idioma,
    DateTime Inicio,
    decimal Precio);

public record PeliculaDetalleDto(
    int Id,
    string Titulo,
    string Sinopsis,
    List<string> Generos,
    int DuracionMin,
    string Clasificacion,
    string Estado,
    DateOnly FechaEstreno,
    string Director,
    List<string> Reparto,
    string ColorA,
    string ColorB,
    string? PosterUrl,
    List<FuncionDto> Funciones);