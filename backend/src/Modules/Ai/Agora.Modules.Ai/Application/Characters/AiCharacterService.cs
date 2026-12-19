using System.Diagnostics;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Common;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Ai.Application.Prompts;
using Agora.Modules.Ai.Application.Validation;
using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Application.Characters;

public sealed class AiCharacterService(
    IAiRepository repository,
    ITextGenerationProvider provider,
    ICharacterPromptCatalog promptCatalog,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<CharacterResponse>> GetCharactersAsync(CancellationToken cancellationToken)
    {
        var characters = await repository.GetCharactersAsync(cancellationToken);
        return characters
            .OrderBy(character => character.SortOrder)
            .Select(MapCharacter)
            .ToArray();
    }

    public async Task<CharacterResponse?> GetCharacterAsync(Guid characterId, CancellationToken cancellationToken)
    {
        var character = await repository.GetCharacterAsync(characterId, cancellationToken);
        return character is null ? null : MapCharacter(character);
    }

    public async Task<AiResult<ConversationResponse>> GetConversationAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken)
    {
        var character = await repository.GetCharacterAsync(characterId, cancellationToken);
        if (character is null)
        {
            return AiResult<ConversationResponse>.NotFound("Personaje no encontrado.");
        }

        var relationship = await repository.GetRelationshipAsync(userId, characterId, cancellationToken);
        var messages = await repository.GetRecentMessagesAsync(userId, characterId, 20, cancellationToken);
        var memories = await repository.GetAllMemoriesAsync(userId, characterId, cancellationToken);

        return AiResult<ConversationResponse>.Ok(new ConversationResponse(
            MapCharacter(character),
            MapRelationship(relationship),
            messages.Select(MapMessage).ToArray(),
            memories.Count));
    }

    public async Task<AiResult<ChatResponse>> ChatAsync(
        Guid userId,
        Guid characterId,
        ChatRequest request,
        CancellationToken cancellationToken)
    {
        var character = await repository.GetCharacterAsync(characterId, cancellationToken);
        if (character is null)
        {
            return AiResult<ChatResponse>.NotFound("Personaje no encontrado.");
        }

        var message = request.Message?.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return AiResult<ChatResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["message"] = ["El mensaje es obligatorio."],
            });
        }

        if (message.Length > 1000)
        {
            return AiResult<ChatResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["message"] = ["El mensaje no puede superar los 1000 caracteres."],
            });
        }

        var relationship = await repository.GetRelationshipAsync(userId, characterId, cancellationToken);
        if (relationship is null)
        {
            relationship = new AiCharacterRelationship(userId, characterId);
            await repository.AddRelationshipAsync(relationship, cancellationToken);
        }

        var recentMessages = await repository.GetRecentMessagesAsync(userId, characterId, 8, cancellationToken);
        var memories = await repository.GetMemoriesAsync(userId, characterId, 3, cancellationToken);
        var dialogueContext = new AiCharacterDialogueContext(
            character.Code,
            character.Name,
            character.Role,
            character.Age,
            character.Personality,
            character.SpeakingStyle,
            character.Greeting,
            relationship.GetLevel(),
            recentMessages
                .Select(item => new AiDialogueTurn(
                    item.Role == AiMessageRole.User ? "user" : "assistant",
                    item.Content))
                .ToArray(),
            memories.Select(memory => memory.Summary).ToArray());
        var behaviorPrompt = promptCatalog.GetBehaviorPrompt(character.Code);
        var generationRequest = AiPromptTemplates.BuildCharacterDialogue(
            character,
            dialogueContext,
            behaviorPrompt,
            message);

        var stopwatch = Stopwatch.StartNew();
        AiGenerationResult generation;
        try
        {
            generation = await provider.GenerateAsync(generationRequest, cancellationToken);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            await SaveFailureUsageAsync(
                userId,
                provider.ProviderId,
                provider.ModelId,
                stopwatch.ElapsedMilliseconds,
                exception.Message,
                cancellationToken);
            return AiResult<ChatResponse>.BadGateway("No se pudo completar la conversación con el proveedor de IA.");
        }

        stopwatch.Stop();
        var (reply, validationError) = AiResponseValidator.ValidateCharacterReply(generation.Content);
        if (validationError is not null || reply is null)
        {
            await SaveFailureUsageAsync(
                userId,
                generation.Provider,
                generation.Model,
                stopwatch.ElapsedMilliseconds,
                validationError ?? "Respuesta inválida.",
                cancellationToken,
                generation.CostEstimateUsd);
            return AiResult<ChatResponse>.BadGateway(
                "La respuesta del personaje no superó la validación.");
        }

        var now = timeProvider.GetUtcNow();
        await repository.AddMessageAsync(
            new AiConversationMessage(Guid.NewGuid(), userId, characterId, AiMessageRole.User, message, now),
            cancellationToken);
        await repository.AddMessageAsync(
            new AiConversationMessage(Guid.NewGuid(), userId, characterId, AiMessageRole.Assistant, reply, now),
            cancellationToken);

        relationship.RegisterInteraction(now);

        var existingMemories = await repository.GetAllMemoriesAsync(userId, characterId, cancellationToken);
        var summary = message.Length > 280 ? message[..280] : message;
        await repository.AddMemoryAsync(
            new AiCharacterMemory(Guid.NewGuid(), userId, characterId, summary, now),
            cancellationToken);
        var obsoleteMemories = existingMemories
            .OrderByDescending(memory => memory.CreatedAt)
            .Skip(4)
            .ToArray();
        if (obsoleteMemories.Length > 0)
        {
            repository.RemoveMemories(obsoleteMemories);
        }

        repository.AddUsageLog(new AiUsageLog(
            Guid.NewGuid(),
            userId,
            AiCapability.CharacterDialogue,
            generation.Provider,
            generation.Model,
            true,
            (int)Math.Min(stopwatch.ElapsedMilliseconds, int.MaxValue),
            generation.InputUnits,
            generation.OutputUnits,
            generation.CostEstimateUsd,
            null,
            now));
        await repository.SaveChangesAsync(cancellationToken);

        return AiResult<ChatResponse>.Ok(new ChatResponse(
            reply,
            MapCharacter(character),
            MapRelationship(relationship),
            true,
            AiPromptTemplates.Attribution,
            generation.Provider,
            generation.Model));
    }

    public async Task<bool> ClearConversationAsync(
        Guid userId,
        Guid characterId,
        CancellationToken cancellationToken)
    {
        var character = await repository.GetCharacterAsync(characterId, cancellationToken);
        if (character is null)
        {
            return false;
        }

        await repository.RemoveMessagesAsync(userId, characterId, cancellationToken);
        var memories = await repository.GetAllMemoriesAsync(userId, characterId, cancellationToken);
        if (memories.Count > 0)
        {
            repository.RemoveMemories(memories);
        }

        var relationship = await repository.GetRelationshipAsync(userId, characterId, cancellationToken);
        if (relationship is not null)
        {
            repository.RemoveRelationship(relationship);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task SaveFailureUsageAsync(
        Guid userId,
        string providerName,
        string model,
        long latencyMs,
        string error,
        CancellationToken cancellationToken,
        decimal costEstimateUsd = 0m)
    {
        repository.AddUsageLog(new AiUsageLog(
            Guid.NewGuid(),
            userId,
            AiCapability.CharacterDialogue,
            providerName,
            model,
            false,
            (int)Math.Min(latencyMs, int.MaxValue),
            0,
            0,
            costEstimateUsd,
            error,
            timeProvider.GetUtcNow()));
        await repository.SaveChangesAsync(cancellationToken);
    }

    private static CharacterResponse MapCharacter(AiCharacter character)
    {
        var visual = CharacterVisualDefaults.Resolve(character.Code, character);
        return new(
            character.Id,
            character.Code,
            character.Name,
            character.Role,
            character.Tagline,
            character.Description,
            character.Personality,
            character.SpeakingStyle,
            character.Greeting,
            character.CanonicalRelations,
            character.VisualShape,
            CharacterVisualDefaults.IsValidHexColor(character.AccentColor) ? character.AccentColor : visual.BodyColor,
            CharacterVisualDefaults.IsValidHexColor(character.SecondaryColor) ? character.SecondaryColor : visual.OutfitColor,
            character.Motif,
            visual.Age,
            visual.BodyCode,
            visual.FaceCode,
            visual.OutfitCode,
            visual.HatCode,
            visual.AccessoryCode,
            visual.BackpackCode,
            visual.EffectCode,
            visual.BodyColor,
            visual.OutfitColor,
            visual.Material,
            visual.Animation,
            true);
    }

    private static RelationshipResponse MapRelationship(AiCharacterRelationship? relationship) =>
        relationship is null
            ? new RelationshipResponse(0, "nuevo", 0, null)
            : new RelationshipResponse(
                relationship.Familiarity,
                relationship.GetLevel(),
                relationship.InteractionCount,
                relationship.LastInteractionAt);

    private static ConversationMessageResponse MapMessage(AiConversationMessage message) =>
        new(
            message.Id,
            message.Role == AiMessageRole.User ? "user" : "assistant",
            message.Content,
            message.CreatedAt);
}
