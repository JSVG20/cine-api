using System.Security.Cryptography;
using System.Text;

namespace TaskManagerAPI.Services;

// Codigo de confirmacion de correo: N digitos aleatorios (criptograficamente seguros). N sale de Cine:Verificacion:Digitos.
// En la base de datos solo se guarda un HMAC del codigo (nunca el codigo), atado al usuario.
public static class CodigoVerificacion
{
    public static string Generar(int digitos)
    {
        var tope = (int)Math.Pow(10, digitos);
        return RandomNumberGenerator.GetInt32(0, tope).ToString($"D{digitos}");
    }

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