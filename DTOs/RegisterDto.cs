using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace TaskManagerAPI.DTOs;

public partial class RegisterDto : IValidatableObject
{
    public static readonly string[] CiudadesPermitidas =
        { "Guayaquil", "Quito", "Cuenca", "Manta", "Ambato", "Machala", "Loja", "Portoviejo", "Otra" };

    public static readonly string[] GenerosPermitidos =
        { "Acción", "Comedia", "Drama", "Terror", "Animación", "Ciencia ficción", "Romance", "Suspenso", "Documental" };

    public const int EdadMinima = 14;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 60 caracteres.")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no es válido.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El celular es obligatorio.")]
    [RegularExpression(@"^09\d{8}$", ErrorMessage = "El celular debe tener 10 dígitos y empezar con 09.")]
    public string Celular { get; set; } = string.Empty;

    // Opcional: solo se pide si el cliente quiere factura con sus datos.
    public string? Cedula { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria.")]
    public DateOnly? FechaNacimiento { get; set; }

    [Required(ErrorMessage = "La ciudad es obligatoria.")]
    public string Ciudad { get; set; } = string.Empty;

    public List<string> GenerosFavoritos { get; set; } = new();

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "La contraseña debe tener entre 8 y 128 caracteres.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes confirmar la contraseña.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool AceptaTerminos { get; set; }
    public bool AceptaPromociones { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(Password) &&
            (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit)))
            yield return new ValidationResult("La contraseña debe incluir letras y números.", new[] { nameof(Password) });

        if (Password != ConfirmPassword)
            yield return new ValidationResult("Las contraseñas no coinciden.", new[] { nameof(ConfirmPassword) });

        if (FechaNacimiento is { } fn)
        {
            var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)); // hora de Ecuador
            if (fn > hoy || fn.Year < 1900)
                yield return new ValidationResult("La fecha de nacimiento no es válida.", new[] { nameof(FechaNacimiento) });
            else if (fn.AddYears(EdadMinima) > hoy)
                yield return new ValidationResult($"Debes tener al menos {EdadMinima} años para registrarte.", new[] { nameof(FechaNacimiento) });
        }

        if (!string.IsNullOrWhiteSpace(Cedula) && !CedulaValida(Cedula.Trim()))
            yield return new ValidationResult("La cédula no es válida.", new[] { nameof(Cedula) });

        if (!string.IsNullOrEmpty(Ciudad) && !CiudadesPermitidas.Contains(Ciudad))
            yield return new ValidationResult("La ciudad no es válida.", new[] { nameof(Ciudad) });

        if (GenerosFavoritos.Count > GenerosPermitidos.Length || GenerosFavoritos.Any(g => !GenerosPermitidos.Contains(g)))
            yield return new ValidationResult("Algún género seleccionado no es válido.", new[] { nameof(GenerosFavoritos) });

        if (!AceptaTerminos)
            yield return new ValidationResult("Debes aceptar los términos y la política de datos personales.", new[] { nameof(AceptaTerminos) });
    }

    // Cédula ecuatoriana: 10 digitos, provincia 01-24 (o 30), tercer digito < 6, verificador modulo 10.
    public static bool CedulaValida(string cedula)
    {
        if (!SoloDiez().IsMatch(cedula)) return false;

        var provincia = int.Parse(cedula[..2]);
        if ((provincia < 1 || provincia > 24) && provincia != 30) return false;
        if (cedula[2] - '0' >= 6) return false;

        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var d = (cedula[i] - '0') * (i % 2 == 0 ? 2 : 1);
            suma += d > 9 ? d - 9 : d;
        }
        var verificador = (10 - suma % 10) % 10;
        return verificador == cedula[9] - '0';
    }

    [GeneratedRegex(@"^\d{10}$")]
    private static partial Regex SoloDiez();
}