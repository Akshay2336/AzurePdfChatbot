
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Indexes.Models;

namespace AzurePdfChatbot.Api.Models;

public class PdfChunkDocument
{
    // Unique identifier for each chunk.
    [SimpleField(IsKey = true, IsFilterable = true)]
    public string Id { get; set; } = string.Empty;

    // Name of the original PDF file.
    [SimpleField(IsFilterable = true)]
    public string FileName { get; set; } = string.Empty;

    // Actual text extracted from the PDF.
    [SearchableField(IsFilterable = false)]
    public string Content { get; set; } = string.Empty;

    // Position of this chunk in the document.
    [SimpleField(IsFilterable = true, IsSortable = true)]
    public int ChunkNumber { get; set; }

    // Embedding vector containing 1536 numerical values.
    [VectorSearchField(
        VectorSearchDimensions = 1536,
        VectorSearchProfileName = "pdf-vector-profile")]
    public ReadOnlyMemory<float> ContentVector { get; set; }
}
