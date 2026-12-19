# TiendaRopa

Tienda de RAGESHIT, desarrollada con ASP.NET Core MVC (.NET 10), SQL Server y Dapper.

## Requisitos

- .NET 10 SDK
- SQL Server local y SQL Server Management Studio (o una herramienta equivalente)

## Preparar la base de datos

Ejecutá en SQL Server Management Studio, en este orden:

1. `BaseDeDatos/tienda_db.sql`
2. `BaseDeDatos/tienda_db_02.sql`
3. Opcional para datos de prueba: `BaseDeDatos/tienda_db_03_prueba.sql`
4. `BaseDeDatos/tienda_db_04_seguimiento.sql`
5. `BaseDeDatos/tienda_db_05_whatsapp_pagos.sql`
6. `BaseDeDatos/tienda_db_06_panel_admin.sql`
7. `BaseDeDatos/tienda_db_07_cuentas_clientes.sql`
8. `BaseDeDatos/tienda_db_08_direccion_predeterminada.sql`
9. `BaseDeDatos/tienda_db_09_gestion_clientes.sql`
10. `BaseDeDatos/tienda_db_10_caja_cupones.sql`
11. `BaseDeDatos/tienda_db_11_direcciones_multiples.sql`
12. `BaseDeDatos/tienda_db_12_favoritos.sql`
13. `BaseDeDatos/tienda_db_13_carrito_persistente.sql`
14. `BaseDeDatos/tienda_db_14_cancelacion_cliente.sql`
15. `BaseDeDatos/tienda_db_15_calificaciones_productos.sql`
16. `BaseDeDatos/tienda_db_16_fotos_resenas.sql`
17. `BaseDeDatos/tienda_db_17_notificaciones_eliminacion.sql`
18. `BaseDeDatos/tienda_db_18_catalogo_avanzado.sql`
19. `BaseDeDatos/tienda_db_19_administracion_completa.sql`
20. `BaseDeDatos/tienda_db_20_contenido_publico.sql`
21. `BaseDeDatos/tienda_db_21_marcas_vintage_lanzamientos.sql`
22. `BaseDeDatos/tienda_db_22_reservas.sql`

Si la base ya existía y ejecutaste los scripts anteriores, aplicá los scripts pendientes en orden. El script 10 habilita cierres diarios de caja y cupones. El script 11 crea las direcciones múltiples y migra la dirección predeterminada existente. El script 12 habilita la lista de favoritos de clientes. El script 13 habilita el carrito persistente para clientes registrados. El script 14 permite cancelar pedidos propios pendientes de pago y libera el stock de forma transaccional. El script 15 habilita calificaciones de productos de 1 a 5 estrellas para clientes con una compra pagada o entregada; la calificación se publica inmediatamente y puede actualizarse. El script 16 añade comentarios opcionales y una foto opcional por reseña. El script 17 crea el historial de notificaciones por cambios de estado o guía y el procedimiento seguro de eliminación de cuenta. El script 18 habilita precios anteriores, productos exclusivos, fecha de publicación, avisos de reposición y campos para el catálogo avanzado. El script 19 agrega suspensión de clientes, moderación de reseñas, banners, colecciones, portada administrable, movimientos de caja y mínimo configurable por variante (inicialmente 2 unidades). El script 20 agrega preguntas frecuentes y páginas editables para cambios/devoluciones, términos, privacidad y guía de tallas. Ejecutá el script 20 después del 19 antes de usar el editor de contenido. Las páginas legales quedan sin publicar inicialmente; completá los textos reales y revisalos con una persona responsable antes de activarlas. El script 21 agrega estado, medidas, marca original y piezas únicas para productos de segunda mano, perfiles públicos para marcas y campos de lanzamiento en colecciones. En **Contenido y marcas** podés editar la historia, el eslogan y la portada de cada marca, programar la fecha de lanzamiento (hora de Costa Rica, UTC−6) y enviar manualmente avisos pendientes cuando llegue la fecha. Para el envío se requiere la configuración SMTP y `Email:PublicBaseUrl` descrita abajo. Si Uber todavía muestra que falta una tarifa, confirmá que el script 05 se ejecutó en la misma base de datos configurada en la aplicación.

La conexión local se configura en `Web/appsettings.json`. Asegurate de que el servicio de SQL Server esté iniciado.

## Ejecutar localmente

Desde la carpeta del proyecto:

```powershell
dotnet restore .\Web\Web.csproj
dotnet run --project .\Web\Web.csproj
```

Abrí la URL que aparece en la consola. La tienda y el checkout funcionan sin iniciar sesión; el carrito invitado se mantiene en la sesión temporal del navegador. Los clientes con cuenta conservan el carrito en la base de datos y pueden recuperarlo desde otro dispositivo al ingresar. Al iniciar sesión o registrarse, los artículos del carrito invitado se combinan con los guardados en la cuenta; cada variante queda limitada a 20 unidades. Un pedido confirmado vacía el carrito de la cuenta. Desde **Mi cuenta → Mis pedidos**, se puede repetir un pedido: se agregan al carrito las prendas todavía publicadas y disponibles, respetando el stock actual y el límite por variante; los artículos agotados o que excedan el stock se informan y se omiten. También se puede cancelar directamente un pedido que siga pendiente de pago; al cancelarlo, el stock apartado se devuelve al inventario. No se puede cancelar desde la cuenta un pedido con comprobante en revisión, pagado o enviado. Los clientes también pueden guardar productos en **Favoritos** desde las tarjetas o fichas de producto; las personas invitadas deben iniciar sesión y vuelven a la tienda al terminar. Ejecutá `tienda_db_13_carrito_persistente.sql` después de los scripts anteriores para habilitar esta función. En **Mi cuenta → Mis direcciones** pueden guardar hasta cinco direcciones con etiqueta y mantener una predeterminada; la dirección elegida se precarga en Correos durante el checkout. Ejecutá `tienda_db_11_direcciones_multiples.sql` después de los scripts anteriores para habilitarlas y migrar la dirección existente.

Para fotos de reseñas, creá una cuenta de Azure Storage y configurá `BlobStorage__ConnectionString` como secreto en la configuración de la aplicación de Azure (o variable de entorno local), y opcionalmente `BlobStorage__ContainerName` (por defecto `product-reviews`). La aplicación crea el contenedor privado al subir la primera foto y sirve las imágenes publicadas a través de la tienda; el contenedor no necesita acceso público. Las fotos aceptadas son JPG, PNG y WebP, con un máximo de 5 MB.

