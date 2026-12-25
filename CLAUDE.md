# CLAUDE.md

Responde siempre en español.

Este archivo proporciona orientación a Claude Code (claude.ai/code) cuando trabaja con el código de este repositorio.

API web en ASP.NET Core (.NET 8, EF Core 9, SQL Server) para una licorería con varias sucursales (`Sucursal`): recursos humanos, almacén/inventario y ventas de mostrador. El cliente es una aplicación WinForms independiente (audiencia del JWT: `Licoreria.WinForms`). Los nombres del dominio, los comentarios y los mensajes al usuario están en español; mantenlo así.

## Reglas de trabajo

**Arquitectura en capas (N-Layer) con patrón Service Layer.** Todo código nuevo debe seguirla: controlador → `I*Service` → servicio → DbContext.

- **Controlador** (`Controllers/`): recibe la petición, llama al servicio y convierte el resultado o la excepción en una respuesta HTTP. No contiene lógica de negocio ni consultas, y no recibe un DbContext.
- **Interfaz** (`Services/<Módulo>/Interfaces/I*Service.cs`): define las operaciones y es lo único que conoce el controlador.
- **Servicio** (`Services/<Módulo>/*Service.cs`): contiene validaciones, reglas de negocio, transacciones y acceso a datos con el DbContext. No usa tipos de MVC (`IActionResult`, `[FromQuery]`). Recibe y devuelve DTO, no entidades.
- **Datos** (`Data/`, `Entities/`): los DbContext y las entidades.

Cada servicio nuevo se registra en `Program.cs` con `AddScoped<I*Service, *Service>()`. Usa como modelo `EmpleadosController` + `IEmpleadoService` + `EmpleadoService`. Al pasar un controlador a servicios, conserva las rutas y el formato de las respuestas.

Para señalar fallos, el servicio lanza `ArgumentException` (400), `KeyNotFoundException` (404) o `InvalidOperationException` (409), nunca `Exception` genérica, porque termina en 500.

**Registro de cambios.** `CAMBIOS.md` contiene lo hecho y lo pendiente. Consúltalo antes de empezar y actualízalo en el mismo trabajo cada vez que cambies el código. Lo que está en Pendiente son propuestas: no las implementes sin que Manuel lo pida.

## Comandos

Ejecutar desde la raíz del repositorio:

```
dotnet build Licoreria.Api.sln
dotnet run --project Licoreria.Api --launch-profile https   # https://localhost:7299/swagger, http://localhost:5234
```

No hay proyecto de pruebas ni configuración de lint. Actualmente la compilación emite muchas advertencias de referencias nulas (CS86xx); solo los errores indican que la compilación está rota.

## Configuración

`appsettings.json` y `appsettings.Development.json` están en `.gitignore`, así que en un clon nuevo hay que crearlos en `Licoreria.Api/`. Claves necesarias: `ConnectionStrings:DefaultConnection` y `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpireMinutes`.

La `DefaultConnection` local puede apuntar a un servidor remoto compartido y no a una base de datos local. Revísala antes de ejecutar la API y probar endpoints que escriban datos.

## Arquitectura

**Primero la base de datos, sin migraciones.** El esquema se administra en SQL Server y las entidades se escriben a mano para que coincidan con él, con nombres de tabla que llevan el prefijo del módulo: `RH_` (recursos humanos), `ALM_` (almacén), `VNT_` (ventas). Un cambio de esquema implica actualizar manualmente la entidad, su DbContext y los DTO. Si generas código con el scaffold de EF para consultar el esquema, no lo dejes en el proyecto: pasa lo necesario a `Entities/` y `Data/`.

**Tres DbContext sobre una misma base de datos**, todos con `DefaultConnection`:

| Contexto | Módulo | Namespace |
|---|---|---|
| `LicoreriaDbContext` | empleados, usuarios, perfiles, clientes, sucursales, IVA | `Data.RecursosHumanosDATA` |
| `LicoreriaAlmacenDbContext` | productos, IEPS, imágenes, existencias, movimientos de inventario | `Data.AlmacenDATA` |
| `LicoreriaVentasDbContext` | ventas, pagos, tickets, cajas | `Data.VentasDATA` (la carpeta es `VentasMostradorDATA`) |

Las entidades de un contexto tienen propiedades de navegación hacia entidades de otros módulos. Cada contexto tiene su propia conexión, por lo que **una transacción en uno no cubre lo que se escribe a través de otro**. La excepción es la venta, que comparte su conexión con almacén mediante `InventarioService.UsarTransaccionAsync`.

