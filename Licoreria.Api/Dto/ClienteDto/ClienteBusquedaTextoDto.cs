using System.Text.Json.Serialization;

namespace Licoreria.Api.Dto.ClienteDto
{
    // La búsqueda por texto siempre ha respondido "clienteID", mientras que
    // las demás consultas responden "clienteId". Se conserva por WinForms.
    public class ClienteBusquedaTextoDto : ClienteConsultaDto
    {
        [JsonPropertyName("clienteID")]
        public override int ClienteId { get; set; }
    }
}
