using AccesoADatos;
using Dapper;
using LogicaDeNegocio;
using Microsoft.AspNetCore.DataProtection;
using OtpNet;
using Xunit;

public sealed partial class ReservasTests
{
    [Fact]
    public async Task AltaVinculadaALaCuentaYRecuperacionDeUnSoloUso()
    {
        var id = await CrearAdmin();
        await db.ExecuteAsync("INSERT dbo.PerfilesPanel(UsuarioId,Perfil) VALUES (@id,'Administrador')",new { id });
        var servicio = new DobleFactor(new FactorPanelDA(conexion), new EphemeralDataProtectionProvider());
        var alta = servicio.Iniciar(id,null);
        var codigo = new Totp(Base32Encoding.ToBytes(alta.Clave)).ComputeTotp();
        Assert.Null(await servicio.ConfirmarAsync(id+1,null,alta.Solicitud,codigo));
        Assert.Null(await servicio.ConfirmarAsync(id,null,alta.Solicitud,"invalido"));
        Assert.Null((await servicio.EstadoAsync(id))!.SecretoProtegido);
        var codigos = await servicio.ConfirmarAsync(id,null,alta.Solicitud,codigo);
        Assert.NotNull(codigos);
        Assert.Equal(10,codigos.Distinct().Count());
        Assert.Null(await servicio.ConfirmarAsync(id,null,alta.Solicitud,codigo));
        var estado = (await servicio.EstadoAsync(id))!;
        Assert.DoesNotContain(alta.Clave,estado.SecretoProtegido);
        Assert.False(await servicio.VerificarAsync(id,estado,codigo));
        var respuestas = await Task.WhenAll(servicio.VerificarAsync(id,estado,codigos[0]),
            servicio.VerificarAsync(id,estado,codigos[0]));
        Assert.Single(respuestas,x => x);
        Assert.Equal(9,(await servicio.EstadoAsync(id))!.CodigosRestantes);
        Assert.True(await servicio.VerificarAsync(id,estado,codigos[1],desactivar:true));
        Assert.False(await servicio.VerificarAsync(id,estado,codigos[2]));
        Assert.Null(await servicio.ConfirmarAsync(id,null,alta.Solicitud,codigo));
    }
}
