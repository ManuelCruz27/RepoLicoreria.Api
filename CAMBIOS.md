# Cambios y pendientes de Licoreria.Api

Registro de lo que ya se hizo y de lo que falta. Se actualiza en cada cambio:

- Al terminar un trabajo, agrégalo arriba en **Hecho** con su fecha y quítalo de **Pendiente**.
- Al detectar un error o decidir algo nuevo, anótalo en **Pendiente**.
- Indica si el cambio afecta al cliente WinForms o a la base de datos, y qué se probó.
- No escribas aquí contraseñas, cadenas de conexión ni claves.

## Hecho

### 2026-12-24

**Fotos de productos en el servidor**

- La API recibe, guarda y entrega las fotos. `AgregarImagen` y `CambiarImagen` ahora reciben un formulario (`multipart/form-data`) con `Archivo`; ya no aceptan la ruta que mandaba el cliente. `AgregarImagen` recibe también `ProductoId` y `Orden`.
- Ruta nueva: `GET AlmacenControllers/Imagen/{imagenId}`. Requiere sesión, como las demás.
- `ArchivoImagenService` acepta JPG y PNG de hasta 8 MB y revisa el contenido, no el nombre. Al cambiar o eliminar una foto, borra su archivo.
- Se guardan en la carpeta de `Imagenes:Carpeta`. En desarrollo es `Fotos/`, que no se sube a git. En el servidor se indica con la variable `Imagenes__Carpeta`: ver [SERVIDOR.md](SERVIDOR.md).
- `ProductosConImagenPrincipal` y `BuscarImagenProducto` agregan `imagenId`.
- **Afecta a WinForms:** ya se hizo en las pantallas de imágenes, catálogo y descripción. La versión anterior ya no puede guardar fotos.
- **Base de datos:** no requiere cambios. Las rutas ya registradas siguen sirviendo, con los archivos copiados a la carpeta nueva.
- Se probó con SQLite, subiendo y descargando fotos. Falta probar con SQL Server y en el servidor.

**Consulta de movimientos de inventario**

- Ruta nueva: `GET AlmacenControllers/VerMovimientos` con `desde`, `hasta`, `tipo` (ENTRADA, SALIDA, VENTA, AJUSTE o vacío) y `q` (nombre, código de barras, SKU o Id). Responde 200, 400 o 500.
- Devuelve `total` y los 500 `movimientos` más recientes de la sucursal del token. `cambio` es negativo si la existencia bajó.
- VENTA son las salidas cuya referencia empieza con `VENTA MOSTRADOR #`, que escribe `InventarioService`. Si se cambia ese texto, hay que cambiarlo también en `MovimientoInventarioService`.
- **Afecta a WinForms:** ya se hizo en `MovimientosInventario`.
- **Base de datos:** no requiere cambios.
- Se probó con SQLite. Falta probar con SQL Server.

### 2026-12-23

**Movimientos de inventario**

- `MovimientoInventario`: AJUSTE recibe `existenciaContada`, la existencia final. Sin ese dato responde 400. Si la existencia ya no es la que manda `stockActual`, responde 409 (`ExistenciaModificadaException`).
- En `ALM_MovimientosInventario`, un ajuste guarda la diferencia en positivo y la referencia dice de cuánto a cuánto cambió, por ejemplo `CONTEO FISICO (DE 10 A 4)`. Si el conteo coincide, no se registra un movimiento; solo se guarda el mínimo.
- El usuario y la sucursal salen del token; los que mande el cliente se ignoran.
- La fecha del movimiento y la de la existencia se guardan en hora local, como las de las ventas. Las anteriores de almacén quedaron en UTC.
- `CargarDatos` devuelve las existencias de la sucursal del token, busca también por SKU y agrega `codigoBarras`, `presentacion` y `contenidoML`.
- **Afecta a WinForms:** ya se hizo en `InventarioProductos`.
- **Base de datos:** no requiere cambios.
- Se probó con SQLite. Falta probar con SQL Server.