Para habilitar recuperación de contraseña, configurá los ajustes SMTP y la URL pública como variables de entorno: `Email__SmtpHost`, `Email__SmtpPort` (por defecto 587), `Email__EnableSsl` (por defecto `true`), `Email__Username`, `Email__Password`, `Email__FromAddress`, `Email__FromName` (opcional) y `Email__PublicBaseUrl` (por ejemplo, la URL HTTPS pública de la tienda; en desarrollo puede ser la URL local HTTP). En Azure, guardalos en la configuración de la aplicación; no incluyas credenciales en el repositorio. El enlace de recuperación vence en 30 minutos.

## Crear el administrador

Antes de publicar en Azure, ejecutá la aplicación localmente y abrí `/Admin/Configurar` desde la misma computadora. El asistente crea la única cuenta administradora inicial, requiere una contraseña de al menos 12 caracteres y luego queda deshabilitado. La contraseña se almacena con el hasher de ASP.NET Core; no se guarda en texto plano.

Después, ingresá en `/Admin/Login`. El panel de administración está en `/Admin/Panel`; sus acciones requieren una sesión con rol `Admin`. Los clientes pueden registrarse e iniciar sesión en `/Cuenta/Registro` y `/Cuenta/Ingresar`; la cuenta permite actualizar nombre, correo y teléfono y consultar pedidos/seguimiento. La recuperación de contraseña envía un enlace de un solo uso al correo. El asistente inicial solo acepta conexiones locales para evitar que un visitante de la tienda pública reclame la cuenta.

No publiques la aplicación hasta haber creado y probado la cuenta administradora. En Azure, configurá la cadena `Tienda` como configuración de la aplicación y usá Azure SQL; no subas credenciales al repositorio.

## Panel de inventario

Después de iniciar sesión, abrí `/Admin/Panel`. Desde ahí podés abrir inventario para crear categorías, crear/editar/desactivar productos, administrar tallas, colores y existencias por variante, y consultar el historial de stock (50 movimientos por página). Los productos se desactivan (no se borran) para conservar pedidos e historial. Los cambios de stock quedan registrados por el trigger de SQL Server.

En **Configurar tarifas de envío**, definí una tarifa para cada zona antes de habilitar el checkout. Cuando un cliente confirma el pedido, `sp_CrearPedido` valida el stock y lo aparta durante 30 minutos. No hace falta programar una tarea periódica: los pedidos vencidos se liberan de forma diferida al procesar nuevas solicitudes de catálogo o compras.

En cada producto podés guardar hasta 10 URLs de imágenes y reordenarlas con las flechas; el orden define la galería de la ficha. También podés guardar productos como borrador y publicar o destacar productos desde su edición. Los borradores no se muestran ni se pueden comprar. En **Cupones**, creá códigos de porcentaje o monto fijo y activalos/desactivalos manualmente. El descuento se valida en SQL al confirmar el pedido, se aplica solo a prendas y no al envío; se permite un solo cupón por pedido y no hay vencimiento ni límite de usos automático. Para Azure, alojá las imágenes en Azure Blob Storage y guardá sus URLs aquí; no dependas del disco local de App Service.

La navegación del panel incluye una bandeja de pedidos con filtros por estado, entrega, fechas y búsqueda por número de pedido, cliente, teléfono o guía; cada pedido tiene un acceso al seguimiento privado. En pedidos pagados/entregados podés abrir mensajes prellenados de WhatsApp para avisar aprobación del pago, despacho (incluye guía y seguimiento) o entrega. Estos mensajes no se envían automáticamente: se abren en WhatsApp para que los revises y envíes.

El inventario permite filtrar por marca/publicación y texto, reactivar productos desactivados y duplicarlos como borradores con fotos y variantes copiadas a stock cero. Revisá y publicá la copia luego de completar sus datos. Desde **Venta presencial** en la barra lateral, registrá las prendas vendidas en persona y elegí efectivo o SINPE; el sistema guarda la venta mediante `dbo.sp_VentaPersona`, usa los precios de la base de datos, descuenta el mismo inventario y deja que el trigger registre el movimiento. Si el stock cambió mientras registrabas la venta, no se guarda una venta parcial y podés revisar las cantidades. En **Cierre de caja**, consultá un día, registrá el fondo inicial, ingresos y egresos, compará el efectivo esperado con el contado y los pagos SINPE recibidos, y guardá un cierre inmutable por fecha; usa el día calendario de Costa Rica, no incluye pedidos web e impide nuevas ventas presenciales dentro de un día ya cerrado. El reporte de ingresos por período/marca incluye pedidos web aprobados y ventas presenciales (ingresos por prendas, sin costo de envío), descontando los cupones usados. El resumen alerta sobre reservas con 10 minutos o menos y pedidos sin procesar o despachar durante más de 24 horas.

El panel se abre desde el enlace **Administración** de la tienda y mantiene su navegación fija a la izquierda. El resumen muestra ventas de los últimos 7 días, alertas por el mínimo configurable de cada variante (2 unidades por defecto), reservas cancelables, pedidos por enviar y actividad en vivo. Los visitantes son navegadores anónimos activos durante los últimos 5 minutos; los carritos con prendas se consideran activos durante 30 minutos. El panel refresca estas dos métricas cada 5 minutos. No se guarda la IP ni historial de navegación; el conteo usa una cookie aleatoria y memoria del proceso, por lo que se reinicia al reciclar la aplicación y representa la instancia que atendió cada visita.

Para direcciones de Correos, los selectores de provincia, cantón y distrito cargan los datos públicos de Costa Rica desde `ubicaciones.paginasweb.cr`; se requiere conexión a Internet para cargar estas listas. Uber Flash no requiere completar dirección en el checkout porque se coordina por WhatsApp.

## Pagos SINPE por WhatsApp

Después de confirmar el pedido, el cliente usa el botón de WhatsApp configurado en `Contacto:WhatsApp`, envía el mensaje prellenado con el número de pedido y adjunta manualmente la imagen del comprobante. No se reciben archivos ni referencias SINPE dentro de la tienda. El stock se reserva 30 minutos; los pedidos que no se aprueban dentro de ese plazo se cancelan y liberan el inventario cuando llega una nueva solicitud.

## Navegación pública, catálogo y SEO

