using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Dto.EmpleadoDto;
using Licoreria.Api.Entities.RecursosHumanos.EmpleadoEntities;
using Licoreria.Api.Entities.RecursosHumanos.UsuarioEntities;
using Licoreria.Api.Services.RecursosHumanos.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Licoreria.Api.Services.RecursosHumanos
{
    public class EmpleadoService : IEmpleadoService
    {
        // Perfil con el que nace un usuario nuevo: MOSTRADOR.
        // Debe coincidir con LoginService.MapPerfilToRole.
        private const int PerfilInicialId = 3;

        // Sin caracteres que se confunden al leerlos (0/O, 1/l/I).
        private const string CaracteresPassword =
            "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
        private const int LongitudPasswordTemporal = 12;

        private readonly LicoreriaDbContext _db;
        public EmpleadoService(LicoreriaDbContext db)
        {
            _db = db;
        }

        private static string QuitaAcentos(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "";

            var normalized =
                text.Normalize(NormalizationForm.FormD);

            var sb = new StringBuilder();

            foreach (var c in normalized)
            {
                var uc =
                    CharUnicodeInfo.GetUnicodeCategory(c);

                if (uc != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }

            return sb
                .ToString()
                .Normalize(NormalizationForm.FormC);
        }
        private static string NormalizaUser(string s)
        {
            s = QuitaAcentos(s ?? "")
                .Trim()
                .ToLowerInvariant();

            s = s.Replace(" ", "");

            return s;
        }
        private static string PrimerNombre(
            string nombreCompleto)
        {
            var parts = (nombreCompleto ?? "")
                .Trim()
                .Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries);

            return parts.Length > 0
                ? parts[0]
                : "";
        }

        //Crear empleado
        public async Task<ResultadoEmpleadoDto> CrearAsync(
            EmpleadoCreateDto dto)
        {

            // 1) Validación rápida (mínimos)
            if (string.IsNullOrWhiteSpace(dto.Nombre))
                throw new ArgumentException("El nombre es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.ApellidoPaterno))
                throw new ArgumentException("El apellido paterno es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.ApellidoMaterno))
                throw new ArgumentException("El apellido materno es obligatorio.");

            // 2) Convertir celular (tu dto trae string)
            long? celular = null;
            if (!string.IsNullOrWhiteSpace(dto.NumeroCelular))
            {
                if (!long.TryParse(dto.NumeroCelular, out var celParsed))
                    throw new ArgumentException("Número de celular inválido (solo números).");

                celular = celParsed;
            }

            // 3) (Opcional) Evitar duplicados por correo
            if (!string.IsNullOrWhiteSpace(dto.CorreoElectronico))
            {
                var existeCorreo = await _db.Empleados
                    .AnyAsync(e => e.Correo == dto.CorreoElectronico);

                if (existeCorreo)
                    throw new ArgumentException("Ya existe un empleado con ese correo.");
            }

            static string? Clean(string? s)
            {
                if (string.IsNullOrWhiteSpace(s)) return null;

                s = s.Trim();
                if (string.Equals(s, "null", StringComparison.OrdinalIgnoreCase)) return null;

                return s;
            }

            // Comienza la transacción
            using var tx =
                await _db.Database.BeginTransactionAsync();
            try
            {
                // 4) Mapear DTO -> Entity
                var empleado = new RH_Gestion_Empleados
                {
                    Nombre = dto.Nombre.Trim(),
                    Apellido_Paterno = dto.ApellidoPaterno.Trim(),
                    Apellido_Materno = Clean(dto.ApellidoMaterno),
                    Sexo = dto.Sexo.Trim(),
                    Correo = Clean(dto.CorreoElectronico),
                    CURP = Clean(dto.CURP),
                    RFC = Clean(dto.RFC),
                    Direccion = Clean(dto.Direccion),
                    NExterior = Clean(dto.NExterior),
                    NInterior = Clean(dto.NInterior),
                    Colonia = Clean(dto.Colonia),
                    Municipio = Clean(dto.Municipio),
                    Estado = Clean(dto.Estado),
                    CodigoPostal = Clean(dto.CodigoPostal),
                    Celular = string.IsNullOrWhiteSpace(dto.NumeroCelular) ? null : long.Parse(dto.NumeroCelular)

                };

                // 5) Guardar en SQL Server
                _db.Empleados.Add(empleado);
                await _db.SaveChangesAsync(); // ya tenemos EmpleadoID

                //generar username base: primerNombre.primerApellido
                var nombre = NormalizaUser(PrimerNombre(dto.Nombre));
                var apParteno = NormalizaUser(dto.ApellidoPaterno);

                var baseUser = $"{nombre}.{apParteno}";
                var userFinal = baseUser;

                //Evitar duplicados: juan.cruz2, juan.cruz3...
                var i = 2;
                while (await _db.GestionUsuario.AnyAsync(u => u.Usuario == userFinal))
                {
                    userFinal = $"{baseUser}{i}";
                    i++;
                }
                //Contraseña temporal aleatoria; en la base solo se guarda el hash
                var passwordTemporal = RandomNumberGenerator.GetString(
                    CaracteresPassword, LongitudPasswordTemporal);
                var hasher = BCrypt.Net.BCrypt.HashPassword(passwordTemporal);

                //Crear usuario ligado al empleadoID
                var usuario = new RH_GestionUsuario
                {
                    EmpleadoId = empleado.EmpleadoID,
                    Usuario = userFinal,
                    Status = true,
                    PerfilId = PerfilInicialId,
                    PasswordHash = hasher,
                    FechaCreacion = DateTime.Now

                };

                _db.GestionUsuario.Add(usuario);
                await _db.SaveChangesAsync();

                await tx.CommitAsync();


                return new ResultadoEmpleadoDto
                {
                    Message =
                    "Empleado Creado correctamente",

                    EmpleadoId = empleado.EmpleadoID,
                    Usuario = userFinal,
                    PasswordTemporal = passwordTemporal
                };


            }
            catch (Exception)
            {
                await tx.RollbackAsync();

                throw;
            }

        }

        //Consultar todos los empleados 
        public async Task<List<EmpleadoConsultaDto>> ObtenerTodosAsync()
        {

            var empleados = await _db.Empleados
            .AsNoTracking()
            .OrderBy(e => e.EmpleadoID)
            .Select(e => new EmpleadoConsultaDto
            {
                EmpleadoID = e.EmpleadoID,
                Nombre = e.Nombre,
                Apellido_Paterno = e.Apellido_Paterno,
                Apellido_Materno = e.Apellido_Materno,
                Sexo = e.Sexo,
                Correo = e.Correo,
                Celular = e.Celular,
                CURP = e.CURP,
                RFC = e.RFC,
                Direccion = e.Direccion,
                NExterior = e.NExterior,
                NInterior = e.NInterior,
                Colonia = e.Colonia,
                Municipio = e.Municipio,
                Estado = e.Estado,
                CodigoPostal = e.CodigoPostal
            })
            .ToListAsync();

            return empleados;


        }

        //Buscar empleado
        public async Task<List<EmpleadoConsultaDto>> BuscarAsync(string q)
        {
            q = (q ?? "").Trim();

            if (string.IsNullOrWhiteSpace(q))
            {
                throw new ArgumentException(
                    "Debes mandar un parámetro q.");
            }


            // 1. SI ES NÚMERO, BUSCAR POR ID

            if (int.TryParse(q, out var id))
            {
                return await _db.Empleados
                    .AsNoTracking()
                    .Where(e => e.EmpleadoID == id)
                    .Select(e => new EmpleadoConsultaDto
                    {
                        EmpleadoID = e.EmpleadoID,
                        Nombre = e.Nombre,
                        Apellido_Paterno = e.Apellido_Paterno,
                        Apellido_Materno = e.Apellido_Materno,
                        Sexo = e.Sexo,
                        Celular = e.Celular,
                        Correo = e.Correo,
                        CURP = e.CURP,
                        RFC = e.RFC,
                        Direccion = e.Direccion,
                        NExterior = e.NExterior,
                        NInterior = e.NInterior,
                        Colonia = e.Colonia,
                        Municipio = e.Municipio,
                        Estado = e.Estado,
                        CodigoPostal = e.CodigoPostal
                    })
                    .ToListAsync();
            }


            // 2. SEPARAR LAS PALABRAS DE BÚSQUEDA

            var tokens = q
                .Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .Where(t => t.Length > 0)
                .ToArray();


            // 3. CREAR CONSULTA

            var query = _db.Empleados
                .AsNoTracking()
                .AsQueryable();


            // 4. BUSCAR EN DIFERENTES CAMPOS

            query = query.Where(e =>

                (e.Nombre ?? "").Contains(q) ||

                (e.Apellido_Paterno ?? "").Contains(q) ||

                (e.Apellido_Materno ?? "").Contains(q) ||

                (e.Correo ?? "").Contains(q) ||

                (e.CURP ?? "").Contains(q) ||

                (e.RFC ?? "").Contains(q) ||

                (
                    (e.Nombre ?? "") + " " +
                    (e.Apellido_Paterno ?? "") + " " +
                    (e.Apellido_Materno ?? "")
                ).Contains(q)
            );


            // 5. BÚSQUEDA POR NOMBRE COMPLETO

            if (tokens.Length > 1)
            {
                foreach (var t in tokens)
                {
                    var token = t;

                    query = query.Where(e =>
                        (
                            (e.Nombre ?? "") + " " +
                            (e.Apellido_Paterno ?? "") + " " +
                            (e.Apellido_Materno ?? "")
                        ).Contains(token)
                    );
                }
            }


            // 6. EJECUTAR CONSULTA

            return await query
                .OrderBy(e => e.EmpleadoID)
                .Select(e => new EmpleadoConsultaDto
                {
                    EmpleadoID = e.EmpleadoID,
                    Nombre = e.Nombre,
                    Apellido_Paterno = e.Apellido_Paterno,
                    Apellido_Materno = e.Apellido_Materno,
                    Sexo = e.Sexo,
                    Celular = e.Celular,
                    Correo = e.Correo,
                    CURP = e.CURP,
                    RFC = e.RFC,
                    Direccion = e.Direccion,
                    NExterior = e.NExterior,
                    NInterior = e.NInterior,
                    Colonia = e.Colonia,
                    Municipio = e.Municipio,
                    Estado = e.Estado,
                    CodigoPostal = e.CodigoPostal
                })
                .ToListAsync();

        }

        //Cargar datos en formulario de editar por id
        public async Task<EmpleadoConsultaDto?> ObtenerPorIdAsync(
        int id)
        {
            var empleado = await _db.Empleados
               .AsNoTracking()
               .Where(e => e.EmpleadoID == id)
               .Select(e => new EmpleadoConsultaDto
               {
                   EmpleadoID = e.EmpleadoID,
                   Nombre = e.Nombre,
                   Apellido_Paterno = e.Apellido_Paterno,
                   Apellido_Materno = e.Apellido_Materno,
                   Sexo = e.Sexo,
                   Correo = e.Correo,
                   Celular = e.Celular,
                   CURP = e.CURP,
                   RFC = e.RFC,
                   Direccion = e.Direccion,
                   NExterior = e.NExterior,
                   NInterior = e.NInterior,
                   Municipio = e.Municipio,
                   Colonia = e.Colonia,
                   Estado = e.Estado,
                   CodigoPostal = e.CodigoPostal

               }).FirstOrDefaultAsync();

            return empleado;

        }

        //Editar empleado
        public async Task<ResultadoEmpleadoDto> EditarAsync(
            int id, EmpleadoUpdateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Nombre))
                throw new("El nombre es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.ApellidoPaterno))
                throw new("El apellido paterno es obligatorio.");

            if (string.IsNullOrWhiteSpace(dto.ApellidoMaterno))
                throw new("El apellido materno es obligatorio.");

            //Buscar el empleado en la base de datos
            var empleado = await _db.Empleados
                .FirstOrDefaultAsync(e => e.EmpleadoID == id);

            if (empleado == null)
                throw new("Empleado no encontrado.");

            //convertir celular a int (DTO trae string)
            long? celular = null;
            if (!string.IsNullOrWhiteSpace(dto.NumeroCelular))
            {
                if (!long.TryParse(dto.NumeroCelular, out var celParsed))
                    throw new("Número de celular inválido (solo números).");
                celular = celParsed;
            }

            //Evitar duplicado de correo
            if (!string.IsNullOrWhiteSpace(dto.CorreoElectronico))
            {
                var existeCorreo = await _db.Empleados.AnyAsync(e =>
                e.Correo == dto.CorreoElectronico && e.EmpleadoID != id);

                if (existeCorreo)
                    throw new("Ya existe un empleado con ese correo.");
            }


            // 5) Mapear DTO -> Entity
            empleado.Nombre = dto.Nombre;
            empleado.Apellido_Paterno = dto.ApellidoPaterno;
            empleado.Apellido_Materno = dto.ApellidoMaterno;
            empleado.Sexo = dto.Sexo;
            empleado.Correo = dto.CorreoElectronico;
            empleado.Celular = celular;

            empleado.CURP = dto.CURP;
            empleado.RFC = dto.RFC;
            empleado.Direccion = dto.Direccion;
            empleado.NExterior = dto.NExterior;
            empleado.NInterior = dto.NInterior;
            empleado.Colonia = dto.Colonia;
            empleado.Municipio = dto.Municipio;
            empleado.Estado = dto.Estado;
            empleado.CodigoPostal = dto.CodigoPostal;

            //Guardar
            await _db.SaveChangesAsync();

            return new ResultadoEmpleadoDto
            {
                Message = "Empleado actualizado correctamente",
                EmpleadoId = empleado.EmpleadoID
            };
        }
    





    }
}