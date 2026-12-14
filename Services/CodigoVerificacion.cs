using System.Security.Cryptography;
using System.Text;

namespace TaskManagerAPI.Services;
public static class CodigoVerificacion
{
    public const int Digitos = 6;
    public const int MinutosDeVigencia = 15;
    public const int MaximoIntentos = 5;
    public const int SegundosEntreEnvios = 60;

    public static string Generar() =>
        RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    public static string Hash(string clave, Guid usuarioId, string codigo)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(clave));
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{usuarioId:N}:{codigo}"));
        return Convert.ToHexString(bytes);
    }

    public static bool Coincide(string clave, Guid usuarioId, string codigo, string? hashGuardado)
    {
        if (string.IsNullOrEmpty(hashGuardado)) return false;
        var esperado = Encoding.UTF8.GetBytes(Hash(clave, usuarioId, codigo));
        var actual = Encoding.UTF8.GetBytes(hashGuardado);
        return CryptographicOperations.FixedTimeEquals(esperado, actual);
    }
}