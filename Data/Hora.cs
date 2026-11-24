namespace TaskManagerAPI.Data;

public static class Hora
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow + Offset, DateTimeKind.Unspecified);

    public static DateTime Hoy() => Ahora().Date;
}