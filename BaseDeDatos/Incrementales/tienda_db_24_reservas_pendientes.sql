-- La liberación de reservas consulta este rango cada minuto y al comprar.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Pedidos')
               AND name = 'IX_Pedidos_Pendientes_VenceEn')
    CREATE INDEX IX_Pedidos_Pendientes_VenceEn ON dbo.Pedidos(VenceEn)
    WHERE Estado = 'Pendiente';
