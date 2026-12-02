using Catalogo.API.Entidades;
using Microsoft.EntityFrameworkCore;

namespace Catalogo.API.Datos;

public class CatalogoDbContext : DbContext
{
    public CatalogoDbContext(DbContextOptions options) : base(options)
    {
    }

    protected CatalogoDbContext()
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Producto>(entidad =>
        {
            entidad.HasKey(x => x.Id);

            entidad.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entidad.Property(x => x.Descripcion)
                .HasMaxLength(1000)
                .IsRequired();

            entidad.Property(x => x.Precio)
                .HasPrecision(18, 2);
        });

    }

    public DbSet<Producto> Productos { get; set; }
}
