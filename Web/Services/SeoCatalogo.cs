using System.Globalization;
using System.Text;
using System.Text.Json;
using Web.Models;

namespace Web.Services;

public static class SeoCatalogo
{
    public static string Base(HttpRequest request) =>
        $"{request.Scheme}://{request.Host.ToUriComponent()}{request.PathBase.ToUriComponent()}";

    public static string Producto(int id, string nombre)
    {
        var slug = new StringBuilder();
        foreach (var letra in nombre.Normalize(NormalizationForm.FormD).ToLowerInvariant())
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letra) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsAsciiLetterOrDigit(letra)) slug.Append(letra);
            else if (slug.Length > 0 && slug[^1] != '-') slug.Append('-');
        }
        return $"/producto/{id}/{(slug.Length == 0 ? "prenda" : slug.ToString().TrimEnd('-'))}";
    }

    public static string DatosProducto(ProductoCompraViewModel modelo, string url) =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"] = "https://schema.org", ["@type"] = "Product",
            ["name"] = modelo.Producto.Producto, ["description"] = modelo.Producto.Descripcion ?? "",
            ["brand"] = new Dictionary<string,string> { ["@type"]="Brand", ["name"]=modelo.Producto.Marca },
            ["image"] = modelo.Imagenes,
            ["offers"] = new Dictionary<string,string>
            {
                ["@type"]="Offer", ["priceCurrency"]="CRC", ["url"]=url,
                ["price"]=modelo.Producto.Precio.ToString("0.00", CultureInfo.InvariantCulture),
                ["availability"]=modelo.Variantes.Any(v => v.Stock > 0)
                    ? "https://schema.org/InStock" : "https://schema.org/OutOfStock"
            }
        });

    public static string Migas(string inicio, string nombre, string url) =>
        JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["@context"]="https://schema.org", ["@type"]="BreadcrumbList",
            ["itemListElement"]=new[]
            {
                new Dictionary<string,object> { ["@type"]="ListItem", ["position"]=1, ["name"]="Inicio", ["item"]=inicio+"/" },
                new Dictionary<string,object> { ["@type"]="ListItem", ["position"]=2, ["name"]=nombre, ["item"]=url }
            }
        });
}
