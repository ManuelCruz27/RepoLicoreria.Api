namespace Licoreria.Api.Dto.EmpleadoDto
{
    public class ResultadoEmpleadoDto
    {
        public string Message { get; set; } = string.Empty;

        public int EmpleadoId { get; set; }

        public string Usuario { get; set; } = string.Empty;

        // Solo se llena al crear el empleado. No se guarda en texto plano,
        // así que esta respuesta es la única vez que se puede consultar.
        public string? PasswordTemporal { get; set; }
    }
}
