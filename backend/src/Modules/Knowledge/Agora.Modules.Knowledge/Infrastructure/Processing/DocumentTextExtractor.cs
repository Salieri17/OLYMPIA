using System.Text;
using Agora.Modules.Knowledge.Application.Abstractions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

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
                return await Task.Run(() => ExtractPdf(content, cancellationToken), cancellationToken);
            default:
                throw new NotSupportedException("Formato de documento no soportado.");
        }
    }

    private static string ExtractPdf(Stream content, CancellationToken cancellationToken)
    {
        using var document = PdfDocument.Open(content);
        var builder = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pageText = ExtractPage(page);
            if (!string.IsNullOrWhiteSpace(pageText))
            {
                builder.AppendLine(pageText.Trim());
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// Reconstruye el texto de una página a partir de los glifos y sus posiciones:
    /// agrupa por línea base, separa palabras por el hueco horizontal (los PDFs no
    /// suelen incluir glifos de espacio), separa columnas por el pasillo vertical y
    /// conserva el orden de lectura de arriba abajo y de izquierda a derecha.
    /// </summary>
    private static string ExtractPage(Page page)
    {
        var letters = page.Letters
            .Where(letter => !string.IsNullOrWhiteSpace(letter.Value))
            .ToList();
        if (letters.Count == 0)
        {
            return page.Text;
        }

        var heights = letters
            .Select(letter => letter.BoundingBox.Height)
            .Where(height => height > 0)
            .OrderBy(height => height)
            .ToList();
        var widths = letters
            .Select(letter => letter.BoundingBox.Width)
            .Where(width => width > 0)
            .OrderBy(width => width)
            .ToList();
        var medianHeight = heights.Count > 0 ? heights[heights.Count / 2] : 10d;
        var medianWidth = widths.Count > 0 ? widths[widths.Count / 2] : 5d;
        var lineTolerance = Math.Max(2d, medianHeight * 0.45);
        var spaceThreshold = Math.Max(1d, medianWidth * 0.32);
        var columnGapThreshold = Math.Max(12d, medianWidth * 3d);

        var lines = new List<List<Letter>>();
        foreach (var letter in letters
                     .OrderByDescending(item => item.StartBaseLine.Y)
                     .ThenBy(item => item.StartBaseLine.X))
        {
            var baseline = letter.StartBaseLine.Y;
            var line = lines.FirstOrDefault(candidate =>
                Math.Abs(candidate[0].StartBaseLine.Y - baseline) <= lineTolerance);
            if (line is null)
            {
                line = [];
                lines.Add(line);
            }

            line.Add(letter);
        }

        var fragments = new List<TextFragment>();
        foreach (var line in lines)
        {
            var ordered = line.OrderBy(letter => letter.BoundingBox.Left).ToList();
            var current = new List<Letter>();
            foreach (var letter in ordered)
            {
                if (current.Count > 0)
                {
                    var previous = current[^1];
                    var gap = letter.BoundingBox.Left - previous.BoundingBox.Right;
                    if (gap > columnGapThreshold)
                    {
                        fragments.Add(BuildFragment(current, spaceThreshold));
                        current = [];
                    }
                }

                current.Add(letter);
            }

            if (current.Count > 0)
            {
                fragments.Add(BuildFragment(current, spaceThreshold));
            }
        }

        var gutter = FindColumnGutter(page.Width, fragments);
        var linesOut = new List<string>();
        if (gutter is not null)
        {
            var pendingLeft = new List<TextFragment>();
            var pendingRight = new List<TextFragment>();
            void FlushColumns()
            {
                linesOut.AddRange(pendingLeft
                    .OrderByDescending(fragment => fragment.Baseline)
                    .ThenBy(fragment => fragment.Left)
                    .Select(fragment => fragment.Text));
                linesOut.AddRange(pendingRight
                    .OrderByDescending(fragment => fragment.Baseline)
                    .ThenBy(fragment => fragment.Left)
                    .Select(fragment => fragment.Text));
                pendingLeft.Clear();
                pendingRight.Clear();
            }

            foreach (var fragment in fragments
                         .OrderByDescending(item => item.Baseline)
                         .ThenBy(item => item.Left))
            {
                var spansColumns = fragment.Left < gutter.Value - 4 && fragment.Right > gutter.Value + 4;
                if (spansColumns)
                {
                    FlushColumns();
                    linesOut.Add(fragment.Text);
                }
                else if (fragment.Left < gutter.Value)
                {
                    pendingLeft.Add(fragment);
                }
                else
                {
                    pendingRight.Add(fragment);
                }
            }

            FlushColumns();
        }
        else
        {
            linesOut.AddRange(fragments
                .OrderByDescending(fragment => fragment.Baseline)
                .ThenBy(fragment => fragment.Left)
                .Select(fragment => fragment.Text));
        }

        return JoinLines(linesOut);
    }

    private static double? FindColumnGutter(double pageWidth, IReadOnlyList<TextFragment> fragments)
    {
        var narrow = fragments
            .Where(fragment => fragment.Right - fragment.Left > 8 && fragment.Right - fragment.Left < pageWidth * 0.55)
            .ToList();
        if (narrow.Count < 6)
        {
            return null;
        }

        var bestWidth = 0;
        double? bestGutter = null;
        var runStart = -1;
        var start = (int)(pageWidth * 0.25);
        var end = (int)(pageWidth * 0.75);
        for (var x = start; x <= end + 1; x++)
        {
            var crossing = x <= end && narrow.Any(fragment => fragment.Left < x - 1 && fragment.Right > x + 1);
            if (crossing)
            {
                if (runStart >= 0 && x - runStart > bestWidth)
                {
                    var leftCount = narrow.Count(fragment => fragment.Right <= runStart + 4);
                    var rightCount = narrow.Count(fragment => fragment.Left >= x - 4);
                    if (leftCount >= 3 && rightCount >= 3)
                    {
                        bestWidth = x - runStart;
                        bestGutter = (runStart + x) / 2d;
                    }
                }

                runStart = -1;
            }
            else if (runStart < 0)
            {
                runStart = x;
            }
        }

        return bestGutter;
    }

    private static TextFragment BuildFragment(IReadOnlyList<Letter> letters, double spaceThreshold)
    {
        var builder = new StringBuilder();
        Letter? previous = null;
        foreach (var letter in letters)
        {
            if (previous is not null)
            {
                var gap = letter.BoundingBox.Left - previous.BoundingBox.Right;
                if (gap > spaceThreshold)
                {
                    builder.Append(' ');
                }
            }

            builder.Append(letter.Value);
            previous = letter;
        }

        return new TextFragment(
            builder.ToString(),
            letters.Min(letter => letter.BoundingBox.Left),
            letters.Max(letter => letter.BoundingBox.Right),
            letters[0].StartBaseLine.Y);
    }

    private static string JoinLines(IReadOnlyList<string> lines)
    {
        var builder = new StringBuilder();
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                var last = builder[^1];
                if (last == '-' && builder.Length > 1 && char.IsLetter(builder[^2]) && char.IsLetter(line[0]))
                {
                    builder.Length -= 1;
                }
                else if (char.IsLetterOrDigit(last) && char.IsLetterOrDigit(line[0]))
                {
                    builder.Append(' ');
                }
                else if (last != ' ')
                {
                    builder.Append(' ');
                }
            }

            builder.Append(line);
        }

        return builder.ToString();
    }

    private sealed record TextFragment(string Text, double Left, double Right, double Baseline);
}