La tienda ofrece navegación desplegable por categorías y marcas, páginas individuales para cada marca, un listado de prendas agotadas, preguntas frecuentes administrables con búsqueda, páginas informativas de cambios/devoluciones, términos y privacidad, y un selector de tema claro/oscuro que recuerda la preferencia del navegador. La interfaz se adapta a pantallas móviles y respeta la preferencia del sistema para reducir movimiento. El carrito, checkout y confirmación muestran las etapas de compra; el aviso de producto agregado aparece en el carrito. El botón flotante y el enlace de pago por WhatsApp usan `Contacto:WhatsApp` (configurá la variable de entorno `Contacto__WhatsApp` con código de país, por ejemplo `506...`); no se muestra si falta el ajuste.

El catálogo consulta páginas de 24 productos en SQL Server y conserva los filtros al avanzar o retroceder. Las imágenes de catálogo usan carga diferida y decodificación asíncrona; la galería de producto anima el cambio entre fotografías. Se publican metadatos de página y producto, datos estructurados de producto, `/robots.txt` y `/sitemap.xml`. Revisá y personalizá los textos informativos de términos y cambios/devoluciones antes de publicar; son orientación general y no definen plazos, reembolsos ni derechos distintos a los legales.


En **Panel → Pagos por verificar**, verificá el pago recibido por WhatsApp antes de aprobar el pedido. También podés cancelar el pedido para liberar el stock. Los registros históricos de comprobantes existentes en la base de datos se conservan, pero ya no se usan para nuevas compras.

## Envíos y seguimiento

En **Panel → Gestionar envíos y seguimiento**, registrá manualmente el número de guía cuando el pedido esté pagado y despachado. Después podés marcarlo como entregado. El cliente con cuenta consulta sus pedidos y guías desde **Mi cuenta → Mis pedidos**. Si compró como invitado, consulta el estado y la guía desde el enlace privado que recibe al crear el pedido; debe guardarlo y no compartirlo. Uber Flash se coordina por WhatsApp y su costo se acuerda directamente, por lo que no se incluye en el total mostrado en checkout. No hay integración automática con Correos ni Uber Flash: los estados se actualizan desde el panel.

## Estado

Implementado: portada con accesos visuales a RAGESHIT, catálogo con filtros, fichas de producto con galería, borradores y productos destacados, gestión de productos, variantes y stock mínimo, configuración y autenticación de administración, registro e inicio de sesión de clientes, recuperación de contraseña, perfil, historial de pedidos, carrito, checkout y seguimiento privado. El panel incluye gestión de pedidos y clientes, moderación de reseñas, reportes de ventas y productos, exportación a Excel/PDF, cierres diarios de caja con fondo inicial y movimientos, cupones editables y contenido administrable de portada.

Los clientes pueden consultar el historial de notificaciones desde **Mi cuenta → Notificaciones**; los cambios de estado, guía y entrega quedan registrados automáticamente. Desde **Mi cuenta → Mis datos → Eliminar mi cuenta**, la cuenta se elimina de forma permanente solo después de confirmar la contraseña actual. Los pedidos conservan su historial operativo, pero pierden la referencia a la cuenta eliminada.

La portada incluye una sección de más vendidos calculada con pedidos web pagados/entregados y ventas presenciales. Cada ficha muestra productos relacionados de la misma categoría o marca. Los clientes pueden administrar hasta cinco direcciones etiquetadas desde **Mi cuenta → Mis direcciones**; siempre hay una predeterminada mientras exista al menos una, y el checkout permite elegir una guardada o ingresar otra. También hay una página de ayuda con preguntas frecuentes y datos de contacto opcionales mediante `Contacto:WhatsApp` y `Contacto:Correo` en la configuración (`Contacto__WhatsApp` y `Contacto__Correo` como variables de entorno). El panel muestra pagos por verificar, reservas, pagos por enviar, stock bajo y ventas aprobadas. En checkout, Correos muestra la tarifa GAM/fuera de GAM; Uber Flash se coordina por WhatsApp y el envío se cotiza aparte. Los cupones activos pueden ser porcentuales o de monto fijo; el descuento se valida al crear el pedido, se aplica a prendas y se resta de los totales y reportes.

El catálogo incluye búsqueda con sugerencias mientras se escribe, filtros por talla, color, disponibilidad y precio, galería ampliable, compartir por WhatsApp o enlace, productos relacionados y vistos recientemente, novedades, más vendidos, últimas unidades y exclusividades. No incluye vista rápida ni comparador de productos. Las fichas muestran precio anterior y porcentaje de ahorro cuando existe una rebaja. Los clientes pueden solicitar avisos de reposición por talla agotada; al volver el stock se genera una notificación personal. Al iniciar sesión, un carrito persistente con prendas pendientes genera también una vez por día un recordatorio visible en notificaciones.

El panel **Clientes** permite buscar por nombre, correo o teléfono, consultar la ficha e historial de compras y ver los conteos de clientes nuevos (altas en 30 días), frecuentes (3 o más pedidos aprobados en 12 meses) e inactivos (sin compras aprobadas en los últimos 180 días), con filtros para cada segmento. La suspensión es reversible y bloquea nuevos inicios de sesión y compras en checkout, incluso si ya existía una sesión activa.

En **Reseñas**, las publicaciones aparecen inmediatamente y después se pueden aprobar, rechazar u eliminar; al eliminar una reseña también se borra su foto almacenada en Azure. En **Contenido y marcas**, se administran banners con imagen, colecciones, los elementos destacados de la portada, nombres de marca, páginas de marca (eslogan, historia e imagen), preguntas frecuentes y textos públicos. Las colecciones pueden configurarse como lanzamientos con fecha/hora local de Costa Rica; los clientes pueden suscribirse con consentimiento explícito y el administrador envía manualmente los correos pendientes una vez llegada la fecha. La FAQ se puede crear, ordenar, editar, publicar, desactivar o eliminar. También se editan los textos de cambios/devoluciones, términos, privacidad y guía de tallas; los tres documentos legales se publican solo cuando se activa su casilla. El contenido se guarda como texto plano para evitar insertar HTML ejecutable. La guía de tallas activa aparece en las fichas de producto. La carga de banners usa la configuración existente de Azure Blob Storage.

Los reportes permiten descargar ventas, inventario, clientes y productos en Excel o PDF. El reporte de ventas muestra ventas diarias y productos más/menos vendidos; el de productos incluye esos rankings para el rango seleccionado. El mínimo de stock se define por variante en Inventario y las alertas del panel usan ese valor (2 unidades de forma predeterminada). El cierre de caja considera fondo inicial, ventas presenciales en efectivo, ingresos, egresos y efectivo contado, y conserva SINPE separado.

