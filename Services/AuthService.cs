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
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

public class AuthService : IAuthService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 210_000;   
    private static readonly string DummyHash = HashPassword("dummy-password-for-timing");

    private readonly CineDbContext _db;
    private readonly IConfiguration _config;
    private readonly CineOpciones _cine;
    private readonly ICorreoService _correo;
    private readonly ILogger<AuthService> _log;

    public AuthService(CineDbContext db, IConfiguration config, CineOpciones cine, ICorreoService correo, ILogger<AuthService> log)
    {
        _db = db;
        _config = config;
        _cine = cine;
        _correo = correo;
        _log = log;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public async Task<RegisterResult> RegisterAsync(RegisterDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var cedula = string.IsNullOrWhiteSpace(dto.Cedula) ? null : dto.Cedula.Trim();
        var ahora = DateTime.UtcNow;

        var pendientes = await _db.Usuarios
            .Where(u => !u.EmailVerificado && (u.Email == email || (cedula != null && u.Cedula == cedula)))
            .ToListAsync();

        var previa = pendientes.FirstOrDefault(u => u.Email == email);
        if (previa?.CodigoEnviadoEn is { } ultimoEnvio)
        {
            var espera = _cine.Verificacion.SegundosEntreEnvios - (int)(ahora - ultimoEnvio).TotalSeconds;
            if (espera > 0)
                return new RegisterResult(RegisterStatus.DemasiadoPronto, EsperaSegundos: espera);
        }

        if (await _db.Usuarios.AnyAsync(u => u.EmailVerificado && u.Email == email))
            return new RegisterResult(RegisterStatus.EmailDuplicado);
        if (cedula is not null && await _db.Usuarios.AnyAsync(u => u.EmailVerificado && u.Cedula == cedula))
            return new RegisterResult(RegisterStatus.CedulaDuplicada);

        if (pendientes.Count > 0)
        {
            _db.Usuarios.RemoveRange(pendientes);
            await _db.SaveChangesAsync();
        }

        var codigo = CodigoVerificacion.Generar(_cine.Verificacion.Digitos);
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
            AceptaPromociones = dto.AceptaPromociones,
            TerminosAceptadosEn = ahora,
            Role = Roles.Cliente,   
            EmailVerificado = false
        };
        PrepararCodigo(user, codigo, ahora);

        _db.Usuarios.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            return pg.ConstraintName == "ux_usuarios_cedula"
                ? new RegisterResult(RegisterStatus.CedulaDuplicada)
                : new RegisterResult(RegisterStatus.EmailDuplicado);
        }

        try
        {
            await _correo.EnviarCodigoVerificacionAsync(user.Email, user.Nombre, codigo);
        }
        catch (CorreoException ex)
        {
            _log.LogError(ex, "No se pudo enviar el codigo de confirmacion a {Email}", user.Email);
            _db.Usuarios.Remove(user);
            await _db.SaveChangesAsync();
            return new RegisterResult(RegisterStatus.ErrorCorreo);
        }

        return new RegisterResult(RegisterStatus.Ok, new RegisterResponseDto
        {
            Email = user.Email,
            SegundosParaReenviar = _cine.Verificacion.SegundosEntreEnvios,
            MinutosDeVigencia = _cine.Verificacion.MinutosVigencia
        });
    }

    public async Task<VerificarResult> VerificarEmailAsync(VerificarEmailDto dto)
    {
        if (dto.Codigo.Length != _cine.Verificacion.Digitos)
            return new VerificarResult(VerificarStatus.CodigoInvalido);

        var email = NormalizeEmail(dto.Email);
        var user = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null || user.EmailVerificado || user.CodigoVerificacionHash is null || user.CodigoExpiraEn is null)
            return new VerificarResult(VerificarStatus.CodigoInvalido);

        if (user.CodigoIntentos >= _cine.Verificacion.MaximoIntentos)
            return new VerificarResult(VerificarStatus.DemasiadosIntentos);

        if (user.CodigoExpiraEn < DateTime.UtcNow)
            return new VerificarResult(VerificarStatus.CodigoInvalido);

        if (!CodigoVerificacion.Coincide(ClaveHmac(), user.Id, dto.Codigo, user.CodigoVerificacionHash))
        {
            user.CodigoIntentos++;
            await _db.SaveChangesAsync();
            return new VerificarResult(user.CodigoIntentos >= _cine.Verificacion.MaximoIntentos
                ? VerificarStatus.DemasiadosIntentos
                : VerificarStatus.CodigoInvalido);
        }

        user.EmailVerificado = true;
        user.CodigoVerificacionHash = null;
        user.CodigoExpiraEn = null;
        user.CodigoEnviadoEn = null;
        user.CodigoIntentos = 0;
        await _db.SaveChangesAsync();

        return new VerificarResult(VerificarStatus.Ok, ToResponse(user));
    }

    public async Task ReenviarCodigoAsync(string email)
    {
        var normalizado = NormalizeEmail(email);
        var user = await _db.Usuarios.FirstOrDefaultAsync(u => u.Email == normalizado);
        if (user is null || user.EmailVerificado) return;

        var ahora = DateTime.UtcNow;
        if (user.CodigoEnviadoEn is { } ultimo && (ahora - ultimo).TotalSeconds < _cine.Verificacion.SegundosEntreEnvios)
            return;

        var codigo = CodigoVerificacion.Generar(_cine.Verificacion.Digitos);
        PrepararCodigo(user, codigo, ahora);
        await _db.SaveChangesAsync();

        try
        {
            await _correo.EnviarCodigoVerificacionAsync(user.Email, user.Nombre, codigo);
        }
        catch (CorreoException ex)
        {
            _log.LogError(ex, "No se pudo reenviar el codigo de confirmacion a {Email}", user.Email);
        }
    }

    private void PrepararCodigo(User user, string codigo, DateTime ahora)
    {
        user.CodigoVerificacionHash = CodigoVerificacion.Hash(ClaveHmac(), user.Id, codigo);
        user.CodigoExpiraEn = ahora.AddMinutes(_cine.Verificacion.MinutosVigencia);
        user.CodigoEnviadoEn = ahora;
        user.CodigoIntentos = 0;
    }

    private string ClaveHmac() =>
        _config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key no configurada.");

    public async Task<LoginResult> LoginAsync(LoginDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var user = await _db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);

        var ok = VerifyPassword(dto.Password, user?.PasswordHash ?? DummyHash);
        if (user is null || !ok)
            return new LoginResult(LoginStatus.Invalido);

        if (!user.EmailVerificado)
            return new LoginResult(LoginStatus.EmailNoVerificado);

        return new LoginResult(LoginStatus.Ok, ToResponse(user));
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
            expires: DateTime.UtcNow.AddHours(_cine.Seguridad.JwtHoras),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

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