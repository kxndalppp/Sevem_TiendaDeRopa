using SkiaSharp;
using Web.Areas.Admin.Services;
using Xunit;
using ZXing;

public class CodigosTests
{
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, int.MaxValue)]
    public void EtiquetaSePuedeDecodificar(bool qr, int id)
    {
        using var bitmap = SKBitmap.Decode(CodigoVariante.Etiqueta(id, qr));
        var origen = new RGBLuminanceSource(bitmap.Bytes, bitmap.Width, bitmap.Height, RGBLuminanceSource.BitmapFormat.BGRA32);
        var resultado = new BarcodeReaderGeneric().Decode(origen);
        Assert.NotNull(resultado);
        Assert.Equal(qr ? BarcodeFormat.QR_CODE : BarcodeFormat.CODE_128, resultado.BarcodeFormat);
        Assert.True(CodigoVariante.Leer(resultado.Text, out var leido));
        Assert.Equal(id, leido);
    }

    [Theory]
    [InlineData("SV0000000000")]
    [InlineData("SV9999999999")]
    [InlineData("SV00000000-1")]
    [InlineData("1")]
    [InlineData("XX0000000001")]
    public void RechazaCodigosAjenos(string valor) => Assert.False(CodigoVariante.Leer(valor,out _));
}
