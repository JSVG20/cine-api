using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public static class GeneradorFunciones
{
    public const int DiasDeFunciones = 7;

    private static decimal PrecioDe(string formato) => formato switch
    {
        "3D" => 7.00m,
        "VIP" => 9.50m,
        _ => 5.50m
    };

    private static readonly string[] HorariosTodos = { "14:30", "16:45", "19:00", "21:15" };
    private static readonly string[] HorariosTarde = { "17:00", "19:15", "21:30" };
    private static readonly string[] HorariosFamilia = { "11:00", "13:15", "15:30", "17:45" };

    private sealed record Programacion(string[] Horarios, string[] Formatos, string[] Idiomas, int SalaBase);

    private static readonly Dictionary<string, Programacion> Programaciones = new()
    {
        ["La Ciudad Dormida"] = new(HorariosTodos, new[] { "2D", "VIP" }, new[] { "Subtitulada" }, 0),
        ["Cuarta Dimensión"] = new(HorariosTodos, new[] { "3D", "2D", "VIP" }, new[] { "Doblada", "Subtitulada" }, 1),
        ["Risas en el Barrio"] = new(HorariosTodos, new[] { "2D" }, new[] { "Doblada" }, 2),
        ["Corazón de Mangle"] = new(HorariosTodos, new[] { "2D", "VIP" }, new[] { "Doblada" }, 3),
        ["Noche en la Hacienda"] = new(HorariosTarde, new[] { "2D" }, new[] { "Subtitulada" }, 0),
        ["Las Aventuras de Pipo"] = new(HorariosFamilia, new[] { "3D", "2D" }, new[] { "Doblada" }, 0),
        ["Operación Halcón Gris"] = new(HorariosTodos, new[] { "2D", "3D", "VIP" }, new[] { "Subtitulada", "Doblada" }, 4),
        ["Voces del Manglar"] = new(new[] { "15:00", "18:00" }, new[] { "2D" }, new[] { "Doblada" }, 0),
    };

    private static Programacion ProgramacionDe(Pelicula pelicula)
    {
        if (Programaciones.TryGetValue(pelicula.Titulo, out var propia)) return propia;

        var familiar = pelicula.Generos.Contains("Animación");
        return new Programacion(
            familiar ? HorariosFamilia : HorariosTodos,
            new[] { "2D" },
            new[] { familiar ? "Doblada" : "Subtitulada" },
            pelicula.Id % 5);
    }

    public static async Task<int> GenerarAsync(CineDbContext db, int? peliculaId = null, CancellationToken ct = default)
    {
        var ahora = Hora.Ahora();
        var hoy = ahora.Date;

        var consulta = db.Peliculas.Where(p => p.Estado == EstadoPelicula.EnCartelera);
        if (peliculaId is { } id) consulta = consulta.Where(p => p.Id == id);
        var peliculas = await consulta.OrderBy(p => p.Id).ToListAsync(ct);
        if (peliculas.Count == 0) return 0;

        var sedes = await db.Sedes.Include(s => s.Salas).OrderBy(s => s.Id).ToListAsync(ct);
        var salasPorSede = sedes
            .Select(s => s.Salas.OrderBy(x => x.Nombre).ToList())
            .Where(l => l.Count > 0)
            .ToList();
        if (salasPorSede.Count == 0) return 0;

        var futuras = await db.Funciones
            .Where(f => f.Inicio >= hoy)
            .Select(f => new { f.PeliculaId, f.SalaId, f.Inicio })
            .ToListAsync(ct);
        var ocupadas = futuras.Select(f => (f.SalaId, f.Inicio)).ToHashSet();      
        var yaProgramadas = futuras.Select(f => (f.PeliculaId, f.Inicio)).ToHashSet(); 

        var creadas = 0;
        foreach (var pelicula in peliculas)
        {
            var prog = ProgramacionDe(pelicula);

            for (var dia = 0; dia < DiasDeFunciones; dia++)
            {
                for (var i = 0; i < prog.Horarios.Length; i++)
                {
                    var inicio = hoy.AddDays(dia) + TimeSpan.Parse(prog.Horarios[i]);
                    if (inicio <= ahora) continue;
                    if (yaProgramadas.Contains((pelicula.Id, inicio))) continue;

                    var sala = ElegirSala(salasPorSede, prog.SalaBase, i, inicio, ocupadas);
                    if (sala is null) continue; 

                    ocupadas.Add((sala.Id, inicio));
                    yaProgramadas.Add((pelicula.Id, inicio));

                    var formato = prog.Formatos[(i + dia) % prog.Formatos.Length];
                    db.Funciones.Add(new Funcion
                    {
                        PeliculaId = pelicula.Id,
                        SalaId = sala.Id,
                        Formato = formato,
                        Idioma = prog.Idiomas[i % prog.Idiomas.Length],
                        Inicio = inicio,
                        Precio = PrecioDe(formato)
                    });
                    creadas++;
                }
            }
        }

        if (creadas > 0) await db.SaveChangesAsync(ct);
        return creadas;
    }

    private static Sala? ElegirSala(List<List<Sala>> salasPorSede, int salaBase, int indiceHorario, DateTime inicio, HashSet<(int SalaId, DateTime Inicio)> ocupadas)
    {
        for (var s = 0; s < salasPorSede.Count; s++)
        {
            var salas = salasPorSede[(indiceHorario + s) % salasPorSede.Count];
            for (var k = 0; k < salas.Count; k++)
            {
                var sala = salas[(salaBase + indiceHorario + k) % salas.Count];
                if (!ocupadas.Contains((sala.Id, inicio))) return sala;
            }
        }
        return null;
    }
}