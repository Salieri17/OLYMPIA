using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Ai.Infrastructure.Persistence;

internal sealed class AiRepository(AiDbContext dbContext) : IAiRepository
{
    public async Task<IReadOnlyList<AiCharacter>> GetCharactersAsync(CancellationToken cancellationToken) =>
        await dbContext.Characters
            .AsNoTracking()
            .Where(character => character.IsPublished)
            .ToListAsync(cancellationToken);

    public Task<AiCharacter?> GetCharacterAsync(Guid characterId, CancellationToken cancellationToken) =>
        dbContext.Characters.SingleOrDefaultAsync(
            character => character.Id == characterId && character.IsPublished,
            cancellationToken);

    public Task<AiCharacter?> GetCharacterByCodeAsync(string code, CancellationToken cancellationToken) =>
        dbContext.Characters.SingleOrDefaultAsync(
            character => character.Code == code && character.IsPublished,
            cancellationToken);

    public Task<AiCharacterRelationship?> GetRelationshipAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken) =>
        dbContext.Relationships.SingleOrDefaultAsync(
            relationship => relationship.UserId == userId && relationship.CharacterId == characterId,
            cancellationToken);

    public async Task AddRelationshipAsync(
        AiCharacterRelationship relationship,
        CancellationToken cancellationToken) =>
        await dbContext.Relationships.AddAsync(relationship, cancellationToken);

    public async Task<IReadOnlyList<AiConversationMessage>> GetRecentMessagesAsync(
        Guid userId,
        Guid characterId,
        int take,
        CancellationToken cancellationToken)
    {
        var messages = await dbContext.Messages
            .AsNoTracking()
            .Where(message => message.UserId == userId && message.CharacterId == characterId)
            .OrderByDescending(message => message.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);
        return messages.OrderBy(message => message.CreatedAt).ToArray();
    }

    public async Task AddMessageAsync(AiConversationMessage message, CancellationToken cancellationToken) =>
        await dbContext.Messages.AddAsync(message, cancellationToken);

    public async Task<IReadOnlyList<AiCharacterMemory>> GetMemoriesAsync(
        Guid userId,
        Guid characterId,
        int take,
        CancellationToken cancellationToken) =>
        await dbContext.Memories
            .AsNoTracking()
            .Where(memory => memory.UserId == userId && memory.CharacterId == characterId)
            .OrderByDescending(memory => memory.CreatedAt)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AiCharacterMemory>> GetAllMemoriesAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken) =>
        await dbContext.Memories
            .Where(memory => memory.UserId == userId && memory.CharacterId == characterId)
            .OrderByDescending(memory => memory.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddMemoryAsync(AiCharacterMemory memory, CancellationToken cancellationToken) =>
        await dbContext.Memories.AddAsync(memory, cancellationToken);

    public void RemoveMemories(IEnumerable<AiCharacterMemory> memories) =>
        dbContext.Memories.RemoveRange(memories);

    public async Task RemoveMessagesAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken)
    {
        var messages = await dbContext.Messages
            .Where(message => message.UserId == userId && message.CharacterId == characterId)
            .ToListAsync(cancellationToken);
        if (messages.Count > 0)
        {
            dbContext.Messages.RemoveRange(messages);
        }
    }

    public void RemoveRelationship(AiCharacterRelationship relationship) =>
        dbContext.Relationships.Remove(relationship);

    public void AddUsageLog(AiUsageLog log) => dbContext.UsageLogs.Add(log);

    public async Task<IReadOnlyList<AiUsageLog>> GetUsageLogsSinceAsync(
        DateTimeOffset since,
        CancellationToken cancellationToken) =>
        await dbContext.UsageLogs
            .AsNoTracking()
            .Where(log => log.CreatedAt >= since)
            .ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
