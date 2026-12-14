using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public enum RegisterStatus { Ok, EmailDuplicado, CedulaDuplicada, DemasiadoPronto, ErrorCorreo }

public record RegisterResult(RegisterStatus Status, RegisterResponseDto? Response = null, int EsperaSegundos = 0);

public enum LoginStatus { Ok, Invalido, EmailNoVerificado }

public record LoginResult(LoginStatus Status, AuthResponseDto? Response = null);

public enum VerificarStatus { Ok, CodigoInvalido, DemasiadosIntentos }

public record VerificarResult(VerificarStatus Status, AuthResponseDto? Response = null);

public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginDto dto);
    Task<RegisterResult> RegisterAsync(RegisterDto dto);
    Task<VerificarResult> VerificarEmailAsync(VerificarEmailDto dto);
    Task ReenviarCodigoAsync(string email);
    Task<ProfileDto?> GetProfileAsync(Guid userId);
}