**Edición de productos en WinForms**

- `EditarProducto` (GET) devuelve también `codigoBarras`, solo para mostrarlo.
- WinForms ya manda `iepsId`, `porcentajeGanancia`, `formaCosto` y `precioCompraCapturado` al editar, desde `AltaDeproductos`.

**Existencias por sucursal en el catálogo**

- `ProductosConImagenPrincipal`, `BuscarImagenProducto` y `ProductoDetalleImagenes` devuelven las existencias de la sucursal del token. Antes el detalle tomaba la primera que encontraba.
- Las dos primeras agregan `codigoBarras`, `contenidoML`, `precioVenta` y `existencia`, y el listado sale ordenado por nombre. El detalle agrega `marca`, `categoria` y `stockMinimo`.
- **Afecta a WinForms:** ya se hizo en `CatalogoProductosImagenes` y `DetalleProductoImagenes`.
- **Base de datos:** no requiere cambios.
- Se probó con SQLite. Falta probar con SQL Server.

**Editar imágenes de productos**

- Rutas nuevas en `AlmacenControllers`: `PUT CambiarImagen/{imagenId}` (recibe `ruta`), `PUT HacerPrincipal/{imagenId}` y `DELETE EliminarImagen/{imagenId}`. Responden 200, 400, 404 o 500.
- `HacerPrincipal` intercambia las dos posiciones en una sola instrucción, porque la base no acepta dos imágenes de un producto en la misma posición.
- Al eliminar la principal, la de menor posición pasa a ser la principal.
- La API no toca los archivos: los guarda y borra WinForms.
- **Afecta a WinForms:** ya se hizo en `AgregarImagenesProducto`.
- **Base de datos:** no requiere cambios.
- Se probó con SQLite. Falta probar con SQL Server.

**Cómo se obtuvo el precio de un producto**

- `ALM_Productos` guarda `PorcentajeGanancia` (la elegida), `FormaCosto` (CON_IMPUESTOS, SIN_IVA o SIN_IMPUESTOS) y `PrecioCompraCapturado` (el costo tal como se escribió). Se reciben en `AgregarProducto` y `EditarProducto`, y se devuelven en `EditarProducto` (GET).
- Son opcionales, pero van juntos: si llega uno, se exigen los tres. Si al editar cambia el costo y no llegan, quedan en NULL.
- La ganancia real no se guarda: se calcula con `PrecioVenta`, para que nunca quede desactualizada.
- **Base de datos:** requiere ejecutar `BaseDeDatos/2026-12-23_OrigenPrecio.sql` antes de correr esta versión.
- **Afecta a WinForms:** ya se hizo en `AltaDeproductos`, al agregar y al editar.
- Se probó con SQLite. Falta probar con SQL Server.

**IEPS de bebidas light**

- Script nuevo `BaseDeDatos/2026-12-23_IepsEdulcorante.sql`: agrega a `dbo.IEPS` la cuota de 2026 para bebidas con edulcorante ($1.50 por litro, tipo C). La API no cambia: `CargarIEPS` ya lo devuelve.
- **Afecta a WinForms:** `AltaDeproductos` busca ese registro por la palabra "edulcorante" en la descripción; no hay que quitarla.
- El script no se ha ejecutado en SQL Server.

### 2026-12-22

Cambios en la carpeta de trabajo, todavía sin commit.

**Existencias, folio y revisión antes de cobrar**

