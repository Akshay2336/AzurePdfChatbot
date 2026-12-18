
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace AzurePdfChatbot.Api.Services;

public class ChatService
{
    private readonly ChatClient _chatClient;

    public ChatService(IConfiguration configuration)
    {
        // Read the Azure AI Foundry endpoint.
        string endpoint =
            configuration["AzureAI:Endpoint"]
            ?? throw new InvalidOperationException(
                "Azure AI endpoint is missing.");

        // Read the GPT deployment name.
        string deploymentName =
            configuration["AzureAI:ChatDeployment"]
            ?? throw new InvalidOperationException(
                "Chat deployment name is missing.");

        // Read the API key from User Secrets.
        string apiKey =
            configuration["AzureAI:ApiKey"]
            ?? throw new InvalidOperationException(
                "Azure AI API key is missing.");

        // Configure the Azure AI Foundry OpenAI endpoint.
        OpenAIClientOptions options = new()
        {
            Endpoint = new Uri(
                $"{endpoint.TrimEnd('/')}/openai/v1/")
        };

        // Create the GPT chat client.
        _chatClient = new ChatClient(
            deploymentName,
            new ApiKeyCredential(apiKey),
            options);
    }

    // Generate an answer using the retrieved PDF content.
    public async Task<string> GenerateAnswerAsync(
        string question,
        string context)
    {
        // Tell GPT to answer using only the supplied PDF context.
        SystemChatMessage systemMessage = new(
            """
            You are a helpful assistant that answers questions
            using the provided PDF context.

            Follow these rules:
            1. Answer using only the provided context.
            2. Do not invent facts or information.
            3. If the answer is not available in the context,
               clearly say that the PDF does not provide enough
               information to answer the question.
            4. Explain answers in clear and simple language.
            """);

        // Combine the retrieved PDF context and user question.
        UserChatMessage userMessage = new(
            $"""
            PDF CONTEXT:

            {context}

            USER QUESTION:

            {question}
            """);

        // Send the messages to GPT-4.1-mini.
        var response = await _chatClient.CompleteChatAsync(
            [systemMessage, userMessage]);

        // Return the generated answer.
        return response.Value.Content[0].Text;
    }
}
