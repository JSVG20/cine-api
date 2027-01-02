using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using TaskManagerAPI.Data;
using TaskManagerAPI.Options;
using TaskManagerAPI.Security;
using TaskManagerAPI.Services;
using TaskManagerAPI.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Cine");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Falta la cadena de conexion ConnectionStrings:Cine (variable de entorno ConnectionStrings__Cine).");

builder.Services.AddDbContext<CineDbContext>(o => o.UseNpgsql(connectionString));

var cine = builder.Configuration.GetSection("Cine").Get<CineOpciones>()
           ?? throw new InvalidOperationException("Falta la seccion \"Cine\" en appsettings.json.");
cine.Validar();
builder.Services.AddSingleton(cine);

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key no configurada o demasiado corta (minimo 32 caracteres). Usa la variable de entorno Jwt__Key.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ClockSkew = TimeSpan.Zero,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization(o =>
    o.AddPolicy(Politicas.Admin, p => p.RequireAuthenticatedUser().AddRequirements(new AdminRequirement())));
builder.Services.AddScoped<IAuthorizationHandler, AdminHandler>();

builder.Services.AddControllers().ConfigureApiBehaviorOptions(o =>
{
    o.InvalidModelStateResponseFactory = ctx =>
    {
        var errors = ctx.ModelState
            .Where(kv => kv.Value is { Errors.Count: > 0 })
            .ToDictionary(
                kv => kv.Key,
                kv => kv.Value!.Errors.Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Valor no válido." : e.ErrorMessage).ToArray());

        var first = errors.Values.SelectMany(v => v).FirstOrDefault() ?? "Datos no válidos.";
        return new BadRequestObjectResult(new { message = first, errors });
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsync("{\"message\":\"Demasiados intentos. Espera un minuto e inténtalo de nuevo.\"}", ct);
    };
    o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = cine.Seguridad.IntentosAuthPorMinuto, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

if (!string.IsNullOrWhiteSpace(builder.Configuration["Brevo:ApiKey"]))
    builder.Services.AddHttpClient<ICorreoService, BrevoCorreoService>(c =>
        c.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int?>("Brevo:TimeoutSegundos") ?? throw new InvalidOperationException("Falta Brevo:TimeoutSegundos en appsettings.json.")));
else if (builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<ICorreoService, ConsolaCorreoService>();
else
    builder.Services.AddSingleton<ICorreoService, SinConfigurarCorreoService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHostedService<RenovadorFuncionesService>();
builder.Services.AddScoped<IPeliculasService, PeliculasService>();
builder.Services.AddScoped<IAdminPeliculasService, AdminPeliculasService>();
builder.Services.AddScoped<IAdminUsuariosService, AdminUsuariosService>();
builder.Services.AddScoped<IAsientosService, AsientosService>();
builder.Services.AddSingleton<IPasarelaPago, PasarelaPagoSimulada>();
builder.Services.AddScoped<IComprasService, ComprasService>();
builder.Services.AddScoped<IReportesService, ReportesService>();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
              ?? throw new InvalidOperationException("Falta Cors:AllowedOrigins (origenes del frontend).");
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngular", policy =>
        policy.WithOrigins(origins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Seed:Enabled"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<CineDbContext>();
    if (app.Environment.IsDevelopment())
        await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db, cine);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseForwardedHeaders();
app.UseCors("AllowAngular");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => "API funcionando");
app.Run();