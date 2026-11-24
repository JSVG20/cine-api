using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Services;

public class AuthService : IAuthService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 210_000;   // recomendacion OWASP para PBKDF2-HMAC-SHA256

    // Hash falso para igualar el tiempo de respuesta cuando el email no existe (evita enumerar usuarios).
    private static readonly string DummyHash = HashPassword("dummy-password-for-timing");

    private readonly CineDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(CineDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<RegisterResult> RegisterAsync(RegisterDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var cedula = string.IsNullOrWhiteSpace(dto.Cedula) ? null : dto.Cedula.Trim();

        // Comprobacion previa para dar un error claro en el caso normal...
        if (await _db.Usuarios.AnyAsync(u => u.Email == email))
            return new RegisterResult(RegisterStatus.EmailDuplicado);
        if (cedula is not null && await _db.Usuarios.AnyAsync(u => u.Cedula == cedula))
            return new RegisterResult(RegisterStatus.CedulaDuplicada);

        var user = new User
        {
            Nombre = dto.Nombre.Trim(),
            Apellido = dto.Apellido.Trim(),
            Email = email,
            PasswordHash = HashPassword(dto.Password),
            Celular = dto.Celular.Trim(),
            Cedula = cedula,
            FechaNacimiento = dto.FechaNacimiento!.Value,
            Ciudad = dto.Ciudad,
            GenerosFavoritos = dto.GenerosFavoritos.Distinct().ToList(),
            AceptaPromociones = dto.AceptaPromociones,
            TerminosAceptadosEn = DateTime.UtcNow,
            Role = Roles.Cliente   // el rol nunca viene del cliente
        };

        _db.Usuarios.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        // ...y los indices unicos de la base cubren la carrera entre dos registros simultaneos.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            return pg.ConstraintName == "ux_usuarios_cedula"
                ? new RegisterResult(RegisterStatus.CedulaDuplicada)
                : new RegisterResult(RegisterStatus.EmailDuplicado);
        }

        return new RegisterResult(RegisterStatus.Ok, ToResponse(user));
    }

    public async Task<AuthResponseDto?> LoginAsync(LoginDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var user = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        var ok = VerifyPassword(dto.Password, user?.PasswordHash ?? DummyHash);
        if (user is null || !ok)
            return null;

        return ToResponse(user);
    }

    public async Task<ProfileDto?> GetProfileAsync(Guid userId)
    {
        var u = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId);
        return u is null ? null : new ProfileDto
        {
            Id = u.Id,
            Nombre = u.Nombre,
            Apellido = u.Apellido,
            Email = u.Email,
            Celular = u.Celular,
            Cedula = u.Cedula,
            FechaNacimiento = u.FechaNacimiento,
            Ciudad = u.Ciudad,
            GenerosFavoritos = u.GenerosFavoritos,
            AceptaPromociones = u.AceptaPromociones,
            Role = u.Role
        };
    }

    private AuthResponseDto ToResponse(User user) => new()
    {
        Token = GenerateJwt(user),
        Nombre = user.Nombre,
        Email = user.Email,
        Role = user.Role
    };

    private string GenerateJwt(User user)
    {
        var keyText = _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key no configurada.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Nombre),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // Formato almacenado: iteraciones.salt.hash (base64). Salt aleatorio por usuario.
    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool VerifyPassword(string password, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations)) return false;

        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}