namespace Agora.Modules.Ai.Application.Abstractions;

public enum LlmTaskKind
{
    CharacterDialogue = 0,
    Explanation = 1,
    Quiz = 2,
    SocialPost = 3,
    SocialComment = 4,
    LessonPost = 5,
    Evaluation = 6,
    Moderation = 7,
    Diagnostic = 8,
}

public enum LlmResponseFormat
{
    Text = 0,
    JsonObject = 1,
}

public sealed record LlmMessage(string Role, string Content);

public sealed record LlmRequest(
    LlmTaskKind Task,
    IReadOnlyList<LlmMessage> Messages,
    double? Temperature = null,
    int? MaxOutputTokens = null,
    LlmResponseFormat ResponseFormat = LlmResponseFormat.Text,
    string? JsonSchema = null);

public sealed record LlmResponse(
    string Content,
    string Provider,
    string Model,
    long InputTokens,
    long OutputTokens,
    decimal EstimatedCostUsd,
    int Attempts);

public sealed class LlmProviderException : Exception
{
    public LlmProviderException(string message, bool isTransient, Exception? innerException = null)
        : base(message, innerException)
    {
        IsTransient = isTransient;
    }

    public bool IsTransient { get; }
}

/// <summary>
/// Puerto desacoplado de proveedores LLM del módulo Ai. Las operaciones son por
/// capacidad (texto, texto estructurado y embeddings) y no por proveedor.
/// </summary>
public interface ILLMProvider
{
    string ProviderId { get; }

    bool SupportsEmbeddings { get; }

    Task<LlmResponse> GenerateResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken);

    Task<LlmResponse> GenerateStructuredResponseAsync(
        LlmRequest request,
        CancellationToken cancellationToken);

    Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken);
}
