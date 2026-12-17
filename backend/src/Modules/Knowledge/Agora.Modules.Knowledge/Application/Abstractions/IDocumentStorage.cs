namespace Agora.Modules.Knowledge.Application.Abstractions;

public interface IDocumentStorage
{
    Task<string> SaveAsync(Guid ownerId, Guid documentId, Stream content, CancellationToken cancellationToken);

    Task<Stream> OpenReadAsync(Guid ownerId, string storageKey, CancellationToken cancellationToken);

    Task DeleteAsync(Guid ownerId, string storageKey, CancellationToken cancellationToken);
}
