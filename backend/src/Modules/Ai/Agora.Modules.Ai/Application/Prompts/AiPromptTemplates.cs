using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Application.Prompts;

public static class AiPromptTemplates
{
    public const string Attribution = "Contenido generado por IA";

    public static AiGenerationRequest BuildExplanation(
        string topic,
        string level,
        IReadOnlyList<AiContextSnippet> snippets) =>
        new(
            AiCapability.Explanation,
            "Eres un tutor educativo en español. Explica con claridad, sin inventar fuentes. " +
            "Devuelve SOLO JSON válido con { title, explanation, keyPoints[] }.",
            BuildAcademicPrompt("Genera una explicación educativa", topic, level, snippets),
            topic,
            level,
            0,
            snippets,
            null,
            null);

    public static AiGenerationRequest BuildQuiz(
        string topic,
        string level,
        int questionCount,
        IReadOnlyList<AiContextSnippet> snippets) =>
        new(
            AiCapability.Quiz,
            "Eres un evaluador educativo en español. Crea preguntas de opción múltiple claras y verificables. " +
            "Devuelve SOLO JSON válido con { title, questions: [{ prompt, options[4], correctIndex, explanation }] }.",
            BuildAcademicPrompt(
                $"Genera un quiz con exactamente {questionCount} preguntas de opción múltiple (4 opciones)",
                topic,
                level,
                snippets),
            topic,
            level,
            questionCount,
            snippets,
            null,
            null);

    public static AiGenerationRequest BuildCharacterDialogue(
        AiCharacter character,
        AiCharacterDialogueContext context,
        string behaviorPrompt,
        string userMessage) =>
        new(
            AiCapability.CharacterDialogue,
            $"Eres {character.Name}, personaje de IA con identidad canónica en Agora ({character.Role}, {character.Age} años). " +
            "No afirmes ser humano. Mantén tu personalidad, estilo y coherencia. Responde en español, " +
            "en texto plano, de forma natural y conversacional, en un máximo de 1600 caracteres.\n\n" +
            "Reglas base y personalidad definidas en Markdown (backend):\n" +
            (string.IsNullOrWhiteSpace(behaviorPrompt)
                ? $"- Personalidad: {character.Personality}\n- Estilo: {character.SpeakingStyle}\n- Saludo: {character.Greeting}\n- Relaciones canónicas: {character.CanonicalRelations}"
                : behaviorPrompt),
            "Personaje: " + character.Name + "\nRol: " + character.Role + "\nEdad: " + character.Age +
            "\nPersonalidad: " + character.Personality + "\nEstilo: " + character.SpeakingStyle +
            "\nRelaciones canónicas: " + character.CanonicalRelations +
            "\nNivel de relación con el usuario: " + context.RelationshipLevel +
            "\nMensajes recientes:\n" + string.Join("\n", context.RecentMessages) +
            "\nMemorias acotadas:\n" + string.Join("\n", context.Memories) +
            "\nMensaje del usuario: " + userMessage,
            character.Role,
            context.RelationshipLevel,
            0,
            [],
            context,
            userMessage);

    private static string BuildAcademicPrompt(
        string task,
        string topic,
        string level,
        IReadOnlyList<AiContextSnippet> snippets)
    {
        var contextBlock = snippets.Count == 0
            ? "No hay fragmentos de documentos del usuario; responde con conocimiento general y sé honesto sobre el alcance."
            : "Usa preferentemente estos fragmentos de documentos privados del usuario:\n" +
              string.Join("\n\n", snippets.Select((snippet, index) =>
                  $"[{index + 1}] {snippet.DocumentTitle}: {snippet.Content}"));
        return $"{task}. Tema: {topic}. Nivel: {level}. {contextBlock}";
    }
}
