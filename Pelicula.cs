namespace TaskManagerAPI.Models;

public static class EstadoPelicula
{
    public const string EnCartelera = "EnCartelera";
    public const string Proximamente = "Proximamente";

    public static bool EsValido(string? valor) => valor is EnCartelera or Proximamente;
}

public class Pelicula
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Sinopsis { get; set; } = string.Empty;
    public List<string> Generos { get; set; } = new();
    public int DuracionMin { get; set; }
    public string Clasificacion { get; set; } = "Todo público";   // Todo público, +12, +15, +18
    public string Estado { get; set; } = EstadoPelicula.EnCartelera;
    public DateOnly FechaEstreno { get; set; }
    public string Director { get; set; } = string.Empty;
    public List<string> Reparto { get; set; } = new();

    // Mientras no haya afiches reales, el frontend dibuja el poster con estos dos colores.
    public string ColorA { get; set; } = "#4f46e5";
    public string ColorB { get; set; } = "#9333ea";
    public string? PosterUrl { get; set; }

    public List<Funcion> Funciones { get; set; } = new();
}

public class Funcion
{
    public int Id { get; set; }
    public int PeliculaId { get; set; }
    public Pelicula Pelicula { get; set; } = null!;
    public int SalaId { get; set; }
    public Sala Sala { get; set; } = null!;
    public string Formato { get; set; } = "2D";                    // 2D, 3D, VIP
    public string Idioma { get; set; } = "Subtitulada";            // Doblada, Subtitulada
    public DateTime Inicio { get; set; }                           // hora local de Ecuador (sin zona horaria)
    public decimal Precio { get; set; }
}