- `POST api/VentasControllers/ValidarVentaMostrador`, nuevo: recibe `productos` (`productoId`, `cantidad`) y revisa la caja abierta, las existencias, el precio y que el producto esté activo. Responde 200, 400, 404 o 409 con `error`. No guarda ni aparta nada. El usuario y la sucursal salen del token.
- El descuento de existencias ya forma parte de la transacción de la venta: `InventarioService.UsarTransaccionAsync` hace que almacén use la misma conexión. Si la venta falla, no se descuenta nada.
- `InventarioService` descuenta con una sola instrucción en SQL, y `MovimientoInventarioService` bloquea el registro mientras calcula. Una venta y un movimiento de almacén simultáneos ya no se borran entre sí.
- El folio del ticket ya es igual a `FolioActual`. Si ese número ya se usó con la versión anterior, toma el siguiente libre, así que no hay que corregir la serie a mano.
- `RegistrarVentaMostrador` rechaza productos con precio en cero, y la falta de existencias responde 409 en lugar de 500.
- **Afecta a WinForms:** ya se hizo en `Mostrador`.
- **Base de datos:** no requiere cambios.
- Se probó con SQLite: ventas rechazadas, folios y movimientos. SQLite no prueba los bloqueos entre dos cajas; falta probar con SQL Server.

**Pago con tarjeta**

- `RegistrarVentaMostrador` exige en los métodos 2 (débito) y 3 (crédito): `autorizacion` (4 a 20 letras o números), `ultimosDigitos` (4 números), `tipoTerminal` (EXTERNA o CABLE) y el monto exacto.
- La misma autorización con los mismos 4 dígitos, usada dos veces el mismo día, responde 409 (`AutorizacionRepetidaException`).
- No suma al efectivo esperado del corte. Nunca se guarda el número completo ni el CVV.
- **Base de datos:** requiere ejecutar `BaseDeDatos/2026-12-22_PagoConTarjeta.sql` antes de correr esta versión. Agrega tres columnas a `VNT_Gestion_VentasPagosDetalles`.
- **Afecta a WinForms:** ya se hizo en `Mostrador`.
- Se probó con SQLite. Falta probar con SQL Server.

**Pago con transferencia**

- `RegistrarVentaMostrador` acepta el método 4 (TRANSFERENCIA). Exige `referencia` (6 a 50 letras o números) y el monto exacto, sin cambio.
- Una referencia ya usada en otra venta responde 409 (`ReferenciaRepetidaException`) con el folio de esa venta.
- No suma al efectivo esperado del corte.
- **Base de datos:** requiere ejecutar `BaseDeDatos/2026-12-22_ReferenciaTransferencia.sql` antes de correr esta versión. Agrega la columna `Referencia` y un índice único a `VNT_Gestion_VentasPagosDetalles`.
- **Afecta a WinForms:** ya se hizo en `Mostrador`.
- Se probó con SQLite. Falta probar con SQL Server.

**Ventas sin duplicar**

- `RegistrarVentaMostrador` recibe `claveVenta` (opcional), única por ticket. Si ya existe con los mismos productos y total, devuelve la venta y el folio guardados, sin registrar ni descontar otra vez.
- Si la clave existe, pero cambiaron los productos o el total, responde 409 (`VentaDuplicadaException`).
- **Base de datos:** requiere ejecutar `BaseDeDatos/2026-12-22_ClaveVenta.sql` antes de correr esta versión. Agrega la columna `ClaveVenta` y un índice único a `VNT_Gestion_Ventas`.
- **Afecta a WinForms:** ya se hizo en `Mostrador`.
- Se probó con SQLite. Falta probar con SQL Server.

**Apertura y corte de caja**

