namespace Licoreria.Api.Dto.EmpleadoDto
{
    public class EmpleadoConsultaDto
    {
        public int EmpleadoID { get; set; }
        public string? Nombre { get; set; }
        public string? Apellido_Paterno { get; set; }
        public string? Apellido_Materno { get; set; }
        public string? Sexo { get; set; }
        public string? Correo { get; set; }
        public long? Celular { get; set; }
        public string? CURP { get; set; }
        public string? RFC { get; set; }
        public string? Direccion { get; set; }
        public string? NExterior { get; set; }
        public string? NInterior { get; set; }
        public string? Colonia { get; set; }
        public string? Municipio { get; set; }
        public string? Estado { get; set; }
        public string? CodigoPostal { get; set; }
    }
}