## Confirmación y vencimiento de reservas

Si la base ya tiene los scripts 01 a 21, aplicá únicamente el 22 durante una ventana de mantenimiento, con la web detenida. Publicá la nueva versión antes de reabrir la tienda. El procedimiento de compras ahora exige un identificador de intento. Para instalaciones nuevas, el script 02 incluye la creación de sp_AprobarPago.

El formulario reutiliza el intento en la misma sesión mientras no cambien el cliente, las prendas, las cantidades o los precios. Al reenviarlo, la tienda puede recuperar la confirmación anterior. El servicio de reservas se ejecuta al iniciar la web y cada minuto mientras la aplicación esté activa. Para mantenerlo en funcionamiento, configurá el alojamiento para que la aplicación permanezca activa.

## Pruebas de integración

Usá una instancia de SQL Server dedicada a pruebas. Definí la variable de entorno RAGESHIT_TEST_SQL con una conexión que permita crear y eliminar bases de prueba. No guardés credenciales en el repositorio. Ejecutá `dotnet test TiendaRopa.slnx`. Cada prueba crea una base temporal con nombre aleatorio, aplica los scripts con datos de ejemplo y elimina esa base al terminar.

## Cotización de checkout

`POST /Compra/Cotizar` recibe formulario con token antifalsificación, sesión del carrito, `metodoEntrega` (Correos o UberFlash), `zonaId` y `codigoCupon` opcional. Omitir el código recalcula sin descuento. Devuelve subtotal, descuento, envio y total en CRC o HTTP 400 con error. Uber Flash se paga aparte. La consulta no reserva unidades. El procedimiento del script 22 vuelve a calcular al confirmar. La conexión del formulario a esta API queda para la etapa visual.

## Ventas y respaldo

Ejecutá `./scripts/Respaldar.ps1` con permisos de respaldo en la instancia local. Genera una copia independiente con checksum y VERIFYONLY en el directorio de SQL Server. La frecuencia, retención, copia externa y ensayo de restauración se gestionan aparte.

Después del 22 aplicá `BaseDeDatos/tienda_db_23_fecha_pago.sql` antes de actualizar la web. Los instantes de creación, pago, envío y entrega se guardan en UTC. Los reportes diarios agrupan por día de Costa Rica (UTC−6), por pago web o venta presencial. Los pagos históricos sin fecha usan creación como aproximación. El resumen diario incluye el envío web y el reporte de prendas lo excluye.

## Operación del backend

Los errores no controlados se registran con Serilog en consola. La respuesta HTTP usa Problem Details con identificador de solicitud. Restringí el acceso a los registros. Para sobreescribir la configuración local usá variables de entorno como `ConnectionStrings__Tienda` y `BlobStorage__ConnectionString`. No subás secretos ni respaldos.

El flujo de GitHub Actions compila en Release y ejecuta las pruebas en Windows con LocalDB en cada push o solicitud de cambios.

### Archivos de reseñas y banners

Los archivos nuevos se decodifican con SkiaSharp antes de contactar a Azure. Se aceptan JPG, PNG y WebP estáticos de hasta 5 MiB, 16 megapíxeles y 8192 píxeles por lado. El límite de la solicitud es 6 MiB. Se conserva el original, incluidos sus metadatos. Las pruebas locales son para Windows. Verificá los componentes nativos de SkiaSharp si desplegás en Linux.

### Secretos y correo

En Development el proyecto Web carga User Secrets. En Visual Studio usá Administrar secretos sobre Web para guardar `Email:Password` y `BlobStorage:ConnectionString` fuera de Git. Para producción usá el almacén de secretos del alojamiento.

SMTP requiere TLS por defecto y las credenciales se configuran en pareja. Solo se admite `Email__EnableSsl=false` para un servidor de prueba local (localhost o IP de loopback) sin usuario ni contraseña. Una configuración inválida deshabilita el envío.

### Respaldo diario local

Con PowerShell 7 ejecutá una vez `./scripts/ProgramarRespaldo.ps1`. Registra la tarea de Windows **RAGESHIT - Respaldo diario TiendaRopa** a las 21:00 locales para la instancia MSSQLSERVER01. Requiere sesión iniciada, acceso al repositorio en su ubicación actual, sqlcmd y permisos de respaldo en SQL Server. Intenta recuperar ejecuciones omitidas cuando esté disponible. Consultá el último resultado con `Get-ScheduledTaskInfo -TaskName 'RAGESHIT - Respaldo diario TiendaRopa'`. El código 0 indica éxito. No elimina copias antiguas. Revisá el espacio libre y mantené una copia fuera del equipo.

### Migraciones con DbUp a partir del script 24

Para una instalación nueva prepará primero la base con los scripts históricos hasta el 23. El 03 contiene datos de prueba. En una base existente respaldá y revisá el esquema antes de actualizar. DbUp comprueba requisitos de los scripts 22 y 23 y solo incluye los archivos de `BaseDeDatos/Incrementales`. La migración 37 vuelve a guardar `sp_AprobarPago` con `ANSI_NULLS` y `QUOTED_IDENTIFIER` activados; aplicala si aprobar pagos falla por esa opción de sesión. La web no ejecuta migraciones al iniciar.

Para usar la conexión local de Windows desde la raíz del repositorio en PowerShell:

```powershell
$env:ConnectionStrings__Tienda = (Get-Content Web/appsettings.json -Raw | ConvertFrom-Json).ConnectionStrings.Tienda
dotnet run --project Migraciones
# Revisá destino y pendientes antes de aplicar.
dotnet run --project Migraciones -- --aplicar
dotnet run --project Migraciones
```

El último comando debe mostrar cero pendientes. En otros ambientes definí la variable con la conexión del destino correspondiente. El ejecutor registra cada script en `dbo.RageshitMigraciones` dentro de su transacción. Usa bloqueo exclusivo por sesión para serializar actualizaciones. No edites ni renombres scripts registrados. Agregá nuevos archivos numerados sin USE ni CREATE DATABASE. El 24 agrega un índice filtrado de vencimiento para pedidos pendientes.

### Carrito e intentos de compra

