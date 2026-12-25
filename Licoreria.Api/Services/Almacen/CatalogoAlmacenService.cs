using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Dto.Almacen;
using Licoreria.Api.Services.Almacen.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Licoreria.Api.Services.Almacen
{
    public class CatalogoAlmacenService : ICatalogoAlmacenService
    {
        private readonly LicoreriaAlmacenDbContext _db;
        private readonly LicoreriaDbContext _dbRH;

        public CatalogoAlmacenService(
            LicoreriaAlmacenDbContext db,
            LicoreriaDbContext dbRH)
        {
            _db = db;
            _dbRH = dbRH;
        }

        //Consultar categorías
        public async Task<List<CategoriaProductoDto>> ObtenerCategoriasAsync()
        {
            return await _db.CategoriasProductos
                .AsNoTracking()
                .OrderBy(c => c.CategoriaId)
                .Select(c => new CategoriaProductoDto
                {
                    CategoriaId = c.CategoriaId,
                    Nombre = c.Nombre
                })
                .ToListAsync();
        }

        //Consultar marcas
        public async Task<List<MarcaProductoDto>> ObtenerMarcasAsync()
        {
            return await _db.MarcaProductos
                .AsNoTracking()
                .OrderBy(m => m.MarcaId)
                .Select(m => new MarcaProductoDto
                {
                    MarcaId = m.MarcaId,
                    Marca = m.Marca
                })
                .ToListAsync();
        }

        //Consultar los IEPS activos
        public async Task<List<IEPSConsultaDto>> ObtenerIEPSAsync()
        {
            return await _db.IEPS
                .AsNoTracking()
                .Where(i => i.Status)
                .OrderBy(i => i.IEPSId)
                .Select(i => new IEPSConsultaDto
                {
                    IEPSId = i.IEPSId,
                    Descripcion = i.Descripcion,
                    Tipo = i.Tipo,
                    Valor = i.Valor
                })
                .ToListAsync();
        }

        //Consultar el IVA de una sucursal
        public async Task<IVASucursalDto?> ObtenerIVAPorSucursalAsync(int sucursalId)
        {
            return await _dbRH.Info_Sucursal
                .AsNoTracking()
                .Where(s => s.SucursalId == sucursalId)
                .Select(s => new IVASucursalDto
                {
                    IVAId = s.IVA.IVAId,
                    Porcentaje = s.IVA.Porcentaje
                })
                .FirstOrDefaultAsync();
        }
    }
}
