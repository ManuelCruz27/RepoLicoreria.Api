using Licoreria.Api.Data.AlmacenDATA;
using Licoreria.Api.Data.RecursosHumanosDATA;
using Licoreria.Api.Data.VentasDATA;
using Licoreria.Api.Services.Almacen;
using Licoreria.Api.Services.Almacen.Interfaces;
using Licoreria.Api.Services.Clientes;
using Licoreria.Api.Services.Clientes.Interfaces;
using Licoreria.Api.Services.Login;
using Licoreria.Api.Services.Login.Interfaces;
using Licoreria.Api.Services.RecursosHumanos;
using Licoreria.Api.Services.RecursosHumanos.Interfaces;
using Licoreria.Api.Services.VentasMostrador;
using Licoreria.Api.Services.VentasMostrador.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;


var builder = WebApplication.CreateBuilder(args);

var jwt = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwt["Key"]!);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Licorería.Api",
        Version = "v1"
    });
});





// ?? DbContext
builder.Services.AddDbContext<LicoreriaDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddDbContext<LicoreriaAlmacenDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))

);

builder.Services.AddDbContext<LicoreriaVentasDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

//service
builder.Services.AddScoped<IEmpleadoService, EmpleadoService>();
builder.Services.AddScoped<IVentaService, VentaService>();
builder.Services.AddScoped<ICajaService, CajaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<ILoginService, LoginService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IControlIntentosLogin, ControlIntentosLogin>();
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<IInventarioService, InventarioService>();
builder.Services.AddScoped<IProductoAlmacenService, ProductoAlmacenService>();
builder.Services.AddScoped<ICatalogoAlmacenService, CatalogoAlmacenService>();
builder.Services.AddScoped<IMovimientoInventarioService, MovimientoInventarioService>();
builder.Services.AddScoped<IProductoImagenService, ProductoImagenService>();
builder.Services.AddSingleton<IArchivoImagenService, ArchivoImagenService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
// ?? Swagger SOLO en desarrollo
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Licorería.Api v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseHttpsRedirection();
app.UseAuthentication(); // <-- primero
app.UseAuthorization();  // <-- después

app.MapControllers();

// Avisa desde el inicio si falta la carpeta de las fotos. Lo demás sigue funcionando.
try
{
    var fotos = app.Services.GetRequiredService<IArchivoImagenService>().Carpeta;
    Directory.CreateDirectory(fotos);
    app.Logger.LogInformation("Las fotos se guardan en {Carpeta}", fotos);
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "No se podrán guardar ni mostrar las fotos");
}

app.Run();