`ServicioCarrito` carga las variantes vigentes, guarda el carrito en sesión y sincroniza el de clientes registrados. `ServicioCheckout` vincula cada intento al usuario, las variantes, las cantidades y los precios. Un reintento de una compra ya confirmada no vacía un carrito nuevo. Ambos servicios viven durante una solicitud HTTP.

### Rendimiento del catálogo

La navegación comparte marcas y categorías por proceso durante cinco minutos. Al agregar una categoría se invalida su lista local. Las solicitudes simultáneas reutilizan una lectura por lista. Stock, precios, usuarios y carritos quedan fuera de esta caché. Si todavía no hay ventas, la portada sin filtros reutiliza la primera página para los ocho productos de respaldo.

El servidor ofrece Brotli y Gzip para CSS, JavaScript y SVG. El HTML y las respuestas JSON quedan fuera de la compresión.

### Área administrativa

Los controladores administrativos están en `Web/Areas/Admin/Controllers`. El área Admin conserva las rutas anteriores (/Admin/Panel, /Inventario, /Pedidos, /Caja, /Promociones y /ContenidoAdmin) y reutiliza las vistas en Web/Views. Los enlaces entre áreas especifican el área de destino. Inventario usa modelos tipados para categorías, opciones de edición y variantes.

El servicio `ExportadorReportes` genera los archivos Excel y PDF. La exportación de inventario obtiene las variantes de todas las prendas seleccionadas en una consulta, conservando el filtro por marca.

### Rentabilidad administrativa en CRC

Aplicá la migración 25 antes de actualizar la aplicación. Los siguientes endpoints requieren el rol Admin. Todas las escrituras usan POST con el token antifalsificación y la sesión del panel.

- `GET /Rentabilidad?desde=2026-01-01&hasta=2026-01-31&marcaId=1` devuelve las métricas del período y del intervalo anterior de igual duración. Los filtros son opcionales. El límite es 366 días y el período predeterminado es de 30 días en Costa Rica.
- `POST /Rentabilidad/Costo` recibe productoId y costo unitario en CRC. El cero es un costo explícito. El historial guarda el administrador y la fecha UTC del cambio.
- `GET /Rentabilidad/Historial?productoId=1` devuelve el precio y costo actuales y los últimos 100 cambios de cada uno.

El costo queda fijado por línea al reservar o vender presencialmente. Las ventas web se contabilizan al aprobar el pago. El importe descuenta cupones proporcionalmente antes de filtrar por marca y excluye el envío. La ganancia bruta y el margen quedan en null si falta algún costo. Los datos históricos sin costo permanecen sin completar. Los grupos de marca, categoría, talla y producto emplean la clasificación actual del catálogo. Un pedido puede figurar en varios grupos. El ticket promedio global cuenta cada documento una vez. El inventario actual valora todas las unidades en stock, incluidas las de prendas desactivadas y borradores, sin contar reservas ya descontadas.

### Gastos operativos

La migración 26 incorpora gastos a nivel de tienda. El resultado operativo es la ganancia bruta de prendas menos los gastos registrados y vigentes. No considera impuestos ni otros rubros sin registrar. Al filtrar por marca se omiten gastos y resultado operativo porque no hay reglas para distribuirlos.

- `POST /Rentabilidad/RegistrarGasto` recibe IntentoId (GUID reutilizado al reintentar), Fecha local, Categoria, Descripcion, Monto y MovimientoCajaId opcional. Si se indica un movimiento debe ser un egreso de igual fecha e importe sin otro gasto activo asociado. Registrar un gasto no mueve efectivo.
- `GET /Rentabilidad/Gastos?desde=2026-01-01&hasta=2026-01-31` lista gastos y anulaciones.
- `POST /Rentabilidad/AnularGasto` recibe gastoId y motivo. Conserva el registro, el responsable y la hora. No altera movimientos ni cierres de caja.

La prueba `PanelConSesionRealYBaseAislada` inicia Kestrel solo en loopback con un puerto temporal y una base aleatoria. Configura un administrador de prueba, comprueba permisos y tokens, abre el panel y las pantallas de inventario, registra un costo y un gasto ficticios y valida una exportación de cada formato. El proceso se cierra al terminar.

### Proveedores y compras de mercancía

La migración 27 habilita el backend de abastecimiento para administradores. Las consultas GET son `/Abastecimiento/Proveedores`, `/Abastecimiento/Compras?proveedorId=1&pagina=1` (50 entradas) y `/Abastecimiento/Detalle?compraId=1`. El formulario POST `/Abastecimiento/GuardarProveedor` recibe nombre, contacto opcional, activo y proveedorId (0 para crear).

`POST /Abastecimiento/Recibir` requiere sesión administrativa, encabezado RequestVerificationToken y JSON como el siguiente.

```json
{"proveedorId":1,"referencia":"FAC-001","lineas":[{"varianteId":2,"cantidad":3,"costoUnitario":6500}]}
```

Cada referencia por proveedor identifica una recepción. Repetirla con iguales cantidades y costos devuelve la misma compra. Un detalle diferente produce HTTP 409. Se admite una línea por variante y hasta 200 líneas. La transacción suma existencias, registra el movimiento y usa el último costo de recepción por producto para ventas futuras. Variantes del mismo producto deben compartir costo dentro de la recepción. Las compras no generan egresos de caja ni gastos operativos automáticos.

Al agregar variantes, ajustar stock o marcar una prenda como pieza única, la validación transaccional cuenta tanto el stock disponible como las reservas pendientes o en revisión. Así se conserva el límite de una unidad incluso cuando una reserva se cancela.

### Ventas presenciales

Aplicá la migración 28 antes de actualizar la web y recargá los formularios de venta abiertos. Cada nueva venta recibe un intento oculto. El procedimiento sp_ConfirmarVentaPersona guarda el vendedor y evita repetir una venta ante doble envío. Si cambia el detalle, vendedor o método de pago con el mismo intento, devuelve conflicto. El procedimiento anterior permanece disponible para compatibilidad. La protección se aplica al flujo nuevo. Los productos inactivos y cierres de caja impiden nuevas ventas.

### Segmentos de clientes

`GET /Admin/Segmentos` devuelve conteos agregados de cuentas de clientes. Los recurrentes tienen al menos dos pedidos aprobados en su historial y los frecuentes al menos tres durante los últimos 12 meses. Se usa la fecha de pago cuando existe. Un carrito persistente se cuenta como inactivo al pasar 24 horas sin cambios en ninguna de sus líneas. Esto no identifica invitados ni confirma que se abandonara la compra. No se envían mensajes automáticos.

