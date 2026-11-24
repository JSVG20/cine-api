using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

// Carga datos de ejemplo (todos ficticios) la primera vez, y en cada arranque completa las funciones
// de los proximos 7 dias que falten, para que siempre haya horarios vigentes.
// Es idempotente: se puede ejecutar todas las veces que se quiera sin duplicar nada.
public static class DbSeeder
{
    private const int DiasDeFunciones = 7;

    private static decimal PrecioDe(string formato) => formato switch
    {
        "3D" => 7.00m,
        "VIP" => 9.50m,
        _ => 5.50m
    };

    private static readonly string[] HorariosTodos = { "14:30", "16:45", "19:00", "21:15" };
    private static readonly string[] HorariosTarde = { "17:00", "19:15", "21:30" };
    private static readonly string[] HorariosFamilia = { "11:00", "13:15", "15:30", "17:45" };

    // SalaBase reparte las peliculas entre las salas para que dos peliculas con el mismo horario no choquen.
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

    public static async Task SeedAsync(CineDbContext db, CancellationToken ct = default)
    {
        if (!await db.Sedes.AnyAsync(ct))
        {
            foreach (var nombre in new[] { "Sede Centro", "Sede Norte" })
            {
                var sede = new Sede { Nombre = nombre };
                for (var n = 1; n <= 5; n++) sede.Salas.Add(new Sala { Nombre = $"Sala {n}" });
                db.Sedes.Add(sede);
            }
        }

        if (!await db.Peliculas.AnyAsync(ct))
            db.Peliculas.AddRange(PeliculasDeEjemplo(Hora.Hoy()));

        await db.SaveChangesAsync(ct);
        await GenerarFuncionesAsync(db, ct);
    }

    private static async Task GenerarFuncionesAsync(CineDbContext db, CancellationToken ct)
    {
        var ahora = Hora.Ahora();
        var hoy = ahora.Date;

        var peliculas = await db.Peliculas
            .Where(p => p.Estado == EstadoPelicula.EnCartelera)
            .ToListAsync(ct);

        var sedes = await db.Sedes.Include(s => s.Salas).OrderBy(s => s.Id).ToListAsync(ct);
        if (sedes.Count == 0) return;

        var existentes = (await db.Funciones
                .Where(f => f.Inicio >= hoy)
                .Select(f => new { f.SalaId, f.Inicio })
                .ToListAsync(ct))
            .Select(f => (f.SalaId, f.Inicio))
            .ToHashSet();

        foreach (var pelicula in peliculas)
        {
            if (!Programaciones.TryGetValue(pelicula.Titulo, out var prog)) continue;

            for (var dia = 0; dia < DiasDeFunciones; dia++)
            {
                for (var i = 0; i < prog.Horarios.Length; i++)
                {
                    var inicio = hoy.AddDays(dia) + TimeSpan.Parse(prog.Horarios[i]);
                    if (inicio <= ahora) continue;

                    var sede = sedes[i % sedes.Count];
                    var salas = sede.Salas.OrderBy(s => s.Nombre).ToList();
                    var sala = salas[(prog.SalaBase + i) % salas.Count];

                    if (!existentes.Add((sala.Id, inicio))) continue;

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
                }
            }
        }

        await db.SaveChangesAsync(ct);
    }

