using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities
{
    [Table("RH_Gestion_SeguridadPerfiles")]
    public class RH_GestionSeguridadPerfile
    {
        [Key]
        public int PerfilId { get; set; }
        public string? Descripcion { get; set; } = null!;

        public virtual ICollection<RH_GestionUsuario> GestionUsuarios { get; set; } = new List<RH_GestionUsuario>();
    }
}
