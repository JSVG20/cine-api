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
}

public static class Roles
{
    public const string Cliente = "Cliente";
    public const string Taquillero = "Taquillero";
    public const string Admin = "Admin";
}