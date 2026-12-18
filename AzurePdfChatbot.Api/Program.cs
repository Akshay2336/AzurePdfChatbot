
using AzurePdfChatbot.Api.Models;
using AzurePdfChatbot.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Register OpenAPI services.
builder.Services.AddOpenApi();

// Configure CORS for local React development.
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Register application services.
builder.Services.AddSingleton<BlobStorageService>();
builder.Services.AddSingleton<PdfExtractionService>();
builder.Services.AddSingleton<TextChunkingService>();
builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddSingleton<AzureSearchService>();
builder.Services.AddSingleton<PdfIndexingService>();
builder.Services.AddSingleton<ChatService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Enable CORS for local React development.
app.UseCors("ReactFrontend");

// Redirect HTTP requests to HTTPS.
app.UseHttpsRedirection();

// Serve index.html as the default page.
app.UseDefaultFiles();

// Serve React static files from wwwroot.
app.UseStaticFiles();

// API welcome endpoint.
app.MapGet("/api", () =>
{
    return Results.Ok(new
    {
        message = "Welcome to Azure PDF Chatbot API",
        health = "/health"
    });
});

// Health check endpoint.
app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        status = "Healthy",
        message = "Azure PDF Chatbot API is running."
    });
});

// Test downloading the PDF from Blob Storage.
app.MapGet(
    "/api/pdf/test-download",
    async (BlobStorageService blobStorageService) =>
    {
        try
        {
            using Stream pdfStream =
                await blobStorageService.DownloadPdfAsync();

            return Results.Ok(new
            {
                status = "Success",
                message = "PDF downloaded successfully.",
                contentLength = pdfStream.Length
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Test extracting text from the PDF.
app.MapGet(
    "/api/pdf/test-extraction",
    async (
        BlobStorageService blobStorageService,
        PdfExtractionService pdfExtractionService) =>
    {
        try
        {
            using Stream pdfStream =
                await blobStorageService.DownloadPdfAsync();

            string extractedText =
                pdfExtractionService.ExtractText(pdfStream);

            return Results.Ok(new
            {
                status = "Success",
                message = "PDF text extracted successfully.",
                totalCharacters = extractedText.Length,
                preview = extractedText.Length > 500
                    ? extractedText[..500]
                    : extractedText
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Test dividing the PDF text into chunks.
app.MapGet(
    "/api/pdf/test-chunking",
    async (
        BlobStorageService blobStorageService,
        PdfExtractionService pdfExtractionService,
        TextChunkingService textChunkingService) =>
    {
        try
        {
            using Stream pdfStream =
                await blobStorageService.DownloadPdfAsync();

            string extractedText =
                pdfExtractionService.ExtractText(pdfStream);

            List<string> chunks =
                textChunkingService.CreateChunks(extractedText);

            return Results.Ok(new
            {
                status = "Success",
                message = "PDF text chunked successfully.",
                totalCharacters = extractedText.Length,
                totalChunks = chunks.Count,
                chunkSize = 1800,
                overlapSize = 200,
                firstChunkPreview = chunks.Count > 0
                    ? chunks[0][..Math.Min(500, chunks[0].Length)]
                    : string.Empty
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Test generating an embedding using Azure AI Foundry.
app.MapGet(
    "/api/pdf/test-embedding",
    async (EmbeddingService embeddingService) =>
    {
        try
        {
            string sampleText =
                "This is a test sentence for generating embeddings.";

            ReadOnlyMemory<float> vector =
                await embeddingService.GenerateEmbeddingAsync(
                    sampleText);

            return Results.Ok(new
            {
                status = "Success",
                message = "Embedding generated successfully.",
                vectorDimensions = vector.Length,
                firstFiveValues = vector.ToArray()
                    .Take(5)
                    .ToArray()
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Test connectivity to Azure AI Search.
app.MapGet(
    "/api/search/test-connection",
    async (AzureSearchService azureSearchService) =>
    {
        try
        {
            long documentCount =
                await azureSearchService.GetDocumentCountAsync();

            return Results.Ok(new
            {
                status = "Success",
                message = "Connected to Azure AI Search successfully.",
                indexName = "pdf-chat-index",
                documentCount
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Manual PDF indexing endpoint.
// The existing 1,344 chunks are already indexed.
// Do not run this endpoint again.
app.MapPost(
    "/api/pdf/index",
    async (PdfIndexingService pdfIndexingService) =>
    {
        try
        {
            int uploadedChunks =
                await pdfIndexingService.IndexPdfAsync();

            return Results.Ok(new
            {
                status = "Success",
                message = "PDF indexed successfully.",
                uploadedChunks
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Diagnostic endpoint for vector search.
app.MapPost(
    "/api/search/test-vector",
    async (
        ChatRequest request,
        EmbeddingService embeddingService,
        AzureSearchService azureSearchService) =>
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return Results.BadRequest(new
                {
                    message = "Please enter a question."
                });
            }

            ReadOnlyMemory<float> questionVector =
                await embeddingService.GenerateEmbeddingAsync(
                    request.Question);

            List<PdfChunkDocument> matchingChunks =
                await azureSearchService.SearchSimilarChunksAsync(
                    questionVector);

            return Results.Ok(new
            {
                status = "Success",
                retrievedChunks = matchingChunks.Count,
                results = matchingChunks.Select(chunk => new
                {
                    chunk.Id,
                    chunk.FileName,
                    chunk.ChunkNumber,
                    chunk.Content
                })
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// Main chatbot endpoint.
app.MapPost(
    "/api/chat/ask",
    async (
        ChatRequest request,
        EmbeddingService embeddingService,
        AzureSearchService azureSearchService,
        ChatService chatService,
        ILogger<Program> logger) =>
    {
        try
        {
            // Validate the user's question.
            if (string.IsNullOrWhiteSpace(request.Question))
            {
                return Results.BadRequest(new
                {
                    message = "Please enter a question."
                });
            }

            // Generate an embedding for the question.
            ReadOnlyMemory<float> questionVector =
                await embeddingService.GenerateEmbeddingAsync(
                    request.Question);

            // Retrieve the five most relevant PDF chunks.
            List<PdfChunkDocument> matchingChunks =
                await azureSearchService.SearchSimilarChunksAsync(
                    questionVector);

            // Return a fallback if no relevant content is found.
            if (matchingChunks.Count == 0)
            {
                return Results.Ok(new ChatResponse
                {
                    Answer =
                        "The PDF does not provide enough information to answer this question.",
                    RetrievedChunks = 0
                });
            }

            // Combine the retrieved chunks into one context.
            string context = string.Join(
                "\n\n",
                matchingChunks.Select((chunk, index) =>
                    $"PDF Source {index + 1}:\n{chunk.Content}"));

            // Generate an answer using GPT-4.1-mini.
            string answer =
                await chatService.GenerateAnswerAsync(
                    request.Question,
                    context);

            // Return the answer and retrieved chunk count.
            return Results.Ok(new ChatResponse
            {
                Answer = answer,
                RetrievedChunks = matchingChunks.Count
            });
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "An error occurred while processing the chat question.");

            return Results.Problem(
                detail: ex.Message,
                statusCode: 500);
        }
    });

// React SPA fallback.
// Unmatched frontend routes load React's index.html.
app.MapFallbackToFile("index.html");

app.Run();