### Publicación del catálogo

`/robots.txt` se genera desde la aplicación. El sitemap usa una sola llamada de lectura y omite borradores, productos sin variantes y lanzamientos futuros. Las fichas aceptan `/producto/{id}/{nombre-normalizado}` y la ruta anterior `/Compra/Producto/{id}`. Ambas indican como canónica la dirección con nombre. Los datos JSON-LD toman en cuenta el stock de todas las variantes. En producción configurá el dominio permitido y el esquema HTTPS en el alojamiento, ya que los enlaces absolutos usan el host y el esquema de la solicitud.

### Auditoría de solicitudes administrativas

La migración 29 crea el registro de solicitudes administrativas autenticadas que modifican datos y de exportaciones. `GET /Auditoria` permite filtrar por administradorId y usar antesDe con el último EventoId para leer las siguientes 100 filas. Guarda hora UTC, administrador, controlador, acción, código HTTP e identificador de solicitud. No incluye cuerpo, parámetros ni credenciales. El código HTTP indica el resultado de la solicitud, no garantiza por sí solo que se haya modificado un dato. Si la escritura de auditoría falla se registra el error en Serilog sin provocar un segundo cobro.

### Ensayo de recuperación

Ejecutá `./scripts/ProbarRestauracion.ps1` con permisos de respaldo, restauración y creación de bases en SQL Server local. Genera un respaldo COPY_ONLY con checksum, verifica el archivo y restaura con acceso restringido y nombres de base y archivos independientes. Ejecuta DBCC CHECKDB, consulta recuentos y elimina únicamente la base temporal. Conserva el .bak y requiere espacio libre para el respaldo y la restauración. Admite bases con un archivo de datos y uno de registro. No reemplaza una copia externa.

### Códigos internos para el punto de venta

El área Admin genera etiquetas PNG por variante sin modificar la base. El identificador usa SV seguido de diez dígitos del VarianteId. Es interno de la tienda. No contiene datos del cliente, costos, precios ni stock.

- `GET /Codigos/Etiqueta?varianteId=1&formato=barras` genera Code 128. Usá `formato=qr` para el mismo identificador en QR.
- `GET /Codigos/Consultar?codigo=SV0000000001` recibe el texto leído, consulta la variante activa y devuelve talla, color, precio, stock y disponibilidad actuales. No reserva ni vende unidades. El punto de venta vuelve a comprobar existencias al confirmar.

### Exportación de rentabilidad

Con sesión administrativa, `GET /Admin/Exportar?tipo=rentabilidad&formato=xlsx` descarga el Excel. Usá `formato=pdf` para el PDF. Acepta desde, hasta y marcaId como el reporte de rentabilidad. Incluye comparación con el período anterior de igual duración, desglose por grupo, gastos e inventario actual. Los importes de Excel son numéricos en CRC. N/D significa que faltan datos o que la métrica no corresponde. No sumés los renglones de diferentes grupos porque representan las mismas ventas.

### Perfiles y permisos del panel

Aplicá la migración 30 antes de iniciar esta versión. El rol general Admin sigue separando al personal de las cuentas de clientes. Cada solicitud protegida del panel comprueba en SQL el perfil de la cuenta y si está suspendida. Las modificaciones de permisos rigen desde la siguiente solicitud. El menú y el resumen muestran las secciones habilitadas para el perfil. Las comprobaciones de permisos se mantienen en el servidor.

| Perfil | Acceso inicial |
| --- | --- |
| Propietario | Todos los módulos y asignación de permisos |
| Administrador | Todos los módulos operativos, incluidos reportes, rentabilidad y auditoría |
| Vendedor | Venta presencial y códigos |
| Inventario | Inventario, códigos y abastecimiento |
| Envios | Consulta de envíos, registro de guía y entrega |

Las cuentas administrativas anteriores conservan el perfil Administrador. En una instalación nueva sin personal, la configuración inicial local crea el primer Propietario. Si ya existen administradores, la designación inicial de propietario requiere una decisión expresa y una actualización de perfil por el responsable de la base. No existe una ruta pública para adjudicarse el perfil.

Solo el propietario puede consultar `GET /Accesos` y enviar `POST /Accesos/Asignar` con token antifalsificación, usuarioId, perfil y listas opcionales concedidos y denegados. Cada asignación reemplaza las excepciones anteriores. No permite editar al propietario, asignar ese perfil ni delegar el control de accesos. Los permisos disponibles son Resumen, Clientes, Reportes, Resenas, Tarifas, Pedidos, Pagos, Envios, Inventario, Venta, Codigos, Caja, Contenido, Promociones, Rentabilidad, Compras y Auditoria. Al exportar clientes, inventario, productos o rentabilidad se exige Reportes y el permiso del módulo correspondiente.

### Doble factor opcional para personal

Aplicá la migración 31 antes de iniciar la versión nueva. No activa el doble factor en cuentas existentes. La integración es de backend. La vista de ingreso aún no solicita el código. Antes de activar una cuenta real, tené disponible un cliente compatible con estos formularios y conservá las claves de ASP.NET Core Data Protection fuera del repositorio. Si hay varias instancias, deben compartir las claves y la identidad de aplicación. Usá HTTPS en el alojamiento.

Todas las operaciones de seguridad son personales. Los POST usan datos de formulario, la cookie de sesión y el token antifalsificación. No enviés códigos en la URL.

1. `GET /Seguridad/Estado` informa si el segundo factor está activo y cuántos códigos de recuperación quedan.
2. `POST /Seguridad/Iniciar` requiere password. Devuelve la clave y el URI otpauth para vincular la aplicación. El alta pendiente vence a los cinco minutos y se vincula a la cuenta y sesión actuales.
3. `POST /Seguridad/Confirmar` requiere password y codigo de seis dígitos. Al confirmar, guardá los diez códigos de recuperación que se muestran una única vez. Se cierran las sesiones anteriores. Esperá al siguiente código antes de iniciar sesión.
4. `POST /Admin/Login` recibe Correo, Password y, si está activo, Codigo. Acepta un código TOTP de seis dígitos o uno de recuperación. Cuando la contraseña es correcta y falta el código o no es válido, responde HTTP 401 con requiereSegundoFactor. No se emite una sesión nueva hasta validar ambos factores.
5. `POST /Seguridad/Desactivar` requiere password y codigo vigente o de recuperación. Invalida las sesiones y elimina el secreto y los códigos restantes de esa cuenta.

