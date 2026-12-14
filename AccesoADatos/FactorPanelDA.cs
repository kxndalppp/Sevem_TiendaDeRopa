using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class FactorPanelDA(string conexion) : IFactorPanelDA
{
    public async Task<FactorPanel?> ObtenerAsync(int usuarioId)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<FactorPanel>("""
            SELECT p.VersionAcceso,p.SecretoProtegido,
                   (SELECT COUNT(*) FROM dbo.RecuperacionPanel r WHERE r.UsuarioId=p.UsuarioId) CodigosRestantes
            FROM dbo.PerfilesPanel p JOIN dbo.Usuarios u ON u.UsuarioId=p.UsuarioId
            WHERE p.UsuarioId=@usuarioId AND u.Rol='Admin' AND u.Suspendida=0;
            """,new { usuarioId });
    }

    public async Task<bool> ActivarAsync(int usuarioId, Guid? version, string secreto, long paso, byte[][] huellas)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        var filas = await db.ExecuteAsync("""
            UPDATE dbo.PerfilesPanel SET SecretoProtegido=@secreto, UltimoPaso=@paso, VersionAcceso=NEWID()
            WHERE UsuarioId=@usuarioId AND SecretoProtegido IS NULL
              AND (VersionAcceso=@version OR (VersionAcceso IS NULL AND @version IS NULL));
            """,new { usuarioId, version, secreto, paso }, tx);
        if (filas != 1) return false;
        await db.ExecuteAsync("INSERT dbo.RecuperacionPanel(UsuarioId,Huella) VALUES (@usuarioId,@huella)",
            huellas.Select(huella => new { usuarioId, huella }),tx);
        tx.Commit();
        return true;
    }

    public async Task<bool> ConsumirAsync(int usuarioId, Guid version, long? paso, byte[]? huella, bool desactivar)
    {
        using var db = new SqlConnection(conexion);
        await db.OpenAsync();
        using var tx = db.BeginTransaction();
        // Serializar también la recuperación para no aceptar dos veces el mismo código.
        var filas = await db.ExecuteAsync("""
            UPDATE dbo.PerfilesPanel SET UltimoPaso=COALESCE(@paso,UltimoPaso)
            WHERE UsuarioId=@usuarioId AND VersionAcceso=@version AND SecretoProtegido IS NOT NULL
              AND (@paso IS NULL OR UltimoPaso<@paso);
            """,new { usuarioId, version, paso },tx);
        if (filas != 1) return false;
        if (paso is null && (huella is null || await db.ExecuteAsync(
            "DELETE dbo.RecuperacionPanel WHERE UsuarioId=@usuarioId AND Huella=@huella",
            new { usuarioId, huella },tx) != 1)) return false;
        if (desactivar)
            await db.ExecuteAsync("""
                UPDATE dbo.PerfilesPanel SET SecretoProtegido=NULL, UltimoPaso=NULL, VersionAcceso=NEWID()
                WHERE UsuarioId=@usuarioId;
                DELETE dbo.RecuperacionPanel WHERE UsuarioId=@usuarioId;
                """,new { usuarioId },tx);
        tx.Commit();
        return true;
    }
}
