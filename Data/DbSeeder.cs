using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(CineDbContext db, CancellationToken ct = default)
    {
        if (await db.Sedes.AnyAsync(ct)) return;

        foreach (var nombre in new[] { "Sede Centro", "Sede Norte" })
        {
            var sede = new Sede { Nombre = nombre };
            for (var n = 1; n <= 5; n++) sede.Salas.Add(new Sala { Nombre = $"Sala {n}" });
            db.Sedes.Add(sede);
        }

        await db.SaveChangesAsync(ct);
    }
}