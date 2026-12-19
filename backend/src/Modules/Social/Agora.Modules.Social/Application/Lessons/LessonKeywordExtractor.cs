using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Agora.Modules.Social.Application.Lessons;

public static class LessonKeywordExtractor
{
    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "para", "como", "pero", "porque", "cuando", "donde", "desde", "hasta", "entre", "sobre",
        "también", "tambien", "muy", "mas", "más", "este", "esta", "estos", "estas", "esos", "esas",
        "como", "cual", "cuales", "quien", "quienes", "todo", "toda", "todos", "todas", "otro", "otra",
        "otros", "otras", "sino", "hace", "puede", "pueden", "tiene", "tienen", "ser", "son", "fue",
        "fueron", "está", "estan", "están", "solo", "sólo", "aunque", "mientras", "mediante", "sobre",
        "within", "which", "there", "their", "these", "those", "about", "after", "before", "between",
        "could", "would", "should", "other", "using", "where", "when", "because", "therefore", "however",
        "figure", "figures", "chapter", "section", "table", "tables", "example", "examples", "equation",
        "equations", "number", "given", "since", "thus", "also", "have", "been", "were", "this", "that",
        "with", "from", "into", "than", "then", "some", "such", "only", "more", "most", "very", "each",
        "used", "using", "case", "cases", "thus", "here", "they", "them", "will", "shall", "must",
        "often", "most", "many", "much", "make", "made", "part", "same", "both", "each", "first",
        "second", "third", "show", "shows", "shown", "give", "gives", "given", "find", "found",
        "line", "lines", "point", "points", "time", "times", "form", "forms", "value", "values",
        "ofthe", "tothe", "inthe", "andthe", "forthe", "withthe", "fromthe", "onthe", "atthe",
        "tobe", "isa", "aswell", "canbe", "maynot", "donot", "doesnot", "notonly", "suchas",
    };

    public static IReadOnlyList<string> ExtractKeywords(IEnumerable<string> texts, int take = 5)
    {
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var text in texts)
        {
            foreach (Match match in Regex.Matches(NormalizeForTokens(text), "[a-z0-9]+"))
            {
                var token = match.Value;
                if (token.Length < 4 || token.All(char.IsDigit) || StopWords.Contains(token))
                {
                    continue;
                }

                counts[token] = counts.GetValueOrDefault(token) + 1;
            }
        }

        return counts
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(take)
            .Select(pair => pair.Key)
            .ToArray();
    }

    public static string BuildTitle(IReadOnlyList<string> keywords, int lessonNumber, string documentTitle)
    {
        if (keywords.Count == 0)
        {
            return $"Lección {lessonNumber}";
        }

        var chosen = new List<string>();
        foreach (var keyword in keywords)
        {
            if (keyword.Length < 4 || keyword.All(char.IsDigit) || IsStopWord(keyword))
            {
                continue;
            }

            // Evita títulos redundantes del tipo "Stars Star" o "Star Stars".
            if (chosen.Any(existing =>
                    existing.StartsWith(keyword, StringComparison.OrdinalIgnoreCase) ||
                    keyword.StartsWith(existing, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            chosen.Add(keyword);
            if (chosen.Count == 2)
            {
                break;
            }
        }

        if (chosen.Count == 0)
        {
            return $"Lección {lessonNumber}";
        }

        var words = chosen.Select(CapitalizeFirst).ToArray();
        if (words.Length == 1)
        {
            return words[0];
        }

        var title = $"{words[0]} {words[1]}";
        return title.Length > 80 ? title[..79].TrimEnd() + "…" : title;
    }

    public static string BuildExcerpt(IReadOnlyList<string> chunks, IReadOnlyList<string> keywords, int maxLength = 1800)
    {
        if (chunks.Count == 0)
        {
            return string.Empty;
        }

        var normalizedKeywords = keywords.Select(keyword => keyword.ToLowerInvariant()).ToArray();
        var bestChunk = chunks[0];
        var bestScore = -1;
        foreach (var chunk in chunks)
        {
            var normalized = chunk.ToLowerInvariant();
            var score = normalizedKeywords.Count(keyword => normalized.Contains(keyword, StringComparison.Ordinal));
            if (score > bestScore)
            {
                bestScore = score;
                bestChunk = chunk;
            }
        }

        var clean = Regex.Replace(bestChunk, @"\s+", " ").Trim();
        if (clean.Length == 0)
        {
            clean = Regex.Replace(chunks[0], @"\s+", " ").Trim();
        }

        var result = clean;
        if (result.Length < 120 && chunks.Count > 1)
        {
            var extra = Regex.Replace(chunks[1], @"\s+", " ").Trim();
            result = $"{result} {extra}".Trim();
        }

        return result.Length > maxLength ? result[..(maxLength - 1)].TrimEnd() + "…" : result;
    }

    public static string NormalizeForSearch(string value)
    {
        var normalized = NormalizeForTokens(value);
        return Regex.Replace(normalized, @"\s+", " ").Trim();
    }

    public static string NormalizeForTokens(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var lowered = char.ToLowerInvariant(character);
            builder.Append(char.IsLetterOrDigit(lowered) ? lowered : ' ');
        }

        return builder.ToString();
    }

    public static bool IsStopWord(string token) => StopWords.Contains(token);

    private static string CapitalizeFirst(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpperInvariant(value[0]) + value[1..];
}