El secreto TOTP se protege con Data Protection. SQL conserva huellas SHA-256 de códigos aleatorios de recuperación de 128 bits. La copia de la base por sí sola no incluye el anillo de claves del alojamiento.

### Cupones avanzados (migración 32)

Los cupones existentes conservan sus condiciones. La fecha de vencimiento incluye todo el día indicado en Costa Rica. Cada pedido con cupón ocupa un uso desde la reserva. Las cancelaciones y las reservas pendientes vencidas liberan ese uso. La cotización es informativa y SQL Server vuelve a comprobar las reglas al confirmar el pedido.

Las promociones de primera compra, por cliente y personales requieren una cuenta de cliente activa. La primera compra se calcula por cuenta según los pedidos web, excluyendo cancelaciones y reservas pendientes vencidas. Si se elimina la cuenta destinataria, el cupón personal queda inutilizable hasta que se editen sus reglas.

Con permiso de Promociones, `GET /Promociones/Reglas` lista condiciones y usos. Para reemplazar las condiciones, enviar `POST /Promociones/GuardarReglas?cuponId=1` con token antifalsificación y los cinco campos JSON. Los límites deben ser positivos o nulos. Un destinatario nulo quita la restricción personal.

```json
{"validoHasta":"2030-01-01","limiteUsos":100,"limitePorCliente":1,"primeraCompra":false,"destinatarioId":null}
```

El alta admite esos mismos campos opcionales con el prefijo `Nuevo.` en el formulario. La edición de código, tipo y valor conserva las reglas. Desde Cupones, usá Reglas para editar los límites, la fecha y el destinatario. El formulario de alta incluye estos campos opcionales.

### Correos transaccionales de pedidos (migración 33)

El servicio está desactivado por defecto. Para habilitarlo, configurá SMTP y fijá `Email:PedidosDesdeUtc` (variable `Email__PedidosDesdeUtc`) al instante de activación en UTC con formato `yyyy-MM-ddTHH:mm:ssZ`. Conservá ese valor al reiniciar. Para desactivarlo, quitá la clave y reiniciá la aplicación.

Mientras Web está en ejecución, cada minuto se procesan hasta 30 avisos para pedidos creados desde ese instante con correo de contacto válido. Solo se consideran eventos de las últimas 24 horas. Una reserva pendiente recibe confirmación si quedan más de diez minutos y un recordatorio durante los últimos diez. Si el servicio arranca en ese tramo solo se envía el recordatorio. En revisión se omiten ambos. Se notifica el pago aprobado y el despacho con guía mientras el pedido siga en tránsito.

`dbo.AvisosPedido` registra los intentos por pedido y tipo. Un fallo permite reintentar después de tres minutos, hasta tres intentos mientras el estado siga siendo aplicable. Revisá las filas con `Intentos = 3 AND EnviadoEn IS NULL AND DisponibleDesde <= SYSUTCDATETIME()` para detectar fallos agotados. Si SMTP acepta el mensaje y el proceso se interrumpe antes de registrar el éxito, el reintento puede duplicarlo.

### Recuperación de carritos (migración 34)

Con Web en ejecución, cada 15 minutos se procesan hasta 100 carritos de clientes activos con entre 24 horas y 7 días sin cambios. Debe quedar al menos una variante publicada, activa y con existencias suficientes para la cantidad solicitada. Se registra un aviso interno por carrito hasta que vuelva a modificarse. Iniciar sesión sin agregar prendas conserva la fecha del último cambio. El servicio no reserva stock ni altera cantidades.

El correo es opcional y está apagado por defecto. Requiere SMTP, `Email__RecuperarCarritos=true` y autorización del cliente anterior al último cambio del carrito. Para autorizar o revocar, el cliente autenticado puede usar `POST /Cuenta/RecordatorioCarrito` con token antifalsificación y campo de formulario `habilitar=true` o `habilitar=false`. El control visual queda pendiente. La autorización para otros correos es independiente.

Solo se intenta enviar al crear el aviso interno. Se vuelve a comprobar la preferencia y la vigencia del carrito antes del envío. La entrega por correo no se reintenta si falla. El enlace `/Cuenta/RetomarCarrito` requiere iniciar sesión y abre el carrito de la propia cuenta. No contiene datos del cliente ni credenciales.

### Avisos internos de reposición (migración 35)

Cada cliente activo puede solicitar un aviso para una variante agotada de un producto activo y publicado que admita reposición. Las solicitudes repetidas mantienen una sola espera por cuenta y variante. Una vez emitido el aviso, el cliente puede inscribirse de nuevo cuando se vuelva a agotar.

La notificación identifica producto, talla y color. Se genera al pasar de cero a existencias positivas, incluso al liberar una reserva. Si el producto está oculto, la solicitud queda pendiente hasta que vuelva a estar publicado y activo con stock. Las cuentas suspendidas se omiten y se vuelven a evaluar en la próxima reposición o republicación. Al eliminar la cuenta se eliminan sus solicitudes.

Para cancelar, enviar `POST /Compra/CancelarAvisoReposicion` con `varianteId`, sesión de cliente y token antifalsificación. Devuelve 204 al retirar la solicitud propia y 404 si no hay una pendiente para esa cuenta. El control visual queda pendiente. Los avisos se entregan en la sección de notificaciones de la cuenta, sin correo ni reserva automática.

### Avisos y confirmaciones compartidas

El Tag Helper de `body` incluye `_Feedback` una vez por documento. Usá `TempData["Mensaje"]` para éxitos, `TempData["Aviso"]` para información y `TempData["Error"]` para errores. Los mensajes se muestran como texto. Los éxitos se ocultan a los seis segundos y el temporizador se pausa con el puntero, el foco o la pestaña oculta. Los demás avisos se descartan manualmente. Desde JavaScript se puede emitir el evento `rageshit:toast` en `document` con `detail.message` y `detail.kind` (`success`, `info` o `error`).

Para confirmar una acción, agregá `data-confirm` con la explicación y `data-accept` con el nombre de la acción al formulario. Usá `data-danger` si es destructiva. El diálogo permite volver con Escape y conserva la validación del formulario. El checkout consulta `/Compra/Cotizar` antes de habilitar la confirmación. El servidor sigue validando la compra al crear el pedido.

### Navegación administrativa

