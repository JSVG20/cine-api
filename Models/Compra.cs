namespace TaskManagerAPI.Models
{
    public class Compra
    {
        public int Id { get; set; }
        public Guid UsuarioId { get; set; }
        public User Usuario { get; set; } = null!;
        public int? FuncionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Pelicula { get; set; } = string.Empty;
        public string Sede {  get; set; } = string.Empty;
        public string Sala {  get; set; } = string.Empty;
        public string Formato { get; set; } = string.Empty;
        public string Idioma {  get; set; } = string.Empty;
        public DateTime Inicio {  get; set; }
        public string Asientos {  get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Total { get; set; }
        public string ReferenciaPago {  get; set; } = string.Empty;
        public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
        public string? PosterUrl { get; set; }
        public string ColorA { get; set; } = string.Empty;
        public string ColorB { get; set; } = string.Empty;
    }
}
