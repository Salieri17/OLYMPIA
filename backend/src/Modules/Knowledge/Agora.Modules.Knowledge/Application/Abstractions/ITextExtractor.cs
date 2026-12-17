namespace Agora.Modules.Knowledge.Application.Abstractions;

public interface ITextExtractor
{
    Task<string> ExtractAsync(Stream content, string fileName, CancellationToken cancellationToken);
}
