using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

public class BrevoCorreoService : ICorreoService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly CineOpciones _cine;
    private readonly ILogger<BrevoCorreoService> _log;

    public BrevoCorreoService(HttpClient http, IConfiguration config, CineOpciones cine, ILogger<BrevoCorreoService> log)
    {
        _http = http;
        _config = config;
        _cine = cine;
        _log = log;
    }

    public Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default)
    {
        var marca = _cine.Marca.Nombre;
        var minutos = _cine.Verificacion.MinutosVigencia;

        return EnviarAsync(
            destinatario,
            nombre,
            $"Tu código de confirmación: {codigo}",
            PlantillaCorreo.Html(nombre, codigo, marca, minutos),
            PlantillaCorreo.Texto(nombre, codigo, marca, minutos),
            ct);
    }

    public Task EnviarConfirmacionCompraAsync(string destinatario, string nombre, CompraDto compra, CancellationToken ct = default)
    {
        var marca = _cine.Marca.Nombre;

        return EnviarAsync(
            destinatario,
            nombre,
            $"Tu compra en {marca}: {compra.Pelicula}",
            PlantillaCorreo.CompraHtml(nombre, compra, marca),
            PlantillaCorreo.CompraTexto(nombre, compra, marca),
            ct);
    }

    private async Task EnviarAsync(string destinatario, string nombre, string asunto, string html, string texto, CancellationToken ct)
    {
        var apiKey = _config["Brevo:ApiKey"];
        var remitente = _config["Brevo:SenderEmail"];
        var url = _config["Brevo:ApiUrl"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(remitente) || string.IsNullOrWhiteSpace(url))
            throw new CorreoException("Brevo no está configurado (falta Brevo:ApiKey, Brevo:SenderEmail o Brevo:ApiUrl).");

        var cuerpo = new
        {
            sender = new { name = _config["Brevo:SenderName"] ?? _cine.Marca.Nombre, email = remitente },
            to = new[] { new { email = destinatario, name = nombre } },
            subject = asunto,
            htmlContent = html,
            textContent = texto
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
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

    public Task EnviarConfirmacionCompraAsync(string destinatario, string nombre, CompraDto compra, CancellationToken ct = default)
    {
        _log.LogWarning(
            "[MODO DESARROLLO] Confirmación de compra para {Email}: {Codigo} · {Pelicula} · {Asientos} · ${Total}",
            destinatario, compra.Codigo, compra.Pelicula, compra.Asientos, compra.Total.ToString("F2", CultureInfo.InvariantCulture));
        return Task.CompletedTask;
    }
}

public class SinConfigurarCorreoService : ICorreoService
{
    public Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default) =>
        throw new CorreoException("El envío de correos no está configurado (falta Brevo__ApiKey y Brevo__SenderEmail).");

    public Task EnviarConfirmacionCompraAsync(string destinatario, string nombre, CompraDto compra, CancellationToken ct = default) =>
        throw new CorreoException("El envío de correos no está configurado (falta Brevo__ApiKey y Brevo__SenderEmail).");
}

internal static class PlantillaCorreo
{
    private static readonly string[] Dias = { "domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado" };

    private static readonly string[] Meses =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    public static string Html(string nombre, string codigo, string marca, int minutos)
    {
        var n = WebUtility.HtmlEncode(nombre);
        var m = WebUtility.HtmlEncode(marca);
        return $"""
            <div style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;max-width:480px;margin:0 auto;padding:24px;color:#111827">
              <h2 style="margin:0 0 12px">Confirma tu correo</h2>
              <p>Hola {n}, usa este código para terminar de crear tu cuenta en {m}:</p>
              <p style="font-size:34px;letter-spacing:8px;font-weight:700;background:#eef2ff;color:#3730a3;padding:16px;border-radius:10px;text-align:center;margin:20px 0">{codigo}</p>
              <p style="font-size:14px;color:#4b5563">El código vence en {minutos} minutos. Si tú no creaste esta cuenta, ignora este mensaje.</p>
            </div>
            """;
    }

