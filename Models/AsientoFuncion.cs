namespace TaskManagerAPI.Models
{
    public static class EstadoAsiento
    {
        public const string Retenido = "Retenido";
        public const string Vendido = "Vendido";
    }
    public class AsientoFuncion
    {
        public int Id { get; set; }
        public int FuncionId { get; set; }
        public Funcion Funcion { get; set; } = null!;
        public Guid UsuarioId { get; set; }
        public User Usuario { get; set; } = null!;
        public int Fila {  get; set; }
        public int Columna { get; set; }
        public string Estado { get; set; } = EstadoAsiento.Retenido;
        public DateTime? ExpiraEn {  get; set; }
        public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
    }
}
