namespace TaskManagerAPI.Data;

public static class Hora
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    public static DateTime Ahora() => DateTime.SpecifyKind(DateTime.UtcNow + Offset, DateTimeKind.Unspecified);

    public static DateTime Hoy() => Ahora().Date;

    public static DateTime ALocal(DateTime utc) => DateTime.SpecifyKind(utc + Offset, DateTimeKind.Unspecified);

    public static DateTime AUtc(DateTime local) => DateTime.SpecifyKind(local - Offset, DateTimeKind.Utc);
}