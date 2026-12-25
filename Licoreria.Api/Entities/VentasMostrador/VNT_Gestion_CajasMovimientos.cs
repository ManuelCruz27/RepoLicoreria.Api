using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.VentasMostrador
{
    // Un turno de caja: se inserta al abrir y se completa al hacer el corte.
    [Table("VNT_Gestion_CajasMovimientos")]
    public class VNT_Gestion_CajasMovimientos
    {
        [Key]
        public int CajaMovimientoId { get; set; }
        public int CajaId { get; set; }
        public int UsuarioId { get; set; }
        public DateTime FechaApertura { get; set; }
        public DateTime? FechaCierre { get; set; }
        public decimal FondoInicial { get; set; }
        public decimal? MontoCierre { get; set; }
        public decimal? Diferencia { get; set; }
        public string? DireccionIP { get; set; }
        public string? NombreEquipo { get; set; }
        public int Estatus { get; set; }
        public string? Observaciones { get; set; }
        public decimal? MontoEsperado { get; set; }
        public decimal? MontoContado { get; set; }
        public bool RequiereRevision { get; set; }
        public int? RevisadoPorUsuarioId { get; set; }
        public DateTime? FechaRevision { get; set; }
        public string? MotivoDiferencia { get; set; }

        [ForeignKey(nameof(CajaId))]
        public virtual VNT_Gestion_CajasMostrador VNT_Gestion_CajasMostrador { get; set; } = null!;

        [ForeignKey(nameof(UsuarioId))]
        public virtual RH_GestionUsuario GestionUsuario { get; set; } = null!;
    }
}
