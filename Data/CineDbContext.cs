using Microsoft.EntityFrameworkCore;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Data;

public class CineDbContext : DbContext
{
    public CineDbContext(DbContextOptions<CineDbContext> options) : base(options) { }

    public DbSet<User> Usuarios => Set<User>();
    public DbSet<Pelicula> Peliculas => Set<Pelicula>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<Sala> Salas => Set<Sala>();
    public DbSet<Funcion> Funciones => Set<Funcion>();
    public DbSet<AsientoFuncion> AsientosFuncion => Set<AsientoFuncion>();
    public DbSet<Compra> Compras => Set<Compra>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>(e =>
        {
            e.ToTable("usuarios");
            e.Property(u => u.Nombre).HasMaxLength(60).IsRequired();
            e.Property(u => u.Apellido).HasMaxLength(60).IsRequired();
            e.Property(u => u.Email).HasMaxLength(254).IsRequired();
            e.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();
            e.Property(u => u.Celular).HasMaxLength(20).IsRequired();
            e.Property(u => u.Cedula).HasMaxLength(10);
            e.Property(u => u.Ciudad).HasMaxLength(60).IsRequired();
            e.Property(u => u.Role).HasMaxLength(20).IsRequired();
            e.Property(u => u.CodigoVerificacionHash).HasMaxLength(100);
            e.HasIndex(u => u.Email).IsUnique().HasDatabaseName("ux_usuarios_email");
            e.HasIndex(u => u.Cedula).IsUnique().HasDatabaseName("ux_usuarios_cedula");
        });

        mb.Entity<Pelicula>(e =>
        {
            e.ToTable("peliculas", t => t.HasCheckConstraint("ck_peliculas_estado", "\"Estado\" IN ('EnCartelera', 'Proximamente')"));
            e.Property(p => p.Titulo).HasMaxLength(200).IsRequired();
            e.Property(p => p.Sinopsis).HasMaxLength(2000).IsRequired();
            e.Property(p => p.Clasificacion).HasMaxLength(20).IsRequired();
            e.Property(p => p.Estado).HasMaxLength(20).IsRequired();
            e.Property(p => p.Director).HasMaxLength(120).IsRequired();
            e.Property(p => p.ColorA).HasMaxLength(9).IsRequired();
            e.Property(p => p.ColorB).HasMaxLength(9).IsRequired();
            e.Property(p => p.PosterUrl).HasMaxLength(500);
            e.HasIndex(p => new { p.Estado, p.FechaEstreno });
        });

        mb.Entity<Sede>(e =>
        {
            e.ToTable("sedes");
            e.Property(s => s.Nombre).HasMaxLength(100).IsRequired();
            e.HasIndex(s => s.Nombre).IsUnique();
        });

        mb.Entity<Sala>(e =>
        {
            e.ToTable("salas");
            e.Property(s => s.Nombre).HasMaxLength(50).IsRequired();
            e.HasOne(s => s.Sede).WithMany(s => s.Salas).HasForeignKey(s => s.SedeId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.SedeId, s.Nombre }).IsUnique();
        });

        mb.Entity<Funcion>(e =>
        {
            e.ToTable("funciones");
            e.Property(f => f.Formato).HasMaxLength(10).IsRequired();
            e.Property(f => f.Idioma).HasMaxLength(20).IsRequired();
            e.Property(f => f.Inicio).HasColumnType("timestamp without time zone");
            e.Property(f => f.Precio).HasPrecision(8, 2);
            e.HasOne(f => f.Pelicula).WithMany(p => p.Funciones).HasForeignKey(f => f.PeliculaId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(f => f.Sala).WithMany().HasForeignKey(f => f.SalaId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(f => new { f.SalaId, f.Inicio }).IsUnique();
            e.HasIndex(f => new { f.PeliculaId, f.Inicio });
        });

        mb.Entity<AsientoFuncion>(e => 
        {
            e.ToTable("asientos_funcion", t => t.HasCheckConstraint("ck_asientos_estado", "\"Estado\" IN ('Retenido', 'Vendido')"));
            e.Property(a => a.Estado).HasMaxLength(10).IsRequired();
            e.HasOne(a => a.Funcion).WithMany().HasForeignKey(a => a.FuncionId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.FuncionId, a.Fila, a.Columna }).IsUnique().HasDatabaseName("ux_asientos_funcion");
            e.HasIndex(a => a.UsuarioId).HasDatabaseName("ix_asientos_funcion_usuario");
        });

        mb.Entity<Compra>(e =>
        {
            e.ToTable("compras", t => t.HasCheckConstraint("ck_compras_cantidad", "\"Cantidad\" > 0"));
            e.Property(c => c.Codigo).HasMaxLength(20).IsRequired();
            e.Property(c => c.Pelicula).HasMaxLength(200).IsRequired();
            e.Property(c => c.Sede).HasMaxLength(100).IsRequired();
            e.Property(c => c.Sala).HasMaxLength(50).IsRequired();
            e.Property(c => c.Formato).HasMaxLength(10).IsRequired();
            e.Property(c => c.Idioma).HasMaxLength(20).IsRequired();
            e.Property(c => c.Inicio).HasColumnType("timestamp without time zone");
            e.Property(c => c.Asientos).HasMaxLength(200).IsRequired();
            e.Property(c => c.PrecioUnitario).HasPrecision(8, 2);
            e.Property(c => c.Total).HasPrecision(10, 2);
            e.Property(c => c.ReferenciaPago).HasMaxLength(60).IsRequired();
            e.HasOne(c => c.Usuario).WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Funcion>().WithMany().HasForeignKey(c => c.FuncionId).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(c => c.Codigo).IsUnique().HasDatabaseName("ux_compras_codigo");
            e.HasIndex(c => new { c.UsuarioId, c.CreadoEn }).HasDatabaseName("ix_compras_usuario");
            e.Property(c => c.PosterUrl).HasMaxLength(500);
            e.Property(c => c.ColorA).HasMaxLength(9).IsRequired();
            e.Property(c => c.ColorB).HasMaxLength(9).IsRequired();
        });
    }
}