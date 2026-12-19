using System.Text.RegularExpressions;

namespace Agora.Modules.Social.Application.Lessons;

public sealed record AnswerEvaluation(int Score, string Feedback, string Quality);

/// <summary>
/// Evaluador local determinista para respuestas escritas. Premia la cobertura de
/// conceptos clave del material, la extensión y el razonamiento expresado; no
/// garantiza una calificación académica, solo orienta el progreso en la lección.
/// </summary>
public static class AnswerEvaluator
{
    private static readonly string[] Connectors =
    [
        "porque", "ya que", "entonces", "por lo tanto", "es decir", "por ejemplo", "cuando",
        "permite", "implica", "relaciona", "significa", "debido", "ademas", "además", "sino",
        "because", "therefore", "which", "when", "means", "allows", "example", "implies",
    ];

    public static AnswerEvaluation Evaluate(string answer, string reference, string keyConcepts)
    {
        var normalizedAnswer = LessonKeywordExtractor.NormalizeForTokens(answer);
        var answerWords = normalizedAnswer
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();
        var meaningfulAnswer = answerWords
            .Where(word => word.Length >= 3 && !LessonKeywordExtractor.IsStopWord(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var concepts = keyConcepts
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(concept => LessonKeywordExtractor.NormalizeForTokens(concept)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Where(word => word.Length >= 3 && !LessonKeywordExtractor.IsStopWord(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var referenceWords = LessonKeywordExtractor.NormalizeForTokens(reference)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(word => word.Length >= 4 && !LessonKeywordExtractor.IsStopWord(word))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var targetConcepts = concepts.Length > 0
            ? concepts.Take(4).ToArray()
            : referenceWords.Take(5).ToArray();
        var matchedConcepts = targetConcepts.Count(concept => meaningfulAnswer.Contains(concept));
        var coverage = targetConcepts.Length == 0
            ? 0
            : Math.Clamp(matchedConcepts / (double)Math.Min(targetConcepts.Length, 3), 0, 1);

        var wordCount = answerWords.Length;
        var lengthFactor = Math.Clamp(wordCount / 18.0, 0, 1);

        var sentenceCount = Math.Max(1, Regex.Matches(answer, @"[.!?]+").Count);
        var hasConnector = Connectors.Any(connector =>
            normalizedAnswer.Contains(connector, StringComparison.Ordinal));
        var structureFactor = Math.Clamp(
            (sentenceCount >= 2 ? 0.45 : 0.2) +
            (hasConnector ? 0.35 : 0) +
            (wordCount >= 12 ? 0.2 : 0),
            0,
            1);

        var rawScore = (int)Math.Round(100 * ((0.5 * coverage) + (0.3 * lengthFactor) + (0.2 * structureFactor)));
        var score = Math.Clamp(rawScore, 0, 100);
        if (wordCount < 4)
        {
            score = Math.Min(score, 25);
        }

        var suggested = targetConcepts.Length > 0 ? string.Join(", ", targetConcepts.Take(3)) : "las ideas principales del texto";
        var feedback = score switch
        {
            >= 70 =>
                "¡Buen trabajo! Tu respuesta integra las ideas clave de la lección y se entiende con claridad.",
            >= 40 =>
                $"Vas por buen camino, pero podés profundizar más. Intentá explicar con tus palabras la relación con: {suggested}.",
            _ =>
                $"Tu respuesta todavía es muy breve o no aborda las ideas centrales. Volvé al texto e intentá explicar con tus palabras: {suggested}.",
        };
        var quality = score switch
        {
            >= 70 => "correct",
            >= 40 => "partial",
            _ => "incorrect",
        };
        return new AnswerEvaluation(score, feedback, quality);
    }
}
