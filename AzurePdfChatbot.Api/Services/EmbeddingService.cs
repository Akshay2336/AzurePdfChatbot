
using OpenAI;
using OpenAI.Embeddings;
using System.ClientModel;

namespace AzurePdfChatbot.Api.Services;

public class EmbeddingService
{
    private readonly EmbeddingClient _embeddingClient;

    public EmbeddingService(IConfiguration configuration)
    {
        // Read the Azure AI Foundry endpoint.
        string endpoint =
            configuration["AzureAI:Endpoint"]
            ?? throw new InvalidOperationException(
                "Azure AI endpoint is missing.");

        // Read the embedding deployment name.
        string deploymentName =
            configuration["AzureAI:EmbeddingDeployment"]
            ?? throw new InvalidOperationException(
                "Embedding deployment name is missing.");

        // Read the API key from User Secrets.
        string apiKey =
            configuration["AzureAI:ApiKey"]
            ?? throw new InvalidOperationException(
                "Azure AI API key is missing.");

        // Configure the Azure AI Foundry endpoint.
        OpenAIClientOptions options = new()
        {
            Endpoint = new Uri(
                $"{endpoint.TrimEnd('/')}/openai/v1/")
        };

        // Create the embedding client.
        _embeddingClient = new EmbeddingClient(
            deploymentName,
            new ApiKeyCredential(apiKey),
            options);
    }

    // Generate an embedding vector for the supplied text.
    public async Task<ReadOnlyMemory<float>> GenerateEmbeddingAsync(
        string text)
    {
        // Request an embedding from Azure AI Foundry.
        var result =
            await _embeddingClient.GenerateEmbeddingAsync(text);

        // Return the numerical vector.
        return result.Value.ToFloats();
    }
}
