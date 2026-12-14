using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public sealed class AuditoriaDA(string conexion) : IAuditoriaDA
{
    public async Task RegistrarAsync(int administradorId, string controlador, string accion, int estadoHttp, string solicitud)
    {
        using var db = new SqlConnection(conexion);
        await db.ExecuteAsync("""
            INSERT dbo.AuditoriaAdmin(AdministradorId,Controlador,Accion,EstadoHttp,Solicitud)
            VALUES (@administradorId,@controlador,@accion,@estadoHttp,@solicitud);
            """, new { administradorId, controlador, accion, estadoHttp, solicitud }, commandTimeout: 3);
    }

    public async Task<IEnumerable<EventoAdmin>> ConsultarAsync(int? administradorId, long? antesDe)
    {
        using var db = new SqlConnection(conexion);
        return await db.QueryAsync<EventoAdmin>("""
            SELECT TOP (100) EventoId,FechaUtc,AdministradorId,Controlador,Accion,EstadoHttp,Solicitud
            FROM dbo.AuditoriaAdmin
            WHERE (@administradorId IS NULL OR AdministradorId=@administradorId)
              AND (@antesDe IS NULL OR EventoId<@antesDe)
            ORDER BY EventoId DESC;
            """, new { administradorId, antesDe });
    }
}
