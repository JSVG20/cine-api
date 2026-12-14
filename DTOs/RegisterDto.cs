using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using TaskManagerAPI.Data;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.DTOs;

public partial class RegisterDto : IValidatableObject
{
    // Las listas (ciudades) y la edad minima salen de appsettings.json (seccion "Cine"). La contrasena va aqui porque
    // los atributos de validacion solo aceptan constantes; el frontend la lee del endpoint /api/catalogos.
    public const int PasswordMinimo = 12;
    public const int PasswordMaximo = 128;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 60 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 60 caracteres.")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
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

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [StringLength(PasswordMaximo, MinimumLength = PasswordMinimo, ErrorMessage = "La contraseña debe tener entre 12 y 128 caracteres.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes confirmar la contraseña.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool AceptaTerminos { get; set; }
    public bool AceptaPromociones { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var cine = (CineOpciones)(validationContext.GetService(typeof(CineOpciones))
                   ?? throw new InvalidOperationException("CineOpciones no esta registrado."));

        if (!string.IsNullOrWhiteSpace(Email) && !Services.ReglasCorreo.EsValido(Email.Trim()))
            yield return new ValidationResult("El email no es válido. Usa el formato nombre@dominio.com.", new[] { nameof(Email) });

        if (!string.IsNullOrEmpty(Password) &&
            (!Password.Any(char.IsLetter) || !Password.Any(char.IsDigit)))
            yield return new ValidationResult("La contraseña debe incluir letras y números.", new[] { nameof(Password) });

        if (Password != ConfirmPassword)
            yield return new ValidationResult("Las contraseñas no coinciden.", new[] { nameof(ConfirmPassword) });

        if (FechaNacimiento is { } fn)
        {
            var hoy = DateOnly.FromDateTime(Hora.Hoy());
            if (fn > hoy || fn.Year < 1900)
                yield return new ValidationResult("La fecha de nacimiento no es válida.", new[] { nameof(FechaNacimiento) });
            else if (fn.AddYears(cine.Registro.EdadMinima) > hoy)
                yield return new ValidationResult($"Debes tener al menos {cine.Registro.EdadMinima} años para registrarte.", new[] { nameof(FechaNacimiento) });
        }

        if (!string.IsNullOrWhiteSpace(Cedula) && !CedulaValida(Cedula.Trim()))
            yield return new ValidationResult("La cédula no es válida.", new[] { nameof(Cedula) });

        if (!string.IsNullOrEmpty(Ciudad) && !cine.Catalogos.Ciudades.Contains(Ciudad))
            yield return new ValidationResult("La ciudad no es válida.", new[] { nameof(Ciudad) });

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