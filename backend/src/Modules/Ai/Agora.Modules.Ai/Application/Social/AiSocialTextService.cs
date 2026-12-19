using System.Diagnostics;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Prompts;
using Agora.Modules.Ai.Application.Validation;
using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Application.Social;

public sealed class AiSocialTextService(
    IAiRepository repository,
    ITextGenerationProvider provider,
    ICharacterPromptCatalog promptCatalog,
    TimeProvider timeProvider) : IAiSocialTextService
{
    public string ProviderId => provider.ProviderId;

    public Task<AiSocialTextResponse> GenerateSocialPostAsync(
        Guid? userId,
        Guid characterId,
        IReadOnlyList<string> topics,
        CancellationToken cancellationToken)
    {
        var topicsList = topics
            .Select(topic => topic.Trim())
            .Where(topic => topic.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return GenerateAsync(
            userId,
            characterId,
            AiCapability.SocialPost,
            (character, context, behaviorPrompt) =>
                AiPromptTemplates.BuildSocialPost(character, context, behaviorPrompt, topicsList),
            cancellationToken);
    }

    public Task<AiSocialTextResponse> GenerateSocialCommentAsync(
        Guid? userId,
        Guid characterId,
        string socialContext,
        CancellationToken cancellationToken)
    {
        var trimmedContext = string.IsNullOrWhiteSpace(socialContext) ? "Publicación reciente del feed." : socialContext.Trim();
        return GenerateAsync(
            userId,
            characterId,
            AiCapability.SocialComment,
            (character, context, behaviorPrompt) =>
                AiPromptTemplates.BuildSocialComment(character, context, behaviorPrompt, trimmedContext),
            cancellationToken);
    }

    public Task<AiSocialTextResponse> GenerateLessonPostAsync(
        Guid? userId,
        Guid characterId,
        string lessonTitle,
        string kind,
        IReadOnlyList<string> keywords,
        string sourceExcerpt,
        CancellationToken cancellationToken)
    {
        var keywordsList = keywords
            .Select(keyword => keyword.Trim())
            .Where(keyword => keyword.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var excerpt = string.IsNullOrWhiteSpace(sourceExcerpt) ? "Sin extracto disponible." : sourceExcerpt.Trim();
        return GenerateAsync(
            userId,
            characterId,
            AiCapability.LessonPost,
            (character, context, behaviorPrompt) =>
                AiPromptTemplates.BuildLessonPost(
                    character,
                    context,
                    behaviorPrompt,
                    lessonTitle,
                    kind,
                    keywordsList,
                    excerpt),
            cancellationToken);
    }

    private async Task<AiSocialTextResponse> GenerateAsync(
        Guid? userId,
        Guid characterId,
        AiCapability capability,
        Func<AiCharacter, AiCharacterDialogueContext, string, AiGenerationRequest> createRequest,
        CancellationToken cancellationToken)
    {
        var character = await repository.GetCharacterAsync(characterId, cancellationToken)
            ?? throw new InvalidOperationException("Personaje IA no encontrado.");
        var dialogContext = new AiCharacterDialogueContext(
            character.Code,
            character.Name,
            character.Role,
            character.Age,
            character.Personality,
            character.SpeakingStyle,
            character.Greeting,
            "nuevo",
            [],
            []);
        var behaviorPrompt = promptCatalog.GetBehaviorPrompt(character.Code);
        var request = createRequest(character, dialogContext, behaviorPrompt);
        var stopwatch = Stopwatch.StartNew();
        AiGenerationResult generation;
        try
        {
            generation = await provider.GenerateAsync(request, cancellationToken);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            await SaveUsageAsync(
                userId,
                capability,
                provider.ProviderId,
                provider.ModelId,
                false,
                stopwatch.ElapsedMilliseconds,
                0,
                0,
                0m,
                exception.Message,
                cancellationToken);
            throw new InvalidOperationException("No se pudo generar el contenido social con IA.", exception);
        }

        stopwatch.Stop();
        var (content, validationError) = AiResponseValidator.ValidateCharacterReply(generation.Content);
        if (validationError is not null || content is null)
        {
            await SaveUsageAsync(
                userId,
                capability,
                generation.Provider,
                generation.Model,
                false,
                stopwatch.ElapsedMilliseconds,
                generation.InputUnits,
                generation.OutputUnits,
                generation.CostEstimateUsd,
                validationError ?? "Respuesta inválida.",
                cancellationToken);
            throw new InvalidOperationException("La respuesta social de IA no superó la validación.");
        }

        var maxLength = capability is AiCapability.SocialPost or AiCapability.LessonPost ? 1400 : 700;
        if (content.Length > maxLength)
        {
            content = content[..(maxLength - 1)].TrimEnd() + "…";
        }

        await SaveUsageAsync(
            userId,
            capability,
            generation.Provider,
            generation.Model,
            true,
            stopwatch.ElapsedMilliseconds,
            generation.InputUnits,
            generation.OutputUnits,
            generation.CostEstimateUsd,
            null,
            cancellationToken);

        return new AiSocialTextResponse(
            content,
            generation.Provider,
            generation.Model,
            true,
            AiPromptTemplates.Attribution);
    }

    private async Task SaveUsageAsync(
        Guid? userId,
        AiCapability capability,
        string providerName,
        string model,
        bool success,
        long latencyMs,
        long inputUnits,
        long outputUnits,
        decimal costEstimateUsd,
        string? error,
        CancellationToken cancellationToken)
    {
        repository.AddUsageLog(new AiUsageLog(
            Guid.NewGuid(),
            userId,
            capability,
            providerName,
            model,
            success,
            (int)Math.Min(latencyMs, int.MaxValue),
            inputUnits,
            outputUnits,
            costEstimateUsd,
            error,
            timeProvider.GetUtcNow()));
        await repository.SaveChangesAsync(cancellationToken);
    }
}