- `CajasController` nuevo (`api/Cajas`), con `ICajaService` y `CajaService`: `Estado`, `Disponibles`, `Abrir`, `Cerrar`, y solo para ADMIN `Cortes` y `Revisar`. El usuario y la sucursal salen del token.
- Entidad nueva `VNT_Gestion_CajasMovimientos`: un renglón por turno. Una caja solo admite un turno abierto, y un usuario solo una caja abierta por sucursal.
- Corte ciego: `Cerrar` no devuelve el monto esperado ni la diferencia. Solo se ven en `Cortes`.
- Monto esperado = fondo inicial + efectivo recibido − cambio entregado. El cambio se redondea hacia arriba a 50 centavos, igual que en `Mostrador` de WinForms; si esa regla cambia allá, hay que cambiar `CalculadoraCorte`.
- Un ADMIN puede cerrar el turno que otra persona dejó abierto, mandando `cajaMovimientoId`.
- `VentaService` ya no usa la caja 1 fija: toma la caja abierta del usuario. Sin caja abierta, la venta responde 409.
- **Afecta a WinForms:** ya se hizo. Pantallas `AperturaCaja`, `CorteCaja` y `RevisionCortes`, y dos opciones nuevas en el menú Mostrador.
- **Base de datos:** no requiere cambios. Tabla, columnas y estatus confirmados con Manuel: `MST_StatusCajaMostrador` tiene 1 = ABIERTO, 2 = PENDIENTE (no se usa) y 3 = CERRADO.
- `DireccionIP` guarda la IP local que manda la máquina al abrir. Si no llega o no es válida, guarda la de la conexión.
- Se probó la API con SQLite, incluidas ventas y cortes. Falta probar con SQL Server y con WinForms.

**IEPS en productos**

- `ALM_Productos` ya guarda `IEPSId` (opcional). Se recibe al agregar y al editar, y se devuelve en `VerProductos`, `BuscarProducto`, `ObtenerDatosPorId` y `EditarProducto` (GET).
- La tabla `dbo.IEPS` ya está en almacén: entidad `Entities/Almacen/IEPS.cs` y relación en `LicoreriaAlmacenDbContext`. Reemplaza a las clases generadas en `Temp/Scaffold`, que nada usaba.
- Endpoint nuevo: `GET api/AlmacenControllers/CargarIEPS` devuelve los IEPS activos (`iepsId`, `descripcion`, `tipo`, `valor`).
- `iepsId` en null o 0 significa "sin IEPS". Uno inexistente o inactivo responde 400 "El IEPS seleccionado no existe o está inactivo.". Al editar se acepta el que el producto ya tenía, aunque esté inactivo.
- **Afecta a WinForms:** debe llenar la lista con `CargarIEPS` y mandar `iepsId` al agregar y al editar. Si al editar no lo manda, el producto se queda sin IEPS.
- No requiere cambios en la base de datos: la columna y la tabla ya existían.

**Almacén en capas**

- `AlmacenControllers` ya no recibe DbContext. Usa cuatro servicios de `Services/Almacen`, registrados en `Program.cs`: `ProductoAlmacenService`, `CatalogoAlmacenService` (categorías, marcas, IVA e IEPS), `MovimientoInventarioService` y `ProductoImagenService`.
- Los servicios devuelven DTO nuevos en `Dto/Almacen`. Se conservan rutas, códigos y respuestas; lo único que se agrega es `iepsId`.
- Se compararon 69 peticiones antes y después, y 17 más de IEPS, con SQLite. Falta probar con SQL Server y con WinForms.

### 2026-12-21

Estos cambios están en la carpeta de trabajo, todavía sin commit. El código compila; falta probarlo con SQL Server y con WinForms.

**Seguridad del login** (`POST api/Auth/login`)

- La sucursal debe existir y estar activa. Si no, responde 400 "La sucursal seleccionada no existe o está inactiva.". Se revisa después de la contraseña.
- Después de 5 intentos fallidos seguidos, ese usuario queda bloqueado 5 minutos y el login responde 429, aunque la contraseña sea correcta. Un inicio de sesión correcto reinicia el conteo.
- El conteo está en memoria (`ControlIntentosLogin`): se borra al reiniciar la API y no se comparte entre varios servidores.
- Un usuario inexistente, uno dado de baja y una contraseña incorrecta responden lo mismo: 401 "Credenciales inválidas.". También tardan lo mismo.
- Un usuario sin contraseña guardada, o con un hash que no es de BCrypt, responde 401 y no 500. Queda una advertencia en el registro de la API con su `UsuarioId`.
- **Afecta a WinForms:** debe mostrar el `message` de los nuevos 400 y 429, y no depender del texto "Credenciales invalidas", que ya no se usa. La respuesta correcta no cambió. No afecta a la base de datos.
- Se probó con SQLite. Falta probar con SQL Server y con WinForms.

