using Microsoft.AspNetCore.Components.Web.Virtualization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.Almacen
{
    [Table("ALM_ProductoImagenes")]
    public class ALM_ProductoImagenes
    {
        [Key]
        public int ImagenId { get; set; }
        public int ProductoId { get; set; }
        public string Ruta { get; set; }
        public byte Orden { get; set; }
        public bool EsPrincipal { get; set; }
        public DateTime FechaCreacion { get; set; }

        //navegación correcta: una imagen -> un producto
        public virtual ALM_Productos Productos { get; set; }

    }
}
