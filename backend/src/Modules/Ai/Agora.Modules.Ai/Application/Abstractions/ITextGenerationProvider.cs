using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Application.Abstractions;

public sealed record AiContextSnippet(string DocumentTitle, string Content);

public sealed record AiDialogueTurn(string Role, string Content);

public sealed record AiCharacterDialogueContext(
    string Code,
    string Name,
    string Role,
    int Age,
    string Personality,
    string SpeakingStyle,
    string Greeting,
    string RelationshipLevel,
    IReadOnlyList<AiDialogueTurn> RecentTurns,
    IReadOnlyList<string> Memories);

public sealed record AiGenerationRequest(
    AiCapability Capability,
    string SystemPrompt,
    string UserPrompt,
    string Topic,
    string Level,
    int QuestionCount,
    IReadOnlyList<AiContextSnippet> Context,
    AiCharacterDialogueContext? Character,
    string? UserMessage,
    string? SocialContext = null,
    string? SocialKind = null);

public sealed record AiGenerationResult(
    string Content,
    string Provider,
    string Model,
    long InputUnits,
    long OutputUnits,
    decimal CostEstimateUsd = 0m,
    int Attempts = 1);

public interface ITextGenerationProvider
{
    string ProviderId { get; }

    string ModelId { get; }

    Task<AiGenerationResult> GenerateAsync(
        AiGenerationRequest request,
        CancellationToken cancellationToken);
}

public interface ICharacterPromptCatalog
{
    string GetBehaviorPrompt(string characterCode);
}