    public static string Texto(string nombre, string codigo, string marca, int minutos) =>
        $"Hola {nombre}, tu código de confirmación de {marca} es {codigo}. Vence en {minutos} minutos. Si no creaste esta cuenta, ignora este mensaje.";

    public static string CompraHtml(string nombre, CompraDto c, string marca)
    {
        var n = WebUtility.HtmlEncode(nombre);
        var m = WebUtility.HtmlEncode(marca);
        var pelicula = WebUtility.HtmlEncode(c.Pelicula);
        var sede = WebUtility.HtmlEncode(c.Sede);
        var sala = WebUtility.HtmlEncode(c.Sala);
        var formato = WebUtility.HtmlEncode($"{c.Formato} · {c.Idioma}");
        var funcion = WebUtility.HtmlEncode(Fecha(c.Inicio));
        var asientos = WebUtility.HtmlEncode(c.Asientos);
        var codigo = WebUtility.HtmlEncode(c.Codigo);
        var total = Dinero(c.Total);

        return $"""
            <div style="font-family:system-ui,-apple-system,Segoe UI,sans-serif;max-width:520px;margin:0 auto;padding:24px;color:#111827">
              <h2 style="margin:0 0 12px">¡Compra confirmada!</h2>
              <p>Hola {n}, tu pago se procesó y tus entradas de {m} están listas.</p>
              <p style="font-size:28px;letter-spacing:3px;font-weight:700;background:#eef2ff;color:#3730a3;padding:14px;border-radius:10px;text-align:center;margin:20px 0">{codigo}</p>
              <table style="width:100%;border-collapse:collapse;font-size:15px">
                <tr><td style="padding:6px 0;color:#6b7280">Película</td><td style="padding:6px 0;font-weight:600">{pelicula}</td></tr>
                <tr><td style="padding:6px 0;color:#6b7280">Función</td><td style="padding:6px 0;font-weight:600">{funcion}</td></tr>
                <tr><td style="padding:6px 0;color:#6b7280">Sede</td><td style="padding:6px 0;font-weight:600">{sede} · {sala}</td></tr>
                <tr><td style="padding:6px 0;color:#6b7280">Formato</td><td style="padding:6px 0;font-weight:600">{formato}</td></tr>
                <tr><td style="padding:6px 0;color:#6b7280">Asientos</td><td style="padding:6px 0;font-weight:600">{asientos}</td></tr>
                <tr><td style="padding:6px 0;color:#6b7280">Entradas</td><td style="padding:6px 0;font-weight:600">{c.Cantidad}</td></tr>
                <tr><td style="padding:10px 0 0;color:#6b7280">Total</td><td style="padding:10px 0 0;font-weight:700;font-size:18px;color:#4f46e5">{total}</td></tr>
              </table>
              <p style="font-size:14px;color:#4b5563;margin-top:20px">Tu código QR está en la sección «Mis entradas» de tu cuenta. Una vez pagada, la compra no se puede cancelar ni cambiar.</p>
            </div>
            """;
    }

    public static string CompraTexto(string nombre, CompraDto c, string marca) =>
        $"Hola {nombre}, tu compra en {marca} está confirmada. " +
        $"Código: {c.Codigo}. Película: {c.Pelicula}. Función: {Fecha(c.Inicio)}. " +
        $"Sede: {c.Sede} · {c.Sala}. Formato: {c.Formato} · {c.Idioma}. " +
        $"Asientos: {c.Asientos}. Entradas: {c.Cantidad}. Total: {Dinero(c.Total)}. " +
        "Tu código QR está en la sección Mis entradas de tu cuenta. Una vez pagada, la compra no se puede cancelar ni cambiar.";

    private static string Dinero(decimal valor) => "$" + valor.ToString("F2", CultureInfo.InvariantCulture);

    private static string Fecha(DateTime f) =>
        $"{Dias[(int)f.DayOfWeek]} {f.Day} de {Meses[f.Month - 1]} de {f.Year}, {f.ToString("HH:mm", CultureInfo.InvariantCulture)}";
}