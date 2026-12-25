using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Dto.ClienteDto;
using Licoreria.Api.Entities.Clientes;
using Licoreria.Api.Services.Clientes.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Services.Clientes
{
    public class ClienteService : IClienteService
    {
        private readonly LicoreriaDbContext _db;

        public ClienteService(LicoreriaDbContext db)
        {
            _db = db;
        }

        //Crear cliente
        public async Task<ResultadoClienteDto> CrearAsync(
            CrearClientesDto dto)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            try
            {
                var cliente = new RH_Gestion_Clientes
                {
                    Nombre = dto.Nombre,
                    ApellidoPaterno = dto.ApellidoPaterno,
                    ApellidoMaterno = dto.ApellidoMaterno,
                    Celular = dto.Celular,
                    Email = dto.Email,
                    FechaNacimiento = dto.FechaNacimiento,
                    Direccion = dto.Direccion,
                    NumeroExterior = dto.NumeroExterior,
                    NumeroInterior = dto.NumeroInterior,
                    Colonia = dto.Colonia,
                    Municipio = dto.Municipio,
                    CodigoPostal = dto.CodigoPostal,
                    Activo = true,
                    FechaCreacion = DateTime.UtcNow,
                    FechaActualizacion = DateTime.UtcNow,
                    SucursalId = dto.SucursalId
                };

                _db.RH_Gestion_Clientes.Add(cliente);
                await _db.SaveChangesAsync();

                await tx.CommitAsync();

                return new ResultadoClienteDto
                {
                    Message = "Cliente creado correctamente",
                    ClienteId = cliente.ClienteId
                };
            }
            catch (Exception)
            {
                await tx.RollbackAsync();

                throw;
            }
        }

        //Consultar los clientes activos
        public async Task<List<ClienteConsultaDto>> ObtenerTodosAsync()
        {
            return await _db.RH_Gestion_Clientes
                .AsNoTracking()
                .Where(c => c.Activo)
                .OrderBy(c => c.ClienteId)
                .Select(c => new ClienteConsultaDto
                {
                    ClienteId = c.ClienteId,
                    Nombre = c.Nombre ?? "",
                    ApellidoPaterno = c.ApellidoPaterno ?? "",
                    ApellidoMaterno = c.ApellidoMaterno ?? "",
                    Celular = c.Celular,
                    Email = c.Email ?? "",
                    FechaNacimiento = c.FechaNacimiento,
                    Direccion = c.Direccion ?? "",
                    NumeroExterior = c.NumeroExterior ?? "",
                    NumeroInterior = c.NumeroInterior ?? "",
                    Colonia = c.Colonia ?? "",
                    Municipio = c.Municipio ?? "",
                    Estado = c.Estado ?? "",
                    CodigoPostal = c.CodigoPostal ?? "",
                    FechaCreacion = c.FechaCreacion,
                    FechaActualizacion = c.FechaActualizacion,
                    SucursalId = c.SucursalId
                })
                .ToListAsync();
        }

        //Buscar cliente por número o por texto
        public async Task<IReadOnlyList<ClienteConsultaDto>> BuscarAsync(string q)
        {
            q = (q ?? "").Trim();

            if (string.IsNullOrWhiteSpace(q))
                throw new ArgumentException("Debes mandar un parámetro q");

            // 1. Si es número, buscar por ID
            if (int.TryParse(q, out var id))
            {
                return await _db.RH_Gestion_Clientes
                    .AsNoTracking()
                    .Where(c => c.ClienteId == id && c.Activo)
                    .Select(c => new ClienteConsultaDto
                    {
                        ClienteId = c.ClienteId,
                        Nombre = c.Nombre ?? "",
                        ApellidoPaterno = c.ApellidoPaterno ?? "",
                        ApellidoMaterno = c.ApellidoMaterno ?? "",
                        Celular = c.Celular,
                        Email = c.Email ?? "",
                        FechaNacimiento = c.FechaNacimiento,
                        Direccion = c.Direccion ?? "",
                        NumeroExterior = c.NumeroExterior ?? "",
                        NumeroInterior = c.NumeroInterior ?? "",
                        Colonia = c.Colonia ?? "",
                        Municipio = c.Municipio ?? "",
                        Estado = c.Estado ?? "",
                        CodigoPostal = c.CodigoPostal ?? "",
                        FechaCreacion = c.FechaCreacion,
                        FechaActualizacion = c.FechaActualizacion,
                        SucursalId = c.SucursalId
                    })
                    .ToListAsync();
            }

            // 2. Buscar el texto en nombre, apellidos y correo
            var tokens = q.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            var query = _db.RH_Gestion_Clientes
                .AsNoTracking()
                .Where(c =>
                    (c.Nombre ?? "").Contains(q) ||
                    (c.ApellidoPaterno ?? "").Contains(q) ||
                    (c.ApellidoMaterno ?? "").Contains(q) ||
                    (c.Email ?? "").Contains(q) ||
                    ((c.Nombre ?? "") + " " + (c.ApellidoPaterno ?? "") + " " + (c.ApellidoMaterno ?? "")).Contains(q)
                );

            // 3. Con varias palabras, todas deben estar en el nombre completo
            if (tokens.Length > 1)
            {
                foreach (var token in tokens)
                {
                    query = query.Where(c =>
                        ((c.Nombre ?? "") + " " + (c.ApellidoPaterno ?? "") + " " + (c.ApellidoMaterno ?? "")).Contains(token)
                    );
                }
            }

            return await query
                .OrderBy(c => c.ClienteId)
                .Select(c => new ClienteBusquedaTextoDto
                {
                    ClienteId = c.ClienteId,
                    Nombre = c.Nombre ?? "",
                    ApellidoPaterno = c.ApellidoPaterno ?? "",
                    ApellidoMaterno = c.ApellidoMaterno ?? "",
                    Celular = c.Celular,
                    Email = c.Email ?? "",
                    FechaNacimiento = c.FechaNacimiento,
                    Direccion = c.Direccion ?? "",
                    NumeroExterior = c.NumeroExterior ?? "",
                    NumeroInterior = c.NumeroInterior ?? "",
                    Colonia = c.Colonia ?? "",
                    Municipio = c.Municipio ?? "",
                    Estado = c.Estado ?? "",
                    CodigoPostal = c.CodigoPostal ?? "",
                    FechaCreacion = c.FechaCreacion,
                    FechaActualizacion = c.FechaActualizacion,
                    SucursalId = c.SucursalId
                })
                .ToListAsync();
        }

        //Cargar datos en formulario de editar por id
        public async Task<ClienteDetalleDto?> ObtenerPorIdAsync(int id)
        {
            return await _db.RH_Gestion_Clientes
                .AsNoTracking()
                .Where(c => c.ClienteId == id)
                .Select(c => new ClienteDetalleDto
                {
                    ClienteId = c.ClienteId,
                    Nombre = c.Nombre,
                    ApellidoPaterno = c.ApellidoPaterno,
                    ApellidoMaterno = c.ApellidoMaterno,
                    Celular = c.Celular,
                    Email = c.Email,
                    FechaNacimiento = c.FechaNacimiento,
                    Direccion = c.Direccion,
                    NumeroExterior = c.NumeroExterior,
                    NumeroInterior = c.NumeroInterior,
                    Colonia = c.Colonia,
                    Municipio = c.Municipio,
                    Estado = c.Estado,
                    CodigoPostal = c.CodigoPostal,
                    FechaCreacion = c.FechaCreacion,
                    FechaActualizacion = c.FechaActualizacion,
                    SucursalId = c.SucursalId
                })
                .FirstOrDefaultAsync();
        }

        //Editar cliente
        public async Task<ResultadoClienteDto> EditarAsync(
            int id, UpdateClientesDto dto)
        {
            var cliente = await _db.RH_Gestion_Clientes
                .FirstOrDefaultAsync(c => c.ClienteId == id);

            if (cliente == null)
                throw new KeyNotFoundException("Cliente no encontrado.");

            if (string.IsNullOrWhiteSpace(dto.Email))
                throw new ArgumentException("El correo es obligatorio.");

            var existeCorreo = await _db.RH_Gestion_Clientes.AnyAsync(c =>
                c.Email == dto.Email && c.ClienteId != id && c.Activo);

            if (existeCorreo)
                throw new ClienteDuplicadoException("Ya existe un cliente con ese correo.");

            cliente.Nombre = dto.Nombre;
            cliente.ApellidoPaterno = dto.ApellidoPaterno;
            cliente.ApellidoMaterno = dto.ApellidoMaterno;
            cliente.Email = dto.Email;
            cliente.Celular = dto.Celular;
            cliente.FechaNacimiento = dto.FechaNacimiento;

            cliente.Direccion = dto.Direccion;
            cliente.NumeroExterior = dto.NumeroExterior;
            cliente.NumeroInterior = dto.NumeroInterior;
            cliente.Colonia = dto.Colonia;
            cliente.Municipio = dto.Municipio;
            cliente.Estado = dto.Estado;
            cliente.CodigoPostal = dto.CodigoPostal;
            cliente.FechaActualizacion = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return new ResultadoClienteDto
            {
                Message = "Cliente actualizado correctamente",
                ClienteId = cliente.ClienteId
            };
        }
    }
}
