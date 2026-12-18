
using AzurePdfChatbot.Api.Models;

namespace AzurePdfChatbot.Api.Services;

public class PdfIndexingService
{
    private readonly BlobStorageService _blobStorageService;
    private readonly PdfExtractionService _pdfExtractionService;
    private readonly TextChunkingService _textChunkingService;
    private readonly EmbeddingService _embeddingService;
    private readonly AzureSearchService _azureSearchService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PdfIndexingService> _logger;

    // Prevent simultaneous indexing requests in this application instance.
    private readonly SemaphoreSlim _indexingLock = new(1, 1);

    public PdfIndexingService(
        BlobStorageService blobStorageService,
        PdfExtractionService pdfExtractionService,
        TextChunkingService textChunkingService,
        EmbeddingService embeddingService,
        AzureSearchService azureSearchService,
        IConfiguration configuration,
        ILogger<PdfIndexingService> logger)
    {
        _blobStorageService = blobStorageService;
        _pdfExtractionService = pdfExtractionService;
        _textChunkingService = textChunkingService;
        _embeddingService = embeddingService;
        _azureSearchService = azureSearchService;
        _configuration = configuration;
        _logger = logger;
    }

    // Download, process, embed, and index the configured PDF.
    public async Task<int> IndexPdfAsync(
        CancellationToken cancellationToken = default)
    {
        await _indexingLock.WaitAsync(cancellationToken);

        try
        {
            // Prevent indexing when documents already exist.
            long existingDocuments =
                await _azureSearchService.GetDocumentCountAsync();

            if (existingDocuments > 0)
            {
                throw new InvalidOperationException(
                    "The Search index already contains documents. " +
                    "Indexing has been stopped.");
            }

            string fileName =
                _configuration["AzureBlob:FileName"]
                ?? throw new InvalidOperationException(
                    "PDF filename is missing.");

            _logger.LogInformation(
                "Starting PDF indexing for {FileName}", fileName);

            // Download the PDF.
            using Stream pdfStream =
                await _blobStorageService.DownloadPdfAsync(
                    cancellationToken);

            // Extract text from the PDF.
            string extractedText =
                _pdfExtractionService.ExtractText(pdfStream);

            // Divide the extracted text into chunks.
            List<string> chunks =
                _textChunkingService.CreateChunks(extractedText);

            if (chunks.Count == 0)
            {
                throw new InvalidOperationException(
                    "No text chunks were generated.");
            }

            _logger.LogInformation(
                "PDF extracted successfully. Total chunks: {Count}",
                chunks.Count);

            List<PdfChunkDocument> documents = new();

            // Generate an embedding for every chunk.
            for (int i = 0; i < chunks.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                ReadOnlyMemory<float> vector =
                    await _embeddingService.GenerateEmbeddingAsync(
                        chunks[i]);

                PdfChunkDocument document = new()
                {
                    Id = $"chunk-{i + 1:D4}",
                    FileName = fileName,
                    Content = chunks[i],
                    ChunkNumber = i + 1,
                    ContentVector = vector
                };

                documents.Add(document);

                // Log progress after every 50 chunks and at completion.
                if ((i + 1) % 50 == 0 || i + 1 == chunks.Count)
                {
                    _logger.LogInformation(
                        "Embedding progress: {Completed}/{Total} chunks",
                        i + 1,
                        chunks.Count);
                }
            }

            _logger.LogInformation(
                "All embeddings generated. Starting Search upload.");

            // Upload documents to Azure AI Search.
            int uploadedCount =
                await _azureSearchService.UploadDocumentsAsync(
                    documents);

            _logger.LogInformation(
                "PDF indexing completed. Uploaded {Count} documents.",
                uploadedCount);

            return uploadedCount;
        }
        finally
        {
            // Always release the indexing lock.
            _indexingLock.Release();
        }
    }
}
