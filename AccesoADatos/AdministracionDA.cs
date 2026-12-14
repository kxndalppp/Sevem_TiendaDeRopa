using Abstracciones;
using Dapper;
using Microsoft.Data.SqlClient;

namespace AccesoADatos;

public class AdministracionDA(string conexion) : IAdministracionDA
{
    public async Task<bool> TieneAdministradorAsync()
    {
        using var db = new SqlConnection(conexion);
        return await db.ExecuteScalarAsync<bool>("SELECT CONVERT(bit, CASE WHEN EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Rol = 'Admin') THEN 1 ELSE 0 END)");
    }

    public async Task<CuentaAdministrador?> BuscarAdministradorAsync(string correo)
    {
        using var db = new SqlConnection(conexion);
        return await db.QuerySingleOrDefaultAsync<CuentaAdministrador>("""
            SELECT UsuarioId, Nombre, Correo, PasswordHash
            FROM dbo.Usuarios
            WHERE Correo = @Correo AND Rol = 'Admin' AND Suspendida=0
              AND EXISTS (SELECT 1 FROM dbo.PerfilesPanel p WHERE p.UsuarioId=dbo.Usuarios.UsuarioId)
            """, new { Correo = correo });
    }

    public async Task<ResultadoConfiguracionAdmin> CrearAdministradorAsync(string nombre, string correo, string passwordHash)
    {
        const string sql = """
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;

            DECLARE @resultado INT = 0;
            DECLARE @usuariosExistentes BIGINT;
            SELECT @usuariosExistentes = COUNT_BIG(*) FROM dbo.Usuarios WITH (TABLOCKX, HOLDLOCK);

            IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Rol = 'Admin')
                SET @resultado = 1;
            ELSE IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Correo = @Correo)
                SET @resultado = 2;
            ELSE
            BEGIN
                INSERT INTO dbo.Usuarios (Nombre, Correo, PasswordHash, Rol)
                VALUES (@Nombre, @Correo, @PasswordHash, 'Admin');
                INSERT dbo.PerfilesPanel(UsuarioId,Perfil) VALUES (SCOPE_IDENTITY(),'Propietario');
            END

            COMMIT TRANSACTION;
            SELECT @resultado;
            """;

        using var db = new SqlConnection(conexion);
        var resultado = await db.QuerySingleAsync<int>(sql, new { Nombre = nombre, Correo = correo, PasswordHash = passwordHash });
        return (ResultadoConfiguracionAdmin)resultado;
    }
}