**Migración a servicios en curso.** Empleados, Usuarios, Clientes, Login y Almacén ya siguen las capas descritas en Reglas de trabajo. El servicio de clientes está en `Services/Clientes`, aunque su controlador sigue en `RecursosHumanosControllers`; el de `AuthController` es `LoginService`, en `Services/Login`. Ventas también usa servicios, pero `VentasControllers` todavía recibe dos DbContext que no usa y responde 500 ante cualquier excepción. `AlmacenControllers` usa cuatro servicios de `Services/Almacen`: `ProductoAlmacenService`, `CatalogoAlmacenService`, `MovimientoInventarioService` y `ProductoImagenService`. `EditarAsync` de empleados y usuarios, y `UsuarioService.BuscarAsync`, aún lanzan `Exception` genérica.

**Flujo de venta** (`VentaService.RegistrarVentaAsync`): valida que los totales de las líneas y los pagos coincidan exactamente con el total → dentro de una transacción de `LicoreriaVentasDbContext` inserta la venta, los detalles y los pagos → toma el siguiente folio de la `VNT_SerieTicket` activa de la sucursal con un `ExecuteUpdateAsync` atómico → inserta el ticket → llama a `IInventarioService` por cada producto, que descuenta existencias y registra un movimiento `SALIDA`. El paso de inventario usa `LicoreriaAlmacenDbContext` dentro de la misma transacción, así que revertir la venta también regresa las existencias. Antes de cobrar, WinForms llama a `ValidarVentaAsync`, que revisa la caja y las existencias sin guardar nada. El cliente predeterminado es una constante (ID 1). La caja es la que el usuario tiene abierta: `ICajaService.BloquearCajaAbiertaAsync` se llama dentro de la transacción de la venta y, si no hay, lanza `CajaNoAbiertaException` (409).

**Turnos de caja** (`CajaService`): cada apertura inserta un renglón en `VNT_Gestion_CajasMovimientos` y el corte lo completa. `FechaCierre` null significa abierto. El corte es ciego: el monto esperado y la diferencia solo deben salir en endpoints de ADMIN.

**Autenticación.** `POST api/Auth/login` verifica el hash BCrypt y que la sucursal esté activa, y emite un JWT. Tras 5 fallos seguidos bloquea al usuario 5 minutos (429). `PerfilId` se convierte en un rol en `LoginService.MapPerfilToRole` (1 RH, 2 ALMACEN, 3 MOSTRADOR, 4 ADMIN) y los controladores restringen el acceso con `[Authorize(Roles = "...")]`. Un perfil nuevo requiere cambios en ambos lugares. Al crear un empleado se crea su usuario con el perfil `EmpleadoService.PerfilInicialId` (3, MOSTRADOR) y una contraseña aleatoria, que solo se devuelve en esa respuesta como `passwordTemporal`. El token también lleva `UsuarioId`, `empleadoId`, `perfilId` y `sucursalId`, pero los endpoints de ventas e inventario toman el usuario y la sucursal del DTO de la petición, no de los claims.

## Errores fáciles de cometer

- Las rutas usan `api/[controller]` y ASP.NET solo elimina el sufijo `Controller`. Las clases llamadas `*Controllers` conservan su nombre completo: `api/AlmacenControllers/...`, `api/VentasControllers/...`, pero `api/Empleados/...`. Renombrar una clase, o corregir una acción mal escrita como `OptenerSucursales`, rompe el cliente WinForms.
- La eliminación de productos es lógica (`Status = false`), aunque sus imágenes se borran físicamente. Las consultas de productos activos deben filtrar por `Status == true`.
- Hay dos clases `ALM_MovimientosInventario`. La real está en `Entities/Almacen/Inventatio` (sic); la de `Entities/VentasMostrador` es una clase vacía.
- `InventarioService` está en `Services/VentasMostrador`, pero su namespace es `Services.Almacen`. Solo descuenta existencias al vender; los movimientos capturados en almacén van en `MovimientoInventarioService`. Igual, `ProductoService` busca para el ticket y `ProductoAlmacenService` administra el catálogo.
- En los productos, `IEPSId` null o 0 significa "sin IEPS". `EditarProducto` reemplaza todos los campos: si no llega `iepsId`, se borra.
- Clientes conserva respuestas irregulares porque WinForms depende de ellas: la búsqueda por texto responde `clienteID` y las demás consultas `clienteId`, el 404 de `ObtenerDatosPorID` usa `mesage`, y la búsqueda de clientes se llama `BuscarEmpleado`.
- El login debe responder el mismo 401 si el usuario no existe, está de baja o falla la contraseña. No agregues mensajes ni salidas anticipadas que revelen qué usuarios existen.
- `ControlIntentosLogin` se registra con `AddSingleton`, no con `AddScoped`: con `AddScoped` el conteo se perdería en cada petición.
- Las fechas son inconsistentes: los servicios de almacén y `ClienteService` usan sobre todo `DateTime.UtcNow`, mientras que ventas y el alta de empleados usan `DateTime.Now`.
