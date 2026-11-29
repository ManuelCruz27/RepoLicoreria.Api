using Licoreria.Api.Entities.RecursosHumanos.EmpleadoEntities;
using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using Microsoft.EntityFrameworkCore;
using Licoreria.Api.Entities.Sucursales;
using Licoreria.Api.Entities.Clientes;

namespace Licoreria.Api.Data.RecursosHumanosDATA
{
    public class LicoreriaDbContext : DbContext
    {
        public LicoreriaDbContext(DbContextOptions<LicoreriaDbContext> options)
            : base(options) { }

        public DbSet<RH_Gestion_Empleados> Empleados => Set<RH_Gestion_Empleados>();
        public DbSet<RH_GestionUsuario> GestionUsuario => Set<RH_GestionUsuario>();
        public DbSet<RH_GestionSeguridadPerfile> GestionSeguridadPerfile => Set<RH_GestionSeguridadPerfile>();
        public DbSet<Info_Sucursal> Info_Sucursal => Set<Info_Sucursal>();
        public DbSet<RH_Gestion_Clientes> RH_Gestion_Clientes => Set<RH_Gestion_Clientes>();
        public DbSet<IVA> IVA => Set<IVA>();
        public DbSet<CodigoSucursal> codigoSucursals => Set<CodigoSucursal>();


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Info_Sucursal>(entity =>
            {
                entity.ToTable("Info_Sucursal");
                entity.HasKey(e => e.SucursalId);

                entity.HasOne(e => e.GestionUsuario)
                      .WithMany()
                      .HasForeignKey(e => e.Encargado)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RH_Gestion_Clientes>(entity =>
            {
                entity.ToTable("RH_Gestion_Clientes");
                entity.HasKey(e => e.ClienteId);

                entity.HasOne(e => e.Info_Sucursal)
                      .WithMany()
                      .HasForeignKey(e => e.SucursalId)
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}
