namespace TaskManagerAPI.Models;

public class Sede
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<Sala> Salas { get; set; } = new();
}

public class Sala
{
    public int Id { get; set; }
    public int SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
    public string Nombre { get; set; } = string.Empty;
}