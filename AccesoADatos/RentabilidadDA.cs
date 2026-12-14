using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;
using System.Data;

namespace AccesoADatos;

public sealed class RentabilidadDA(string conexion) : IRentabilidadDA
{
    public async Task RegistrarCostoAsync(int productoId, decimal costo, int administradorId)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("dbo.sp_RegistrarCosto", new { productoId, costo, administradorId },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<HistorialProducto?> HistorialAsync(int productoId)
    {
        using var db = new SqlConnection(conexion);
        using var lector = await db.QueryMultipleAsync("""
            SELECT Precio,CostoAdquisicion FROM dbo.Productos WHERE ProductoId=@productoId;
            SELECT TOP (100) FechaUtc,Anterior,Nuevo,CAST(NULL AS int) AdministradorId
            FROM dbo.HistorialPrecios WHERE ProductoId=@productoId ORDER BY CambioId DESC;
            SELECT TOP (100) FechaUtc,Anterior,Nuevo,AdministradorId
            FROM dbo.HistorialCostos WHERE ProductoId=@productoId ORDER BY CambioId DESC;
            """, new { productoId });
        var actual = await lector.ReadSingleOrDefaultAsync<ProductoConCosto>();
        if (actual is null) return null;
        return new(actual.Precio, actual.CostoAdquisicion, (await lector.ReadAsync<CambioValor>()).AsList(),
            (await lector.ReadAsync<CambioValor>()).AsList());
    }

    private sealed record ProductoConCosto(decimal Precio, decimal? CostoAdquisicion);

    public async Task<ReporteRentabilidad> ReporteAsync(DateTime desde, DateTime hasta, int? marcaId)
    {
        var inicioUtc = desde.AddHours(6);
        var finUtc = hasta.AddDays(1).AddHours(6);
        var previoUtc = inicioUtc - (finUtc - inicioUtc);
        using var db = new SqlConnection(conexion);
        using var lector = await db.QueryMultipleAsync("""
            SELECT CASE WHEN Fecha < @desde THEN 'Anterior' ELSE 'Actual' END Periodo,
                   Tipo,DocumentoId,ProductoId,Producto,MarcaId,Marca,CategoriaId,Categoria,Talla,
                   Cantidad,Importe,Costo
            INTO #ventas
            FROM dbo.fn_VentasPrendas(@previoUtc,@finUtc)
            WHERE @marcaId IS NULL OR MarcaId=@marcaId;

            SELECT CASE WHEN GROUPING(ProductoId)=0 THEN 'Producto' WHEN GROUPING(MarcaId)=0 THEN 'Marca'
                        WHEN GROUPING(CategoriaId)=0 THEN 'Categoria' WHEN GROUPING(Talla)=0 THEN 'Talla'
                        WHEN GROUPING(Tipo)=0 THEN 'Canal' ELSE Periodo END Grupo,
                   COALESCE(ProductoId,MarcaId,CategoriaId) Id,
                   COALESCE(Producto,Marca,Categoria,Talla,Tipo,Periodo) Nombre,
                   COUNT(DISTINCT CONCAT(Tipo,':',DocumentoId)) Transacciones,
                   SUM(CONVERT(bigint,Cantidad)) Unidades, SUM(Importe) Ingresos,
                   SUM(CASE WHEN Costo IS NULL THEN CONVERT(bigint,Cantidad) ELSE 0 END) UnidadesSinCosto,
                   SUM(COALESCE(Costo,0)) CostoRegistrado
            FROM #ventas
            GROUP BY Periodo, GROUPING SETS ((),(ProductoId,Producto),(MarcaId,Marca),
                (CategoriaId,Categoria),(Talla),(Tipo))
            HAVING Periodo='Actual' OR GROUPING_ID(ProductoId,MarcaId,CategoriaId,Talla,Tipo)=31
            ORDER BY Grupo,Ingresos DESC,Nombre;

            SELECT COALESCE(SUM(CONVERT(bigint,v.Stock)),0) Unidades,
                   COALESCE(SUM(CASE WHEN p.CostoAdquisicion IS NULL THEN CONVERT(bigint,v.Stock) ELSE 0 END),0) UnidadesSinCosto,
                   COALESCE(SUM(v.Stock*p.CostoAdquisicion),0) CostoRegistrado,
                   COALESCE(SUM(v.Stock*p.Precio),0) ValorDeVenta
            FROM dbo.Variantes v JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
            WHERE @marcaId IS NULL OR p.MarcaId=@marcaId;
            """, new { desde, previoUtc, finUtc, marcaId });
        var filas = (await lector.ReadAsync<MetricasVenta>()).AsList();
        MetricasVenta Total(string periodo) => filas.SingleOrDefault(x => x.Grupo == periodo)
            ?? new() { Grupo = periodo, Nombre = periodo };
        return new(desde, hasta, Total("Actual"), Total("Anterior"),
            filas.Where(x => x.Grupo is not ("Actual" or "Anterior")).ToList(),
            await lector.ReadSingleAsync<ValorInventario>());
    }
}
