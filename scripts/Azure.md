# Publicar RAGESHIT en Azure

Destino previsto — App Service Windows con .NET 10, 64 bits y una instancia. Los carritos de invitados usan memoria local y pueden perderse al reiniciar. No escalar horizontalmente sin compartir la sesión.

## Preparar la entrega

Desde la raíz con PowerShell 7 y el SDK .NET 10 o compatible, ejecutar `./scripts/PrepararAzure.ps1`. Cada ejecución genera una carpeta nueva en `artifacts/azure` con RAGESHIT.zip y, si existen, los modelos en Modelos. El ZIP incluye el destinatario público de SINPE. No incluye SQL, credenciales, copias de seguridad ni los GLB de productos. Revisar el contenido antes de subirlo.

## Base de datos

1. Confirmar suscripción, región, presupuesto y qué datos se van a trasladar. Revisar administradores, clientes y pedidos de prueba. Guardar un respaldo antes del traslado.
2. Para conservar el catálogo y sus identificadores, exportar una copia consistente a BACPAC mediante SqlPackage o SSMS e importarla como base nueva en Azure SQL. Mantener ese archivo privado fuera de Git y del ZIP. Corregir incompatibilidades indicadas por la exportación. No ejecutar los scripts de creación sobre una base importada.
3. Verificar migraciones, inventario, procedimientos y permisos de la aplicación en el destino. Dar acceso de red al App Service. Para identidad administrada, habilitarla en App Service y crear su usuario en la base mediante un administrador de Microsoft Entra. Conceder solo los permisos requeridos por las operaciones de la aplicación. Comprobar también la ejecución de dbo.sp_LiberarPedidosVencidos.
4. Antes del cambio definitivo, detener las escrituras de la tienda anterior y sincronizar los últimos datos. Evitar dos tiendas con inventarios divergentes.

## Configurar App Service

- Activar HTTPS Only y Always On en un plan compatible. Mantener el sitio restringido durante las pruebas.
- En las variables de entorno establecer `ASPNETCORE_ENVIRONMENT=Production` y `ConnectionStrings__Tienda`. Ejemplo con identidad administrada del sistema ya autorizada en SQL
  ```
  Server=tcp:<servidor>.database.windows.net,1433;Database=<base>;Authentication=Active Directory Managed Identity;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30
  ```
- Para correos configurar `Email__PublicBaseUrl` con la URL HTTPS definitiva, `Email__SmtpHost`, `Email__SmtpPort`, `Email__EnableSsl`, `Email__FromAddress`, `Email__Username` y `Email__Password`. Para las imágenes de reseñas y banners configurar `BlobStorage__ConnectionString` y `BlobStorage__ContainerName`. Usar referencias de Key Vault para secretos. Establecer `Contacto__WhatsApp` para contacto general. El pago usa `PagoSinpe` por separado.
- Copiar los GLB de Modelos mediante la consola Kudu a `%HOME%\App_Data\Modelos` fuera de wwwroot. Comprobar que cada ID corresponda a la prenda del destino. No reemplazar modelos más recientes. Respaldar esta carpeta por separado.

## Desplegar y verificar

Con Azure CLI autenticada, comprobar primero la suscripción y el sitio de destino. Este comando reemplaza el contenido publicado.

```powershell
az account show --query "{nombre:name,id:id}"
az webapp show --resource-group <grupo> --name <app> --query defaultHostName
az webapp deploy --resource-group <grupo> --name <app> --src-path <ruta-al-zip> --type zip
```

Configurar Health Check en `/healthz`. Debe responder 200 con acceso a Pedidos y 503 si falla la conexión. Verificar la portada, inicio de sesión, panel, catálogo, GLB, carrito, entrega, SINPE y WhatsApp con una reserva controlada. Revisar los registros y la recuperación de contraseña. Habilitar acceso público solo después de validar. Para revertir, conservar el ZIP anterior y verificar compatibilidad con el esquema antes de volver a desplegarlo.
