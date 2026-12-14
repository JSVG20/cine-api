using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Data;

// Genera las funciones (horarios) de los proximos dias de las peliculas EN CARTELERA.
// Sirve para cualquier pelicula (creada o editada desde el panel de admin), sin depender de su titulo.
// Todos los numeros (precios, horas, dias, etc.) vienen de appsettings.json (seccion "Cine:Funciones").
// Es idempotente: solo agrega lo que falta, nunca duplica ni toca funciones existentes.
public static class GeneradorFunciones
{
    private static decimal PrecioDe(FuncionesOpciones cfg, string formato) =>
        cfg.Precios.TryGetValue(formato, out var precio)
            ? precio
            : throw new InvalidOperationException($"No hay precio configurado para el formato '{formato}' (Cine:Funciones:Precios).");

    private sealed record Programacion(TimeSpan[] Horarios, string[] Formatos, string[] Idiomas, int SalaBase);

    private static Programacion ProgramacionDe(Pelicula pelicula, FuncionesOpciones cfg, int totalSalas)
    {
        var familiar = pelicula.Generos.Any(g => cfg.GenerosFamiliares.Contains(g));
        var primera = (familiar ? cfg.PrimeraFuncionFamiliar : cfg.PrimeraFuncion)
                      + TimeSpan.FromMinutes((pelicula.Id % cfg.Escalones) * cfg.EscalonMin);
        var horarios = Enumerable.Range(0, cfg.MaxPorDia)
            .Select(i => primera + TimeSpan.FromMinutes(i * cfg.SeparacionMin))
            .ToArray();

        return new Programacion(
            horarios,
            new[] { cfg.FormatoPorDefecto },
            new[] { familiar ? cfg.IdiomaFamiliar : cfg.IdiomaGeneral },
            pelicula.Id % totalSalas);
    }
    public static async Task<int> GenerarAsync(CineDbContext db, FuncionesOpciones cfg, int? peliculaId = null, CancellationToken ct = default)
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
        var porDia = Math.Clamp(totalSalas * cfg.FuncionesPorSalaYDia / Math.Max(enCartelera, 1), 1, cfg.MaxPorDia);

        var futuras = await db.Funciones
            .Where(f => f.Inicio >= hoy)
            .Select(f => new { f.PeliculaId, f.SalaId, f.Inicio, f.Pelicula.DuracionMin })
            .ToListAsync(ct);

        var ocupacion = new Dictionary<int, List<(DateTime Ini, DateTime Fin)>>();
        var horasPorPelicula = new Dictionary<int, List<DateTime>>();
        foreach (var f in futuras)
        {
            Reservar(ocupacion, f.SalaId, f.Inicio, f.Inicio + Duracion(cfg, f.DuracionMin));
            if (!horasPorPelicula.TryGetValue(f.PeliculaId, out var l)) horasPorPelicula[f.PeliculaId] = l = new();
            l.Add(f.Inicio);
        }

        var programaciones = peliculas.ToDictionary(p => p.Id, p => ProgramacionDe(p, cfg, totalSalas));
        foreach (var p in peliculas)
            if (!horasPorPelicula.ContainsKey(p.Id)) horasPorPelicula[p.Id] = new();

        var creadas = 0;
        for (var dia = 0; dia < cfg.DiasProgramados; dia++)
        {
            var fecha = hoy.AddDays(dia);

            var yaTiene = peliculas.ToDictionary(p => p.Id, p => horasPorPelicula[p.Id].Count(h => h.Date == fecha));

            for (var ronda = 0; ronda < porDia; ronda++)
            {
                foreach (var pelicula in peliculas)
                {
                    if (yaTiene[pelicula.Id] > ronda) continue; // esa funcion del dia ya existe

                    var prog = programaciones[pelicula.Id];
                    var duracion = Duracion(cfg, pelicula.DuracionMin);

                    for (var inicio = fecha + prog.Horarios[ronda]; inicio.TimeOfDay <= cfg.UltimoInicio; inicio = inicio.AddMinutes(cfg.PasoMin))
                    {
                        if (inicio <= ahora) continue;

                        var sala = ElegirSala(salasPorSede, prog.SalaBase, ronda, inicio, inicio + duracion, ocupacion);
                        if (sala is null) continue; // sin sala libre a esa hora: se prueba un poco mas tarde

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
                            Precio = PrecioDe(cfg, formato)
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

    private static TimeSpan Duracion(FuncionesOpciones cfg, int duracionMin) => TimeSpan.FromMinutes(Math.Max(duracionMin, 1) + cfg.LimpiezaMin);

    private static void Reservar(Dictionary<int, List<(DateTime Ini, DateTime Fin)>> ocupacion, int salaId, DateTime ini, DateTime fin)
    {
        if (!ocupacion.TryGetValue(salaId, out var lista)) ocupacion[salaId] = lista = new();
        lista.Add((ini, fin));
    }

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