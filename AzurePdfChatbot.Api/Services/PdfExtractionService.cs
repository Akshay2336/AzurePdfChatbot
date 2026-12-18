
using System.Text;
using UglyToad.PdfPig;

namespace AzurePdfChatbot.Api.Services;

public class PdfExtractionService
{
    // Extract readable text from the downloaded PDF stream.
    public string ExtractText(Stream pdfStream)
    {
        // Store the extracted text from all PDF pages.
        StringBuilder extractedText = new StringBuilder();

        // Open the PDF using PdfPig.
        using (PdfDocument document = PdfDocument.Open(pdfStream))
        {
            // Read each page one by one.
            foreach (var page in document.GetPages())
            {
                // Extract text from the current page.
                string pageText = page.Text;

                // Add the extracted text to the result.
                extractedText.AppendLine(pageText);

                // Add a separator between pages.
                extractedText.AppendLine();
            }
        }

        // Return the complete extracted text.
        return extractedText.ToString();
    }
}
