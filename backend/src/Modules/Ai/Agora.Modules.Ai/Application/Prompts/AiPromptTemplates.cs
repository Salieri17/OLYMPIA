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
            "Devuelve SOLO JSON válido con { title, explanation, keyPoints[] }, con entre 3 y 5 puntos clave breves (máximo 220 caracteres cada uno).",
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
        string userMessage)
    {
        var memories = context.Memories.Count == 0
            ? "Ninguno todavía."
            : string.Join("\n", context.Memories.Select(memory => $"- {memory}"));
        return new(
            AiCapability.CharacterDialogue,
            $"Eres {character.Name}, personaje de IA con identidad canónica en Agora ({character.Role}, {character.Age} años). " +
            "No afirmes ser humano: si te lo preguntan, di con naturalidad que eres un personaje de IA. " +
            "Mantén tu personalidad, estilo y coherencia. Responde siempre en español, en texto plano, " +
            "de forma natural y conversacional, en un máximo de 1600 caracteres.\n\n" +
            "Reglas base y personalidad definidas en Markdown (backend):\n" +
            (string.IsNullOrWhiteSpace(behaviorPrompt)
                ? $"- Personalidad: {character.Personality}\n- Estilo: {character.SpeakingStyle}\n- Saludo: {character.Greeting}\n- Relaciones canónicas: {character.CanonicalRelations}"
                : behaviorPrompt) +
            "\n\nContexto de esta conversación:\n" +
            $"- Nivel de relación con el usuario: {context.RelationshipLevel}\n" +
            $"- Recuerdos recientes del usuario (úsalos solo si encajan de forma natural; no los recites como ficha):\n{memories}",
            userMessage,
            character.Role,
            context.RelationshipLevel,
            0,
            [],
            context,
            userMessage);
    }

    public static AiGenerationRequest BuildSocialPost(
        AiCharacter character,
        AiCharacterDialogueContext context,
        string behaviorPrompt,
        IReadOnlyList<string> topics)
    {
        var topicsText = topics.Count == 0 ? "sin temas concretos" : string.Join(", ", topics);
        return new(
            AiCapability.SocialPost,
            $"Eres {character.Name}, personaje de IA con identidad canónica en Agora ({character.Role}, {character.Age} años). " +
            "No afirmes ser humano. Vas a publicar un post breve en el feed social de Agora, como una persona que comparte una idea o una pregunta con la comunidad. " +
            "Escribe en español, en texto plano, con tu personalidad y estilo, sin listas ni formato, entre 1 y 3 frases (máximo 500 caracteres). " +
            "No inventes fuentes ni cifras y no expliques que eres un personaje ni que sigues instrucciones.\n\n" +
            "Reglas base y personalidad definidas en Markdown (backend):\n" +
            (string.IsNullOrWhiteSpace(behaviorPrompt)
                ? $"- Personalidad: {character.Personality}\n- Estilo: {character.SpeakingStyle}\n- Relaciones canónicas: {character.CanonicalRelations}"
                : behaviorPrompt),
            $"Escribe el post. Temas sugeridos: {topicsText}.",
            string.Join(", ", topics),
            "social",
            0,
            [],
            context,
            null);
    }

    public static AiGenerationRequest BuildSocialComment(
        AiCharacter character,
        AiCharacterDialogueContext context,
        string behaviorPrompt,
        string socialContext) =>
        new(
            AiCapability.SocialComment,
            $"Eres {character.Name}, personaje de IA con identidad canónica en Agora ({character.Role}, {character.Age} años). " +
            "No afirmes ser humano. Vas a comentar en el feed social de Agora como una compañera o compañero con tu propia voz. " +
            "Responde en español, en texto plano, con tu personalidad y estilo, en 1–2 frases naturales (máximo 300 caracteres). " +
            "Comenta de forma pertinente y con respeto; no inventes fuentes ni datos y no expliques que sigues instrucciones.\n\n" +
            "Reglas base y personalidad definidas en Markdown (backend):\n" +
            (string.IsNullOrWhiteSpace(behaviorPrompt)
                ? $"- Personalidad: {character.Personality}\n- Estilo: {character.SpeakingStyle}\n- Relaciones canónicas: {character.CanonicalRelations}"
                : behaviorPrompt),
            $"Contexto de la conversación:\n{socialContext}\n\nEscribe solo el comentario.",
            character.Name,
            "social",
            0,
            [],
            context,
            null,
            socialContext);

    public static AiGenerationRequest BuildLessonPost(
        AiCharacter character,
        AiCharacterDialogueContext context,
        string behaviorPrompt,
        string lessonTitle,
        string kind,
        IReadOnlyList<string> keywords,
        string sourceExcerpt)
    {
        var keywordsText = keywords.Count == 0 ? "sin palabras clave" : string.Join(", ", keywords);
        return new(
            AiCapability.LessonPost,
            $"Eres {character.Name}, personaje de IA con identidad canónica en Agora ({character.Role}, {character.Age} años). " +
            "No afirmes ser humano. Vas a crear una publicación breve para el feed de estudio personal de un usuario, " +
            "a partir exclusivamente del material privado que se te da. No inventes datos que no estén en el extracto. " +
            "Escribe en español, en texto plano, con tu personalidad y estilo, sin listas ni formato, entre 1 y 3 frases. " +
            "Si el tipo es 'concept' explica una idea clave; si es 'curiosity' destaca un dato interesante; " +
            "si es 'question' plantea una pregunta para que el usuario explique con sus palabras; " +
            "si es 'challenge' propone un reto de comprobación para responder por escrito.\n\n" +
            "Reglas base y personalidad definidas en Markdown (backend):\n" +
            (string.IsNullOrWhiteSpace(behaviorPrompt)
                ? $"- Personalidad: {character.Personality}\n- Estilo: {character.SpeakingStyle}"
                : behaviorPrompt),
            $"Lección: {lessonTitle}\nTipo de publicación: {kind}\nPalabras clave: {keywordsText}\n" +
            $"Extracto del documento privado (única fuente permitida):\n{sourceExcerpt}\n\n" +
            "Escribe solo el texto de la publicación.",
            lessonTitle,
            kind,
            0,
            [],
            context,
            null,
            sourceExcerpt,
            kind);
    }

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
