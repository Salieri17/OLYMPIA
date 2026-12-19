using System.Text.Json;

namespace Agora.Modules.Ai.Application.Validation;

public sealed record ExplanationContent(string Title, string Explanation, IReadOnlyList<string> KeyPoints);

public sealed record QuizQuestionContent(string Prompt, IReadOnlyList<string> Options, int CorrectIndex, string Explanation);

public sealed record QuizContent(string Title, IReadOnlyList<QuizQuestionContent> Questions);

public static class AiResponseValidator
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static (ExplanationContent? Value, string? Error) ValidateExplanation(string content)
    {
        ExplanationPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<ExplanationPayload>(CleanJson(content), SerializerOptions);
        }
        catch (JsonException)
        {
            return (null, "La explicación no es JSON válido.");
        }

        if (payload is null)
        {
            return (null, "La explicación está vacía.");
        }

        var title = payload.Title?.Trim();
        var explanation = payload.Explanation?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return (null, "El título de la explicación no es válido.");
        }

        if (string.IsNullOrWhiteSpace(explanation) || explanation.Length < 10 || explanation.Length > 8000)
        {
            return (null, "El texto de la explicación no es válido.");
        }

        var points = (payload.KeyPoints ?? [])
            .Select(point => point?.Trim())
            .Where(point => !string.IsNullOrWhiteSpace(point))
            .Cast<string>()
            .ToArray();
        if (points.Length is < 1 or > 8 || points.Any(point => point.Length > 300))
        {
            return (null, "Los puntos clave de la explicación no son válidos.");
        }

        return (new ExplanationContent(title, explanation, points), null);
    }

    public static (QuizContent? Value, string? Error) ValidateQuiz(string content, int expectedQuestionCount)
    {
        QuizPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<QuizPayload>(CleanJson(content), SerializerOptions);
        }
        catch (JsonException)
        {
            return (null, "El quiz no es JSON válido.");
        }

        if (payload is null)
        {
            return (null, "El quiz está vacío.");
        }

        var title = payload.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            return (null, "El título del quiz no es válido.");
        }

        var questions = payload.Questions ?? [];
        if (questions.Count != expectedQuestionCount)
        {
            return (null, "El número de preguntas no coincide con el solicitado.");
        }

        var validated = new List<QuizQuestionContent>(questions.Count);
        foreach (var question in questions)
        {
            var prompt = question.Prompt?.Trim();
            if (string.IsNullOrWhiteSpace(prompt) || prompt.Length is < 5 or > 500)
            {
                return (null, "Una pregunta del quiz no es válida.");
            }

            var options = (question.Options ?? [])
                .Select(option => option?.Trim() ?? string.Empty)
                .ToArray();
            if (options.Length != 4 || options.Any(string.IsNullOrWhiteSpace) ||
                options.Any(option => option.Length > 300) ||
                options.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 4)
            {
                return (null, "Las opciones de una pregunta deben ser cuatro y distintas.");
            }

            var correctIndex = question.CorrectIndex;
            if (correctIndex is null or < 0 or > 3)
            {
                return (null, "El índice de respuesta correcta no es válido.");
            }

            var explanation = question.Explanation?.Trim();
            if (string.IsNullOrWhiteSpace(explanation) || explanation.Length > 500)
            {
                return (null, "La explicación de una pregunta no es válida.");
            }

            validated.Add(new QuizQuestionContent(prompt, options, correctIndex.Value, explanation));
        }

        return (new QuizContent(title, validated), null);
    }

    public static (string? Value, string? Error) ValidateCharacterReply(string content)
    {
        var reply = content?.Trim();
        if (string.IsNullOrWhiteSpace(reply) || reply.Length > 2000)
        {
            return (null, "La respuesta del personaje no es válida.");
        }

        return (reply, null);
    }

    private static string CleanJson(string content)
    {
        var trimmed = content.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewLine = trimmed.IndexOf('\n');
            trimmed = firstNewLine >= 0 ? trimmed[(firstNewLine + 1)..] : trimmed;
            if (trimmed.EndsWith("```", StringComparison.Ordinal))
            {
                trimmed = trimmed[..^3];
            }
        }

        return trimmed.Trim();
    }

    private sealed class ExplanationPayload
    {
        public string? Title { get; set; }

        public string? Explanation { get; set; }

        public List<string?>? KeyPoints { get; set; }
    }

    private sealed class QuizPayload
    {
        public string? Title { get; set; }

        public List<QuizQuestionPayload>? Questions { get; set; }
    }

    private sealed class QuizQuestionPayload
    {
        public string? Prompt { get; set; }

        public List<string?>? Options { get; set; }

        public int? CorrectIndex { get; set; }

        public string? Explanation { get; set; }
    }
}
