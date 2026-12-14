using Web.Services;
using Web.Models;
using System.Text.Json;
using Xunit;

public sealed class SeoTests
{
    [Fact]
    public void UrlEstableConAcentosYCaracteresEspeciales()
    {
        Assert.Equal("/producto/18/camison-azul", SeoCatalogo.Producto(18, "  Camisón / AZUL!"));
        Assert.Equal("/producto/7/prenda", SeoCatalogo.Producto(7, " # "));
    }

    [Fact]
    public void DisponibilidadUsaTodasLasTallasYLosDatosSeEscapan()
    {
        var modelo = new ProductoCompraViewModel
        {
            Producto = new() { Producto="Camisa </script>", Stock=0, Precio=1500 },
            Variantes = [new() { Stock=0 }, new() { Stock=1 }]
        };
        var json = SeoCatalogo.DatosProducto(modelo, "https://example.org/producto/1/camisa");
        Assert.DoesNotContain("</script>",json);
        using var datos = JsonDocument.Parse(json);
        Assert.Equal("https://schema.org",datos.RootElement.GetProperty("@context").GetString());
        Assert.Equal("https://schema.org/InStock",datos.RootElement.GetProperty("offers").GetProperty("availability").GetString());
    }
}
