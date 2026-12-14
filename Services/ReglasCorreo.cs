using System.Text.RegularExpressions;

namespace TaskManagerAPI.Services;
public static partial class ReglasCorreo
{
    public const int MaximoLargo = 254;

    [GeneratedRegex(@"^[A-Za-z0-9]+([._%+\-][A-Za-z0-9]+)*@([A-Za-z0-9]+(-[A-Za-z0-9]+)*\.)+[A-Za-z]{2,}$")]
    private static partial Regex Formato();

    public static bool EsValido(string? correo)
    {
        if (string.IsNullOrWhiteSpace(correo) || correo.Length > MaximoLargo) return false;
        var arroba = correo.IndexOf('@');
        if (arroba < 1 || arroba > 64) return false; 
        return Formato().IsMatch(correo);
    }
}