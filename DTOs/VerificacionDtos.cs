using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs;
public class RegisterResponseDto
{
    public string Email { get; set; } = string.Empty;
    public bool RequiereVerificacion { get; set; } = true;
}

public class VerificarEmailDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código es obligatorio.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener 6 dígitos.")]
    public string Codigo { get; set; } = string.Empty;
}

public class ReenviarCodigoDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}