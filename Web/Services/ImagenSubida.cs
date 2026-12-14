using SkiaSharp;

namespace Web.Services;

public static class ImagenSubida
{
    public static (string Extension, string Tipo) Validar(byte[] contenido)
    {
        const string error = "La foto debe ser una imagen JPG, PNG o WebP válida.";
        using var datos = SKData.CreateCopy(contenido);
        using var codec = SKCodec.Create(datos) ?? throw new InvalidDataException(error);
        var formato = codec.EncodedFormat switch
        {
            SKEncodedImageFormat.Jpeg => (".jpg", "image/jpeg"),
            SKEncodedImageFormat.Png => (".png", "image/png"),
            SKEncodedImageFormat.Webp => (".webp", "image/webp"),
            _ => throw new InvalidDataException(error)
        };
        var info = codec.Info;
        if (info.Width is < 1 or > 8192 || info.Height is < 1 or > 8192 ||
            (long)info.Width * info.Height > 16_000_000 || codec.FrameCount > 1)
            throw new InvalidDataException("Usá una foto estática de hasta 16 megapíxeles y 8192 píxeles por lado.");

        using var imagen = new SKBitmap(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        if (codec.GetPixels(imagen.Info, imagen.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException(error);
        return formato;
    }
}
