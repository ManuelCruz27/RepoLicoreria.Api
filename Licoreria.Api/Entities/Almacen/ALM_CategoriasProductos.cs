using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.Almacen
{
    [Table("ALM_CategoriasProductos")]
    public class ALM_CategoriasProductos
    {
        [Key]
        public int CategoriaId { get; set; }
        public string Nombre { get; set; }
        public bool Status { get; set; }


        public virtual ICollection<ALM_Productos> Productos { get; set; } = new List<ALM_Productos>();
    }
}
