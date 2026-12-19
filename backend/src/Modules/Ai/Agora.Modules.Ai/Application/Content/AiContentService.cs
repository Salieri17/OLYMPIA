using System.Diagnostics;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Common;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Ai.Application.Prompts;
using Agora.Modules.Ai.Application.Validation;
using Agora.Modules.Ai.Domain;
using Agora.Modules.Knowledge.Application.Abstractions;
using Agora.Modules.Knowledge.Application.Contracts;

namespace Agora.Modules.Ai.Application.Content;

public sealed class AiContentService(
    IAiRepository repository,
    ITextGenerationProvider provider,
    IKnowledgeContextService knowledge,
    TimeProvider timeProvider)
{
    public async Task<AiResult<ExplanationResponse>> GenerateExplanationAsync(
        Guid userId,
        ExplanationRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var topic = request.Topic?.Trim();
        var level = NormalizeLevel(request.Level, errors);
        ValidateTopic(topic, request.DocumentId, errors);
        if (errors.Count > 0)
        {
            return AiResult<ExplanationResponse>.Invalid(errors);
        }

        var effectiveTopic = string.IsNullOrWhiteSpace(topic) ? "ideas principales del documento" : topic!;
        var context = await LoadContextAsync(userId, effectiveTopic, request.DocumentId, 4, cancellationToken);
        if (request.DocumentId is not null && context.Snippets.Count == 0)
        {
            return AiResult<ExplanationResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["documentId"] = ["El documento no existe, no está listo o no tiene texto indexado."],
            });
        }

        var displayTopic = string.IsNullOrWhiteSpace(topic)
            ? context.Sources.FirstOrDefault()?.DocumentTitle ?? "Documento"
            : topic!;
        var generationRequest = AiPromptTemplates.BuildExplanation(effectiveTopic, level, context.Snippets);
        var stopwatch = Stopwatch.StartNew();
        AiGenerationResult generation;
        try
        {
            generation = await provider.GenerateAsync(generationRequest, cancellationToken);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            await SaveUsageAsync(
                userId,
                AiCapability.Explanation,
                provider.ProviderId,
                provider.ModelId,
                false,
                stopwatch.ElapsedMilliseconds,
                0,
                0,
                0m,
                exception.Message,
                cancellationToken);
            return AiResult<ExplanationResponse>.BadGateway("No se pudo completar la generación con el proveedor de IA.");
        }

        stopwatch.Stop();
        var (content, validationError) = AiResponseValidator.ValidateExplanation(generation.Content);
        if (validationError is not null || content is null)
        {
            await SaveUsageAsync(
                userId,
                AiCapability.Explanation,
                generation.Provider,
                generation.Model,
                false,
                stopwatch.ElapsedMilliseconds,
                generation.InputUnits,
                generation.OutputUnits,
                generation.CostEstimateUsd,
                validationError ?? "Respuesta inválida.",
                cancellationToken);
            return AiResult<ExplanationResponse>.BadGateway(
                "La respuesta del proveedor de IA no superó la validación.");
        }

        await SaveUsageAsync(
            userId,
            AiCapability.Explanation,
            generation.Provider,
            generation.Model,
            true,
            stopwatch.ElapsedMilliseconds,
            generation.InputUnits,
            generation.OutputUnits,
            generation.CostEstimateUsd,
            null,
            cancellationToken);

        return AiResult<ExplanationResponse>.Ok(new ExplanationResponse(
            content.Title,
            displayTopic,
            level,
            content.Explanation,
            content.KeyPoints,
            context.Sources,
            true,
            AiPromptTemplates.Attribution,
            generation.Provider,
            generation.Model));
    }

    public async Task<AiResult<QuizResponse>> GenerateQuizAsync(
        Guid userId,
        QuizRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var topic = request.Topic?.Trim();
        var level = NormalizeLevel(request.Level, errors);
        ValidateTopic(topic, request.DocumentId, errors);
        var questionCount = request.QuestionCount ?? 3;
        if (questionCount is < 1 or > 5)
        {
            errors["questionCount"] = ["El número de preguntas debe estar entre 1 y 5."];
        }

        if (errors.Count > 0)
        {
            return AiResult<QuizResponse>.Invalid(errors);
        }

        var effectiveTopic = string.IsNullOrWhiteSpace(topic) ? "ideas principales del documento" : topic!;
        var context = await LoadContextAsync(userId, effectiveTopic, request.DocumentId, 4, cancellationToken);
        if (request.DocumentId is not null && context.Snippets.Count == 0)
        {
            return AiResult<QuizResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["documentId"] = ["El documento no existe, no está listo o no tiene texto indexado."],
            });
        }

        var displayTopic = string.IsNullOrWhiteSpace(topic)
            ? context.Sources.FirstOrDefault()?.DocumentTitle ?? "Documento"
            : topic!;
        var generationRequest = AiPromptTemplates.BuildQuiz(effectiveTopic, level, questionCount, context.Snippets);
        var stopwatch = Stopwatch.StartNew();
        AiGenerationResult generation;
        try
        {
            generation = await provider.GenerateAsync(generationRequest, cancellationToken);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            await SaveUsageAsync(
                userId,
                AiCapability.Quiz,
                provider.ProviderId,
                provider.ModelId,
                false,
                stopwatch.ElapsedMilliseconds,
                0,
                0,
                0m,
                exception.Message,
                cancellationToken);
            return AiResult<QuizResponse>.BadGateway("No se pudo completar la generación con el proveedor de IA.");
        }

        stopwatch.Stop();
        var (content, validationError) = AiResponseValidator.ValidateQuiz(generation.Content, questionCount);
        if (validationError is not null || content is null)
        {
            await SaveUsageAsync(
                userId,
                AiCapability.Quiz,
                generation.Provider,
                generation.Model,
                false,
                stopwatch.ElapsedMilliseconds,
                generation.InputUnits,
                generation.OutputUnits,
                generation.CostEstimateUsd,
                validationError ?? "Respuesta inválida.",
                cancellationToken);
            return AiResult<QuizResponse>.BadGateway(
                "La respuesta del proveedor de IA no superó la validación.");
        }

        await SaveUsageAsync(
            userId,
            AiCapability.Quiz,
            generation.Provider,
            generation.Model,
            true,
            stopwatch.ElapsedMilliseconds,
            generation.InputUnits,
            generation.OutputUnits,
            generation.CostEstimateUsd,
            null,
            cancellationToken);

        return AiResult<QuizResponse>.Ok(new QuizResponse(
            content.Title,
            displayTopic,
            level,
            content.Questions
                .Select(question => new QuizQuestionResponse(
                    question.Prompt,
                    question.Options,
                    question.CorrectIndex,
                    question.Explanation))
                .ToArray(),
            context.Sources,
            true,
            AiPromptTemplates.Attribution,
            generation.Provider,
            generation.Model));
    }

    private async Task<(IReadOnlyList<AiContextSnippet> Snippets, IReadOnlyList<AiSourceResponse> Sources)> LoadContextAsync(
        Guid userId,
        string query,
        Guid? documentId,
        int limit,
        CancellationToken cancellationToken)
    {
        var result = await knowledge.SearchAsync(
            userId,
            new SearchKnowledgeRequest(query, limit) { DocumentId = documentId },
            cancellationToken);
        var matches = result.Response?.Results ?? [];
        var snippets = matches
            .Select(match => new AiContextSnippet(match.DocumentTitle, match.Content))
            .ToArray();
        var sources = matches
            .Select(match => new AiSourceResponse(match.DocumentId, match.DocumentTitle))
            .DistinctBy(source => source.DocumentId)
            .ToArray();
        return (snippets, sources);
    }

    private static void ValidateTopic(string? topic, Guid? documentId, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(topic) && documentId is null)
        {
            errors["topic"] = ["Indica un tema o selecciona un documento."];
        }
        else if (topic is { Length: > 300 })
        {
            errors["topic"] = ["El tema no puede superar los 300 caracteres."];
        }
    }

    private static string NormalizeLevel(string? input, Dictionary<string, string[]> errors)
    {
        var normalized = (input ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "intermedio";
        }

        if (normalized == "basico" || normalized == "básico")
        {
            return "basico";
        }

        if (normalized is "intermedio" or "avanzado")
        {
            return normalized;
        }

        errors["level"] = ["El nivel debe ser basico, intermedio o avanzado."];
        return "intermedio";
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
