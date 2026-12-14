using SkiaSharp;
using Web.Services;
using Xunit;

public sealed class ImagenesTests
{
    private static byte[] Crear(SKEncodedImageFormat formato, int ancho = 16)
    {
        using var bitmap = new SKBitmap(ancho, 16);
        bitmap.Erase(SKColors.Blue);
        using var imagen = SKImage.FromBitmap(bitmap);
        using var datos = imagen.Encode(formato, 90);
        return datos.ToArray();
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg, ".jpg", "image/jpeg")]
    [InlineData(SKEncodedImageFormat.Png, ".png", "image/png")]
    [InlineData(SKEncodedImageFormat.Webp, ".webp", "image/webp")]
    public void ValidaContenido(SKEncodedImageFormat formato, string extension, string tipo)
    {
        var archivo = Crear(formato);
        Assert.Equal((extension, tipo), ImagenSubida.Validar(archivo));
        Assert.Throws<InvalidDataException>(() => ImagenSubida.Validar(archivo[..12]));
    }

    [Fact]
    public void RechazaExcesoDeAnchoYDatosInvalidos()
    {
        Assert.Throws<InvalidDataException>(() => ImagenSubida.Validar(Crear(SKEncodedImageFormat.Png, 8193)));
        Assert.Throws<InvalidDataException>(() => ImagenSubida.Validar("sin imagen"u8.ToArray()));
    }
}
