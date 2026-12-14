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

        using var input = new MemoryStream((int)image.Length);
        await image.CopyToAsync(input, cancellationToken);
        var (extension, contentType) = ImagenSubida.Validar(input.ToArray());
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
}
