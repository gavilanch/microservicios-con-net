using Microsoft.EntityFrameworkCore;
using Notificaciones.Entidades;
using System;
using System.Collections.Generic;
using System.Text;

namespace Notificaciones.Datos
{
    internal class NotificacionesDbContext : DbContext
    {
        public NotificacionesDbContext(DbContextOptions options) : base(options)
        {
        }

        protected NotificacionesDbContext()
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<MensajeEntrada>(entidad =>
            {
                entidad.HasKey(x => x.EventoId);

                entidad.Property(x => x.FechaProcesamiento)
                    .IsRequired();
            });
        }

        public DbSet<MensajeEntrada> InboxMessages { get; set; }

    }
}
