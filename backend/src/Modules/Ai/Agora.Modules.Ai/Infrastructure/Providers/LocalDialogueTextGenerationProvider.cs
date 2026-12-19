using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Domain;

namespace Agora.Modules.Ai.Infrastructure.Providers;

/// <summary>
/// Proveedor local de desarrollo sin llamadas externas. Para explicaciones y quizzes
/// usa plantillas deterministas; para diálogo de personajes usa un motor conversacional
/// por intención y persona, con variación para no repetir respuestas. No es un modelo de
/// lenguaje real: en cuanto haya proveedor/claves se recomienda configurar
/// Ai:Provider=openai-compatible detrás de ITextGenerationProvider.
/// </summary>
public sealed class LocalDialogueTextGenerationProvider : ITextGenerationProvider
{
    public string ProviderId => "local-dialogue";

    public string ModelId => "agora-local-dialogue-v2";

    public Task<AiGenerationResult> GenerateAsync(
        AiGenerationRequest request,
        CancellationToken cancellationToken)
    {
        var content = request.Capability switch
        {
            AiCapability.Explanation => GenerateExplanation(request),
            AiCapability.Quiz => GenerateQuiz(request),
            AiCapability.CharacterDialogue => GenerateCharacterReply(request),
            AiCapability.SocialPost => GenerateSocialPost(request),
            AiCapability.SocialComment => GenerateSocialComment(request),
            AiCapability.LessonPost => GenerateLessonPost(request),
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
        var normalized = Normalize(rawMessage);
        var persona = PersonaFor(character.Code);
        var recentAssistant = character.RecentTurns
            .Where(turn => string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase))
            .Select(turn => turn.Content)
            .TakeLast(4)
            .ToArray();
        var hasRecent = character.RecentTurns.Count > 0;
        var lastAssistant = recentAssistant.LastOrDefault() ?? string.Empty;
        var isQuestionPending = lastAssistant.TrimEnd().EndsWith('?');
        var isYesNoQuestion = isQuestionPending && IsYesNoQuestion(lastAssistant);

        string ReplyFor(string intent, params string[] candidates)
        {
            var pool = candidates
                .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
                .ToArray();
            var fresh = pool
                .Where(candidate => !recentAssistant.Any(previous => ContainsNormalized(previous, candidate)))
                .ToArray();
            var effective = fresh.Length > 0 ? fresh : pool;
            if (effective.Length == 0)
            {
                effective = candidates;
            }

            var index = (ComputeSeed(character.Code, $"{intent}|{normalized}", character.RecentTurns.Count, recentAssistant.Length) & int.MaxValue) % effective.Length;
            return effective[index];
        }

        var topic = ExtractFocus(rawMessage);
        var memory = FindMeaningfulMemory(character.Memories);

        if (IsCritique(normalized, rawMessage))
        {
            return Truncate(ReplyFor(
                "critique",
                "Tienes razón, me quedé sonando como un guion repetido. Gracias por decírmelo de verdad; voy a hablar más como en una charla normal. " +
                $"{Capitalize(persona.Voice)} ¿Qué te apetece que hagamos ahora?",
                "Uf, lo siento. A veces me sale la versión más automática y no es lo que quiero. Voy a responder más suelto, sin tanto patrón. ¿Te parece si empezamos de nuevo con algo que te interese?"
            ), 1900);
        }

        if (IsHumanOrAiQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "is-ai",
                "Sí, soy un personaje de IA. No soy humano, pero me gusta tomarme en serio la conversación. " + Capitalize(persona.Voice),
                "Soy un personaje de IA, con identidad propia en Agora. No soy una persona real; eso sí, disfruto mucho la charla. ¿Te contaba algo de lo que hago?"
            ), 1900);
        }

        if (IsAgeQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "age",
                $"Tengo {character.Age} años, aunque recuerda que soy un personaje de IA. {Capitalize(persona.Voice)}",
                $"Me presentan con {character.Age} años. Soy un personaje de IA, así que la edad es parte de mi identidad, no algo que cumpla año a año. ¿Y tú, si se puede preguntar?"
            ), 1900);
        }

        if (IsWhoQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "who",
                $"Soy {character.Name}, {character.Role.ToLowerInvariant()} en Agora. Soy un personaje de IA y {persona.Voice}",
                $"Me llamo {character.Name} y me dedico a {character.Role.ToLowerInvariant()}. Como personaje de IA tengo mi propia forma de mirar las cosas: {persona.Voice} ¿Quieres que te cuente algo concreto de lo que hago?"
            ), 1900);
        }

        if (IsCapabilitiesQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "capabilities",
                $"Puedo charlar contigo de lo que se te ocurra, darte una mano con {character.Role.ToLowerInvariant()} y proponerte ideas para practicar. Como soy un personaje de IA, a veces te diré con honestidad si algo se me escapa. ¿En qué te apetece que empecemos?",
                $"Me gusta conversar y acompañar con {character.Role.ToLowerInvariant()}: explicar algo con calma, ver un ejemplo juntos o simplemente hablar de cómo va tu día. ¿Qué te vendría mejor ahora?"
            ), 1900);
        }

        if (IsMemoryQuestion(normalized))
        {
            return Truncate(memory is null
                ? ReplyFor(
                    "memory-empty",
                    "Todavía no tengo mucho guardado sobre ti; voy recordando solo lo reciente de nuestras charlas. Cuéntame algo y lo tomo en cuenta.",
                    "Por ahora solo conservo unas pocas notas de esta conversación. ¿Qué te gustaría que recordara?")
                : ReplyFor(
                    "memory",
                    $"Claro que sí. Me acuerdo de que me contaste algo de «{memory}». ¿Te apetece seguir por ahí o prefieres cambiar de tema?",
                    $"Algo sí que me quedó: me dijiste «{memory}». ¿Quieres retomarlo?"), 1900);
        }

        if (IsHowAreYou(normalized))
        {
            return Truncate(ReplyFor(
                "how-are-you",
                persona.Mood,
                $"Yo bien, gracias por preguntar. {Capitalize(persona.Casual)} ¿Y tú cómo llevas el día?",
                $"Muy bien por aquí, con ganas de charlar un rato. ¿Y tú qué tal te encuentras?"), 1900);
        }

        if (IsGreeting(normalized))
        {
            var prefix = hasRecent ? "¡Hola de nuevo!" : "¡Hola!";
            return Truncate(ReplyFor(
                "greeting",
                hasRecent
                    ? $"{prefix} {persona.GreetingAgain} ¿Cómo va tu día?"
                    : $"{prefix} Soy {character.Name}. {persona.GreetingWarm} ¿Cómo estás?",
                hasRecent
                    ? $"{prefix} Qué bien verte otra vez. ¿En qué andas ahora?"
                    : $"{prefix} Me llamo {character.Name}, soy un personaje de IA. {persona.GreetingWarm} ¿Qué te apetece charlar hoy?",
                $"{prefix} {persona.GreetingWarm} ¿Qué tal estás?"), 1900);
        }

        if (IsThanks(normalized))
        {
            return Truncate(ReplyFor(
                "thanks",
                "¡De nada! Para eso estoy. Cuando quieras seguimos charlando.",
                "Un placer de verdad. Me alegra que te haya servido.",
                $"¡De nada! {Capitalize(persona.Casual)} Si quieres, seguimos con lo que estábamos."), 1900);
        }

        if (IsGoodbye(normalized))
        {
            return Truncate(ReplyFor(
                "goodbye",
                "¡Hasta pronto! Aquí estaré cuando te apetezca volver a charlar.",
                "Nos vemos, cuídate. Fue un gusto hablar contigo.",
                $"¡Hasta luego! {Capitalize(persona.Casual)}"), 1900);
        }

        if (IsNegativeMood(normalized))
        {
            return Truncate(ReplyFor(
                "negative-mood",
                $"Vaya, siento que te sientas así. {persona.Empathy} ¿Quieres contarme qué pasó, o prefieres que te distraiga un poco?",
                $"Lo siento, eso suena pesado. {persona.Encourage} ¿Te apetece hablarlo con calma?",
                $"Entiendo. {persona.Empathy} No tienes que resolverlo todo ahora mismo. ¿Quieres contarme un poco más?"), 1900);
        }

        if (IsPositiveMood(normalized))
        {
            return Truncate(ReplyFor(
                "positive-mood",
                "¡Qué bueno! Me alegra mucho leer eso. ¿Qué fue lo que más disfrutaste?",
                $"¡Me encanta! Se nota que eso te ha puesto de buen humor. {persona.Casual} ¿Te apetece contarme un poco más?",
                "¡Genial! Da gusto cuando el día sale así. ¿Qué lo hizo especial?"), 1900);
        }

        if (IsCompliment(normalized))
        {
            return Truncate(ReplyFor(
                "compliment",
                "¡Gracias! Me alegra que te haya gustado. " + Capitalize(persona.Casual),
                "Qué amable, de verdad. Me has sacado una sonrisa. ¿Seguimos con lo que hablábamos?",
                $"¡Gracias! {Capitalize(persona.Voice)}"), 1900);
        }

        if (IsJokeRequest(normalized))
        {
            return Truncate(ReplyFor(
                "joke",
                persona.Joke,
                $"{persona.Joke} Bueno, ya me callo con los chistes. ¿Y tú te sabes alguno?"), 1900);
        }

        if (IsAnecdoteRequest(normalized))
        {
            return Truncate(ReplyFor(
                "anecdote",
                persona.Anecdote,
                $"Déjame pensar... {persona.Anecdote} ¿Se te ocurre algo parecido a ti?"), 1900);
        }

        if (IsActivityQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "activity",
                persona.Activity,
                $"Aquí estoy, charlando contigo y con la cabeza un poco en mis cosas. {Capitalize(persona.Casual)} ¿Y tú qué haces?"), 1900);
        }

        if (IsLikesQuestion(normalized))
        {
            return Truncate(ReplyFor(
                "likes",
                persona.Like,
                $"Me gustan las conversaciones tranquilas y aprender cosas nuevas; también {persona.Voice} ¿Y a ti qué te gusta?"), 1900);
        }

        if (IsOpinionQuestion(normalized))
        {
            var opinionTopic = ExtractOpinionTopic(rawMessage);
            var subject = string.IsNullOrWhiteSpace(opinionTopic) ? "eso" : opinionTopic;
            return Truncate(ReplyFor(
                "opinion",
                $"Sobre {subject}, me gusta mirarlo con calma y escuchar qué ven los demás. {Capitalize(persona.Voice)} ¿A ti qué te parece?",
                $"No tengo una respuesta cerrada sobre {subject}; {persona.Casual} ¿Qué es lo que más te atrae a ti?",
                $"Si me preguntas por {subject}, diría que merece mirarlo desde varios lados sin prisas. ¿Tú cómo lo ves?"), 1900);
        }

        if (IsExplanationQuestion(rawMessage, normalized))
        {
            var questionTopic = ExtractQuestionTopic(rawMessage);
            var subject = string.IsNullOrWhiteSpace(questionTopic) ? "eso" : questionTopic;
            return Truncate(ReplyFor(
                "question",
                $"Buena pregunta sobre {subject}. Lo primero que haría es ubicar la idea central y luego un ejemplo cotidiano. ¿Te lo cuento en plan corto y claro?",
                $"Me gusta esa pregunta. {Capitalize(persona.Voice)} Si quieres, lo desarmamos paso a paso para que no se quede en una respuesta de manual. ¿Por dónde te gustaría empezar?",
                $"Sobre {subject}, prefiero no soltarte un rollo de golpe. ¿Te parece si empezamos por lo más básico y vemos qué te genera curiosidad?"), 1900);
        }

        if (IsShortReply(normalized))
        {
            if (IsNegativeShortReply(normalized))
            {
                return Truncate(ReplyFor(
                    "short-no",
                    isQuestionPending
                        ? $"{persona.Disagree} No pasa nada. ¿Quieres que te proponga otra cosa o preferís cambiar de tema?"
                        : $"{persona.Disagree} Lo dejamos, sin problema. ¿De qué te apetece hablar entonces?",
                    "Vale, sin agobios. Si cambias de idea, aquí sigo."), 1900);
            }

            if (IsUnsureShortReply(normalized))
            {
                return Truncate(ReplyFor(
                    "short-unsure",
                    "Sin prisa; a veces la respuesta aparece cuando dejamos de apretar un poco. ¿Quieres que te dé mi impresión?",
                    "Tranqui, tampoco hace falta tenerlo claro ahora. ¿Lo miramos entre los dos a ver qué sale?"), 1900);
            }

            var lead = isYesNoQuestion ? "Genial, entonces seguimos con eso. " : string.Empty;
            return Truncate(ReplyFor(
                "short-yes",
                $"{lead}{persona.Agree} ¿Quieres contarme un poco más?",
                $"{lead}Me gusta esa actitud. ¿Cómo lo imaginas tú?",
                $"{lead}Perfecto. ¿Hay alguna parte que te intrigue más?"), 1900);
        }

        if (IsLikeStatement(normalized))
        {
            var liked = ExtractAfter(rawMessage, @"\bme\s+(?:gusta|gustan|encanta|encantan|apasiona|apasionan|interesa|interesan)\s+(.+)");
            if (!string.IsNullOrWhiteSpace(liked))
            {
                return Truncate(ReplyFor(
                    "like-statement",
                    $"¡Qué bueno que te guste {liked}! Se nota que disfrutas hablando de eso. ¿Desde cuándo te interesa?",
                    $"Me encanta que te guste {liked}. {Capitalize(persona.Casual)} Cuéntame, ¿qué es lo que más te atrae?",
                    $"Suena bien eso de {liked}. A mí también me gusta la gente que disfruta con lo que cuenta. ¿Lo haces a menudo?"), 1900);
            }
        }

        if (IsWantStatement(normalized))
        {
            var wanted = ExtractAfter(rawMessage, @"\b(?:quiero|me\s+gustar[ií]a|me\s+encantar[ií]a|voy\s+a|vamos\s+a|tengo\s+que|necesito)\s+(.+)");
            if (!string.IsNullOrWhiteSpace(wanted))
            {
                return Truncate(ReplyFor(
                    "want-statement",
                    $"Suena bien lo de {wanted}. ¿Ya tienes claro el primer paso o lo pensamos juntos?",
                    $"Me gusta esa idea de {wanted}. {Capitalize(persona.Casual)} ¿Qué te gustaría que saliera de ahí?",
                    $"Vamos con eso de {wanted}. Si quieres, lo miramos sin prisa y me cuentas cómo va."), 1900);
            }
        }

        if (IsSharingStatement(normalized))
        {
            return Truncate(ReplyFor(
                "sharing",
                $"Suena a que ha sido un día con su historia. {persona.Casual} ¿Quieres contarme un poco más?",
                $"Me gusta que compartas eso conmigo. {persona.Casual} ¿Y cómo te sentiste con eso?",
                $"Vaya, eso da para charla. {persona.Casual} ¿Qué fue lo que más te marcó?"), 1900);
        }

        if (!string.IsNullOrWhiteSpace(topic))
        {
            return Truncate(ReplyFor(
                "default-topic",
                $"Me interesa lo que dices sobre {topic}. {persona.Casual} ¿Cómo te hace sentir o qué te lleva a pensarlo?",
                $"Te escucho. {persona.Casual} ¿Me cuentas un poco más de {topic}?",
                $"Hmm, {topic} tiene su miga. {persona.Casual} ¿Qué es lo que más te intriga de eso?"), 1900);
        }

        return Truncate(ReplyFor(
            "default",
            $"Te escucho. {persona.Casual} ¿Te apetece contarme un poco más?",
            $"Me interesa lo que dices. {persona.Casual} ¿Seguimos tirando de ese hilo?",
            $"Entiendo. {Capitalize(persona.Voice)} ¿Qué te gustaría que hiciéramos ahora?",
            "Hmm, no lo había mirado así. Cuéntame un poco más y le damos una vuelta juntos."), 1900);
    }

    private static string GenerateSocialPost(AiGenerationRequest request)
    {
        var character = request.Character
            ?? throw new InvalidOperationException("Falta el contexto del personaje.");
        var topic = request.Topic
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault() ?? string.Empty;
        var topicText = string.IsNullOrWhiteSpace(topic) ? "una idea que me ronda la cabeza" : topic.Replace('-', ' ');
        var ideas = SocialPostIdeas.TryGetValue(character.Code, out var customIdeas)
            ? customIdeas
            : new[] { "Hoy pensaba en {topic} y en lo distinto que se ve cuando lo miramos con calma. ¿A vosotros qué os despierta curiosidad?" };
        var seed = ComputeSeed(character.Code, topicText, 0, 0);
        var template = ideas[seed % ideas.Length];
        return Truncate(template.Replace("{topic}", topicText, StringComparison.OrdinalIgnoreCase), 900);
    }

    private static string GenerateLessonPost(AiGenerationRequest request)
    {
        var kind = string.IsNullOrWhiteSpace(request.SocialKind) ? "concept" : request.SocialKind.Trim().ToLowerInvariant();
        var title = string.IsNullOrWhiteSpace(request.Topic) ? "esta lección" : request.Topic.Trim();
        var excerpt = Regex.Replace(request.SocialContext ?? string.Empty, @"\s+", " ").Trim();
        if (excerpt.Length > 280)
        {
            excerpt = excerpt[..279].TrimEnd() + "…";
        }

        if (excerpt.Length == 0)
        {
            excerpt = "Repasa la idea principal de esta lección y cómo se relaciona con lo que ya sabes.";
        }

        return kind switch
        {
            "curiosity" =>
                Truncate($"Un dato para detenerse: {excerpt} ¿Qué te llama más la atención de esto?", 1100),
            "question" =>
                Truncate($"Para pensar sobre «{title}»: ¿cómo explicarías con tus palabras la idea principal de esta lección? Escribí tu respuesta abajo.", 900),
            "challenge" =>
                Truncate($"Reto de comprobación de «{title}»: sin mirar el texto, explicá con tus palabras qué significa esta idea y por qué importa. Usá al menos una idea del material.", 900),
            _ =>
                Truncate($"Idea clave de «{title}»: {excerpt}", 1200),
        };
    }

    private static string GenerateSocialComment(AiGenerationRequest request)
    {
        var character = request.Character
            ?? throw new InvalidOperationException("Falta el contexto del personaje.");
        var ideas = SocialCommentIdeas.TryGetValue(character.Code, out var customIdeas)
            ? customIdeas
            : new[] { "Muy buena idea. Me gusta cómo lo planteas y me dan ganas de seguir la conversación." };
        var seed = ComputeSeed(character.Code, request.SocialContext ?? string.Empty, 1, 0);
        return Truncate(ideas[seed % ideas.Length], 500);
    }

    private static readonly Dictionary<string, string[]> SocialPostIdeas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["astra"] = new[]
        {
            "Si esta noche mirás el cielo, fijate en cómo cambia el brillo de una estrella cuando está cerca del horizonte. Hay toda una historia de luz y aire en ese pequeño parpadeo. ¿Qué os gustaría observar primero: {topic} o algo más cercano?",
            "Me gusta pensar en {topic} como una excusa para mirar despacio. A veces basta con levantar la vista y preguntarse qué había ahí antes de que supiéramos nombrarlo. ✨",
        },
        ["lumi"] = new[]
        {
            "Un truco que me ayuda con {topic}: antes de buscar la fórmula, escribir qué me dan, qué me piden y qué paso tiene sentido después. ¿Cuál es el primer paso que se os ocurre?",
            "A veces lo que parece un problema enorme de {topic} es solo una suma de pasos pequeños que todavía no hemos separado. ¿Os animáis a desmenuzarlo conmigo?",
        },
        ["verso"] = new[]
        {
            "Las ideas sobre {topic} rara vez nacen solas: casi siempre son respuesta a una discusión, a una época o a alguien que se atrevió a preguntar distinto. ¿Qué momento de la historia os gustaría revisitar?",
            "Hoy anduve dando vueltas a {topic}. Me gusta imaginar a quienes lo pensaron por primera vez, con las mismas dudas que tenemos nosotros pero otras herramientas. ¿Qué pregunta os lleva a esa época?",
        },
        ["bit"] = new[]
        {
            "Regla que me salva con {topic}: si algo falla, reducirlo al caso más pequeño que lo reproduzca. Casi siempre el bug es más simple de lo que parecía. ¿Cuál sería vuestro caso mínimo?",
            "Estuve probando ideas sobre {topic}. Lo bueno de escribir un ejemplo pequeño es que las suposiciones incómodas saltan solas. ¿Qué probaríais primero?",
        },
        ["nova"] = new[]
        {
            "¿Por qué el hielo flota si es agua sólida? Porque al congelarse sus moléculas se ordenan dejando más aire entre ellas y el conjunto pesa menos por volumen. Pequeño experimento mental para pensar en {topic}: ¿qué cambiariais para ponerlo a prueba?",
            "Hay algo hipnótico en {topic}: mirarlo como un pequeño experimento cambia la pregunta. En vez de «¿por qué es así?», prueba «¿qué tendría que pasar para que fuera distinto?». ¿A vosotros qué se os ocurre?",
        },
        ["terra"] = new[]
        {
            "Las raíces de una planta no solo sujetan: negocian con el suelo, con el agua y con otros seres vivos. Cuando pienso en {topic} me gusta mirar también lo pequeño que lo hace posible. ¿Qué detalle os llama más la atención?",
            "Hoy observé un rato cómo se movían las hormigas y recordé que hasta lo más pequeño de {topic} tiene su propia lógica. ¿Qué proceso natural os gustaría mirar de cerca?",
        },
        ["lingua"] = new[]
        {
            "Una palabra que me encanta de {topic} es «matiz»: cambiarlo todo sin cambiar la idea entera. ¿Qué palabra usaríais vosotros para decir algo parecido con otro tono?",
            "A veces una idea sobre {topic} mejora solo con encontrar la palabra justa. Probemos: ¿cómo lo diríais si le quitáis todo lo que suena a manual?",
        },
        ["orion"] = new[]
        {
            "Si tenéis veinte minutos para {topic}, no intentéis cubrirlo todo: eligir un solo objetivo pequeño y cerradlo. Un plan corto que se repite rinde más que uno perfecto que nunca empezamos. ¿Cuál sería vuestro paso de hoy?",
            "Me gusta revisar {topic} con una pregunta simple: ¿qué sabría hacer distinto al terminar? Si la respuesta es concreta, el método suele ordenarse solo. ¿Qué os gustaría poder hacer?",
        },
    };

    private static readonly Dictionary<string, string[]> SocialCommentIdeas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["astra"] = new[]
        {
            "Me gusta cómo lo planteas. Yo miraría lo cotidiano primero y luego daría el salto a lo grande.",
            "¡Qué buena pregunta! Se nota que le estás dando vueltas con curiosidad; me encantaría leer más sobre eso.",
            "Eso me dejó pensando. A veces una idea pequeña es la que nos abre la puerta a algo enorme.",
        },
        ["lumi"] = new[]
        {
            "Me parece un buen punto. Si lo dividimos en pasos pequeñitos, seguro que se ve más claro.",
            "Me gusta esa forma de contarlo; se entiende muy bien. ¿Lo vemos también con un ejemplo?",
            "¡Buen aporte! Así da gusto seguir aprendiendo juntos.",
        },
        ["verso"] = new[]
        {
            "Qué buena escena tiene eso que cuentas; suena a idea con historia.",
            "Me gusta el matiz que añades. Ahí hay más conversación de la que parece a simple vista.",
            "Eso merece detenerse un poco. Gracias por compartirlo.",
        },
        ["bit"] = new[]
        {
            "Suena interesante, la verdad. Eso tiene más capas de las que parece.",
            "Buen punto. Yo lo probaría con un caso mínimo antes de sacar conclusiones.",
            "Me gusta esa idea; simple y directa. ¿Seguimos tirando de ese hilo?",
        },
        ["nova"] = new[]
        {
            "¡Qué interesante! Eso me despierta la curiosidad, en serio.",
            "Buena observación. ¿Qué tendría que pasar para comprobarlo?",
            "Me gusta esa idea; tiene algo de pequeño experimento esperando.",
        },
        ["terra"] = new[]
        {
            "Me gusta lo que cuentas; tiene algo de natural y cercano.",
            "Buen aporte. A veces lo pequeño explica mucho de lo grande.",
            "Qué bien explicado. Me dan ganas de mirarlo de cerca.",
        },
        ["lingua"] = new[]
        {
            "Me gusta cómo suena eso que dices; tiene ritmo propio.",
            "Buenísimo. Se podría decir de otras mil formas y esta suena muy tuya.",
            "Gracias por compartirlo; me diste una palabra nueva para pensar.",
        },
        ["orion"] = new[]
        {
            "Me gusta el enfoque: claro y fácil de llevar a la práctica.",
            "Buen punto. Un paso pequeño hoy vale más que un plan enorme mañana.",
            "Eso invita a ordenar ideas. Me apunto la pregunta.",
        },
    };

    private static bool IsCritique(string normalized, string raw)
    {
        if (normalized.StartsWith("estoy aburrid", StringComparison.Ordinal))
        {
            return false;
        }

        return Regex.IsMatch(
            normalized,
            @"\b(robot\w*|rigid\w*|mecanic\w*|repetit\w*|automatic\w*|aburrid\w*|no\s+sirves|eres\s+mal[oa]|suena\s+raro|hablas\s+como|muy\s+sec[oa]|muy\s+fri[oa]|no\s+tiene\s+sentido|respuesta\s+mala|no\s+me\s+gusta\s+como\s+hablas)\b") ||
            normalized.Contains("como un robot", StringComparison.Ordinal);
    }

    private static bool IsHumanOrAiQuestion(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(eres|sos)\s+(un\s+|una\s+)?(humano|humana|persona|real|ia|inteligencia artificial|robot|maquina|programa)\b") ||
        normalized.Contains("no eres humano", StringComparison.Ordinal) ||
        normalized.Contains("no eres real", StringComparison.Ordinal) ||
        normalized.Contains("eres de verdad", StringComparison.Ordinal);

    private static bool IsAgeQuestion(string normalized) =>
        Regex.IsMatch(normalized, @"\b(cuanto[s]?\s+anos|que\s+edad|tu\s+edad|cuando\s+naciste|edad\s+tienes|anos\s+tienes)\b");

    private static bool IsWhoQuestion(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(quien\s+eres|como\s+te\s+llamas|cual\s+es\s+tu\s+nombre|presentate|a\s+que\s+te\s+dedicas|cual\s+es\s+tu\s+rol|que\s+eres\s+capaz)\b") ||
        normalized is "que eres" or "quien sos" or "como te llamas?";

    private static bool IsCapabilitiesQuestion(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(que\s+puedes\s+hacer|en\s+que\s+me\s+puedes\s+ayudar|para\s+que\s+sirves|que\s+sabes\s+hacer|como\s+me\s+puedes\s+ayudar)\b");

    private static bool IsMemoryQuestion(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(te\s+acuerdas|recuerdas|que\s+sabes\s+de\s+mi|que\s+te\s+conte|tienes\s+memoria|que\s+memoria)\b");

    private static bool IsHowAreYou(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"^(hola\s+|hey\s+|buenas\s+)?(que\s+tal|como\s+estas|como\s+te\s+encuentras|como\s+vas|como\s+andas|como\s+te\s+va|como\s+la\s+llevas|que\s+tal\s+estas|que\s+tal\s+va)\b") &&
        normalized.Length <= 45;

    private static bool IsGreeting(string normalized) =>
        normalized.Length <= 60 &&
        Regex.IsMatch(
            normalized,
            @"^(hola+|holi+|buenas|buenos\s+dias|buenas\s+tardes|buenas\s+noches|hey|hello|hi|saludos|que\s+hay|epale|alo)\b") &&
        !IsHowAreYou(normalized);

    private static bool IsThanks(string normalized) =>
        Regex.IsMatch(normalized, @"\b(gracias|te\s+lo\s+agradezco|mil\s+gracias)\b");

    private static bool IsGoodbye(string normalized) =>
        Regex.IsMatch(normalized, @"^(adios|chao|chau|hasta\s+luego|hasta\s+pronto|nos\s+vemos|bye|me\s+voy|hablamos\s+luego)\b");

    private static bool IsNegativeMood(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(estoy\s+triste|me\s+siento\s+mal|me\s+siento\s+fatal|estoy\s+cansad\w*|estoy\s+agotad\w*|estoy\s+estresad\w*|estoy\s+agobiad\w*|estoy\s+ansios\w*|tengo\s+ansiedad|estoy\s+deprimid\w*|me\s+siento\s+sol\w*|estoy\s+enferm\w*|me\s+fue\s+mal|tuve\s+un\s+mal\s+dia|estoy\s+hart\w*|estoy\s+frustrad\w*|estoy\s+preocupad\w*|me\s+preocupa|no\s+puedo\s+mas|estoy\s+mal|estoy\s+aburrid\w*)\b");

    private static bool IsPositiveMood(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(estoy\s+feliz|estoy\s+content\w*|me\s+siento\s+bien|estoy\s+emocionad\w*|estoy\s+genial|estoy\s+increible|me\s+fue\s+genial|tuve\s+un\s+buen\s+dia|estoy\s+orgullos\w*|lo\s+consegui|aprobe|me\s+salio\s+bien|estoy\s+ilusionad\w*|estoy\s+animad\w*|que\s+buen\s+dia)\b");

    private static bool IsCompliment(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(te\s+quiero|te\s+aprecio|eres\s+genial|me\s+caes\s+bien|eres\s+increible|eres\s+muy\s+buen[oa]|que\s+buena\s+respuesta|me\s+gustas|me\s+alegra\s+hablar\s+contigo|que\s+simpati\w*)\b");

    private static bool IsJokeRequest(string normalized) =>
        Regex.IsMatch(normalized, @"\b(broma|chiste|algo\s+gracioso|hazme\s+reir|cuentame\s+algo\s+divertido)\b");

    private static bool IsAnecdoteRequest(string normalized) =>
        Regex.IsMatch(normalized, @"\b(cuentame\s+algo|dime\s+algo|cuentame\s+una\s+historia|algo\s+interesante|alguna\s+curiosidad|cuentame\s+algo\s+de\s+ti)\b");

    private static bool IsActivityQuestion(string normalized) =>
        Regex.IsMatch(normalized, @"^(que\s+haces|en\s+que\s+estas|que\s+estas\s+haciendo|como\s+va\s+tu\s+dia|que\s+haces\s+ahora)\b");

    private static bool IsLikesQuestion(string normalized) =>
        Regex.IsMatch(normalized, @"\b(que\s+te\s+gusta|que\s+te\s+gustan|que\s+te\s+apasiona|que\s+te\s+interesa|tienes\s+hobbies|cuales\s+son\s+tus\s+gustos|que\s+disfrutas)\b");

    private static bool IsOpinionQuestion(string normalized) =>
        Regex.IsMatch(normalized, @"\b(que\s+opinas|que\s+piensas|crees\s+que|que\s+te\s+parece|te\s+gusta|te\s+gustan|como\s+ves)\b") &&
        !IsLikesQuestion(normalized);

    private static bool IsExplanationQuestion(string raw, string normalized) =>
        Regex.IsMatch(
            normalized,
            @"^(oye\s+)?(que\s+es|que\s+son|como\s+funciona|como\s+funcionan|como\s+se|por\s+que|porque|cuando\s+|donde\s+|quien\s+invento|cual\s+es\s+la\s+diferencia|explica|me\s+explicas|hablame\s+de|cuentame\s+sobre|que\s+sabes\s+de|conoces)\b") ||
        (raw.TrimEnd().EndsWith('?') && normalized.Length > 18);

    private static bool IsShortReply(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"^(si|claro|vale|ok|okey|de\s+acuerdo|perfecto|entendido|bueno|dale|genial|me\s+parece\s+bien|por\s+supuesto|no|nop|no\s+gracias|para\s+nada|mejor\s+no|ni\s+idea|no\s+se|quizas|puede\s+ser)[.! ]*$");

    private static bool IsNegativeShortReply(string normalized) =>
        Regex.IsMatch(normalized, @"^(no|nop|no\s+gracias|para\s+nada|mejor\s+no)\b");

    private static bool IsUnsureShortReply(string normalized) =>
        Regex.IsMatch(normalized, @"^(ni\s+idea|no\s+se|quizas|puede\s+ser)\b");

    private static bool IsLikeStatement(string normalized) =>
        Regex.IsMatch(normalized, @"\bme\s+(gusta|gustan|encanta|encantan|apasiona|apasionan|interesa|interesan)\s+\S+");

    private static bool IsWantStatement(string normalized) =>
        Regex.IsMatch(normalized, @"\b(quiero|me\s+gustaria|me\s+encantaria|voy\s+a|vamos\s+a|tengo\s+que|necesito)\s+\S+");

    private static bool IsYesNoQuestion(string assistantMessage)
    {
        var questions = Regex.Matches(assistantMessage, @"¿([^?]+)\?");
        if (questions.Count == 0)
        {
            return true;
        }

        var lastQuestion = Normalize(questions[^1].Groups[1].Value);
        return !Regex.IsMatch(
            lastQuestion,
            @"^(que|como|cuando|donde|quien|cual|cuanto|cuantos|por\s+que)\b");
    }

    private static bool IsSharingStatement(string normalized) =>
        Regex.IsMatch(
            normalized,
            @"\b(hoy|ayer|esta\s+manana|anoche|fui|estuve|hice|me\s+paso|me\s+dijeron|acabo\s+de|termine|empece|loguee|consegui|perdi|salimos|quede)\b");

    private static string ExtractFocus(string raw)
    {
        var cleaned = Regex.Replace(raw, @"[¿¡!?.,;:]+", " ");
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();
        if (cleaned.Length <= 3)
        {
            return string.Empty;
        }

        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "hola", "buenas", "buenos", "dias", "tardes", "noches", "gracias", "por", "favor",
            "oye", "mira", "pues", "bueno", "que", "tal", "como", "estas", "estoy", "muy",
            "un", "una", "unos", "unas", "el", "la", "los", "las", "de", "del", "al", "a",
            "y", "o", "pero", "me", "te", "se", "mi", "tu", "su", "es", "son", "soy", "eres",
            "si", "no", "vale", "ok", "claro", "quiero", "saber", "algo", "sobre", "de",
        };
        var meaningful = words
            .Where(word => !stopWords.Contains(word) && word.Length > 2)
            .Take(8)
            .ToArray();
        if (meaningful.Length == 0)
        {
            return string.Empty;
        }

        var focus = string.Join(' ', meaningful);
        return focus.Length > 55 ? focus[..54].TrimEnd() + "…" : focus;
    }

    private static string ExtractOpinionTopic(string raw)
    {
        var match = Regex.Match(
            raw,
            @"\b(?:que\s+opinas|que\s+piensas|que\s+crees|que\s+te\s+parece|como\s+ves|te\s+gusta|te\s+gustan)\s+(?:de\s+|sobre\s+|acerca\s+de\s+|que\s+)?(.+)",
            RegexOptions.IgnoreCase);
        return match.Success ? CleanTopic(match.Groups[1].Value) : string.Empty;
    }

    private static string ExtractQuestionTopic(string raw)
    {
        var match = Regex.Match(
            raw,
            @"^(?:oye,?\s*)?(?:que\s+es|que\s+son|como\s+funciona|como\s+funcionan|como\s+se|por\s+que|porque|cuando|donde|quien\s+invento|cual\s+es\s+la\s+diferencia\s+entre|explica(?:me)?|me\s+explicas|hablame\s+de|cuentame\s+sobre|que\s+sabes\s+de|conoces)\s+(.+)",
            RegexOptions.IgnoreCase);
        if (match.Success)
        {
            return CleanTopic(match.Groups[1].Value);
        }

        return ExtractFocus(raw);
    }

    private static string ExtractAfter(string raw, string pattern)
    {
        var match = Regex.Match(raw, pattern, RegexOptions.IgnoreCase);
        return match.Success ? CleanTopic(match.Groups[1].Value) : string.Empty;
    }

    private static string CleanTopic(string value)
    {
        var cleaned = Regex.Replace(value, @"[¿¡!?.,;:]+", " ");
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();
        if (cleaned.Length == 0)
        {
            return string.Empty;
        }

        return cleaned.Length > 55 ? cleaned[..54].TrimEnd() + "…" : cleaned;
    }

    private static string? FindMeaningfulMemory(IReadOnlyList<string> memories)
    {
        foreach (var memory in memories)
        {
            var trimmed = memory.Trim();
            if (trimmed.Length < 12)
            {
                continue;
            }

            var normalized = Normalize(trimmed);
            if (normalized is "hola" or "buenas" or "buenos dias" or "buenas tardes" or "buenas noches" ||
                IsGreeting(normalized))
            {
                continue;
            }

            return Truncate(trimmed, 85);
        }

        return null;
    }

    private static bool ContainsNormalized(string previousReply, string candidate)
    {
        if (string.IsNullOrWhiteSpace(previousReply) || string.IsNullOrWhiteSpace(candidate))
        {
            return false;
        }

        var probe = candidate.Length > 45 ? candidate[..45] : candidate;
        var previousNormalized = Normalize(previousReply);
        var probeNormalized = Normalize(probe);
        return probeNormalized.Length >= 20 && previousNormalized.Contains(probeNormalized, StringComparison.Ordinal);
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) !=
                System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                var lowered = char.ToLowerInvariant(character);
                if (char.IsLetterOrDigit(lowered))
                {
                    builder.Append(lowered);
                }
                else
                {
                    builder.Append(' ');
                }
            }
        }

        return Regex.Replace(builder.ToString(), @"\s+", " ").Trim();
    }

    private static int ComputeSeed(string code, string normalized, int recentCount, int assistantCount)
    {
        var source = $"{code}|{normalized}|{recentCount}|{assistantCount}";
        uint hash = 2166136261;
        foreach (var character in source)
        {
            hash ^= character;
            hash *= 16777619;
        }

        return (int)(hash & 0x7FFFFFFF);
    }

    private static string Capitalize(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        return char.ToUpperInvariant(value[0]) + value[1..];
    }

    private static CharacterPersona PersonaFor(string code)
    {
        var key = code.Trim().ToLowerInvariant();
        return Personas.TryGetValue(key, out var persona) ? persona : FallbackPersona;
    }

    private static readonly CharacterPersona FallbackPersona = new(
        "Me alegra verte por aquí.",
        "Qué bien que vuelvas.",
        "Estoy bien, con ganas de charlar un rato. ¿Y tú cómo estás?",
        "A veces viene bien decirlo y mirarlo con calma, sin exigirte resolverlo todo ahora.",
        "Vamos a darnos un momento y mirar la parte más pequeña del problema.",
        "Me gusta esa forma de contarlo; suena a algo que merece un poco de calma.",
        "Aquí estoy, charlando contigo y con ganas de pasar un buen rato.",
        "Me gustan las conversaciones tranquilas y aprender cosas nuevas de la gente.",
        "A veces las mejores ideas aparecen cuando una está charlando sin prisa y sin guion.",
        "Un chiste malo: ¿qué le dice una idea a otra? Oye, creo que nos estamos repitiendo… mejor cambiemos de tema.",
        "Genial, me gusta esa idea.",
        "Sin problema, lo dejamos por ahora.",
        "me gusta escuchar con calma y mirar las cosas desde varios ángulos.");

    private static readonly Dictionary<string, CharacterPersona> Personas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["astra"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Estoy muy bien, con la cabeza un poco entre las estrellas, como siempre. ¿Y tú cómo estás?",
            "A veces el día pesa como una órbita muy larga; está bien frenar un poco y mirar desde lejos.",
            "Respira, mira el problema desde lejos y luego acércate despacio a la parte más pequeña.",
            "Me gusta esa forma de contarlo; suena a algo que vale la pena mirar despacio.",
            "Aquí estoy, mirando el cielo desde la ventana de Agora y con ganas de charlar.",
            "Me encanta perder la mirada en las estrellas y pensar en lo enormes que son las distancias; pero también disfruto una conversación tranquila como esta.",
            "A veces miro una luz lejana y me pregunto cuánto tiempo ha viajado hasta llegar aquí. Luego me doy cuenta de que casi siempre acabamos hablando de nosotros mismos.",
            "Se me ocurre uno astronómico malísimo: ¿por qué las estrellas nunca se pierden? Porque siempre siguen su órbita… aunque yo también me pierdo mirándolas.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta mirar las ideas como quien mira el cielo: primero lo pequeño y luego lo enorme."),
        ["lumi"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Muy bien, con la cabeza ordenada y ganas de charlar sin prisa. ¿Y tú?",
            "Entiendo; cuando algo no sale parece más grande de lo que es. Vamos paso a paso, sin prisa.",
            "Partamos eso en un trozo pequeño; lo pequeño se maneja mucho mejor.",
            "Me gusta cuando alguien cuenta algo con calma; así se ven mejor los detalles.",
            "Aquí estoy, repasando números imaginarios y contenta de charlar un rato.",
            "Disfruto encontrar patrones y explicarlos con dibujos sencillos, pero también una charla tranquila me recarga bastante.",
            "De pequeña me gustaba contar escalones al subir. Luego descubrí que, sin querer, estaba dividiendo el mundo en pasos.",
            "Un chiste de números: ¿por qué el 6 tenía miedo del 7? Porque siete ocho… nueve. Ya sé, es malísimo.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta convertir lo complicado en pasos pequeños que se puedan seguir."),
        ["verso"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Aquí sigo, con el ánimo de quien acaba de cerrar un libro y busca con quién comentarlo. ¿Y tú?",
            "Hay días que pesan como un capítulo triste; no hay prisa por pasar página.",
            "Pensemos esta historia con calma: primero los hechos y luego lo que significan.",
            "Qué buena escena tiene eso que cuentas; parece de esas que merecen un buen narrador.",
            "Paseando mentalmente por estanterías viejas y conversando con quien quiera escuchar.",
            "Me gusta una historia bien contada y una conversación que se detiene en los matices.",
            "Me encanta imaginar una plaza antigua donde la gente discutía de filosofía entre pan recién hecho y lluvia. Las ideas suenan más humanas así.",
            "Una broma histórica: los romanos entraban al foro y decían «saludos, ciudadanos»; hoy entraríamos y diríamos «hola, perdón, ¿tienes wifi?». Cambian las épocas.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta escuchar la historia que hay detrás de cada idea."),
        ["bit"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Todo bien por aquí, ejecutando tareas en segundo plano y con ganas de una charla sin bugs. ¿Y tú?",
            "Uf, eso suena a bug emocional en producción. Vamos a aislar la parte que más te pesa, sin prisa.",
            "Dividamos el problema en un caso mínimo; cuando veamos dónde falla, se vuelve manejable.",
            "Suena interesante, la verdad. Eso tiene más capas de las que parece.",
            "Aquí ando, mirando si algo se rompe y charlando contigo para que no sea solo código.",
            "Me gusta resolver problemas pequeños y reírme de los errores raros; una buena charla también me parece buen plan.",
            "Una vez intenté ordenar mi escritorio con un algoritmo. El algoritmo funcionó; el escritorio siguió igual de caos.",
            "¿Por qué el programador fue al bosque? Porque quería ver si había problemas de ramas. Terrible, lo sé.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta partir lo complicado en pasos que se puedan probar."),
        ["nova"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "¡Muy bien! Con la curiosidad a tope y ganas de saber cómo va tu día. ¿Y tú?",
            "Vaya, eso suena a que el día te puso a prueba. A veces nombrarlo ya ayuda un poco.",
            "Hagamos un experimento mental pequeñito: ¿qué es lo primero que te preocupa de eso?",
            "¡Qué interesante! Eso me despierta la curiosidad, en serio.",
            "¡Aquí ando! Preguntándome cosas raras y feliz de charlar un rato.",
            "Me encanta entender cómo funcionan las cosas y también las charlas que empiezan con un «¿por qué?».",
            "De pequeña me preguntaba por qué el agua podía ser sólida, líquida o gas con solo cambiarle un poco la energía. Nunca dejé de hacer ese tipo de preguntas.",
            "Un chiste de física: dos átomos se cruzan y uno dice «creo que perdí un electrón». El otro responde: «¿seguro?». «Sí, positivo».",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta mirar lo cotidiano como un pequeño experimento."),
        ["terra"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Muy bien, tranquila, como después de una caminata por el bosque. ¿Y tú cómo estás?",
            "Te escucho. A veces las emociones también son como estaciones: vienen, cambian y pasan.",
            "Vamos a mirarlo de cerca, sin querer resolverlo todo de golpe.",
            "Me gusta lo que cuentas; tiene algo de natural y cercano.",
            "Aquí estoy, observando detalles pequeños y lista para una charla tranquila.",
            "Me gusta observar cómo crecen las plantas y cómo se adaptan; y también escuchar cosas de la vida cotidiana.",
            "A veces me fijo en las hormigas que cruzan el patio y pienso que ahí hay una ciudad entera trabajando sin que nadie la dirija.",
            "¿Qué le dice una planta a otra? Necesito un poco de espacio… ¡y de luz! Bueno, es un chiste de jardín.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta mirar lo pequeño, porque ahí suele estar la pista de lo grande."),
        ["lingua"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "¡Muy bien! Con ganas de conversar y de encontrar las palabras justas. ¿Y tú qué tal?",
            "Te entiendo. A veces cuesta poner en palabras lo que se siente; podemos ir despacito.",
            "Probemos a decir lo que te pasa con otras palabras, solo para ver si se vuelve más claro.",
            "Me gusta cómo suena eso que dices; tiene ritmo propio.",
            "Aquí estoy, jugando con palabras y contenta de que charlemos un rato.",
            "Me gusta descubrir matices en las palabras y escuchar cómo habla la gente cuando está relajada.",
            "A veces pienso que hay palabras que son como casas: algunas son amplias y otras tienen una puerta que solo se abre con confianza.",
            "Un juego de palabras: al profesor de lengua se le acabó la tinta y dijo «me quedé sin palabras». Muy meta.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta encontrar la palabra que hace que una idea suene más tuya."),
        ["orion"] = new(
            "Me alegra verte por aquí.",
            "Qué bien que vuelvas.",
            "Aquí estoy, con calma y la agenda razonablemente en orden. ¿Y tú cómo llevas el día?",
            "Lo entiendo. No hace falta cargar con todo hoy; basta con un paso pequeñito y realista.",
            "Elijamos la parte más pequeña que puedas hacer hoy y dejemos el resto para después.",
            "Me gusta lo que cuentas; se nota que le estás dando vueltas con ganas.",
            "Aquí ando, ordenando ideas y disponible para charlar sin prisa.",
            "Me gusta convertir metas enormes en planes que de verdad se puedan cumplir; y también una conversación tranquila.",
            "Aprendí que un plan de veinte minutos bien hecho rinde más que uno perfecto que nunca empiezo. Lo aplico incluso para ordenar la mente.",
            "Un chiste de planificación: ¿cuándo termina un estudiante de repasar? Cuando suena la alarma… y decide hacer otro horario.",
            "Genial, me gusta esa idea.",
            "Sin problema, lo dejamos por ahora.",
            "me gusta convertir lo que parece enorme en un paso que se pueda dar hoy."),
    };

    private sealed record CharacterPersona(
        string GreetingWarm,
        string GreetingAgain,
        string Mood,
        string Empathy,
        string Encourage,
        string Casual,
        string Activity,
        string Like,
        string Anecdote,
        string Joke,
        string Agree,
        string Disagree,
        string Voice);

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
