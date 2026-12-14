using Microsoft.Extensions.Configuration;
using Web.Services;
using Xunit;

public sealed class CorreoTests
{
    [Theory]
    [InlineData("smtp.example.com", null, "usuario", "prueba", true)]
    [InlineData("smtp.example.com", "false", null, null, false)]
    [InlineData("smtp.example.com", "true", "usuario", null, false)]
    [InlineData("smtp.example.com", "true", null, "prueba", false)]
    [InlineData("localhost", "false", "usuario", "prueba", false)]
    [InlineData("localhost", "false", null, null, true)]
    [InlineData("127.0.0.1", "false", null, null, true)]
    [InlineData("localhost", "error", null, null, false)]
    public async Task ValidaTransporteAntesDeEnviar(string host, string? ssl, string? usuario, string? clave, bool valido)
    {
        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Email:SmtpHost"] = host,
            ["Email:EnableSsl"] = ssl,
            ["Email:Username"] = usuario,
            ["Email:Password"] = clave,
            ["Email:FromAddress"] = "tienda@example.com",
            ["Email:PublicBaseUrl"] = "https://example.com"
        }).Build();
        var correo = new SmtpEmailSender(configuracion);
        Assert.Equal(valido, correo.IsConfigured);
        if (!valido)
            await Assert.ThrowsAsync<InvalidOperationException>(() => correo.SendAsync("test@example.com", "test", "test"));
    }
}
