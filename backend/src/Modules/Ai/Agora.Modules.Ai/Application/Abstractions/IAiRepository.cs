using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Application.Abstractions;

public interface IAiRepository
{
    Task<IReadOnlyList<AiCharacter>> GetCharactersAsync(CancellationToken cancellationToken);

    Task<AiCharacter?> GetCharacterAsync(Guid characterId, CancellationToken cancellationToken);

    Task<AiCharacter?> GetCharacterByCodeAsync(string code, CancellationToken cancellationToken);

    Task<AiCharacterRelationship?> GetRelationshipAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken);

    Task AddRelationshipAsync(AiCharacterRelationship relationship, CancellationToken cancellationToken);

    Task<IReadOnlyList<AiConversationMessage>> GetRecentMessagesAsync(
        Guid userId,
        Guid characterId,
        int take,
        CancellationToken cancellationToken);

    Task AddMessageAsync(AiConversationMessage message, CancellationToken cancellationToken);

    Task<IReadOnlyList<AiCharacterMemory>> GetMemoriesAsync(
        Guid userId,
        Guid characterId,
        int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AiCharacterMemory>> GetAllMemoriesAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken);

    Task AddMemoryAsync(AiCharacterMemory memory, CancellationToken cancellationToken);

    void RemoveMemories(IEnumerable<AiCharacterMemory> memories);

    Task RemoveMessagesAsync(Guid userId, Guid characterId, CancellationToken cancellationToken);

    void RemoveRelationship(AiCharacterRelationship relationship);

    void AddUsageLog(AiUsageLog log);

    Task<IReadOnlyList<AiUsageLog>> GetUsageLogsSinceAsync(
        DateTimeOffset since,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
