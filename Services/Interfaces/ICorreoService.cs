using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public class CorreoException : Exception
{
    public CorreoException(string mensaje, Exception? inner = null) : base(mensaje, inner) { }
}

public interface ICorreoService
{
    Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo, CancellationToken ct = default);

    Task EnviarConfirmacionCompraAsync(string destinatario, string nombre, CompraDto compra, CancellationToken ct = default);
}