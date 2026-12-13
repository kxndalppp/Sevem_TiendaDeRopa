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



El campo de imagen acepta una URL. Para Azure, alojá las imágenes en Azure Blob Storage y guardá sus URLs aquí; no dependas del disco local de App Service.

## Estado

Implementado: catálogo con filtro por marca, configuración inicial de administrador, autenticación protegida, gestión de productos, variantes y stock, historial, carrito de invitado, checkout y reserva de stock por 30 minutos.

Pendiente: subida del comprobante SINPE y revisión/aprobación de pedidos desde el panel; luego guía de envío y seguimiento.
