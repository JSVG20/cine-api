using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Data;

// Crea las sedes y salas la primera vez, segun appsettings.json (Cine:Sedes y Cine:PrefijoSala).
// El generador de funciones las necesita para programar horarios. Las peliculas se crean desde el panel de administrador.
// Es idempotente: si ya hay sedes, no hace nada.
public static class DbSeeder
{
    public static async Task SeedAsync(CineDbContext db, CineOpciones cine, CancellationToken ct = default)
    {
        if (await db.Sedes.AnyAsync(ct)) return;

        foreach (var cfg in cine.Sedes)
        {
            var sede = new Sede { Nombre = cfg.Nombre };
            for (var n = 1; n <= cfg.Salas; n++) sede.Salas.Add(new Sala { Nombre = $"{cine.PrefijoSala} {n}" });
            db.Sedes.Add(sede);
        }

        await db.SaveChangesAsync(ct);
    }
}