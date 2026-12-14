using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.DTOs;

public partial class PeliculaGuardarDto : IValidatableObject
{
    [Required(ErrorMessage = "El título es obligatorio.")]
    [StringLength(200, ErrorMessage = "El título no puede pasar de 200 caracteres.")]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La sinopsis es obligatoria.")]
    [StringLength(2000, ErrorMessage = "La sinopsis no puede pasar de 2000 caracteres.")]
    public string Sinopsis { get; set; } = string.Empty;

    public List<string> Generos { get; set; } = new();

    [Range(1, 600, ErrorMessage = "La duración debe estar entre 1 y 600 minutos.")]
    public int DuracionMin { get; set; }

    [Required(ErrorMessage = "La clasificación es obligatoria.")]
    public string Clasificacion { get; set; } = string.Empty;

    [Required(ErrorMessage = "El estado es obligatorio.")]
    public string Estado { get; set; } = string.Empty;

    [Required(ErrorMessage = "La fecha de estreno es obligatoria.")]
    public DateOnly? FechaEstreno { get; set; }

    [Required(ErrorMessage = "El director es obligatorio.")]
    [StringLength(120, ErrorMessage = "El director no puede pasar de 120 caracteres.")]
    public string Director { get; set; } = string.Empty;

    public List<string> Reparto { get; set; } = new();

    public string ColorA { get; set; } = string.Empty;
    public string ColorB { get; set; } = string.Empty;

    public string? PosterUrl { get; set; }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorRegex();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var cine = (CineOpciones)(validationContext.GetService(typeof(CineOpciones))
                   ?? throw new InvalidOperationException("CineOpciones no esta registrado."));

        if (string.IsNullOrWhiteSpace(Titulo))
            yield return new ValidationResult("El título es obligatorio.", new[] { nameof(Titulo) });

        if (Generos.Count == 0)
            yield return new ValidationResult("Elige al menos un género.", new[] { nameof(Generos) });
        else if (Generos.Any(g => !cine.Catalogos.Generos.Contains(g)))
            yield return new ValidationResult("Hay un género no válido.", new[] { nameof(Generos) });

        if (!cine.Catalogos.Clasificaciones.Contains(Clasificacion))
            yield return new ValidationResult("La clasificación no es válida.", new[] { nameof(Clasificacion) });

        if (!EstadoPelicula.EsValido(Estado))
            yield return new ValidationResult("El estado debe ser EnCartelera o Proximamente.", new[] { nameof(Estado) });

        if (Reparto.Count > 20 || Reparto.Any(r => r is null || r.Length > 100))
            yield return new ValidationResult("El reparto admite hasta 20 nombres de máximo 100 caracteres.", new[] { nameof(Reparto) });

        if (!ColorRegex().IsMatch(ColorA ?? "") || !ColorRegex().IsMatch(ColorB ?? ""))
            yield return new ValidationResult("Los colores deben tener el formato #RRGGBB.", new[] { nameof(ColorA) });

        if (!string.IsNullOrWhiteSpace(PosterUrl))
        {
            var ok = Uri.TryCreate(PosterUrl.Trim(), UriKind.Absolute, out var uri)
                     && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                     && PosterUrl.Trim().Length <= 500;
            if (!ok)
                yield return new ValidationResult("La URL del afiche debe ser http(s) y de máximo 500 caracteres.", new[] { nameof(PosterUrl) });
        }
    }
}

public record PeliculaAdminDto(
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
    int FuncionesProximas);


public record UsuarioAdminDto(
    Guid Id,
    string Nombre,
    string Apellido,
    string Email,
    string Celular,
    string Ciudad,
    string Role,
    DateTime CreatedAt);

public class CambiarRolDto
{
    [Required(ErrorMessage = "El rol es obligatorio.")]
    public string Role { get; set; } = string.Empty;
}