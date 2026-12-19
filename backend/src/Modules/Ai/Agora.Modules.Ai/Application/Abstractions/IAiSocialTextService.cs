namespace Agora.Modules.Ai.Application.Abstractions;

public sealed record AiSocialTextResponse(
    string Content,
    string Provider,
    string Model,
    bool IsAiGenerated,
    string Attribution);

/// <summary>
/// Puerto de aplicación para que el feed social pueda pedir publicaciones y comentarios
/// de personajes IA sin conocer proveedores ni prompts. El módulo Ai valida, etiqueta y registra uso.
/// </summary>
public interface IAiSocialTextService
{
    string ProviderId { get; }

    Task<AiSocialTextResponse> GenerateSocialPostAsync(
        Guid? userId,
        Guid characterId,
        IReadOnlyList<string> topics,
        CancellationToken cancellationToken);

    Task<AiSocialTextResponse> GenerateSocialCommentAsync(
        Guid? userId,
        Guid characterId,
        string socialContext,
        CancellationToken cancellationToken);

    Task<AiSocialTextResponse> GenerateLessonPostAsync(
        Guid? userId,
        Guid characterId,
        string lessonTitle,
        string kind,
        IReadOnlyList<string> keywords,
        string sourceExcerpt,
        CancellationToken cancellationToken);
}
