
namespace AzurePdfChatbot.Api.Services;

public class TextChunkingService
{
    // Maximum number of characters in each chunk.
    private const int ChunkSize = 1800;

    // Number of characters repeated between consecutive chunks.
    private const int OverlapSize = 200;

    public List<string> CreateChunks(string extractedText)
    {
        // Store all generated chunks.
        List<string> chunks = new List<string>();

        // Validate the input text.
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            return chunks;
        }

        // Start reading from the beginning of the text.
        int startIndex = 0;

        while (startIndex < extractedText.Length)
        {
            // Calculate how many characters are available.
            int remainingCharacters =
                extractedText.Length - startIndex;

            // Avoid reading beyond the end of the text.
            int currentChunkSize =
                Math.Min(ChunkSize, remainingCharacters);

            // Extract the current chunk.
            string chunk = extractedText
                .Substring(startIndex, currentChunkSize)
                .Trim();

            // Store non-empty chunks.
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }

            // Move forward while preserving the configured overlap.
            startIndex += ChunkSize - OverlapSize;
        }

        return chunks;
    }
}
