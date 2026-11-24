using TaskManagerAPI.DTOs;

namespace TaskManagerAPI.Services;

public enum RegisterStatus { Ok, EmailDuplicado, CedulaDuplicada }

public record RegisterResult(RegisterStatus Status, AuthResponseDto? Response = null);

public interface IAuthService
{
    Task<AuthResponseDto?> LoginAsync(LoginDto dto);
    Task<RegisterResult> RegisterAsync(RegisterDto dto);
    Task<ProfileDto?> GetProfileAsync(Guid userId);
}