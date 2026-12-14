using Abstracciones;
using Microsoft.Data.SqlClient;
using Dapper;
using System.Data;

namespace AccesoADatos;

public sealed class FidelidadDA(string conexion) : IFidelidadDA
{
    public async Task<BeneficiosCliente?> ConsultarAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        using var reader = await db.QueryMultipleAsync("""
            SELECT CONVERT(bit,IIF(RecordatorioCarritoDesde IS NULL,0,1))
            FROM dbo.Usuarios WHERE UsuarioId=@usuarioId AND Suspendida=0 AND Rol='Cliente';
            SELECT Ganados,Canjeados,Disponibles FROM dbo.fn_SaldoCliente(@usuarioId);
            SELECT c.Codigo,c.Valor,CONVERT(bit,IIF(d.CuponId IS NULL,0,1)) Disponible
            FROM dbo.CanjesCliente r JOIN dbo.Cupones c ON r.CuponId=c.CuponId
            OUTER APPLY dbo.fn_CuponDisponible(c.CuponId,@usuarioId,SYSUTCDATETIME()) d
            WHERE r.UsuarioId=@usuarioId AND c.DestinatarioId=@usuarioId ORDER BY r.CanjeId DESC;
            SELECT a.VarianteId,p.Nombre Producto,v.Talla,v.Color FROM dbo.AvisosReposicion a
            JOIN dbo.Variantes v ON a.VarianteId=v.VarianteId JOIN dbo.Productos p ON p.ProductoId=v.ProductoId
            WHERE a.UsuarioId=@usuarioId AND a.NotificadoEnUtc IS NULL ORDER BY a.CreadoEnUtc DESC;
            """,new { usuarioId });
        var recordatorio = await reader.ReadSingleOrDefaultAsync<bool?>();
        if (!recordatorio.HasValue) return null;
        return new(await reader.ReadSingleAsync<SaldoCliente>(),recordatorio.Value,
            (await reader.ReadAsync<PremioCliente>()).AsList(),(await reader.ReadAsync<EsperaCliente>()).AsList());
    }

    public async Task<string> CanjearAsync(int usuarioId, Guid intentoId, int premio)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleAsync<string>("dbo.sp_CanjearPuntos",new { usuarioId,intentoId,premio },
            commandType:CommandType.StoredProcedure);
    }
}
