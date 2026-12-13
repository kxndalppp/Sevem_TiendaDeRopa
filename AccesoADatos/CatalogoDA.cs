using System.Data;
using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public class CatalogoDA(string conexion) : ICatalogoDA
{
    public async Task<IEnumerable<ProductoCatalogo>> Listar(int? marcaId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_LiberarPedidosVencidos", commandType: CommandType.StoredProcedure);
        return await db.QueryAsync<ProductoCatalogo>("""
            SELECT p.ProductoId, m.Nombre AS Marca, p.Nombre, p.Precio,
                   ISNULL((SELECT SUM(Stock) FROM dbo.Variantes v WHERE v.ProductoId = p.ProductoId), 0) AS Stock,
                   (SELECT TOP 1 Url FROM dbo.ProductoImagenes i
                    WHERE i.ProductoId = p.ProductoId ORDER BY Orden) AS Imagen
            FROM dbo.Productos p
            JOIN dbo.Marcas m ON m.MarcaId = p.MarcaId
            WHERE p.Activo = 1 AND (@marcaId IS NULL OR p.MarcaId = @marcaId)
            ORDER BY p.ProductoId DESC
            """, new { marcaId });
    }
}
