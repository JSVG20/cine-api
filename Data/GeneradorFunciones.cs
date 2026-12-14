using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public static class GeneradorFunciones
{
    public const int DiasDeFunciones = 7;

    private const int LimpiezaMin = 15;          // tiempo entre el final de una funcion y la siguiente en la misma sala
    private const int PasoMin = 15;              // si la hora deseada no tiene sala libre, se prueba 15 min despues...
    private const int DesplazamientoMaxMin = 90; // ...hasta un maximo de 90 minutos
    private static readonly TimeSpan UltimoInicio = new(22, 45, 0);

    private static decimal PrecioDe(string formato) => formato switch
    {
        "3D" => 7.00m,
        "VIP" => 9.50m,
        _ => 5.50m
    };

    private const int MaxFuncionesPorDia = 4;
    private const int FuncionesPorSalaYDia = 4;      // para repartir: salas x 4 funciones entre las peliculas en cartelera
    private const int SeparacionEntreFuncionesMin = 180;
    private const int EscalonMin = 30;               // cada pelicula arranca 30 min distinto para no chocar todas a la misma hora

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

        var creadas = 0;
        foreach (var pelicula in peliculas)
        {
            var prog = ProgramacionDe(pelicula);
            var duracion = Duracion(pelicula.DuracionMin);
            if (!horasPorPelicula.TryGetValue(pelicula.Id, out var propias)) horasPorPelicula[pelicula.Id] = propias = new();

            for (var dia = 0; dia < DiasDeFunciones; dia++)
            {
                for (var i = 0; i < porDia; i++)
                {
                    var deseada = hoy.AddDays(dia) + prog.Horarios[i];

                    // Si la pelicula ya tiene una funcion en esa franja, no se repite (asi no se duplica al volver a generar).
                    if (propias.Any(h => h >= deseada && h <= deseada.AddMinutes(DesplazamientoMaxMin))) continue;

                    for (var desplazamiento = 0; desplazamiento <= DesplazamientoMaxMin; desplazamiento += PasoMin)
                    {
                        var inicio = deseada.AddMinutes(desplazamiento);
                        if (inicio <= ahora) continue;
                        if (inicio.TimeOfDay > UltimoInicio) break;

                        var sala = ElegirSala(salasPorSede, prog.SalaBase, i, inicio, inicio + duracion, ocupacion);
                        if (sala is null) continue; // sin sala libre a esa hora: se prueba un poco mas tarde

                        Reservar(ocupacion, sala.Id, inicio, inicio + duracion);
                        propias.Add(inicio);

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