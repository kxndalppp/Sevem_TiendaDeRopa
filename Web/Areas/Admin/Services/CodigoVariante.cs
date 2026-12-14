using System.Globalization;
using SkiaSharp;
using ZXing;

namespace Web.Areas.Admin.Services;

public static class CodigoVariante
{
    public static string Texto(int id)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        return "SV" + id.ToString("D10", CultureInfo.InvariantCulture);
    }

    public static bool Leer(string? texto, out int id)
    {
        id = 0;
        texto = texto?.Trim();
        return texto is { Length: 12 } && texto.StartsWith("SV", StringComparison.Ordinal)
            && int.TryParse(texto.AsSpan(2), NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && id > 0 && texto == Texto(id);
    }

    public static byte[] Etiqueta(int id, bool qr)
    {
        var matriz = new MultiFormatWriter().encode(Texto(id),
            qr ? BarcodeFormat.QR_CODE : BarcodeFormat.CODE_128, qr ? 290 : 640, qr ? 290 : 150,
            new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = qr ? 4 : 24 });
        using var bitmap = new SKBitmap(matriz.Width, matriz.Height);
        bitmap.Erase(SKColors.White);
        using var lienzo = new SKCanvas(bitmap);
        using var tinta = new SKPaint { Color = SKColors.Black, IsAntialias = false };
        for (var y = 0; y < matriz.Height; y++)
        {
            for (var x = 0; x < matriz.Width; x++)
            {
                if (!matriz[x, y]) continue;
                var inicio = x;
                while (x + 1 < matriz.Width && matriz[x + 1, y]) x++;
                lienzo.DrawRect(inicio, y, x - inicio + 1, 1, tinta);
            }
        }
        using var imagen = SKImage.FromBitmap(bitmap);
        using var datos = imagen.Encode(SKEncodedImageFormat.Png, 100);
        return datos.ToArray();
    }
}
