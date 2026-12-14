using DbUp;
using Microsoft.Data.SqlClient;

namespace Migraciones;

public static class Migrador
{
    public static int Main(string[] args)
    {
        var conexion = Environment.GetEnvironmentVariable("ConnectionStrings__Tienda");
        if (string.IsNullOrWhiteSpace(conexion) || args is not ([] or ["--aplicar"]))
        {
            Console.Error.WriteLine("Definí ConnectionStrings__Tienda y ejecutá Migraciones [--aplicar].");
            return 2;
        }
        try
        {
            Ejecutar(conexion, args.Length == 1);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    public static int Ejecutar(string conexion, bool aplicar)
    {
        using var db = new SqlConnection(new SqlConnectionStringBuilder(conexion) { Pooling = false }.ConnectionString);
        db.Open();
        Console.WriteLine($"Destino: {db.DataSource} / {db.Database}");
        using var validar = db.CreateCommand();
        validar.CommandText = """
            IF COL_LENGTH('dbo.Pedidos','PagadoEn') IS NULL
               OR COL_LENGTH('dbo.Pedidos','IntentoId') IS NULL
               OR ISNULL(INDEXPROPERTY(OBJECT_ID('dbo.Pedidos'),'UX_Pedidos_Intento','IsUnique'),0) <> 1
               OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id=OBJECT_ID('dbo.sp_CrearPedido') AND name='@IntentoId')
               OR ISNULL(OBJECT_DEFINITION(OBJECT_ID('dbo.sp_AprobarPago')), '') NOT LIKE '%PagadoEn%'
                THROW 51000, 'La base requiere los scripts históricos hasta el 23 y permisos de lectura del esquema.', 1;
            """;
        if (aplicar)
            validar.CommandText += """

                DECLARE @resultado int;
                EXEC @resultado=sys.sp_getapplock @Resource='RAGESHIT.Migraciones', @LockMode='Exclusive',
                    @LockOwner='Session', @LockTimeout=10000;
                IF @resultado < 0 THROW 51001, 'Otra migración está en curso.', 1;
                """;
        validar.ExecuteNonQuery();
        var motor = DeployChanges.To.SqlDatabase(conexion)
            .WithScriptsEmbeddedInAssembly(typeof(Migrador).Assembly)
            .JournalToSqlTable("dbo", "RageshitMigraciones")
            .WithTransactionPerScript()
            .Build();
        var pendientes = motor.GetScriptsToExecute();
        Console.WriteLine($"Pendientes: {pendientes.Count}");
        foreach (var script in pendientes) Console.WriteLine(script.Name);
        if (aplicar && pendientes.Count > 0)
        {
            var resultado = motor.PerformUpgrade();
            if (!resultado.Successful) throw resultado.Error;
        }
        return pendientes.Count;
    }
}
