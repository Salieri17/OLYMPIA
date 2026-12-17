using System.Text;

namespace Agora.Modules.Knowledge.Application;

public sealed class TextChunker
{
    public const int DefaultMaxCharacters = 900;
    public const int DefaultOverlapCharacters = 120;

    public IReadOnlyList<string> Chunk(
        string text,
        int maxCharacters = DefaultMaxCharacters,
        int overlapCharacters = DefaultOverlapCharacters)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var words = text
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return [];
        }

        var chunks = new List<string>();
        var current = new List<string>();
        var currentLength = 0;

        foreach (var word in words)
        {
            var addedLength = current.Count == 0 ? word.Length : word.Length + 1;
            if (current.Count > 0 && currentLength + addedLength > maxCharacters)
            {
                chunks.Add(string.Join(' ', current));
                current = TakeOverlapTail(current, overlapCharacters);
                currentLength = current.Sum(item => item.Length) + Math.Max(0, current.Count - 1);
            }

            current.Add(word);
            currentLength += current.Count == 1 ? word.Length : word.Length + 1;
        }

        if (current.Count > 0)
        {
            var last = string.Join(' ', current);
            if (chunks.Count == 0 || !string.Equals(chunks[^1], last, StringComparison.Ordinal))
            {
                chunks.Add(last);
            }
        }

        return chunks;
    }

    private static List<string> TakeOverlapTail(List<string> words, int overlapCharacters)
    {
        if (overlapCharacters <= 0)
        {
            return [];
        }

        var tail = new List<string>();
        var length = 0;
        for (var index = words.Count - 1; index >= 0; index--)
        {
            var wordLength = words[index].Length + (tail.Count > 0 ? 1 : 0);
            if (length + wordLength > overlapCharacters && tail.Count > 0)
            {
                break;
            }

            tail.Insert(0, words[index]);
            length += wordLength;
        }

        return tail;
    }
}
