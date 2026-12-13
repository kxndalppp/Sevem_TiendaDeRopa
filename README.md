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
5. `BaseDeDatos/tienda_db_05_whatsapp_pagos.sql`
6. `BaseDeDatos/tienda_db_06_panel_admin.sql`

Si la base ya existía y ejecutaste los scripts anteriores, aplicá `tienda_db_05_whatsapp_pagos.sql` si aún no lo hiciste y después `tienda_db_06_panel_admin.sql` para agregar borradores y destacados. Si Uber todavía muestra que falta una tarifa, confirmá que el script 05 se ejecutó en la misma base de datos configurada en la aplicación.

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

En cada producto podés guardar hasta 10 URLs de imágenes y reordenarlas con las flechas; el orden define la galería de la ficha. También podés guardar productos como borrador y publicar o destacar productos desde su edición. Los borradores no se muestran ni se pueden comprar. Para Azure, alojá las imágenes en Azure Blob Storage y guardá sus URLs aquí; no dependas del disco local de App Service.

La navegación del panel incluye una bandeja de pedidos con filtros por estado, entrega, fechas y búsqueda por número de pedido, cliente, teléfono o guía; cada pedido tiene un acceso al seguimiento privado. En pedidos pagados/entregados podés abrir mensajes prellenados de WhatsApp para avisar aprobación del pago, despacho (incluye guía y seguimiento) o entrega. Estos mensajes no se envían automáticamente: se abren en WhatsApp para que los revises y envíes.

El inventario permite filtrar por marca/publicación y texto, reactivar productos desactivados y duplicarlos como borradores con fotos y variantes copiadas a stock cero. Revisá y publicá la copia luego de completar sus datos. Desde **Venta presencial** en la barra lateral, registrá las prendas vendidas en persona y elegí efectivo o SINPE; el sistema guarda la venta mediante `dbo.sp_VentaPersona`, usa los precios de la base de datos, descuenta el mismo inventario y deja que el trigger registre el movimiento. Si el stock cambió mientras registrabas la venta, no se guarda una venta parcial y podés revisar las cantidades. El reporte de ingresos por período/marca incluye pedidos web aprobados y ventas presenciales (ingresos por prendas, sin costo de envío). El resumen alerta sobre reservas con 10 minutos o menos y pedidos sin procesar o despachar durante más de 24 horas.

El panel se abre desde el enlace **Administración** de la tienda y mantiene su navegación fija a la izquierda. El resumen muestra ventas de los últimos 7 días, alertas de variantes con 2 unidades o menos, reservas cancelables, pedidos por enviar y actividad en vivo. Los visitantes son navegadores anónimos activos durante los últimos 5 minutos; los carritos con prendas se consideran activos durante 30 minutos. El panel refresca estas dos métricas cada 5 minutos. No se guarda la IP ni historial de navegación; el conteo usa una cookie aleatoria y memoria del proceso, por lo que se reinicia al reciclar la aplicación y representa la instancia que atendió cada visita.

Para direcciones de Correos, los selectores de provincia, cantón y distrito cargan los datos públicos de Costa Rica desde `ubicaciones.paginasweb.cr`; se requiere conexión a Internet para cargar estas listas. Uber Flash no requiere completar dirección en el checkout porque se coordina por WhatsApp.

## Pagos SINPE por WhatsApp

Después de confirmar el pedido, el cliente usa el botón de WhatsApp (506 6070-4617), envía el mensaje prellenado con el número de pedido y adjunta manualmente la imagen del comprobante. No se reciben archivos ni referencias SINPE dentro de la tienda. El stock se reserva 30 minutos; los pedidos que no se aprueban dentro de ese plazo se cancelan y liberan el inventario cuando llega una nueva solicitud.

En **Panel → Pagos por verificar**, verificá el pago recibido por WhatsApp antes de aprobar el pedido. También podés cancelar el pedido para liberar el stock. Los registros históricos de comprobantes existentes en la base de datos se conservan, pero ya no se usan para nuevas compras.

## Envíos y seguimiento

En **Panel → Gestionar envíos y seguimiento**, registrá manualmente el número de guía cuando el pedido esté pagado y despachado. Después podés marcarlo como entregado. El cliente consulta el estado y la guía desde el enlace privado que recibe al crear el pedido; debe guardarlo y no compartirlo. Uber Flash se coordina por WhatsApp y su costo se acuerda directamente, por lo que no se incluye en el total mostrado en checkout. No hay integración automática con Correos ni Uber Flash: los estados se actualizan desde el panel.

## Estado

Implementado: portada con accesos visuales a Sevem y rag3sh!t, catálogo con filtro por marca, búsqueda y orden por precio, fichas de producto con descripción y galería de hasta 10 imágenes, borradores y productos destacados, gestión de productos, variantes y stock, configuración inicial de administrador, autenticación protegida, historial, carrito de invitado con ajuste de cantidades validado contra stock, checkout, reserva de stock por 30 minutos, aprobación manual de pagos SINPE recibidos por WhatsApp y registro manual de guía/entrega con seguimiento privado del pedido. El panel incluye gestión filtrable de pedidos, reporte de ventas por fechas y marca, productos más vendidos y alertas de pedidos atrasados/reservas próximas a vencer.

También hay una página de ayuda con preguntas frecuentes y datos de contacto opcionales mediante `Contacto:WhatsApp` y `Contacto:Correo` en la configuración (`Contacto__WhatsApp` y `Contacto__Correo` como variables de entorno). El panel muestra pagos por verificar, reservas, pagos por enviar, stock bajo y ventas aprobadas. En checkout, Correos muestra la tarifa GAM/fuera de GAM; Uber Flash se coordina por WhatsApp y el envío se cotiza aparte.

Pendiente: automatizar notificaciones al cliente y/o integrar el seguimiento directamente con los transportistas, si se desea.
