-- Ejecutar una sola vez después de tienda_db_19_administracion_completa.sql.
USE TiendaRopa;
GO

IF OBJECT_ID(N'dbo.PreguntasFrecuentes', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.PreguntasFrecuentes (
		PreguntaId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PreguntasFrecuentes PRIMARY KEY,
		Pregunta NVARCHAR(200) NOT NULL,
		Respuesta NVARCHAR(4000) NOT NULL,
		Orden INT NOT NULL CONSTRAINT DF_PreguntasFrecuentes_Orden DEFAULT(0),
		Activa BIT NOT NULL CONSTRAINT DF_PreguntasFrecuentes_Activa DEFAULT(1),
		CreadaEnUtc DATETIME2 NOT NULL CONSTRAINT DF_PreguntasFrecuentes_CreadaEnUtc DEFAULT(SYSUTCDATETIME())
	);
	CREATE INDEX IX_PreguntasFrecuentes_ActivaOrden ON dbo.PreguntasFrecuentes(Activa, Orden, PreguntaId);
END;
GO

IF OBJECT_ID(N'dbo.PaginasInformativas', N'U') IS NULL
BEGIN
	CREATE TABLE dbo.PaginasInformativas (
		Clave NVARCHAR(30) NOT NULL CONSTRAINT PK_PaginasInformativas PRIMARY KEY,
		Titulo NVARCHAR(120) NOT NULL,
		Contenido NVARCHAR(MAX) NOT NULL,
		Activa BIT NOT NULL CONSTRAINT DF_PaginasInformativas_Activa DEFAULT(0),
		ActualizadaEnUtc DATETIME2 NOT NULL CONSTRAINT DF_PaginasInformativas_ActualizadaEnUtc DEFAULT(SYSUTCDATETIME())
	);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PreguntasFrecuentes)
BEGIN
	INSERT INTO dbo.PreguntasFrecuentes(Pregunta, Respuesta, Orden, Activa) VALUES
	(N'¿Cómo compro una prenda?', N'Elegí talla y color, agregá la prenda al carrito y completá el checkout con tus datos y zona de envío.', 1, 1),
	(N'¿Cómo funciona la reserva?', N'Al confirmar el pedido, el stock se aparta durante 30 minutos. Dentro de ese plazo enviá por WhatsApp el comprobante SINPE y adjuntá la imagen en el chat.', 2, 1),
	(N'¿Cómo pago con SINPE Móvil?', N'Después de confirmar el pedido, usá el enlace de WhatsApp de la confirmación y adjuntá manualmente la imagen del comprobante. El pago queda en revisión hasta su aprobación; la tienda no recibe la imagen dentro del sitio.', 3, 1),
	(N'¿Qué pasa si no envío el comprobante a tiempo?', N'La reserva vence después de 30 minutos y el stock se libera automáticamente.', 4, 1),
	(N'¿Qué métodos de entrega ofrecen?', N'La tienda permite Correos de Costa Rica y Uber Flash según la zona y tarifa configuradas por la administración.', 5, 1),
	(N'¿Cómo sigo mi pedido?', N'Iniciá sesión para ver tus pedidos y su seguimiento desde Mi cuenta. Si compraste como invitado, usá el enlace privado de confirmación que recibiste al crear el pedido.', 6, 1);
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PaginasInformativas WHERE Clave = N'cambios')
	INSERT INTO dbo.PaginasInformativas(Clave, Titulo, Contenido, Activa)
	VALUES (N'cambios', N'Cambios y devoluciones', N'PÁGINA PENDIENTE DE COMPLETAR POR LA TIENDA.' + NCHAR(10) + NCHAR(10) + N'Definí aquí las condiciones reales de cambios y devoluciones, incluyendo los plazos, el estado del producto requerido, el canal de solicitud, quién cubre los costos de envío y cómo se gestionan los reembolsos. No publiques esta página hasta revisar el texto con la persona responsable y verificar que respete la normativa vigente.', 0);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PaginasInformativas WHERE Clave = N'terminos')
	INSERT INTO dbo.PaginasInformativas(Clave, Titulo, Contenido, Activa)
	VALUES (N'terminos', N'Términos y condiciones', N'PÁGINA PENDIENTE DE COMPLETAR POR LA TIENDA.' + NCHAR(10) + NCHAR(10) + N'Revisá y completá las condiciones comerciales, precios e impuestos, existencias, métodos y plazos de pago, entregas y sus costos, cancelaciones, garantías, uso del sitio y canales de atención. Asegurate de que el texto sea consistente con la operación real y la normativa vigente antes de publicarlo.', 0);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PaginasInformativas WHERE Clave = N'privacidad')
	INSERT INTO dbo.PaginasInformativas(Clave, Titulo, Contenido, Activa)
	VALUES (N'privacidad', N'Política de privacidad', N'PÁGINA PENDIENTE DE COMPLETAR POR LA TIENDA.' + NCHAR(10) + NCHAR(10) + N'Documentá qué datos personales recoge la tienda y para qué los utiliza; los proveedores que los procesan; los plazos y criterios de conservación; las medidas y canales de seguridad; cómo ejercer derechos, corregir o eliminar datos; y un contacto responsable de privacidad. Revisá que el contenido refleje la operación y la normativa aplicable antes de publicarlo.', 0);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PaginasInformativas WHERE Clave = N'guia-tallas')
	INSERT INTO dbo.PaginasInformativas(Clave, Titulo, Contenido, Activa)
	VALUES (N'guia-tallas', N'Guía de tallas', N'Las medidas son una referencia general en centímetros; la caída puede variar según la prenda y el corte. Si tenés dudas sobre el calce, consultá a la tienda antes de comprar.' + NCHAR(10) + NCHAR(10) + N'Talla XS: pecho 82–86 cm; cintura 62–66 cm; cadera 86–90 cm.' + NCHAR(10) + N'Talla S: pecho 87–91 cm; cintura 67–71 cm; cadera 91–95 cm.' + NCHAR(10) + N'Talla M: pecho 92–96 cm; cintura 72–76 cm; cadera 96–100 cm.' + NCHAR(10) + N'Talla L: pecho 97–102 cm; cintura 77–82 cm; cadera 101–106 cm.' + NCHAR(10) + N'Talla XL: pecho 103–108 cm; cintura 83–88 cm; cadera 107–112 cm.', 1);
GO
