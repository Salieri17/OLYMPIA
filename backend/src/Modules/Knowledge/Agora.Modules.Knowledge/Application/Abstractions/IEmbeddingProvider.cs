namespace Agora.Modules.Knowledge.Application.Abstractions;

public interface IEmbeddingProvider
{
    string ModelId { get; }

    int Dimensions { get; }

    Task<float[]> EmbedAsync(string text, CancellationToken cancellationToken);
}
