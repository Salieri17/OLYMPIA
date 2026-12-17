using System.Text;
using Agora.Modules.Knowledge.Application.Abstractions;
using UglyToad.PdfPig;

namespace Agora.Modules.Knowledge.Infrastructure.Processing;

public sealed class DocumentTextExtractor : ITextExtractor
{
    public async Task<string> ExtractAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        switch (extension)
        {
            case ".txt":
            case ".md":
            case ".markdown":
                using (var reader = new StreamReader(
                           content,
                           Encoding.UTF8,
                           detectEncodingFromByteOrderMarks: true,
                           bufferSize: 4096,
                           leaveOpen: true))
                {
                    return await reader.ReadToEndAsync(cancellationToken);
                }
            case ".pdf":
                return await Task.Run(() => ExtractPdf(content), cancellationToken);
            default:
                throw new NotSupportedException("Formato de documento no soportado.");
        }
    }

    private static string ExtractPdf(Stream content)
    {
        using var document = PdfDocument.Open(content);
        var builder = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            var pageText = page.Text;
            if (!string.IsNullOrWhiteSpace(pageText))
            {
                builder.AppendLine(pageText);
            }
        }

        return builder.ToString();
    }
}
