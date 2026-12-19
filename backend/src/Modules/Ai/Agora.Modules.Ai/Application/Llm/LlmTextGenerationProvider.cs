using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Configuration;
using Agora.Modules.Ai.Domain;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Ai.Application.Llm;

/// <summary>
/// Adapta el puerto de alto nivel ITextGenerationProvider que ya usan los servicios
/// de contenido/personajes al puerto desacoplado ILLMProvider y sus opciones por tarea.
/// </summary>
public sealed class LlmTextGenerationProvider(
    ILLMProvider llmProvider,
    IOptions<AiOptions> options) : ITextGenerationProvider
{
    public string ProviderId => llmProvider.ProviderId;

    public string ModelId
    {
        get
        {
            var configured = options.Value.DefaultModel ?? options.Value.ResolveEndpoint().Model;
            return string.IsNullOrWhiteSpace(configured) ? "multi-model" : configured.Trim();
        }
    }

    public async Task<AiGenerationResult> GenerateAsync(
        AiGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var messages = BuildMessages(request);
        var structured = request.Capability is AiCapability.Explanation or AiCapability.Quiz;
        var llmRequest = new LlmRequest(
            MapCapability(request.Capability),
            messages,
            ResponseFormat: structured ? LlmResponseFormat.JsonObject : LlmResponseFormat.Text);
        var response = structured
            ? await llmProvider.GenerateStructuredResponseAsync(llmRequest, cancellationToken)
            : await llmProvider.GenerateResponseAsync(llmRequest, cancellationToken);
        return new AiGenerationResult(
            response.Content,
            response.Provider,
            response.Model,
            response.InputTokens,
            response.OutputTokens,
            response.EstimatedCostUsd,
            response.Attempts);
    }

    private static IReadOnlyList<LlmMessage> BuildMessages(AiGenerationRequest request)
    {
        var messages = new List<LlmMessage>
        {
            new("system", request.SystemPrompt),
        };

        if (request.Capability == AiCapability.CharacterDialogue && request.Character is not null)
        {
            foreach (var turn in request.Character.RecentTurns.TakeLast(12))
            {
                var role = string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                    ? "assistant"
                    : "user";
                messages.Add(new LlmMessage(role, turn.Content));
            }

            messages.Add(new LlmMessage("user", request.UserMessage ?? request.UserPrompt));
            return messages;
        }

        messages.Add(new LlmMessage("user", request.UserPrompt));
        return messages;
    }

    private static LlmTaskKind MapCapability(AiCapability capability) => capability switch
    {
        AiCapability.Explanation => LlmTaskKind.Explanation,
        AiCapability.Quiz => LlmTaskKind.Quiz,
        AiCapability.CharacterDialogue => LlmTaskKind.CharacterDialogue,
        AiCapability.SocialPost => LlmTaskKind.SocialPost,
        AiCapability.SocialComment => LlmTaskKind.SocialComment,
        AiCapability.LessonPost => LlmTaskKind.LessonPost,
        _ => throw new NotSupportedException("Capacidad de IA no soportada por el proveedor LLM."),
    };
}
