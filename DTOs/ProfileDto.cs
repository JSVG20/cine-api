namespace TaskManagerAPI.DTOs;

public class ProfileDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Celular { get; set; } = string.Empty;
    public string? Cedula { get; set; }
    public DateOnly FechaNacimiento { get; set; }
    public string Ciudad { get; set; } = string.Empty;
    public List<string> GenerosFavoritos { get; set; } = new();
    public bool AceptaPromociones { get; set; }
    public string Role { get; set; } = string.Empty;
}