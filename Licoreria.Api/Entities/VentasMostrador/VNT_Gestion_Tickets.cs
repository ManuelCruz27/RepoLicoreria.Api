using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.VentasMostrador
{
    [Table("VNT_Gestion_Tickets")]
    public class VNT_Gestion_Tickets
    {
        [Key]
        public int TicketId { get; set; }
        public int VentaId { get; set; }
        public int SucursalId { get; set; }
        public int SerieTicketId { get; set; }
        public int Folio { get; set; }
        public string FolioTicket { get; set; } = string.Empty;
        public int UsuarioId { get; set; }
        public DateTime FechaCreacion { get; set; }
        public int Impresiones { get; set; }
        public bool Estatus { get; set; }

        [ForeignKey(nameof(VentaId))]
        public virtual VNT_Gestion_Ventas Venta {  get; set; }

        // FK -> VNT_SerieTicket
        [ForeignKey(nameof(SerieTicketId))]
        public virtual VNT_SerieTicket SerieTicket { get; set; } = null!;

    }
}
