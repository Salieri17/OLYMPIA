using System.Globalization;
using System.Text;
using Agora.Modules.Knowledge.Application.Abstractions;

namespace Agora.Modules.Knowledge.Infrastructure.Processing;

/// <summary>
/// Embeddings deterministas locales por hashing de términos. Permiten desarrollar y
/// probar el flujo completo sin proveedor externo; no sustituyen a un modelo semántico
/// real, que se integrará a través del puerto IEmbeddingProvider en la Fase 4.
/// </summary>
public sealed class LocalHashingEmbeddingProvider : IEmbeddingProvider
{
    public const int VectorDimensions = 384;

    public string ModelId => "local-hash-384-v1";

    public int Dimensions => VectorDimensions;

    public Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken)
    {
        var vector = new float[VectorDimensions];
        var tokens = Tokenize(text);
        if (tokens.Count == 0)
        {
            var fallbackHash = Fnv1a(text.Trim().ToLowerInvariant());
            vector[(int)(fallbackHash % VectorDimensions)] = 1f;
            return Task.FromResult(vector);
        }

        foreach (var token in tokens)
        {
            var hash = Fnv1a(token);
            var index = (int)(hash % VectorDimensions);
            var sign = (hash & 1UL) == 0 ? 1f : -1f;
            vector[index] += sign;
        }

        double norm = 0;
        for (var index = 0; index < vector.Length; index++)
        {
            norm += vector[index] * vector[index];
        }

        if (norm > 0)
        {
            var magnitude = (float)Math.Sqrt(norm);
            for (var index = 0; index < vector.Length; index++)
            {
                vector[index] /= magnitude;
            }
        }

        return Task.FromResult(vector);
    }

    private static List<string> Tokenize(string text)
    {
        var normalized = RemoveDiacritics(text.Normalize(NormalizationForm.FormD)).ToLowerInvariant();
        var tokens = new List<string>();
        var current = new StringBuilder();

        foreach (var character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(character);
            }
            else if (current.Length > 0)
            {
                if (current.Length >= 2)
                {
                    tokens.Add(current.ToString());
                }

                current.Clear();
            }
        }

        if (current.Length >= 2)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    private static string RemoveDiacritics(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static ulong Fnv1a(string value)
    {
        const ulong offset = 14695981039346656037;
        const ulong prime = 1099511628211;
        var hash = offset;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= prime;
        }

        return hash;
    }
}
