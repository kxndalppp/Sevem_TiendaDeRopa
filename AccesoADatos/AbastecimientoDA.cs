using System.Data;
using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class AbastecimientoDA(string conexion) : IAbastecimientoDA
{
    public async Task<IEnumerable<Proveedor>> ProveedoresAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<Proveedor>("SELECT ProveedorId,Nombre,Contacto,Activo FROM dbo.Proveedores ORDER BY Nombre");
    }

    public async Task<int?> GuardarProveedorAsync(Proveedor proveedor)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<int?>(proveedor.ProveedorId == 0
            ? "INSERT dbo.Proveedores(Nombre,Contacto,Activo) OUTPUT inserted.ProveedorId VALUES(@Nombre,@Contacto,@Activo)"
            : "UPDATE dbo.Proveedores SET Nombre=@Nombre,Contacto=@Contacto,Activo=@Activo OUTPUT inserted.ProveedorId WHERE ProveedorId=@ProveedorId",
            proveedor);
    }

    public async Task<ResultadoRecepcion> RecibirAsync(Recepcion compra, int administradorId)
    {
        var filas = new DataTable();
        filas.Columns.Add("VarianteId", typeof(int));
        filas.Columns.Add("Cantidad", typeof(int));
        filas.Columns.Add("CostoUnitario", typeof(decimal));
        foreach (var linea in compra.Lineas)
            filas.Rows.Add(linea.VarianteId, linea.Cantidad, linea.CostoUnitario);
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<ResultadoRecepcion>("dbo.sp_RecibirMercancia",
            new { compra.ProveedorId, compra.Referencia, administradorId, Lineas = filas.AsTableValuedParameter("dbo.LineasRecepcion") },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<IEnumerable<CompraMercancia>> ComprasAsync(int? proveedorId, int pagina)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<CompraMercancia>("""
            WITH pagina AS (
                SELECT CompraId,ProveedorId,Referencia,RecibidaEnUtc,AdministradorId FROM dbo.ComprasMercancia
                WHERE @proveedorId IS NULL OR ProveedorId=@proveedorId
                ORDER BY CompraId DESC OFFSET @inicio ROWS FETCH NEXT 50 ROWS ONLY
            )
            SELECT c.CompraId,c.ProveedorId,p.Nombre Proveedor,c.Referencia,c.RecibidaEnUtc,c.AdministradorId,
                   SUM(d.Cantidad) Unidades,SUM(d.Cantidad*d.CostoUnitario) Total
            FROM pagina c JOIN dbo.Proveedores p ON p.ProveedorId=c.ProveedorId
            JOIN dbo.CompraMercanciaDetalle d ON d.CompraId=c.CompraId
            GROUP BY c.CompraId,c.ProveedorId,p.Nombre,c.Referencia,c.RecibidaEnUtc,c.AdministradorId
            ORDER BY c.CompraId DESC
            """, new { proveedorId, inicio = (pagina-1)*50 });
    }

    public async Task<IEnumerable<LineaRecepcion>> DetalleAsync(int compraId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<LineaRecepcion>("""
            SELECT VarianteId,Cantidad,CostoUnitario FROM dbo.CompraMercanciaDetalle
            WHERE CompraId=@compraId ORDER BY VarianteId
            """, new { compraId });
    }
}
