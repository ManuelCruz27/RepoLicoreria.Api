using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.VentasMostrador
{
    [Table("VNT_SerieTicket")]
    public class VNT_SerieTicket
    {
        [Key]
        public int SerieTicketId { set; get; }
        public int SucursalId { set; get; }
        public string Serie { get; set; } = string.Empty;
        public int FolioActual { set; get; }
        public bool Activa { set; get; }
        public DateTime FechaCreacion { set; get; }

        
    }
}
