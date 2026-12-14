using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Data;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Security;

public static class Politicas
{
    public const string Admin = "Admin";
}

public class AdminRequirement : IAuthorizationRequirement { }
public class AdminHandler : AuthorizationHandler<AdminRequirement>
{
    private readonly CineDbContext _db;

    public AdminHandler(CineDbContext db)
    {
        _db = db;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AdminRequirement requirement)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return;

        var esAdmin = await _db.Usuarios.AsNoTracking().AnyAsync(u => u.Id == id && u.Role == Roles.Admin);
        if (esAdmin)
            context.Succeed(requirement);
    }
}