    private static List<Pelicula> PeliculasDeEjemplo(DateTime hoyEc)
    {
        var hoy = DateOnly.FromDateTime(hoyEc);

        return new List<Pelicula>
        {
            // ---------- En cartelera ----------
            new()
            {
                Titulo = "La Ciudad Dormida", Generos = { "Suspenso", "Drama" }, DuracionMin = 118,
                Clasificacion = "+12", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-14),
                Director = "Marina Salvatierra", Reparto = { "Andrés Villacís", "Lucía Paredes", "Tomás Cedeño" },
                Sinopsis = "Una periodista regresa a su ciudad natal y descubre que todos los vecinos llevan años sin dormir. Mientras investiga, la línea entre el insomnio colectivo y un secreto enterrado se vuelve cada vez más delgada.",
                ColorA = "#1e1b4b", ColorB = "#4338ca"
            },
            new()
            {
                Titulo = "Cuarta Dimensión", Generos = { "Ciencia ficción", "Acción" }, DuracionMin = 132,
                Clasificacion = "+12", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-7),
                Director = "Rafael Montalvo", Reparto = { "Camila Ortega", "Diego Intriago", "Valeria Zambrano" },
                Sinopsis = "Cuando un experimento en un laboratorio abre una puerta a otra realidad, un equipo de científicos tiene 48 horas para cerrarla antes de que ambos mundos colapsen.",
                ColorA = "#0f766e", ColorB = "#0891b2"
            },
            new()
            {
                Titulo = "Risas en el Barrio", Generos = { "Comedia" }, DuracionMin = 98,
                Clasificacion = "Todo público", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-21),
                Director = "Patricia Loor", Reparto = { "Jorge Macías", "Rosa Delgado", "Esteban Quinde" },
                Sinopsis = "Los vecinos de una cuadra tranquila compiten por ganar el concurso de la mejor decoración navideña, y la rivalidad amistosa se sale completamente de control.",
                ColorA = "#f59e0b", ColorB = "#ef4444"
            },
            new()
            {
                Titulo = "Corazón de Mangle", Generos = { "Romance", "Drama" }, DuracionMin = 109,
                Clasificacion = "Todo público", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-10),
                Director = "Silvana Cobo", Reparto = { "Mateo Barzola", "Daniela Franco" },
                Sinopsis = "Dos jóvenes de orillas opuestas del estuario se conocen durante la temporada de pesca y deberán decidir si su historia vale más que las tradiciones de sus familias.",
                ColorA = "#be185d", ColorB = "#f97316"
            },
            new()
            {
                Titulo = "Noche en la Hacienda", Generos = { "Terror", "Suspenso" }, DuracionMin = 101,
                Clasificacion = "+15", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-5),
                Director = "Ismael Troya", Reparto = { "Karina Bravo", "Luis Alarcón", "Gabriela Mero" },
                Sinopsis = "Un grupo de amigos pasa el fin de semana en una hacienda abandonada. A medianoche, las puertas comienzan a cerrarse solas y alguien más camina por los pasillos.",
                ColorA = "#111827", ColorB = "#7f1d1d"
            },
            new()
            {
                Titulo = "Las Aventuras de Pipo", Generos = { "Animación", "Comedia" }, DuracionMin = 87,
                Clasificacion = "Todo público", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-12),
                Director = "Estudio Garúa", Reparto = { "Voces de: Nicolás Rendón", "Ana Belén Ruiz" },
                Sinopsis = "Pipo, un pequeño pingüino con miedo al agua, sueña con ser el mejor nadador de la Antártida. Con la ayuda de sus nuevos amigos descubrirá que ser valiente es intentarlo aunque den nervios.",
                ColorA = "#38bdf8", ColorB = "#6366f1"
            },
            new()
            {
                Titulo = "Operación Halcón Gris", Generos = { "Acción", "Suspenso" }, DuracionMin = 124,
                Clasificacion = "+12", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-3),
                Director = "Gustavo Ledesma", Reparto = { "Hernán Zurita", "Paola Játiva", "Marco Jaramillo" },
                Sinopsis = "Un exagente de inteligencia es obligado a volver a la acción para recuperar un archivo robado antes de que caiga en las manos equivocadas, en una persecución que cruza tres países.",
                ColorA = "#374151", ColorB = "#2563eb"
            },
            new()
            {
                Titulo = "Voces del Manglar", Generos = { "Documental" }, DuracionMin = 76,
                Clasificacion = "Todo público", Estado = EstadoPelicula.EnCartelera, FechaEstreno = hoy.AddDays(-20),
                Director = "Colectivo Raíces", Reparto = { "Con testimonios de comunidades locales" },
                Sinopsis = "Un recorrido por los manglares de la costa a través de quienes viven de ellos: pescadores, concheras y científicos que luchan por conservar uno de los ecosistemas más importantes del país.",
                ColorA = "#166534", ColorB = "#65a30d"
            },

            // ---------- Próximamente ----------
            new()
            {
                Titulo = "El Reloj de Arena", Generos = { "Ciencia ficción", "Suspenso" }, DuracionMin = 127,
                Clasificacion = "+12", Estado = EstadoPelicula.Proximamente, FechaEstreno = hoy.AddDays(9),
                Director = "Rafael Montalvo", Reparto = { "Camila Ortega", "Bruno Salcedo" },
                Sinopsis = "Cada vez que la arena cae, el protagonista revive el mismo día con un detalle distinto. Solo tiene una oportunidad para entender por qué.",
                ColorA = "#78350f", ColorB = "#d97706"
            },
            new()
            {
                Titulo = "Boda en Galápagos", Generos = { "Comedia", "Romance" }, DuracionMin = 104,
                Clasificacion = "Todo público", Estado = EstadoPelicula.Proximamente, FechaEstreno = hoy.AddDays(16),
                Director = "Patricia Loor", Reparto = { "Rosa Delgado", "Andrés Villacís", "Jorge Macías" },
                Sinopsis = "Una boda de destino en las islas se complica cuando el novio, la novia y sus 40 invitados quedan varados por una tormenta con el pastel de bodas como única provisión.",
                ColorA = "#0ea5e9", ColorB = "#14b8a6"
            },
            new()
            {
                Titulo = "Pipo y el Tesoro Perdido", Generos = { "Animación" }, DuracionMin = 92,
                Clasificacion = "Todo público", Estado = EstadoPelicula.Proximamente, FechaEstreno = hoy.AddDays(23),
                Director = "Estudio Garúa", Reparto = { "Voces de: Nicolás Rendón", "Ana Belén Ruiz" },
                Sinopsis = "Pipo y sus amigos encuentran un mapa antiguo dentro de una botella y se embarcan en la búsqueda de un tesoro que podría cambiar su isla para siempre.",
                ColorA = "#8b5cf6", ColorB = "#ec4899"
            },
            new()
            {
                Titulo = "Sombras del Volcán", Generos = { "Terror" }, DuracionMin = 96,
                Clasificacion = "+15", Estado = EstadoPelicula.Proximamente, FechaEstreno = hoy.AddDays(30),
                Director = "Ismael Troya", Reparto = { "Karina Bravo", "Mateo Barzola" },
                Sinopsis = "Un equipo de vulcanólogos instala sus sensores en una cumbre olvidada y empieza a registrar señales que no vienen de la montaña.",
                ColorA = "#450a0a", ColorB = "#9a3412"
            }
        };
    }
}