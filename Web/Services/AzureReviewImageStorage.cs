using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Web.Services;

public interface IReviewImageStorage
{
    bool IsConfigured { get; }
    Task<string> UploadAsync(IFormFile image, CancellationToken cancellationToken = default);
    Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken = default);
    Task DeleteAsync(string blobName, CancellationToken cancellationToken = default);
}

public sealed class AzureReviewImageStorage(IConfiguration configuration) : IReviewImageStorage
{
    private const long MaximumImageSize = 5 * 1024 * 1024;
    private readonly string? connectionString = configuration["BlobStorage:ConnectionString"];
    private readonly string containerName = configuration["BlobStorage:ContainerName"] ?? "product-reviews";
    private BlobContainerClient? container;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(connectionString);

    public async Task<string> UploadAsync(IFormFile image, CancellationToken cancellationToken = default)
    {
        if (image.Length is <= 0 or > MaximumImageSize)
            throw new InvalidDataException("La foto debe tener un tamaño máximo de 5 MB.");

        await using var input = image.OpenReadStream();
        var (extension, contentType) = await DetectImageTypeAsync(input, cancellationToken);
        if (extension is null || contentType is null)
            throw new InvalidDataException("El archivo debe ser una imagen JPG, PNG o WebP válida.");
        input.Position = 0;

        var blobName = $"{Guid.NewGuid():N}{extension}";
        var blobContainer = GetContainer();
        await blobContainer.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await blobContainer.GetBlobClient(blobName).UploadAsync(
            input,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
            },
            cancellationToken);
        return blobName;
    }

    public async Task<Stream?> OpenReadAsync(string blobName, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await GetContainer().GetBlobClient(blobName).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return response.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string blobName, CancellationToken cancellationToken = default)
    {
        await GetContainer().GetBlobClient(blobName).DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    private BlobContainerClient GetContainer()
    {
        if (!IsConfigured)
            throw new InvalidOperationException("Configure BlobStorage:ConnectionString antes de guardar o servir fotos de reseñas.");

        if (string.IsNullOrWhiteSpace(containerName) || containerName.Length is < 3 or > 63)
            throw new InvalidOperationException("BlobStorage:ContainerName no es válido.");

        return container ??= new BlobServiceClient(connectionString).GetBlobContainerClient(containerName);
    }

    private async Task<(string? Extension, string? ContentType)> DetectImageTypeAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await stream.ReadAsync(header, cancellationToken);
        if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return (".jpg", "image/jpeg");
        if (read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
            return (".png", "image/png");
        if (read == 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return (".webp", "image/webp");
        return (null, null);
    }
}
