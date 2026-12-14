USE TiendaRopa;
GO
INSERT INTO dbo.Categorias (Nombre) VALUES (N'Camisetas');
DECLARE @c INT = SCOPE_IDENTITY();
INSERT INTO dbo.Productos (MarcaId, CategoriaId, Nombre, Precio) VALUES (2, @c, N'Prenda vintage de prueba', 12000);
INSERT INTO dbo.Variantes (ProductoId, Talla, Color, Stock) VALUES (SCOPE_IDENTITY(), N'M', N'Negro', 1);
INSERT INTO dbo.Productos (MarcaId, CategoriaId, Nombre, Precio) VALUES (2, @c, N'Camiseta de prueba', 15000);
INSERT INTO dbo.Variantes (ProductoId, Talla, Color, Stock) VALUES (SCOPE_IDENTITY(), N'L', N'Blanco', 5);
GO
