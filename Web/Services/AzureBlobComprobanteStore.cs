using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Web.Services;

public sealed record ArchivoComprobante(Stream Contenido, string TipoContenido);

public interface IAlmacenamientoComprobantes
{
    Task<string> GuardarAsync(Stream contenido, string tipoContenido, string extension, CancellationToken cancellationToken);
    Task<ArchivoComprobante?> LeerAsync(string nombre, CancellationToken cancellationToken);
    Task EliminarAsync(string nombre, CancellationToken cancellationToken);
}

public sealed class AzureBlobComprobanteStore(IConfiguration configuration) : IAlmacenamientoComprobantes
{
    private const string Seccion = "AzureBlobStorage";
    private readonly string contenedor = configuration[$"{Seccion}:ComprobantesContainer"] ?? "comprobantes";

    public async Task<string> GuardarAsync(Stream contenido, string tipoContenido, string extension, CancellationToken cancellationToken)
    {
        var client = await ObtenerContenedorAsync(cancellationToken);
        var nombre = $"{Guid.NewGuid():N}{extension}";
        var blob = client.GetBlobClient(nombre);
        await blob.UploadAsync(contenido, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = tipoContenido }
        }, cancellationToken);
        return nombre;
    }

    public async Task<ArchivoComprobante?> LeerAsync(string nombre, CancellationToken cancellationToken)
    {
        if (!NombreValido(nombre))
            return null;

        var client = await ObtenerContenedorAsync(cancellationToken);
        var blob = client.GetBlobClient(nombre);
        if (!await blob.ExistsAsync(cancellationToken))
            return null;

        var descarga = await blob.DownloadStreamingAsync(cancellationToken: cancellationToken);
        return new ArchivoComprobante(descarga.Value.Content, descarga.Value.Details.ContentType ?? "application/octet-stream");
    }

    public async Task EliminarAsync(string nombre, CancellationToken cancellationToken)
    {
        if (!NombreValido(nombre))
            return;

        var client = await ObtenerContenedorAsync(cancellationToken);
        await client.DeleteBlobIfExistsAsync(nombre, cancellationToken: cancellationToken);
    }

    private async Task<BlobContainerClient> ObtenerContenedorAsync(CancellationToken cancellationToken)
    {
        var uri = configuration[$"{Seccion}:ServiceUri"];
        var connectionString = configuration[$"{Seccion}:ConnectionString"];
        BlobServiceClient servicio;
        if (!string.IsNullOrWhiteSpace(uri) && Uri.TryCreate(uri, UriKind.Absolute, out var serviceUri))
        {
            servicio = new BlobServiceClient(serviceUri, new DefaultAzureCredential());
        }
        else if (!string.IsNullOrWhiteSpace(connectionString))
        {
            servicio = new BlobServiceClient(connectionString);
        }
        else
        {
            throw new InvalidOperationException(
                "Configurá AzureBlobStorage:ServiceUri con identidad administrada o AzureBlobStorage:ConnectionString en la configuración del entorno.");
        }

        var client = servicio.GetBlobContainerClient(contenedor);
        await client.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken);
        return client;
    }

    private static bool NombreValido(string nombre)
    {
        var extension = Path.GetExtension(nombre);
        return Guid.TryParseExact(Path.GetFileNameWithoutExtension(nombre), "N", out _) &&
               extension is ".jpg" or ".png" or ".webp";
    }
}