**Login en capas**

- `AuthController` ya no recibe el DbContext ni la configuración: solo usa `ILoginService`. El login, la creación del JWT, `MapPerfilToRole` y la consulta de sucursales están en `Services/Login/LoginService.cs`, registrado en `Program.cs`.
- Los datos faltantes lanzan `DatosLoginException` (400) y las credenciales incorrectas `CredencialesInvalidasException` (401). Son tipos propios para no confundirlos con fallas de configuración, que siguen siendo 500.
- DTO nuevo: `Dto/LoginDto/SucursalConsultaDto`.
- No afecta a WinForms ni a la base de datos: se conservan rutas (incluida `OptenerSucursales`), códigos, mensajes, claims, roles y duración del token.
- Se compararon las respuestas de los 2 endpoints antes y después, con SQLite. Falta probar con SQL Server y con WinForms.

**Clientes en capas**

- `ClientesControllers` ya no recibe el DbContext: solo usa `IClienteService`. La lógica y las consultas están en `Services/Clientes/ClienteService.cs`, registrado en `Program.cs`.
- El servicio devuelve DTO nuevos en `Dto/ClienteDto`: `ClienteConsultaDto`, `ClienteBusquedaTextoDto`, `ClienteDetalleDto` y `ResultadoClienteDto`.
- El correo repetido lanza `ClienteDuplicadoException` (409), para no confundirlo con fallas de EF Core.
- No afecta a WinForms ni a la base de datos: se conservan rutas, códigos y respuestas. Única diferencia: si al crear un cliente no se puede abrir la conexión, el 500 ahora trae el mensaje "Error al crear al cliente"; antes no se controlaba.
- Se compararon las respuestas de los 5 endpoints antes y después, con SQLite. Falta probar con SQL Server y con WinForms.

**Empleados y usuarios en capas**

- `UsuarioControllers` ya no recibe el DbContext: solo usa `IUsuarioService`. `EmpleadosController` ya usaba solo `IEmpleadoService`.
- Se quitaron `[FromQuery]` y las referencias a MVC de los servicios, y los `using` sobrantes de los controladores e interfaces.
- `ObtenerPorIdAsync` declara que puede devolver nulo, en la interfaz y en el servicio.
- Las rutas no cambiaron.

**Alta de empleados** (`EmpleadoService.CrearAsync`)

- Corregido el ciclo infinito cuando ya existían dos usuarios con el mismo nombre. Ahora genera `juan.cruz`, `juan.cruz2`, `juan.cruz3`...
- El usuario nuevo recibe el perfil MOSTRADOR (3). Antes recibía RH (1). *Falta que Manuel confirme este perfil.*
- La contraseña inicial es aleatoria, de 12 caracteres. Antes era el número de empleado. En la base solo se guarda el hash.
- **Afecta a WinForms:** la respuesta trae el campo nuevo `passwordTemporal`, y es la única vez que se puede ver.
- El alta se probó con SQLite, no con SQL Server.

**Seguridad**

- `Program.cs` ya no imprime la cadena de conexión en la consola.

**Documentación**

- Se creó este archivo y se agregó a `CLAUDE.md` la regla de arquitectura en capas.

### Antes del 2026-12-21

Según el historial de git:

- 2026-11-28: actualización de las APIs.
- 2026-04-03: gestión de clientes y corrección de su consulta.
- 2026-04-02: primera versión de la API.

## Pendiente

Son propuestas: el orden y el alcance los decide Manuel.

### Servidor

Decisión del 2026-12-24: la API ya corre en la instancia, pero no se abre a internet. Por ahora se usa solo con el túnel SSH (`SERVIDOR.md`, paso 4).

Antes de abrirla para las cajas:

