-- Válido hasta el final de la fecha indicada en Costa Rica. NULL equivale a sin límite.
ALTER TABLE dbo.Cupones ADD
    ValidoHasta date NULL,
    LimiteUsos int NULL CHECK (LimiteUsos > 0),
    LimitePorCliente int NULL CHECK (LimitePorCliente > 0),
    PrimeraCompra bit NOT NULL DEFAULT 0,
    Personalizado bit NOT NULL DEFAULT 0,
    DestinatarioId int NULL REFERENCES dbo.Usuarios(UsuarioId) ON DELETE SET NULL;
GO
-- Personalizado permanece activo si se elimina la cuenta para no convertir el cupón en público.
ALTER TABLE dbo.Cupones ADD CONSTRAINT CK_Cupon_Destinatario CHECK (Personalizado=1 OR DestinatarioId IS NULL);
CREATE INDEX IX_Pedidos_Cupon_Cliente ON dbo.Pedidos(CuponId,UsuarioId) INCLUDE (Estado,VenceEn)
    WHERE CuponId IS NOT NULL;
CREATE INDEX IX_Pedidos_Cliente_Estado ON dbo.Pedidos(UsuarioId,Estado) INCLUDE (VenceEn)
    WHERE UsuarioId IS NOT NULL;
GO
CREATE FUNCTION dbo.fn_CuponDisponible(@CuponId int, @UsuarioId int, @AhoraUtc datetime2)
RETURNS TABLE AS RETURN (
    SELECT c.CuponId, c.Tipo, c.Valor
    FROM dbo.Cupones c
    WHERE c.CuponId=@CuponId AND c.Activo=1
      AND (c.ValidoHasta IS NULL OR c.ValidoHasta>=CONVERT(date,DATEADD(hour,-6,@AhoraUtc)))
      AND (c.Personalizado=0 OR c.DestinatarioId=@UsuarioId)
      AND ((c.Personalizado=0 AND c.PrimeraCompra=0 AND c.LimitePorCliente IS NULL)
           OR EXISTS (SELECT 1 FROM dbo.Usuarios WHERE UsuarioId=@UsuarioId AND Rol='Cliente' AND Suspendida=0))
      AND (c.PrimeraCompra=0 OR NOT EXISTS (
          SELECT 1 FROM dbo.Pedidos WHERE UsuarioId=@UsuarioId AND Estado<>'Cancelado'
            AND (Estado<>'Pendiente' OR VenceEn>=@AhoraUtc)))
      AND (c.LimiteUsos IS NULL OR c.LimiteUsos>(
          SELECT COUNT_BIG(*) FROM dbo.Pedidos WHERE CuponId=c.CuponId AND Estado<>'Cancelado'
            AND (Estado<>'Pendiente' OR VenceEn>=@AhoraUtc)))
      AND (c.LimitePorCliente IS NULL OR c.LimitePorCliente>(
          SELECT COUNT_BIG(*) FROM dbo.Pedidos WHERE CuponId=c.CuponId AND UsuarioId=@UsuarioId AND Estado<>'Cancelado'
            AND (Estado<>'Pendiente' OR VenceEn>=@AhoraUtc)))
);
GO
ALTER PROCEDURE dbo.sp_CrearPedido
	@UsuarioId INT = NULL,
	@NombreCliente NVARCHAR(100),
	@Telefono VARCHAR(20),
	@Correo NVARCHAR(150) = NULL,
	@MetodoEntrega VARCHAR(10),
	@Direccion NVARCHAR(400),
	@ZonaId INT,
	@Items dbo.ItemsPedido READONLY,
	@CodigoCupon VARCHAR(30) = NULL,
	@IntentoId UNIQUEIDENTIFIER
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;
	EXEC dbo.sp_LiberarPedidosVencidos;
	IF NOT EXISTS (SELECT 1 FROM @Items) THROW 50001, 'El pedido no tiene prendas.', 1;

	DECLARE @Envio DECIMAL(10,2), @ZonaGuardada INT = NULLIF(@ZonaId, 0);
	IF @MetodoEntrega = 'Correos'
	BEGIN
		SELECT @Envio = Tarifa FROM dbo.ZonasEnvio WHERE ZonaId = @ZonaGuardada;
		IF @Envio IS NULL THROW 50004, 'La zona no tiene tarifa definida.', 1;
	END
	ELSE IF @MetodoEntrega = 'UberFlash'
	BEGIN
		SET @Envio = 0;
		SET @ZonaGuardada = NULL;
	END
	ELSE
		THROW 50009, 'El método de entrega no es válido.', 1;

	DECLARE @CuponId INT = NULL, @TipoCupon VARCHAR(12), @ValorCupon DECIMAL(10,2),
			@Subtotal DECIMAL(12,2), @Descuento DECIMAL(10,2) = 0;

	BEGIN TRAN;
	-- Serializar solo las confirmaciones del mismo intento.
	DECLARE @Recurso NVARCHAR(80) = CONCAT('checkout:', CONVERT(VARCHAR(36), @IntentoId)), @Resultado INT;
	IF @IntentoId IS NULL THROW 50122, 'Falta el intento de compra.', 1;
	EXEC @Resultado = sys.sp_getapplock @Resource = @Recurso, @LockMode = 'Exclusive', @LockTimeout = 10000;
	IF @Resultado < 0 THROW 50123, 'No se pudo confirmar el intento.', 1;
	IF EXISTS (SELECT 1 FROM dbo.Pedidos WHERE IntentoId = @IntentoId)
	BEGIN
		SELECT PedidoId, Codigo, VenceEn, Descuento, CAST(1 AS bit) AS Repetido
		FROM dbo.Pedidos WHERE IntentoId = @IntentoId
		  AND (UsuarioId = @UsuarioId OR (UsuarioId IS NULL AND @UsuarioId IS NULL));
		IF @@ROWCOUNT = 0 THROW 50122, 'Intento inválido.', 1;
		COMMIT;
		RETURN;
	END;

    -- Dos confirmaciones del mismo cliente, aun con códigos distintos, no pueden ser la primera.
    IF @UsuarioId IS NOT NULL
    BEGIN
        SET @Recurso=CONCAT('cliente-checkout:',@UsuarioId);
        EXEC @Resultado=sys.sp_getapplock @Resource=@Recurso,@LockMode='Exclusive',@LockTimeout=10000;
        IF @Resultado<0 THROW 50123, 'No se pudo confirmar el intento.', 1;
    END;

	-- Otra pestaña o dispositivo puede haber confirmado el carrito entretanto.
	IF @UsuarioId IS NOT NULL AND EXISTS (
		SELECT VarianteId, Cantidad FROM @Items
		EXCEPT
		SELECT VarianteId, Cantidad FROM dbo.CarritoCliente WITH (UPDLOCK, HOLDLOCK)
		WHERE UsuarioId = @UsuarioId
	) THROW 50002, 'El carrito cambió.', 1;

	EXEC sys.sp_set_session_context N'Motivo', N'Pedido web';
	UPDATE v SET Stock = v.Stock - i.Cantidad
	FROM dbo.Variantes v
	JOIN @Items i ON i.VarianteId = v.VarianteId
	JOIN dbo.Productos p WITH (HOLDLOCK) ON p.ProductoId = v.ProductoId AND p.Activo = 1 AND p.Publicado = 1
	WHERE v.Stock >= i.Cantidad;
	IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @Items)
		THROW 50002, 'Alguna prenda ya no está disponible.', 1;

	SELECT @Subtotal = SUM(i.Cantidad * p.Precio)
	FROM @Items i
	JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;

	IF NULLIF(LTRIM(RTRIM(@CodigoCupon)), '') IS NOT NULL
	BEGIN
		SELECT @CuponId = CuponId
        FROM dbo.Cupones WITH (UPDLOCK,HOLDLOCK)
        WHERE Codigo=UPPER(LTRIM(RTRIM(@CodigoCupon)));
        SELECT @TipoCupon=Tipo,@ValorCupon=Valor
        FROM dbo.fn_CuponDisponible(@CuponId,@UsuarioId,SYSUTCDATETIME());
        IF @TipoCupon IS NULL THROW 50010, 'El cupón no está disponible para este pedido.', 1;

        SET @Descuento = CASE WHEN @TipoCupon = 'Porcentaje'
			THEN ROUND(@Subtotal * @ValorCupon / 100, 2)
			ELSE @ValorCupon END;
		IF @Descuento > @Subtotal SET @Descuento = @Subtotal;
	END;

	INSERT INTO dbo.Pedidos (
		UsuarioId, NombreCliente, Telefono, Correo, MetodoEntrega, Direccion,
		CostoEnvio, ZonaId, CuponId, Descuento, IntentoId)
	VALUES (
		@UsuarioId, @NombreCliente, @Telefono, @Correo, @MetodoEntrega, @Direccion,
		@Envio, @ZonaGuardada, @CuponId, @Descuento, @IntentoId);
	DECLARE @Id INT = SCOPE_IDENTITY();
	INSERT INTO dbo.PedidoDetalle (PedidoId, VarianteId, Cantidad, PrecioUnitario)
	SELECT @Id, i.VarianteId, i.Cantidad, p.Precio
	FROM @Items i
	JOIN dbo.Variantes v ON v.VarianteId = i.VarianteId
	JOIN dbo.Productos p ON p.ProductoId = v.ProductoId;
	DELETE c FROM dbo.CarritoCliente c
	JOIN @Items i ON i.VarianteId = c.VarianteId AND i.Cantidad = c.Cantidad
	WHERE c.UsuarioId = @UsuarioId;
	EXEC sys.sp_set_session_context N'Motivo', NULL;
	COMMIT;

	SELECT PedidoId, Codigo, VenceEn, Descuento FROM dbo.Pedidos WHERE PedidoId = @Id;
END
GO
