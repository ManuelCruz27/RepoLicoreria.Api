using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Dto.UsuarioDto;
using Licoreria.Api.Services.RecursosHumanos.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace Licoreria.Api.Services.RecursosHumanos
{
    public class UsuarioService : IUsuarioService
    {
        private readonly LicoreriaDbContext _db;

        public UsuarioService(LicoreriaDbContext db) 
        {
            _db = db;
        }
        //Consultar todos los usuarios 
        public async Task<List<UsuarioConsultaDto>> ObtenerTodosAsync()
        {
            var Usuarios = await _db.GestionUsuario
                    .AsNoTracking()
                    .OrderBy(e => e.UsuarioId)
                    .Select(e => new UsuarioConsultaDto
                    {
                       UsuarioId = e.UsuarioId,
                       Usuario = e.Usuario,
                       EmpleadoId = e.EmpleadoId,
                       Status = e.Status,
                       PerfilId = e.PerfilId,
                       FechaCreacion = e.FechaCreacion
                    })
                    .ToListAsync();
            return Usuarios;
        }

        public async Task<List<UsuarioConsultaDto>> BuscarAsync(
            [FromQuery] string q)
        {
            q = (q ?? "").Trim();

            if (string.IsNullOrWhiteSpace(q))
                throw new ("Debes mandar parámetro q." );

            var esNumero = int.TryParse(q, out var empleadoId);

            var query = _db.GestionUsuario.AsNoTracking().AsQueryable();

            if (esNumero)
                query = query.Where(u => u.EmpleadoId == empleadoId);
            else
                query = query.Where(u => u.Usuario.Contains(q));

            var data = await query
                .Select(u => new UsuarioConsultaDto 
                {
                   UsuarioId = u.UsuarioId,
                   Usuario = u.Usuario,
                   EmpleadoId = u.EmpleadoId,
                   Status = u.Status,
                   PerfilId = u.PerfilId,
                   FechaCreacion = u.FechaCreacion
                })
                .ToListAsync();

            return data;
        }

        public async Task<List<UsuarioPerfilesDto>> ObtenerPerfilesAsync()
        {
            var datos = await _db.GestionSeguridadPerfile
                    .AsNoTracking()
                    .OrderBy(e => e.PerfilId)
                    .Select(e => new UsuarioPerfilesDto
                    {
                        PerfilID = e.PerfilId,
                        Descripcion = e.Descripcion

                    }).ToListAsync();

            return datos;
        }

        public async Task<UsuarioConsultaDto> ObtenerPorIdAsync(
            int id)
        {
            var usuario = await _db.GestionUsuario
                .AsNoTracking()
                .Where(u => u.EmpleadoId == id)
                .Select(u => new UsuarioConsultaDto
                {
                    UsuarioId = u.UsuarioId,
                    Usuario = u.Usuario,
                    EmpleadoId = u.EmpleadoId,
                    Status = u.Status,
                    PerfilId = u.PerfilId,
                    FechaCreacion = u.FechaCreacion

                }).FirstOrDefaultAsync();
            return usuario;
        }


        public async Task<ResultadoUsuarioDto> EditarAsync(
            int id, 
            UsuarioIUpdateDto dto)
        {

            //Buscar el empleado en la base de datos
            var empleado = 
                await _db.GestionUsuario
                .FirstOrDefaultAsync(e => e.EmpleadoId == id);
            
            if (empleado == null)
                throw new ("ususario no encontrado." );

            empleado.PerfilId = dto.PerfilId;

            await _db.SaveChangesAsync();

            return new ResultadoUsuarioDto
            {
               Message = "Empleado actualizado correctamente",
               Usuario = dto.Usuario
            };


        }

    }
}
