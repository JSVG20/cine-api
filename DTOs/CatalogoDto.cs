namespace TaskManagerAPI.DTOs;

public record ReglasDto(
    int PasswordMinimo,
    int PasswordMaximo,
    int EdadMinima,
    int CodigoDigitos,
    int CodigoMinutosVigencia,
    int SegundosEntreEnvios);

public record CatalogosDto(
    IReadOnlyList<string> Ciudades,
    IReadOnlyList<string> Generos,
    IReadOnlyList<string> Clasificaciones,
    IReadOnlyList<string> Roles,
    string ColorPorDefectoA,
    string ColorPorDefectoB,
    ReglasDto Reglas);