using Licoreria.Api.Entities.Almacen.Inventatio;
using Licoreria.Api.Entities.RecursosHumanos.EmpleadoEntities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Runtime.CompilerServices;


namespace Licoreria.Api.Entities.Almacen
{
    [Table("ALM_Productos")]
    public class ALM_Productos
    {
        [Key]
        public int ProductoId { get; set; }

        public string CodigoBarras { get; set; }
        public string SkucodigoInterno { get; set; }

        public string Nombre { get; set; }
        public int MarcaId { get; set; }
        public string Descripcion { get; set; }

        public int ContenidoMl { get; set; }
        public decimal GraduacionAlcohol { get; set; }
        public string Presentacion { get; set; }

        public int CategoriaId { get; set; }

        public decimal PrecioCompra { get; set; }
        public decimal PrecioVenta { get; set; }
        public decimal Iva { get; set; }
        public int? IEPSId { get; set; }

        // Cómo se obtuvo el precio. Null en productos anteriores a 2026-12-23.
        // Ganancia que se eligió para el precio sugerido. La real se calcula con
        // PrecioVenta, porque el precio final se puede ajustar.
        public decimal? PorcentajeGanancia { get; set; }

        // CON_IMPUESTOS, SIN_IVA (con IEPS incluido) o SIN_IMPUESTOS.
        public string? FormaCosto { get; set; }

        // El costo tal como se escribió. PrecioCompra siempre va sin impuestos.
        public decimal? PrecioCompraCapturado { get; set; }

        public bool Status { get; set; }

        public DateTime FechaCreacion { get; set; }
        public DateTime FechaActualizacion { get; set; }

        //[ForeignKey(nameof(CategoriaId))]
        public virtual ALM_CategoriasProductos Categoria { get; set; }

        [ForeignKey(nameof(IEPSId))]
        public virtual IEPS? IEPS { get; set; }

        // SOLO UNA relación con inventario
        public virtual ICollection<ALM_InventarioProductos> Inventarios { get; set; }
          = new List<ALM_InventarioProductos>();

        public virtual ICollection<ALM_ProductoImagenes> ProductoImagenes { get; set; }
            = new List<ALM_ProductoImagenes>();
        
    }
}

