using Licoreria.Api.Entities.Almacen;
using Licoreria.Api.Entities.Almacen.Inventatio;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Data.AlmacenDATA
{
    public class LicoreriaAlmacenDbContext : DbContext
    {
        public LicoreriaAlmacenDbContext(DbContextOptions<LicoreriaAlmacenDbContext> options) 
            : base(options) { }

        public DbSet<ALM_CategoriasProductos> CategoriasProductos => Set<ALM_CategoriasProductos>();
        public DbSet<ALM_Productos> Productos => Set<ALM_Productos>();
        public DbSet<IEPS> IEPS => Set<IEPS>();
        public DbSet<ALM_MarcaProductos> MarcaProductos => Set<ALM_MarcaProductos>();
        public DbSet<VNT_Gestion_Proveedores> Gestion_Proveedores => Set<VNT_Gestion_Proveedores>();
        public DbSet<ALM_ProductoImagenes> ProductoImagenes => Set<ALM_ProductoImagenes>();
        public DbSet<ALM_InventarioProductos> ALM_InventarioProductos => Set<ALM_InventarioProductos>();
        public DbSet<ALM_MovimientosInventario> ALM_MovimientosInventarios => Set<ALM_MovimientosInventario>();
       

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =========================================
            // PRODUCTO -> IEPS
            // =========================================
            modelBuilder.Entity<ALM_Productos>()
                .HasOne(p => p.IEPS)
                .WithMany()
                .HasForeignKey(p => p.IEPSId);

            // =========================================
            // INVENTARIO -> PRODUCTO
            // =========================================
            modelBuilder.Entity<ALM_InventarioProductos>()
                .HasOne(i => i.Producto)
                .WithMany(p => p.Inventarios)
                .HasForeignKey(i => i.ProductoId);

            // =========================================
            // INVENTARIO -> SUCURSAL
            // =========================================
            modelBuilder.Entity<ALM_InventarioProductos>()
                .HasOne(i => i.Info_Sucursal)
                .WithMany()
                .HasForeignKey(i => i.SucursalId);

            // =========================================
            // IMAGEN -> PRODUCTO
            // =========================================
            modelBuilder.Entity<ALM_ProductoImagenes>()
                .HasOne(pi => pi.Productos)
                .WithMany(p => p.ProductoImagenes)
                .HasForeignKey(pi => pi.ProductoId);

            // =========================================
            // MOVIMIENTO INVENTARIO -> PRODUCTO
            // =========================================
            modelBuilder.Entity<ALM_MovimientosInventario>()
                .HasOne(i => i.Productos)
                .WithMany()
                .HasForeignKey(i => i.ProductoId);

            // =========================================
            // MOVIMIENTO INVENTARIO -> SUCURSAL
            // =========================================
            modelBuilder.Entity<ALM_MovimientosInventario>()
                .HasOne(i => i.Info_Sucursal)
                .WithMany()
                .HasForeignKey(i => i.SucursalId);

            // =========================================
            // MOVIMIENTO INVENTARIO -> USUARIO
            // =========================================
            modelBuilder.Entity<ALM_MovimientosInventario>()
                .HasOne(i => i.GestionUsuario)
                .WithMany()
                .HasForeignKey(i => i.UsuarioID);
        }

    }
}
