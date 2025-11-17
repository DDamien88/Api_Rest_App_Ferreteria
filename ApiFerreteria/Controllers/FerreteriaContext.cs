using Microsoft.EntityFrameworkCore;
using FerreteriaAPI.Models;

namespace FerreteriaAPI.Data
{
    public class FerreteriaContext : DbContext
    {
        public FerreteriaContext(DbContextOptions<FerreteriaContext> options) : base(options) { }

        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Producto> Productos { get; set; }
        public DbSet<MovimientoInventario> MovimientosInventario { get; set; }
        public DbSet<ReporteVentas> ReporteVentas { get; set; }
        public DbSet<Venta> Ventas { get; set; }
        public DbSet<DetalleVenta> DetallesVenta { get; set; }
        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Notificacion> Notificaciones { get; set; }
        public DbSet<UsuarioFCMToken> UsuariosFCM { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // --------- MODELO PRODUCTO -------------
            modelBuilder.Entity<Producto>()
                .Property(p => p.Precio)
                .HasColumnType("decimal(10, 2)");

            // --------- RELACIONES VENTAS -------------
            modelBuilder.Entity<Venta>()
                .HasOne(v => v.Cliente)
                .WithMany(c => c.Ventas)
                .HasForeignKey(v => v.id_cliente);

            modelBuilder.Entity<DetalleVenta>()
                .HasOne(d => d.Venta)
                .WithMany(v => v.Detalles)
                .HasForeignKey(d => d.id_venta);

            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<ReporteVentas>().HasNoKey();
        }
    }
}
