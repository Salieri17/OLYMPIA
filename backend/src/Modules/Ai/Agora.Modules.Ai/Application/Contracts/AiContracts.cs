namespace Agora.Modules.Ai.Application.Contracts;

public sealed record ExplanationRequest(string? Topic, Guid? DocumentId, string? Level);

public sealed record AiSourceResponse(Guid DocumentId, string DocumentTitle);

public sealed record ExplanationResponse(
    string Title,
    string Topic,
    string Level,
    string Explanation,
    IReadOnlyList<string> KeyPoints,
    IReadOnlyList<AiSourceResponse> Sources,
    bool IsAiGenerated,
    string Attribution,
    string Provider,
    string Model);

public sealed record QuizRequest(string? Topic, Guid? DocumentId, string? Level, int? QuestionCount);

public sealed record QuizQuestionResponse(
    string Prompt,
    IReadOnlyList<string> Options,
    int CorrectIndex,
    string Explanation);

public sealed record QuizResponse(
    string Title,
    string Topic,
    string Difficulty,
    IReadOnlyList<QuizQuestionResponse> Questions,
    IReadOnlyList<AiSourceResponse> Sources,
    bool IsAiGenerated,
    string Attribution,
    string Provider,
    string Model);

public sealed record CharacterResponse(
    Guid Id,
    string Code,
    string Name,
    string Role,
    string Tagline,
    string Description,
    string Personality,
    string SpeakingStyle,
    string Greeting,
    string CanonicalRelations,
    string VisualShape,
    string AccentColor,
    string SecondaryColor,
    string Motif,
    int Age,
    string BodyCode,
    string FaceCode,
    string OutfitCode,
    string? HatCode,
    string? AccessoryCode,
    string? BackpackCode,
    string? EffectCode,
    string BodyColor,
    string OutfitColor,
    string Material,
    string Animation,
    bool IsAi);

public sealed record RelationshipResponse(
    int Familiarity,
    string Level,
    int InteractionCount,
    DateTimeOffset? LastInteractionAt);

public sealed record ConversationMessageResponse(
    Guid Id,
    string Role,
    string Content,
    DateTimeOffset CreatedAt);

public sealed record ConversationResponse(
    CharacterResponse Character,
    RelationshipResponse Relationship,
    IReadOnlyList<ConversationMessageResponse> Messages,
    int MemoryCount);

public sealed record ChatRequest(string? Message);

public sealed record ChatResponse(
    string Reply,
    CharacterResponse Character,
    RelationshipResponse Relationship,
    bool IsAiGenerated,
    string Attribution,
    string Provider,
    string Model);

public sealed record AiProviderStatusResponse(
    string Provider,
    bool IsLocal,
    string? DefaultModel,
    bool SupportsEmbeddings,
    bool EmbeddingsConfigured,
    int TimeoutSeconds,
    int MaxRetries,
    int MaxRequestsPerMinute,
    int MaxInputCharacters,
    decimal MaxDailyBudgetUsd,
    IReadOnlyDictionary<string, string> TaskModels);

public sealed record AiProviderTestResponse(
    bool Success,
    string Provider,
    string Model,
    string? Content,
    int LatencyMs,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    int Attempts,
    string? Error);
