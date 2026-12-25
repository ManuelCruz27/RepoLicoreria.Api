namespace Licoreria.Api.Dto.ClienteDto
{
    // Conserva el formato que ya recibía WinForms, cuando se devolvía la entidad.
    public class ClienteDetalleDto
    {
        public int ClienteId { get; set; }
        public string Nombre { get; set; } = "";
        public string ApellidoPaterno { get; set; } = "";
        public string? ApellidoMaterno { get; set; }
        public long? Celular { get; set; }
        public string? Email { get; set; }
        public DateTime? FechaNacimiento { get; set; }

        public string? Direccion { get; set; }
        public string? NumeroExterior { get; set; }
        public string? NumeroInterior { get; set; }
        public string? Colonia { get; set; }
        public string? Municipio { get; set; }
        public string? Estado { get; set; }
        public string? CodigoPostal { get; set; }

        // La consulta no lo llena: siempre sale false.
        public bool Activo { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime? FechaActualizacion { get; set; }
        public int SucursalId { get; set; }

        // La consulta no la carga: siempre sale null.
        public object? Info_Sucursal { get; set; }
    }
}
