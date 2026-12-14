using System.Net;
using System.Net.Http.Json;

namespace TaskManagerAPI.Services;
public class BrevoCorreoService : ICorreoService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<BrevoCorreoService> _log;

    public BrevoCorreoService(HttpClient http, IConfiguration config, ILogger<BrevoCorreoService> log)
    {
        _http = http;
        _config = config;
        _log = log;
    }

    public async Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default)
    {
        var apiKey = _config["Brevo:ApiKey"];
        var remitente = _config["Brevo:SenderEmail"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(remitente))
            throw new CorreoException("Brevo no está configurado (falta Brevo:ApiKey o Brevo:SenderEmail).");

        var cuerpo = new
        {
            sender = new { name = _config["Brevo:SenderName"] ?? "CINE", email = remitente },
            to = new[] { new { email = destinatario, name = nombre } },
            subject = $"Tu código de confirmación: {codigo}",
            htmlContent = PlantillaCorreo.Html(nombre, codigo),
            textContent = PlantillaCorreo.Texto(nombre, codigo)
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
        {
            Content = JsonContent.Create(cuerpo)
        };
        req.Headers.Add("api-key", apiKey);
        req.Headers.Add("accept", "application/json");

        try
        {
            using var resp = await _http.SendAsync(req, ct);
            if (resp.IsSuccessStatusCode) return;

            var detalle = await resp.Content.ReadAsStringAsync(ct);
            _log.LogError("Brevo rechazó el envío ({Status}): {Detalle}", (int)resp.StatusCode, detalle);
            throw new CorreoException($"Brevo respondió {(int)resp.StatusCode}.");
        }
        catch (CorreoException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.LogError(ex, "No se pudo contactar con Brevo.");
            throw new CorreoException("No se pudo contactar con Brevo.", ex);
        }
    }
}
public class ConsolaCorreoService : ICorreoService
{
    private readonly ILogger<ConsolaCorreoService> _log;

    public ConsolaCorreoService(ILogger<ConsolaCorreoService> log)
    {
        _log = log;
    }

    public Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default)
    {
        _log.LogWarning("[MODO DESARROLLO] Código de confirmación para {Email}: {Codigo}", destinatario, codigo);
        return Task.CompletedTask;
    }
}

public class SinConfigurarCorreoService : ICorreoService
{
    public Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default) =>
        throw new CorreoException("El envío de correos no está configurado (falta Brevo__ApiKey y Brevo__SenderEmail).");
}

internal static class PlantillaCorreo
{
    public static string Html(string nombre, string codigo)
    {
        var n = WebUtility.HtmlEncode(nombre);
        var minutos = CodigoVerificacion.MinutosDeVigencia;
        return $"""
            <div style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#111827">
              <h2 style="margin:0 0 12px">Confirma tu correo</h2>
              <p>Hola {n}, usa este código para terminar de crear tu cuenta en CINE:</p>
              <p style="font-size:34px;letter-spacing:8px;font-weight:700;background:#eef2ff;color:#3730a3;padding:16px;border-radius:10px;text-align:center;margin:20px 0">{codigo}</p>
              <p style="font-size:14px;color:#4b5563">El código vence en {minutos} minutos. Si tú no creaste esta cuenta, ignora este mensaje.</p>
            </div>
            """;
    }

    public static string Texto(string nombre, string codigo) =>
        $"Hola {nombre}, tu código de confirmación de CINE es {codigo}. Vence en {CodigoVerificacion.MinutosDeVigencia} minutos. Si no creaste esta cuenta, ignora este mensaje.";
}