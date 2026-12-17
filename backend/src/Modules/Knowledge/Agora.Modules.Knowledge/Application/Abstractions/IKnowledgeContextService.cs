using Agora.Modules.Knowledge.Application.Contracts;

namespace Agora.Modules.Knowledge.Application.Abstractions;

public interface IKnowledgeContextService
{
    Task<KnowledgeSearchResult> SearchAsync(
        Guid ownerId,
        SearchKnowledgeRequest request,
        CancellationToken cancellationToken);
}
