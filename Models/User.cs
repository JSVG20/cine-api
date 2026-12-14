namespace TaskManagerAPI.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;          // siempre normalizado (minusculas, sin espacios)
    public string PasswordHash { get; set; } = string.Empty;
    public string Celular { get; set; } = string.Empty;
    public string? Cedula { get; set; }
    public DateOnly FechaNacimiento { get; set; }
    public string Ciudad { get; set; } = string.Empty;
    public List<string> GenerosFavoritos { get; set; } = new();
    public bool AceptaPromociones { get; set; }
    public DateTime TerminosAceptadosEn { get; set; }
    public string Role { get; set; } = Roles.Cliente;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool EmailVerificado { get; set; }
    public string? CodigoVerificacionHash { get; set; }   
    public DateTime? CodigoExpiraEn { get; set; }          
    public DateTime? CodigoEnviadoEn { get; set; }         
    public int CodigoIntentos { get; set; }               
}

public static class Roles
{
    public const string Cliente = "Cliente";
    public const string Admin = "Admin";

    public static readonly string[] Todos = { Cliente, Admin };

    public static bool EsValido(string? valor) => valor is not null && Todos.Contains(valor);
}