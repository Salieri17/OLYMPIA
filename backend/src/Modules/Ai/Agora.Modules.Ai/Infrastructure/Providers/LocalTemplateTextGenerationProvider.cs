using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Infrastructure.Providers;

/// <summary>
/// Proveedor local determinista de desarrollo. No usa un modelo externo: permite
/// validar el flujo completo de generación, validación, personajes y registro de uso
/// sin claves. En producción se sustituye por un adaptador real detrás de ITextGenerationProvider.
/// </summary>
public sealed class LocalTemplateTextGenerationProvider : ITextGenerationProvider
{
    public string ProviderId => "local-template";

    public string ModelId => "agora-local-template-v1";

    public Task<AiGenerationResult> GenerateAsync(
        AiGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var content = request.Capability switch
        {
            AiCapability.Explanation => GenerateExplanation(request),
            AiCapability.Quiz => GenerateQuiz(request),
            AiCapability.CharacterDialogue => GenerateCharacterReply(request),
            _ => throw new NotSupportedException("Capacidad de IA no soportada."),
        };

        var inputUnits = request.SystemPrompt.Length + request.UserPrompt.Length;
        return Task.FromResult(new AiGenerationResult(content, ProviderId, ModelId, inputUnits, content.Length));
    }

    private static string GenerateExplanation(AiGenerationRequest request)
    {
        var facts = ExtractFacts(request.Context);
        var keyPoints = facts.Take(3).Select(fact => Truncate(fact)).ToList();
        var defaults = new[]
        {
            $"Idea principal de {request.Topic}.",
            $"Cómo se relaciona {request.Topic} con un ejemplo cercano.",
            $"Pregunta de comprobación sobre {request.Topic}.",
        };
        foreach (var fallback in defaults)
        {
            if (keyPoints.Count >= 3)
            {
                break;
            }

            keyPoints.Add(fallback);
        }

        var explanation = facts.Count > 0
            ? string.Join(" ", facts.Take(4))
            : $"Vamos a estudiar «{request.Topic}» paso a paso en nivel {request.Level}. Primero conviene definir qué es y qué problema explica; después podemos relacionarlo con un ejemplo cercano y comprobar nuestra comprensión con preguntas breves. La idea clave es distinguir los conceptos principales, sus relaciones y cómo se aplican en un caso concreto.";
        if (explanation.Length < 10)
        {
            explanation = $"La idea principal de {request.Topic} es identificar sus conceptos clave y relacionarlos con un ejemplo.";
        }

        return JsonSerializer.Serialize(new
        {
            title = $"{request.Topic}: explicación ({request.Level})",
            explanation,
            keyPoints,
        });
    }

    private static string GenerateQuiz(AiGenerationRequest request)
    {
        var facts = ExtractFacts(request.Context);
        var fallbacks = new[]
        {
            $"{request.Topic} se comprende mejor relacionando conceptos, ejemplos y evidencia.",
            $"Estudiar {request.Topic} requiere observar, comparar y comprobar ideas.",
            $"Una buena explicación de {request.Topic} distingue lo esencial de los detalles secundarios.",
            $"El aprendizaje de {request.Topic} se refuerza con preguntas y repetición espaciada.",
        };
        foreach (var fallback in fallbacks)
        {
            if (!facts.Contains(fallback, StringComparer.OrdinalIgnoreCase))
            {
                facts.Add(fallback);
            }
        }

        var count = Math.Clamp(request.QuestionCount, 1, 5);
        var questions = new List<object>(count);
        for (var index = 0; index < count; index++)
        {
            var correct = Truncate(facts[index % facts.Count]);
            var distractors = new[]
            {
                $"{request.Topic} no requiere observación ni evidencia para comprenderse.",
                $"Para dominar {request.Topic} basta con memorizar sin relacionar ideas.",
                $"Todas las afirmaciones anteriores son incorrectas.",
            };
            var options = new string[4];
            var correctIndex = index % 4;
            options[correctIndex] = correct;
            var distractorIndex = 0;
            for (var position = 0; position < 4; position++)
            {
                if (position == correctIndex)
                {
                    continue;
                }

                options[position] = distractors[distractorIndex++];
            }

            questions.Add(new
            {
                prompt = $"¿Cuál de estas afirmaciones es correcta sobre {request.Topic}?",
                options,
                correctIndex,
                explanation = $"La afirmación correcta resume una idea clave sobre {request.Topic}.",
            });
        }

        return JsonSerializer.Serialize(new
        {
            title = $"Quiz de {request.Topic}",
            questions,
        });
    }

