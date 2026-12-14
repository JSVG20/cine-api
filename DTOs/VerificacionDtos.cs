using System.ComponentModel.DataAnnotations;

namespace TaskManagerAPI.DTOs;

public class RegisterResponseDto
{
    public string Email { get; set; } = string.Empty;
    public bool RequiereVerificacion { get; set; } = true;
    public int SegundosParaReenviar { get; set; }   // el frontend los usa para la cuenta regresiva del reenvio
    public int MinutosDeVigencia { get; set; }      // para avisar cuanto dura el codigo
}

public class VerificarEmailDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código es obligatorio.")]
    [RegularExpression(@"^\d{4,10}$", ErrorMessage = "El código no es válido.")]
    public string Codigo { get; set; } = string.Empty;
}

public class ReenviarCodigoDto
{
    [Required(ErrorMessage = "El email es obligatorio.")]
    [StringLength(254)]
    public string Email { get; set; } = string.Empty;
}