namespace Licoreria.Api.Dto.Almacen
{
    public class IEPSConsultaDto
    {
        public int IEPSId { get; set; }
        public string Descripcion { get; set; } = "";
        public string Tipo { get; set; } = "";
        public decimal Valor { get; set; }
    }
}
