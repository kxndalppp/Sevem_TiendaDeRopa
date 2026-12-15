namespace Web.Models;

public sealed record TarjetaProducto(Abstracciones.ProductoCatalogo Producto, bool? Favorito = null);

public static class FotosPrenda
{
    public static IReadOnlyList<string> ParaMostrar(string nombre, IEnumerable<string> urls)
    {
        var fotos = urls.Where(url => !string.IsNullOrWhiteSpace(url)
            && !url.StartsWith("https://placehold.co/",StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
        if (fotos.Count == 0 && nombre.Equals("Rageshit Zip Up",StringComparison.OrdinalIgnoreCase))
            fotos.Add("/img/hero/rag-zip.webp");
        return fotos;
    }
}
