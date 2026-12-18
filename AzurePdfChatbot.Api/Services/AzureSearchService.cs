
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Models;
using AzurePdfChatbot.Api.Models;

namespace AzurePdfChatbot.Api.Services;

public class AzureSearchService
{
    private readonly SearchClient _searchClient;

    public AzureSearchService(IConfiguration configuration)
    {
        // Read the Azure AI Search endpoint.
        string endpoint =
            configuration["AzureSearch:Endpoint"]
            ?? throw new InvalidOperationException(
                "Azure AI Search endpoint is missing.");

        // Read the existing Search index name.
        string indexName =
            configuration["AzureSearch:IndexName"]
            ?? throw new InvalidOperationException(
                "Azure AI Search index name is missing.");

        // Read the Search admin key from User Secrets.
        string adminKey =
            configuration["AzureSearch:AdminKey"]
            ?? throw new InvalidOperationException(
                "Azure AI Search admin key is missing.");

        // Create credentials for Azure AI Search.
        AzureKeyCredential credential =
            new AzureKeyCredential(adminKey);

        // Connect to the existing Search index.
        _searchClient = new SearchClient(
            new Uri(endpoint),
            indexName,
            credential);
    }

    // Get the number of documents currently in the index.
    public async Task<long> GetDocumentCountAsync()
    {
        var response =
            await _searchClient.GetDocumentCountAsync();

        return response.Value;
    }

    // Upload documents in batches of 100.
    public async Task<int> UploadDocumentsAsync(
        List<PdfChunkDocument> documents)
    {
        const int batchSize = 100;

        int uploadedCount = 0;

        for (int i = 0; i < documents.Count; i += batchSize)
        {
            // Select the next batch.
            List<PdfChunkDocument> batch =
                documents.Skip(i)
                    .Take(batchSize)
                    .ToList();

            // Create an upload batch.
            IndexDocumentsBatch<PdfChunkDocument> uploadBatch =
                IndexDocumentsBatch.Upload(batch);

            // Upload documents to Azure AI Search.
            var response =
                await _searchClient.IndexDocumentsAsync(uploadBatch);

            // Check for failed documents.
            var failedDocuments =
                response.Value.Results
                    .Where(result => !result.Succeeded)
                    .ToList();

            if (failedDocuments.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Failed to upload {failedDocuments.Count} documents. " +
                    $"First error: {failedDocuments[0].ErrorMessage}");
            }

            uploadedCount += batch.Count;
        }

        return uploadedCount;
    }

    // Find the most relevant PDF chunks using vector search.
   
// Find the most relevant PDF chunks using vector search.
public async Task<List<PdfChunkDocument>> SearchSimilarChunksAsync(
    ReadOnlyMemory<float> questionVector)
{
    // Configure vector search.
    VectorizedQuery vectorQuery =
        new VectorizedQuery(questionVector)
        {
            KNearestNeighborsCount = 5,
            Fields = { "contentVector" }
        };

    // Configure Search options.
    SearchOptions searchOptions = new()
    {
        Size = 5
    };

    searchOptions.VectorSearch = new VectorSearchOptions
    {
        Queries = { vectorQuery }
    };

    // Request results as SearchDocument dictionaries.
    SearchResults<SearchDocument> response =
        await _searchClient.SearchAsync<SearchDocument>(
            searchText: null,
            options: searchOptions);

    // Store matching PDF chunks.
    List<PdfChunkDocument> matchingChunks = new();

    // Read the search results.
    await foreach (SearchResult<SearchDocument> result
        in response.GetResultsAsync())
    {
        SearchDocument document = result.Document;

        // Read the content field explicitly.
        string content =
            document.TryGetValue("content", out object contentValue)
                ? contentValue?.ToString() ?? string.Empty
                : string.Empty;

        // Read the filename field explicitly.
        string fileName =
            document.TryGetValue("fileName", out object fileNameValue)
                ? fileNameValue?.ToString() ?? string.Empty
                : string.Empty;

        // Read the chunk number explicitly.
        int chunkNumber =
            document.TryGetValue("chunkNumber", out object chunkValue)
                ? Convert.ToInt32(chunkValue)
                : 0;

        // Read the document ID.
        string id =
            document.TryGetValue("id", out object idValue)
                ? idValue?.ToString() ?? string.Empty
                : string.Empty;

        // Convert the Search result into our C# model.
        matchingChunks.Add(new PdfChunkDocument
        {
            Id = id,
            FileName = fileName,
            ChunkNumber = chunkNumber,
            Content = content
        });
    }

    return matchingChunks;
}

}
