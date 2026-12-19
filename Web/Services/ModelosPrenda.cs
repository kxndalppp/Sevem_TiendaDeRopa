using System.Buffers.Binary;
using System.Text.Json;

namespace Web.Services;

public sealed class ModelosPrenda(IWebHostEnvironment entorno)
{
    public const int MaxBytes = 20 * 1024 * 1024;
    private readonly string carpeta = Path.Combine(
        Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID") is { Length: > 0 }
            ? Environment.GetEnvironmentVariable("HOME") ?? throw new InvalidOperationException("Falta HOME en App Service.")
            : entorno.ContentRootPath, "App_Data", "Modelos");
    private string Ruta(int id) => Path.Combine(carpeta, $"{id}.glb");

    public string? Url(int id)
    {
        var archivo = new FileInfo(Ruta(id));
        return archivo.Exists ? $"/modelos/{id}.glb?v={archivo.LastWriteTimeUtc.Ticks}" : null;
    }

    public FileStream? Abrir(int id)
    {
        try { return new FileStream(Ruta(id), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public async Task<string> PrepararAsync(IFormFile archivo)
    {
        if (archivo.Length is < 28 or > MaxBytes || !Path.GetExtension(archivo.FileName).Equals(".glb", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Elegí un archivo GLB de hasta 20 MB.");
        await using var entrada = archivo.OpenReadStream();
        var cabecera = new byte[20];
        await entrada.ReadExactlyAsync(cabecera);
        uint Numero(int posicion) => BinaryPrimitives.ReadUInt32LittleEndian(cabecera.AsSpan(posicion));
        var largo = Numero(12);
        if (Numero(0) != 0x46546c67 || Numero(4) != 2 || Numero(8) != archivo.Length ||
            Numero(16) != 0x4e4f534a || largo > archivo.Length - 28 || largo > 4 * 1024 * 1024)
            throw new InvalidDataException("El archivo debe ser GLB 2.0 con geometría incluida.");
        var json = new byte[largo];
        await entrada.ReadExactlyAsync(json);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var raiz = doc.RootElement;
            if (raiz.ValueKind != JsonValueKind.Object || !raiz.TryGetProperty("meshes", out var meshes) ||
                meshes.ValueKind != JsonValueKind.Array || meshes.GetArrayLength() == 0 ||
                !raiz.TryGetProperty("buffers", out var buffers) || buffers.ValueKind != JsonValueKind.Array ||
                buffers.GetArrayLength() != 1 || TieneUri(raiz))
                throw new InvalidDataException("Exportá la prenda con geometría y texturas dentro del GLB.");
        }
        catch (JsonException) { throw new InvalidDataException("El contenido del GLB está dañado."); }
        var bin = new byte[8];
        await entrada.ReadExactlyAsync(bin);
        if (BinaryPrimitives.ReadUInt32LittleEndian(bin) != archivo.Length - largo - 28 ||
            BinaryPrimitives.ReadUInt32LittleEndian(bin.AsSpan(4)) != 0x004e4942)
            throw new InvalidDataException("Faltan datos del modelo 3D.");
        Directory.CreateDirectory(carpeta);
        var temporal = Path.Combine(carpeta, Path.GetRandomFileName());
        try
        {
            await using var salida = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write);
            entrada.Position = 0;
            await entrada.CopyToAsync(salida);
            return temporal;
        }
        catch { File.Delete(temporal); throw; }
    }

    private static bool TieneUri(JsonElement nodo) => nodo.ValueKind switch
    {
        JsonValueKind.Object => nodo.EnumerateObject().Any(p => p.NameEquals("uri") || TieneUri(p.Value)),
        JsonValueKind.Array => nodo.EnumerateArray().Any(TieneUri),
        _ => false
    };

    public void Guardar(int id, string? temporal, bool quitar)
    {
        if (temporal != null) File.Move(temporal, Ruta(id), true);
        else if (quitar && File.Exists(Ruta(id))) File.Delete(Ruta(id));
    }
}
