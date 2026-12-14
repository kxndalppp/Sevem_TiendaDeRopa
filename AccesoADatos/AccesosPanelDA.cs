using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class AccesosPanelDA(string conexion) : IAccesosPanelDA
{
    private const string Consulta = """
        SELECT p.UsuarioId,p.Perfil,p.Concedidos,p.Denegados,u.Nombre
        FROM dbo.PerfilesPanel p JOIN dbo.Usuarios u ON u.UsuarioId=p.UsuarioId
        WHERE u.Rol='Admin' AND u.Suspendida=0
        """;

    public async Task<PerfilPanel?> BuscarAsync(int id)
    {
        using var db = new SqlConnection(conexion);
        var fila = await db.QuerySingleOrDefaultAsync<(int Id,string Perfil,string Concedidos,string Denegados,Guid? Version)>("""
            SELECT p.UsuarioId,p.Perfil,p.Concedidos,p.Denegados,p.VersionAcceso
            FROM dbo.PerfilesPanel p JOIN dbo.Usuarios u ON u.UsuarioId=p.UsuarioId
            WHERE u.Rol='Admin' AND u.Suspendida=0 AND p.UsuarioId=@id
            """, new { id });
        return fila.Id == 0 ? null : new PerfilPanel(fila.Id,fila.Perfil,fila.Concedidos,fila.Denegados)
            { VersionAcceso = fila.Version };
    }

    public async Task<IEnumerable<PerfilPanel>> ListarAsync()
    {
        using var db = new SqlConnection(conexion);
        var filas = await db.QueryAsync<(int Id,string Perfil,string Concedidos,string Denegados,string Nombre)>(
            Consulta+" ORDER BY p.UsuarioId");
        return filas.Select(f => new PerfilPanel(f.Id,f.Perfil,f.Concedidos,f.Denegados) { Nombre=f.Nombre });
    }

    public async Task<bool> ActualizarAsync(int propietario, PerfilPanel perfil)
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteAsync("""
            UPDATE p SET Perfil=@Perfil,Concedidos=@Concedidos,Denegados=@Denegados,
                         ModificadoPor=@propietario,ModificadoEnUtc=SYSUTCDATETIME()
            FROM dbo.PerfilesPanel p JOIN dbo.Usuarios u ON u.UsuarioId=p.UsuarioId
            WHERE p.UsuarioId=@UsuarioId AND p.UsuarioId<>@propietario AND u.Rol='Admin'
              AND u.Suspendida=0 AND p.Perfil<>'Propietario'
              AND @Perfil IN ('Administrador','Vendedor','Inventario','Envios')
              AND EXISTS (SELECT 1 FROM dbo.PerfilesPanel a JOIN dbo.Usuarios b ON a.UsuarioId=b.UsuarioId
                  WHERE a.UsuarioId=@propietario AND a.Perfil='Propietario' AND b.Rol='Admin' AND b.Suspendida=0);
            """, new { propietario, perfil.UsuarioId, perfil.Perfil, perfil.Concedidos, perfil.Denegados }) == 1;
    }
}
