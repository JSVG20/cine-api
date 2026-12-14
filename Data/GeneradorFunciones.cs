using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;
public static class GeneradorFunciones
{
    public const int DiasDeFunciones = 7;

    private const int LimpiezaMin = 15;          
    private const int PasoMin = 15;              
    private static readonly TimeSpan UltimoInicio = new(22, 45, 0);

    private static decimal PrecioDe(string formato) => formato switch
    {
        "3D" => 7.00m,
        "VIP" => 9.50m,
        _ => 5.50m
    };

    private const int MaxFuncionesPorDia = 4;
    private const int FuncionesPorSalaYDia = 4;    
    private const int SeparacionEntreFuncionesMin = 180;
    private const int EscalonMin = 30;              

    private sealed record Programacion(TimeSpan[] Horarios, string[] Formatos, string[] Idiomas, int SalaBase);

    private static Programacion ProgramacionDe(Pelicula pelicula)
    {
        var familiar = pelicula.Generos.Contains("Animación");
        var primera = TimeSpan.FromHours(familiar ? 10 : 11) + TimeSpan.FromMinutes((pelicula.Id % 5) * EscalonMin);
        var horarios = Enumerable.Range(0, MaxFuncionesPorDia)
            .Select(i => primera + TimeSpan.FromMinutes(i * SeparacionEntreFuncionesMin))
            .ToArray();

        return new Programacion(
            horarios,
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

        var totalSalas = salasPorSede.Sum(l => l.Count);
        var enCartelera = await db.Peliculas.CountAsync(p => p.Estado == EstadoPelicula.EnCartelera, ct);
        var porDia = Math.Clamp(totalSalas * FuncionesPorSalaYDia / Math.Max(enCartelera, 1), 1, MaxFuncionesPorDia);

        var futuras = await db.Funciones
            .Where(f => f.Inicio >= hoy)
            .Select(f => new { f.PeliculaId, f.SalaId, f.Inicio, f.Pelicula.DuracionMin })
            .ToListAsync(ct);

        var ocupacion = new Dictionary<int, List<(DateTime Ini, DateTime Fin)>>();
        var horasPorPelicula = new Dictionary<int, List<DateTime>>();
        foreach (var f in futuras)
        {
            Reservar(ocupacion, f.SalaId, f.Inicio, f.Inicio + Duracion(f.DuracionMin));
            if (!horasPorPelicula.TryGetValue(f.PeliculaId, out var l)) horasPorPelicula[f.PeliculaId] = l = new();
            l.Add(f.Inicio);
        }

        var programaciones = peliculas.ToDictionary(p => p.Id, ProgramacionDe);
        foreach (var p in peliculas)
            if (!horasPorPelicula.ContainsKey(p.Id)) horasPorPelicula[p.Id] = new();

        var creadas = 0;
        for (var dia = 0; dia < DiasDeFunciones; dia++)
        {
            var fecha = hoy.AddDays(dia);

            var yaTiene = peliculas.ToDictionary(p => p.Id, p => horasPorPelicula[p.Id].Count(h => h.Date == fecha));

            for (var ronda = 0; ronda < porDia; ronda++)
            {
                foreach (var pelicula in peliculas)
                {
                    if (yaTiene[pelicula.Id] > ronda) continue; 

                    var prog = programaciones[pelicula.Id];
                    var duracion = Duracion(pelicula.DuracionMin);

                    for (var inicio = fecha + prog.Horarios[ronda]; inicio.TimeOfDay <= UltimoInicio; inicio = inicio.AddMinutes(PasoMin))
                    {
                        if (inicio <= ahora) continue;

                        var sala = ElegirSala(salasPorSede, prog.SalaBase, ronda, inicio, inicio + duracion, ocupacion);
                        if (sala is null) continue;

                        Reservar(ocupacion, sala.Id, inicio, inicio + duracion);
                        horasPorPelicula[pelicula.Id].Add(inicio);

                        var formato = prog.Formatos[(ronda + dia) % prog.Formatos.Length];
                        db.Funciones.Add(new Funcion
                        {
                            PeliculaId = pelicula.Id,
                            SalaId = sala.Id,
                            Formato = formato,
                            Idioma = prog.Idiomas[ronda % prog.Idiomas.Length],
                            Inicio = inicio,
                            Precio = PrecioDe(formato)
                        });
                        creadas++;
                        break;
                    }
                }
            }
        }

        if (creadas > 0) await db.SaveChangesAsync(ct);
        return creadas;
    }

    private static TimeSpan Duracion(int duracionMin) => TimeSpan.FromMinutes(Math.Max(duracionMin, 1) + LimpiezaMin);

    private static void Reservar(Dictionary<int, List<(DateTime Ini, DateTime Fin)>> ocupacion, int salaId, DateTime ini, DateTime fin)
    {
        if (!ocupacion.TryGetValue(salaId, out var lista)) ocupacion[salaId] = lista = new();
        lista.Add((ini, fin));
    }

    // Prefiere la sala que le toca a la pelicula; si esta ocupada en ese rato, busca la siguiente libre (de cualquier sede).
    private static Sala? ElegirSala(List<List<Sala>> salasPorSede, int salaBase, int indiceHorario, DateTime ini, DateTime fin,
        Dictionary<int, List<(DateTime Ini, DateTime Fin)>> ocupacion)
    {
        for (var s = 0; s < salasPorSede.Count; s++)
        {
            var salas = salasPorSede[(indiceHorario + s) % salasPorSede.Count];
            for (var k = 0; k < salas.Count; k++)
            {
                var sala = salas[(salaBase + indiceHorario + k) % salas.Count];
                var libre = !ocupacion.TryGetValue(sala.Id, out var lista) || !lista.Any(o => ini < o.Fin && o.Ini < fin);
                if (libre) return sala;
            }
        }
        return null;
    }
}