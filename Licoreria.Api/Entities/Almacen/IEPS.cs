using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.Almacen
{
    [Table("IEPS")]
    public class IEPS
    {
        [Key]
        public int IEPSId { get; set; }

        [StringLength(100)]
        public string Descripcion { get; set; } = "";

        [Column(TypeName = "char(1)")]
        public string Tipo { get; set; } = "";

        [Column(TypeName = "decimal(10,4)")]
        public decimal Valor { get; set; }

        public bool Status { get; set; }
    }
}
