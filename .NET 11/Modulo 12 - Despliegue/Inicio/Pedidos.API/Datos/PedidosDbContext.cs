using Microsoft.EntityFrameworkCore;
using Pedidos.API.Entidades;

namespace Pedidos.API.Datos;

public class PedidosDbContext : DbContext
{
    public PedidosDbContext(DbContextOptions options) : base(options)
    {
    }

    protected PedidosDbContext()
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Pedido>(entidad =>
        {
            entidad.HasKey(x => x.Id);

            entidad.Property(x => x.Total)
                .HasPrecision(18, 2);
        });

        modelBuilder.Entity<DetallePedido>(entidad =>
        {
            entidad.HasKey(x => x.Id);

            entidad.Property(x => x.PrecioUnitario)
                .HasPrecision(18, 2);
        });


    }

    public DbSet<Pedido> Pedidos { get; set; }
    public DbSet<DetallePedido> DetallesPedidos { get; set; }
    public DbSet<MensajeBandejaTransaccional> MensajesBandejaTransaccional { get; set; }

}