- [ ] Dominio con HTTPS y puertos 80 y 443.
- [ ] Claves propias del servidor en `/etc/licoreria-api.env` (`Jwt:Key` y la conexión).
- [ ] Verificar en la API el precio, el usuario y la sucursal de cada venta (A-02).
- [ ] Limitar los puertos 22 y 1433 a la IP de Manuel.
- [ ] Respaldo diario de la base y las fotos, y probar que se restaura.
- [ ] Confirmar que la edición de SQL Server se puede usar en producción.

### Accesos

- [ ] Comprobar que WinForms muestra el mensaje del login en los códigos 400, 401 y 429.
- [ ] Mostrar `passwordTemporal` en WinForms al crear un empleado.
- [ ] Confirmar el perfil inicial de los empleados nuevos (hoy MOSTRADOR).
- [ ] Crear un endpoint para cambiar y restablecer contraseñas.
- [ ] Revisar los usuarios creados antes: pueden tener perfil RH sin necesitarlo, o su número de empleado como contraseña.

### Clientes

- [ ] Guardar el estado al crear un cliente. `CrearClientesDto` lo recibe, pero no se copia y queda vacío.
- [ ] Corregir la búsqueda por varias palabras: "Lopez Ana" no encuentra a "Ana Lopez", porque primero exige el texto completo en ese orden.
- [ ] Excluir a los clientes inactivos de la búsqueda por texto, como ya hace la búsqueda por número.
- [ ] Validar el correo al crear. Hoy se acepta vacío o repetido, pero al editar es obligatorio y único.
- [ ] `ObtenerDatosPorID` siempre responde `activo: false`, porque la consulta no lee ese campo.
- [ ] Unificar con WinForms `clienteID`/`clienteId`, `mesage` y el nombre `BuscarEmpleado`.
- [ ] Responder 500, y no 400, cuando falla la base de datos en las consultas. `EditarDatosCliente` no controla esos errores.

### Venta de mostrador

- [ ] Verificar en el servidor el precio, el usuario y la sucursal. Hoy se aceptan los que manda el cliente.
- [ ] Responder 400, 404 o 409 cuando corresponda. `VentasControllers` todavía devuelve 500 con datos inválidos y al buscar un producto que no existe.
- [ ] Consultar, cancelar y devolver ventas.
- [ ] Reimprimir tickets.

### Cajas

- [ ] Probar apertura y corte con SQL Server y WinForms.
- [ ] Retiros y entradas de efectivo durante el turno. Hoy un retiro sale como faltante en el corte.

### Almacén

- [ ] Al eliminar un producto se borran sus registros de imágenes, pero no los archivos.
- [ ] Calcular el IEPS en la venta de mostrador. Hoy solo se guarda en el producto; la venta no lo toma en cuenta. Hay que definir qué significa cada valor de `IEPS.Tipo`.
- [ ] Permitir nulos en `ALM_Productos`: la base los acepta en `CodigoBarras`, `SKUCodigoInterno`, `Descripcion`, `ContenidoML`, `GraduacionAlcohol`, `Presentacion` y `FechaActualizacion`, pero la entidad no. Un producto con alguno vacío haría fallar las consultas.
- [ ] Agregar `DescuentoId` a `ALM_Productos` cuando se trabajen los descuentos. La columna existe en la base, pero no en la entidad.
- [ ] Altas de proveedores, marcas, categorías y sucursales.

### Arquitectura en capas

- [ ] Quitar de `VentasControllers` los dos DbContext que recibe y no usa.

### Errores y calidad

- [ ] Empleados y usuarios: `EditarAsync` (en ambos servicios) y `UsuarioService.BuscarAsync` lanzan `Exception` genérica, por lo que los datos inválidos y los registros no encontrados responden 500 en vez de 400 o 404.
- [ ] Dejar de enviar detalles internos (`ex.Message`) en las respuestas 500.
- [ ] Unificar las fechas: unas se guardan en UTC y otras en hora local.
- [ ] Reportes.
- [ ] Proyecto de pruebas automáticas.