El menú agrupa operación, catálogo y gestión. Ctrl+K o Cmd+K abre el buscador de secciones. Las flechas recorren los resultados y Escape cierra el diálogo. En celular, abrí el menú desde la barra superior. Los filtros de listados se despliegan con Buscar y filtrar.

El resumen permite actualizar visitantes y carritos sin recargar. Los demás indicadores se consultan al cargar la página. Cada vista usa los mismos permisos que las rutas protegidas. Las reservas vencidas se excluyen de los contadores de pendientes incluso antes de la siguiente liberación automática.

Con permiso de Rentabilidad, `/Rentabilidad/Informe` muestra el período seleccionado en hora de Costa Rica y lo compara con el anterior de igual duración. El filtro por marca excluye los gastos generales. Las descargas además requieren Reportes. El endpoint JSON `/Rentabilidad` sigue disponible.

En Inventario, el botón Costo requiere acceso adicional a Rentabilidad. El diálogo consulta el historial y guarda el costo unitario de adquisición en CRC. Usá punto o coma decimal, sin separadores de miles y con un máximo de dos decimales. El historial se presenta en hora de Costa Rica.

### Operación y cuenta del equipo

Gastos permite registrar y anular egresos con motivo. El registro del gasto no mueve efectivo y puede vincularse al egreso de caja. Auditoría muestra hasta 100 eventos por página. Mi seguridad permite configurar el segundo factor y guardar los códigos de recuperación al activarlo. Roles y permisos permanece reservado al propietario. Cada opción conserva el control de permisos en el servidor.

En Inventario, Variantes ofrece las etiquetas de barras y QR. En Venta presencial, un lector que emule teclado puede ingresar el código y Enter. La cantidad se acumula hasta el menor entre 100 y la disponibilidad mostrada. SQL vuelve a verificar las existencias al confirmar.

El carrito lateral consulta el estado de la sesión y los cambios de cantidad actualizan el contenido sin navegar. El checkout valida el cupón al aplicarlo y antes de confirmar. La página de reserva usa la hora del servidor para calcular el tiempo restante. Para habilitar la copia de SINPE configurá `Contacto__Sinpe` con los ocho dígitos de la cuenta de cobro. El monto de Uber Flash excluye el envío.

### Beneficios de clientes y análisis comercial

La migración 36 habilita /Beneficios. El saldo incluye el historial de pedidos web pagados o entregados de la cuenta. Cada ₡1 000 acumulados en prendas después de descuentos genera un punto. El envío queda fuera. Los niveles Plata y Oro se alcanzan con 100 y 250 puntos ganados.

El canje está deshabilitado de forma predeterminada. Para activarlo, configurá Fidelidad__PremioPor100Puntos con el valor entero en colones del cupón de un solo uso. Solo sirve para el titular. Reintentar la misma operación devuelve el mismo código. El panel conserva los canjes como registros de solo lectura. La cuenta también permite administrar recordatorios del carrito y avisos de reposición.

En /Rentabilidad/Informe el porcentaje pagado usa todos los pedidos web creados durante el período y su estado actual. Los ingresos diarios se asignan por fecha de venta o pago en Costa Rica. El listado sin ventas utiliza existencias actuales y respeta la marca seleccionada.

### Ficha de producto

La guía reúne las medidas reales y la guía configurada cuando existen. Incluye instrucciones para comparar el calce y funciona como sección desplegable sin JavaScript. Con varias variantes se pueden filtrar talla y color. Las recomendaciones requieren stock y priorizan categoría, marca y cercanía de precio.

### Vista rápida del catálogo

El botón de cada tarjeta consulta /Compra/VistaRapida/{id} al abrirse. Solo se muestran productos activos y publicados. La selección de talla y color es obligatoria para agregar una unidad. El servidor vuelve a validar disponibilidad al enviar el formulario. Cerrar el diálogo conserva la búsqueda y la posición. Si falla la consulta, queda un enlace a la ficha completa.

### Navegación del catálogo

La búsqueda y el orden se mantienen visibles. Más filtros permite seleccionar marca, talla, color, precios y otras características. Cada etiqueta quita un filtro y vuelve a la primera página conservando el resto. Las búsquedas y los listados ordenados muestran los resultados en el orden de la consulta, sin intercalar colecciones de portada.

## RAGESHIT

La instalación nueva usa una sola marca con identificador 2. El catálogo conserva los identificadores existentes de productos y variantes. La portada recupera la introducción de la bandera, el logo 3D y las escenas de la colección al desplazarse. Three.js 0.160.0 se sirve localmente. Abrí /?intro=full para repetir la introducción. El panel mantiene la operación de inventario bajo la marca propia.

La cuenta reúne pedidos, avisos, favoritos, beneficios, direcciones y perfil. Si falla el servicio de ubicaciones, el formulario permite escribir la provincia, el cantón y el distrito. La reserva muestra el monto para SINPE, separa Uber Flash del importe de prendas y deja de ofrecer el pago al vencer. El teléfono SINPE solo aparece si se configuró Contacto__Sinpe con ocho dígitos.

En bases existentes, comprobá que el historial DbUp esté en dbo.RageshitMigraciones antes de aplicar scripts. La conversión de la base local fue una operación única y no se repite en instalaciones nuevas. El cambio de identificadores afecta a los secretos de desarrollo y al propósito de protección TOTP. Antes de actualizar otro ambiente, conservá su configuración y planificá la migración de los factores activos.

## Modelos 3D de las prendas

En Inventario, elegí Modelo 3D o abrí Agregar producto. En la sección 05 podés elegir un GLB 2.0 de hasta 20 MB con texturas incluidas, girarlo y guardar la prenda. La primera foto de la galería se usa como portada. El modelo conserva los colores de su textura.

Respaldá la carpeta de contenido `Web/App_Data/Modelos` junto con la base de datos. Cada archivo se llama `<ProductoId>.glb`. La carpeta se excluye de Git. Al publicar, montá almacenamiento persistente con permisos de lectura y escritura para la aplicación y restaurá los archivos con los mismos identificadores de producto. Si hay varias instancias, compartí esa carpeta entre ellas. La vista pública requiere una prenda activa y publicada. Para ver modelos de borradores se necesita el permiso de Inventario.

La hoodie original también está en `Web/Assets/hoodie-v2.glb`. En una instalación nueva se puede asignar desde el editor. Reemplazar o quitar el modelo actualiza el archivo de la carpeta de modelos al guardar el producto.
