# TiendaRopa

Tienda para las marcas Sevem y rag3sh!t, desarrollada con ASP.NET Core MVC (.NET 10), SQL Server y Dapper.

## Requisitos

- .NET 10 SDK
- SQL Server local y SQL Server Management Studio (o una herramienta equivalente)

## Preparar la base de datos

Ejecutá en SQL Server Management Studio, en este orden:

1. `BaseDeDatos/tienda_db.sql`
2. `BaseDeDatos/tienda_db_02.sql`
3. Opcional para datos de prueba: `BaseDeDatos/tienda_db_03_prueba.sql`
4. `BaseDeDatos/tienda_db_04_seguimiento.sql`

Si la base ya existía y ejecutaste los scripts anteriores, ejecutá únicamente `tienda_db_04_seguimiento.sql` para actualizar los procedimientos de envío.

La conexión local se configura en `Web/appsettings.json`. Asegurate de que el servicio de SQL Server esté iniciado.

## Ejecutar localmente

Desde la carpeta del proyecto:

```powershell
dotnet restore .\Web\Web.csproj
dotnet run --project .\Web\Web.csproj
```

Abrí la URL que aparece en la consola. La tienda y el checkout funcionan sin iniciar sesión; el carrito se mantiene en la sesión temporal del navegador.

## Crear el administrador

Antes de publicar en Azure, ejecutá la aplicación localmente y abrí `/Admin/Configurar` desde la misma computadora. El asistente crea la única cuenta administradora inicial, requiere una contraseña de al menos 12 caracteres y luego queda deshabilitado. La contraseña se almacena con el hasher de ASP.NET Core; no se guarda en texto plano.

Después, ingresá en `/Admin/Login`. El panel de administración está en `/Admin/Panel`; sus acciones requieren una sesión con rol `Admin`. El asistente inicial solo acepta conexiones locales para evitar que un visitante de la tienda pública reclame la cuenta.

No publiques la aplicación hasta haber creado y probado la cuenta administradora. En Azure, configurá la cadena `Tienda` como configuración de la aplicación y usá Azure SQL; no subas credenciales al repositorio.

## Panel de inventario

Después de iniciar sesión, abrí `/Admin/Panel`. Desde ahí podés abrir inventario para crear categorías, crear/editar/desactivar productos, administrar tallas, colores y existencias por variante, y consultar el historial de stock (50 movimientos por página). Los productos se desactivan (no se borran) para conservar pedidos e historial. Los cambios de stock quedan registrados por el trigger de SQL Server.

En **Configurar tarifas de envío**, definí una tarifa para cada zona antes de habilitar el checkout. Cuando un cliente confirma el pedido, `sp_CrearPedido` valida el stock y lo aparta durante 30 minutos. No hace falta programar una tarea periódica: los pedidos vencidos se liberan de forma diferida al procesar nuevas solicitudes de catálogo o compras.

El campo de imagen de producto acepta una URL. Para Azure, alojá las imágenes en Azure Blob Storage y guardá sus URLs aquí; no dependas del disco local de App Service.

## Comprobantes SINPE

El cliente puede cargar una referencia y una imagen JPG, PNG o WebP de hasta 5 MB desde la confirmación del pedido. El comprobante se almacena en un contenedor privado y solo un administrador autenticado puede consultarlo desde **Revisar comprobantes SINPE**. Al aprobarlo se marca el pedido como pagado; al rechazarlo se cancela el pedido y se libera el inventario reservado.

Configurá Azure Blob Storage mediante variables de entorno o configuración segura del entorno, nunca guardes secretos en el repositorio:

- `AzureBlobStorage__ServiceUri`: URI de la cuenta, por ejemplo `https://<cuenta>.blob.core.windows.net`. En App Service, habilitá la identidad administrada y asignale el rol **Storage Blob Data Contributor**.
- Para desarrollo local, podés usar `AzureBlobStorage__ConnectionString` en vez de `ServiceUri`; guardala como secreto o variable de entorno, no en `appsettings.json`.
- `AzureBlobStorage__ComprobantesContainer`: opcional; por defecto es `comprobantes`.

El contenedor debe permanecer privado. No se generan enlaces públicos ni SAS; la imagen se transmite mediante una acción protegida por autenticación de administrador.

## Envíos y seguimiento

En **Panel → Gestionar envíos y seguimiento**, registrá manualmente el número de guía cuando el pedido esté pagado y despachado. Después podés marcarlo como entregado. El cliente consulta el estado y la guía desde el enlace privado que recibe al crear el pedido; debe guardarlo y no compartirlo. No hay integración automática con Correos de Costa Rica ni Uber Flash: los estados se actualizan desde el panel.

## Estado

Implementado: catálogo con filtro por marca, configuración inicial de administrador, autenticación protegida, gestión de productos, variantes y stock, historial, carrito de invitado, checkout, reserva de stock por 30 minutos, carga/revisión manual de comprobantes SINPE y registro manual de guía/entrega con seguimiento privado del pedido.

Pendiente: automatizar notificaciones al cliente y/o integrar el seguimiento directamente con los transportistas, si se desea.