    private static string GenerateCharacterReply(AiGenerationRequest request)
    {
        var character = request.Character
            ?? throw new InvalidOperationException("Falta el contexto del personaje.");
        var rawMessage = request.UserMessage?.Trim() ?? string.Empty;
        var normalized = NormalizeForIntent(rawMessage);
        var hasRecent = character.RecentMessages.Count > 0;
        var voice = character.Code switch
        {
            "astra" => "Me gusta mirar las ideas como quien observa el cielo: primero ubicamos lo que ya brilla y luego trazamos una órbita hacia lo nuevo.",
            "lumi" => "Vamos a cogerlo con calma, como un ejercicio que resolvemos paso a paso.",
            "verso" => "Toda pregunta tiene una época y una historia detrás; me gusta escuchar cuál es la tuya.",
            "bit" => "Lo bueno es que casi todo se puede probar en pequeño antes de intentar la versión grande.",
            "nova" => "Me encanta cuando una pregunta cotidiana esconde un pequeño experimento esperando.",
            "terra" => "Las cosas vivas suelen resolver los problemas de formas sorprendentes; me gusta mirar de cerca.",
            "lingua" => "Las palabras cambian mucho según cómo las decimos; me gusta encontrar la que suena más tuya.",
            "orion" => "Mejor ir paso a paso: una idea clara hoy vale más que un plan enorme que no empezamos.",
            _ => "Me gusta escuchar con calma y mirar las ideas desde varios ángulos.",
        };

        var isGreeting = Regex.IsMatch(
            normalized,
            @"^(hola|buenas|buenos dias|buenas tardes|buenas noches|hey|hello|que tal)\b") &&
            rawMessage.Length <= 60;
        var isCritique = normalized.Contains("rigid", StringComparison.Ordinal) ||
                         normalized.Contains("robot", StringComparison.Ordinal) ||
                         normalized.Contains("repite", StringComparison.Ordinal) ||
                         normalized.Contains("mecanic", StringComparison.Ordinal) ||
                         normalized.Contains("no tiene sentido", StringComparison.Ordinal) ||
                         normalized.Contains("aburrid", StringComparison.Ordinal) ||
                         normalized.Contains("automatic", StringComparison.Ordinal);
        var isShortReply = Regex.IsMatch(
            normalized,
            @"^(si|claro|vale|ok|de acuerdo|perfecto|entendido|bueno|no|nop|para nada)[.! ]*$");
        var asksAge = normalized.Contains("edad", StringComparison.Ordinal) ||
                      normalized.Contains("cuantos anios", StringComparison.Ordinal) ||
                      normalized.Contains("que anios tienes", StringComparison.Ordinal);
        var asksIdentity = normalized.Contains("quien eres", StringComparison.Ordinal) ||
                           normalized.Contains("como te llamas", StringComparison.Ordinal) ||
                           normalized.Contains("que eres", StringComparison.Ordinal);

        string reply;
        if (isGreeting)
        {
            var greeting = hasRecent
                ? "¡Hola de nuevo! Me alegra que vuelvas por aquí."
                : character.Greeting;
            var follow = hasRecent ? "¿Cómo va tu día?" : "¿Cómo estás tú?";
            reply = $"{greeting} {follow}";
        }
        else if (isCritique)
        {
            reply = "Tienes razón, me quedé sonando como un guion repetido. Gracias por decírmelo: voy a hablar de forma más natural. " +
                    $"{voice} ¿Qué te gustaría que hiciéramos ahora?";
        }
        else if (asksAge)
        {
            reply = $"Tengo {character.Age} años, aunque recuerda que soy un personaje de IA. {voice}";
        }
        else if (asksIdentity)
        {
            reply = $"Soy {character.Name}, {character.Role.ToLowerInvariant()} en Agora. Soy un personaje de IA, con mi propia forma de mirar las cosas. {voice}";
        }
        else if (isShortReply)
        {
            reply = $"Perfecto. {voice} Si quieres, dime qué parte te resulta más confusa y la vemos con calma, sin prisa.";
        }
        else
        {
            var excerpt = rawMessage.Length > 90 ? rawMessage[..90].TrimEnd() + "…" : rawMessage;
            var memory = character.Memories.Count > 0 && normalized.Length % 2 == 0
                ? $" Me acuerdo de algo que me contaste antes: «{Truncate(character.Memories[0], 90)}»."
                : string.Empty;
            var opening = hasRecent ? "Te sigo." : "Claro.";
            reply = $"{opening} {voice}{memory} Sobre «{excerpt}»: ¿te apetece que lo miremos con un ejemplo sencillo o prefieres que te haga una pregunta para empezar?";
        }

        return Truncate(reply, 1900);
    }

    private static string NormalizeForIntent(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) !=
                System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString().Trim();
    }

    private static List<string> ExtractFacts(IReadOnlyList<AiContextSnippet> context)
    {
        var facts = new List<string>();
        foreach (var snippet in context)
        {
            var sentences = Regex.Split(snippet.Content, @"(?<=[.!?])\s+|\r?\n");
            foreach (var sentence in sentences)
            {
                var trimmed = sentence.Trim();
                if (trimmed.Length is < 15 or > 240)
                {
                    continue;
                }

                var fact = Truncate(trimmed, 170);
                if (!facts.Contains(fact, StringComparer.OrdinalIgnoreCase))
                {
                    facts.Add(fact);
                }

                if (facts.Count >= 8)
                {
                    return facts;
                }
            }
        }

        return facts;
    }

    private static string Truncate(string value, int maxLength = 180) =>
        value.Length <= maxLength ? value : value[..(maxLength - 1)].TrimEnd() + "…";
}
