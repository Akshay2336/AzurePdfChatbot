
using Azure.Storage.Blobs;

namespace AzurePdfChatbot.Api.Services;

public class BlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly string _containerName;
    private readonly string _fileName;

    // Read Blob Storage configuration and create the Azure client.
    public BlobStorageService(IConfiguration configuration)
    {
        string connectionString =
            configuration["AzureBlob:ConnectionString"]
            ?? throw new InvalidOperationException(
                "Blob Storage connection string is missing.");

        _containerName =
            configuration["AzureBlob:ContainerName"]
            ?? throw new InvalidOperationException(
                "Blob container name is missing.");

        _fileName =
            configuration["AzureBlob:FileName"]
            ?? throw new InvalidOperationException(
                "PDF file name is missing.");

        // Create a client to communicate with Azure Blob Storage.
        _blobServiceClient = new BlobServiceClient(connectionString);
    }

    // Download the configured PDF from the existing Blob container.
    public async Task<Stream> DownloadPdfAsync(
        CancellationToken cancellationToken = default)
    {
        // Get a reference to the existing container.
        BlobContainerClient containerClient =
            _blobServiceClient.GetBlobContainerClient(_containerName);

        // Get a reference to the PDF file.
        BlobClient blobClient =
            containerClient.GetBlobClient(_fileName);

        // Download the PDF content from Azure Blob Storage.
        var response = await blobClient.DownloadContentAsync(
            cancellationToken);

        // Convert the downloaded content into a stream.
        return response.Value.Content.ToStream();
    }
}
