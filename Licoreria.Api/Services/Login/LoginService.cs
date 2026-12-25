using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Dto.LoginDto;
using Licoreria.Api.Services.Login.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Licoreria.Api.Services.Login
{
    public class LoginService : ILoginService
    {
        // Hash de relleno: si el usuario no existe se verifica contra él, para que
        // la respuesta tarde lo mismo y no revele qué usuarios existen.
        private static readonly string HashDeRelleno =
            BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString());

        private readonly LicoreriaDbContext _db;
        private readonly IConfiguration _config;
        private readonly IControlIntentosLogin _intentos;
        private readonly ILogger<LoginService> _logger;

        public LoginService(
            LicoreriaDbContext db,
            IConfiguration config,
            IControlIntentosLogin intentos,
            ILogger<LoginService> logger)
        {
            _db = db;
            _config = config;
            _intentos = intentos;
            _logger = logger;
        }

        //Iniciar sesión
        public async Task<LoginResponseDto> IniciarSesionAsync(
            LoginRequestDto dto)
        {
            var usuario = (dto.Usuario ?? "").Trim();

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(dto.Password))
                throw new DatosLoginException("Usuario y contraseña son obligatorios.");

            var user = await _db.GestionUsuario
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Usuario == usuario && u.Status == true);

            // Los usuarios que no existen también se cuentan, para que el bloqueo no los delate.
            var claveIntentos = user != null
                ? "id:" + user.UsuarioId
                : "nombre:" + usuario.ToUpperInvariant();

            if (!_intentos.RegistrarIntento(claveIntentos))
                throw new LoginBloqueadoException(
                    $"Demasiados intentos fallidos. Espera {ControlIntentosLogin.MinutosBloqueo} minutos e inténtalo de nuevo.");

            // Mismo mensaje si falla el usuario o la contraseña.
            var passwordCorrecta = VerificarPassword(dto.Password, user?.PasswordHash, user?.UsuarioId);
            if (user == null || !passwordCorrecta)
                throw new CredencialesInvalidasException("Credenciales inválidas.");

            _intentos.Reiniciar(claveIntentos);

            var sucursalValida = await _db.Info_Sucursal
                .AsNoTracking()
                .AnyAsync(s => s.SucursalId == dto.SucursalID && s.Activo == true);

            if (!sucursalValida)
                throw new DatosLoginException("La sucursal seleccionada no existe o está inactiva.");

            var token = CrearJwt(user.Usuario, user.UsuarioId, user.EmpleadoId, user.PerfilId, dto.SucursalID);

            return new LoginResponseDto
            {
                Token = token,
                EmpleadoId = user.EmpleadoId,
                PerfilId = user.PerfilId,
                UsuarioId = user.UsuarioId,
                Usuario = user.Usuario,
                SucursalId = dto.SucursalID
            };
        }

        //Consultar las sucursales activas
        public async Task<List<SucursalConsultaDto>> ObtenerSucursalesAsync()
        {
            return await _db.Info_Sucursal
                .AsNoTracking()
                .Where(s => s.Activo == true)
                .OrderBy(s => s.SucursalId)
                .Select(s => new SucursalConsultaDto
                {
                    SucursalId = s.SucursalId,
                    Nombre = s.Nombre
                })
                .ToListAsync();
        }

        //Verificar contraseña (BCrypt)
        private bool VerificarPassword(string password, string? hash, int? usuarioId)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(hash))
                    return BCrypt.Net.BCrypt.Verify(password, hash);
            }
            catch (Exception ex) when (ex is BCrypt.Net.SaltParseException
                or ArgumentException or FormatException or IndexOutOfRangeException)
            {
                // El hash guardado no es de BCrypt: se trata como contraseña incorrecta.
            }

            if (usuarioId != null)
                _logger.LogWarning("El usuario {UsuarioId} no tiene una contraseña válida guardada.", usuarioId);

            BCrypt.Net.BCrypt.Verify(password, HashDeRelleno);
            return false;
        }

        // Estos roles son los que usan los [Authorize(Roles = "...")] de los controladores.
        private static string MapPerfilToRole(int perfilId) => perfilId switch
        {
            1 => "RH",
            2 => "ALMACEN",
            3 => "MOSTRADOR",
            4 => "ADMIN",
            _ => "SIN_PERFIL"
        };

        private string CrearJwt(string usuario, int usuarioId, int empleadoId, int perfilId, int sucursalID)
        {
            var jwt = _config.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var role = MapPerfilToRole(perfilId);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, usuario),
                new Claim("UsuarioId", usuarioId.ToString()),
                new Claim("empleadoId", empleadoId.ToString()),
                new Claim("perfilId", perfilId.ToString()),
                new Claim("sucursalId", sucursalID.ToString()),
                new Claim(ClaimTypes.Role, role)
            };

            var expires = DateTime.UtcNow.AddMinutes(int.Parse(jwt["ExpireMinutes"]!));

            var token = new JwtSecurityToken(
                issuer: jwt["Issuer"],
                audience: jwt["Audience"],
                claims: claims,
                expires: expires,
                signingCredentials: creds
                );
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
