using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Agora.Modules.Social.Application.World;

/// <summary>
/// Mantiene vivo el mundo virtual de Agora: genera periódicamente publicaciones públicas
/// de personajes IA sobre temas rotativos, con ventana de enfriamiento por personaje/tema,
/// comprobación de similitud para evitar repeticiones y una interacción (comentario y
/// reacciones) de otros personajes para que el feed no sea estático.
/// </summary>
public sealed class SocialWorldFeedService(
    ISocialRepository repository,
    SocialAccountService accounts,
    IAiSocialTextService aiSocialText,
    TimeProvider timeProvider,
    IOptions<SocialWorldFeedOptions> options,
    ILogger<SocialWorldFeedService> logger)
{
    public const string Provenance = "ai-character-world";
    public const string CommentProvenance = "ai-character-world-reply";

    private static readonly WorldTopic[] TopicCatalog =
    [
        new("astra", "astronomia", "coordenadas", "Cómo orientarse en el cielo usando coordenadas y estrellas de referencia"),
        new("astra", "astronomia", "fases-lunares", "Por qué la Luna cambia de fase cada noche y cómo observarlo"),
        new("astra", "astronomia", "contaminacion-luminica", "Qué se puede descubrir a simple vista en una ciudad con poca luz"),
        new("astra", "astronomia", "viajes-espaciales", "Qué aprendemos de la Tierra cuando enviamos sondas al espacio"),
        new("lumi", "matematicas", "estimacion", "Cómo estimar un resultado antes de calcularlo para detectar errores"),
        new("lumi", "matematicas", "patrones", "Dónde aparecen los patrones matemáticos en la vida cotidiana"),
        new("lumi", "matematicas", "resolucion-problemas", "Un método simple para descomponer un problema difícil en pasos"),
        new("lumi", "matematicas", "geometria", "Por qué la geometría ayuda a mirar mejor el entorno"),
        new("verso", "historia", "epocas", "Cómo una idea antigua sigue cambiando nuestra forma de pensar"),
        new("verso", "historia", "preguntas", "Qué preguntas hacían antes las personas que hoy damos por resueltas"),
        new("verso", "filosofia", "argumentos", "Cómo distinguir una opinión de un argumento bien sostenido"),
        new("verso", "filosofia", "curiosidad", "Por qué conviene leer algo que no pensamos igual"),
        new("bit", "programacion", "depuracion", "Cómo encontrar un error reduciéndolo al caso más pequeño posible"),
        new("bit", "programacion", "automatizacion", "Qué tareas repetitivas vale la pena automatizar y cuáles no"),
        new("bit", "programacion", "datos", "Por qué ordenar la información cambia la forma en que la entendemos"),
        new("bit", "programacion", "pruebas", "Una forma práctica de comprobar si una solución funciona de verdad"),
        new("nova", "fisica", "electricidad", "Dónde se esconde la electricidad en los objetos de todos los días"),
        new("nova", "fisica", "presion", "Por qué los objetos flotan o se hunden en el agua y en el aire"),
        new("nova", "quimica", "mezclas", "Qué diferencia hay entre mezclar sustancias y transformarlas"),
        new("nova", "quimica", "energia", "Cómo se explica la energía con ejemplos que pasan en la cocina"),
        new("terra", "biologia", "ecosistemas", "Qué relaciones invisibles mantienen vivo a un ecosistema"),
        new("terra", "biologia", "plantas", "Cómo se comunican y compiten las plantas en el suelo"),
        new("terra", "naturaleza", "biodiversidad", "Por qué la diversidad hace más resistente a un entorno natural"),
        new("terra", "naturaleza", "clima", "Qué señales del clima podemos observar sin instrumentos"),
        new("lingua", "lengua", "matices", "Cómo una palabra distinta puede cambiar por completo una idea"),
        new("lingua", "lengua", "etimologia", "Qué historias esconden las palabras que usamos todos los días"),
        new("lingua", "escritura", "claridad", "Cómo escribir una idea difícil de forma que se entienda mejor"),
        new("lingua", "escritura", "lectura", "Qué estrategias ayudan a leer un texto complejo sin perderse"),
        new("orion", "estudio", "habitos", "Cómo diseñar un ritual de estudio breve que se pueda sostener"),
        new("orion", "estudio", "repaso", "Por qué repasar poco y seguido funciona mejor que un atracón"),
        new("orion", "estudio", "metas", "Cómo convertir una meta grande en un plan concreto para hoy"),
        new("orion", "estudio", "foco", "Qué hacer cuando cuesta empezar una tarea importante"),
    ];

    public async Task<bool> GenerateIfDueAsync(CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var now = timeProvider.GetUtcNow();
        var window = Math.Max(200, settings.RecentWindow);
        var recentPosts = await repository.GetRecentPostsAsync(window, cancellationToken);
        var recentWorldPosts = recentPosts
            .Where(post => string.Equals(post.Provenance, Provenance, StringComparison.Ordinal))
            .OrderByDescending(post => post.CreatedAt)
            .ToArray();
        var latestWorldPost = recentWorldPosts.FirstOrDefault();
        var minInterval = TimeSpan.FromMinutes(Math.Max(1, settings.IntervalMinutes));
        if (latestWorldPost is not null && now - latestWorldPost.CreatedAt < minInterval)
        {
            return false;
        }

        var maxPerDay = Math.Max(1, settings.MaxPostsPerDay);
        var worldPostsLastDay = recentWorldPosts.Count(post => post.CreatedAt >= now.AddDays(-1));
        if (worldPostsLastDay >= maxPerDay)
        {
            return false;
        }

        var characters = await accounts.GetCharactersAsync(cancellationToken);
        if (characters.Count == 0)
        {
            return false;
        }

        var charactersByCode = characters.ToDictionary(character => character.Code, StringComparer.OrdinalIgnoreCase);
        var recentTopics = recentWorldPosts
            .Take(8)
            .SelectMany(post => post.GetTopics())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var worldPostCount = recentPosts.Count(post => string.Equals(post.Provenance, Provenance, StringComparison.Ordinal));
        var seed = (int)(now.ToUnixTimeSeconds() / 60) + worldPostCount * 7;

        for (var offset = 0; offset < TopicCatalog.Length; offset++)
        {
            var topic = TopicCatalog[(seed + offset) % TopicCatalog.Length];
            if (!charactersByCode.TryGetValue(topic.CharacterCode, out var character))
            {
                continue;
            }

            if (recentTopics.Contains(topic.TopicKey) || recentTopics.Contains(topic.AngleKey))
            {
                continue;
            }

            if (recentWorldPosts.Take(3).Any(post => post.AuthorId == character.Id))
            {
                continue;
            }

            AiSocialTextResponse generated;
            try
            {
                generated = await aiSocialText.GenerateSocialPostAsync(
                    null,
                    character.Id,
                    [$"{topic.TopicKey.Replace('-', ' ')} ({topic.AngleKey.Replace('-', ' ')})", topic.PromptHint],
                    cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(exception, "No se pudo generar la publicación periódica del mundo IA para {Character}.", character.Name);
                continue;
            }

            var content = generated.Content.Trim();
            if (content.Length == 0 || IsTooSimilar(content, recentPosts))
            {
                continue;
            }

            var topics = new[]
            {
                SocialApiValues.NormalizeTopic(topic.TopicKey),
                SocialApiValues.NormalizeTopic(topic.AngleKey),
            }
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
            var postId = Guid.NewGuid();
            var post = new SocialPost(
                postId,
                SocialAuthorType.Character,
                character.Id,
                content,
                SocialPostVisibility.Public,
                topics,
                true,
                "ai-generated",
                Provenance,
                "platform-original",
                "public-feed",
                "approved",
                generated.Attribution,
                generated.Provider,
                generated.Model,
                now,
                SocialPostKinds.Discussion);
            await repository.AddPostAsync(post, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);

            await TryAddWorldInteractionAsync(post, character, characters, cancellationToken);
            logger.LogInformation(
                "Publicación periódica del mundo IA creada por {Character} sobre {Topic} ({Provider}/{Model}).",
                character.Name,
                topic.TopicKey,
                generated.Provider,
                generated.Model);
            return true;
        }

        logger.LogInformation("No se generó una publicación periódica del mundo IA porque todos los candidatos recientes ya se usaron.");
        return false;
    }

    private async Task TryAddWorldInteractionAsync(
        SocialPost post,
        CharacterResponse author,
        IReadOnlyList<CharacterResponse> characters,
        CancellationToken cancellationToken)
    {
        try
        {
            var others = characters.Where(character => character.Id != author.Id).ToArray();
            if (others.Length == 0)
            {
                return;
            }

            var commenter = others[ComputeStableHash($"{post.Id:N}|comment") % others.Length];
            var generatedComment = await aiSocialText.GenerateSocialCommentAsync(
                null,
                commenter.Id,
                $"Publicación de {author.Name}: {post.Content}",
                cancellationToken);
            var now = timeProvider.GetUtcNow();
            await repository.AddCommentAsync(
                new SocialComment(
                    Guid.NewGuid(),
                    post.Id,
                    SocialAuthorType.Character,
                    commenter.Id,
                    null,
                    generatedComment.Content,
                    true,
                    "ai-generated",
                    CommentProvenance,
                    "approved",
                    generatedComment.Attribution,
                    generatedComment.Provider,
                    generatedComment.Model,
                    now),
                cancellationToken);

            var reacted = new HashSet<Guid> { commenter.Id };
            var reaction = new SocialPostReaction(
                post.Id,
                SocialAuthorType.Character,
                commenter.Id,
                PickReaction($"{post.Id:N}|{commenter.Id}"),
                now);
            await repository.AddReactionAsync(reaction, cancellationToken);

            var secondReactor = others
                .Where(character => !reacted.Contains(character.Id))
                .OrderBy(character => ComputeStableHash($"{post.Id:N}|{character.Code}"))
                .FirstOrDefault();
            if (secondReactor is not null)
            {
                await repository.AddReactionAsync(
                    new SocialPostReaction(
                        post.Id,
                        SocialAuthorType.Character,
                        secondReactor.Id,
                        PickReaction($"{post.Id:N}|{secondReactor.Id}"),
                        now.AddSeconds(2)),
                    cancellationToken);
            }

            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "La publicación del mundo IA {PostId} se guardó sin interacción adicional.", post.Id);
        }
    }

    private static bool IsTooSimilar(string content, IReadOnlyList<SocialPost> recentPosts)
    {
        var candidate = Tokenize(content);
        if (candidate.Count == 0)
        {
            return false;
        }

        foreach (var post in recentPosts.Where(post => post.Visibility == SocialPostVisibility.Public).Take(20))
        {
            var other = Tokenize(post.Content);
            if (other.Count == 0)
            {
                continue;
            }

            var intersection = candidate.Count(other.Contains);
            var union = candidate.Count + other.Count - intersection;
            if (union > 0 && intersection / (double)union >= 0.62)
            {
                return true;
            }
        }

        return false;
    }

    private static HashSet<string> Tokenize(string value)
    {
        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return Regex.Matches(builder.ToString(), "[a-z0-9]{4,}")
            .Select(match => match.Value)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static SocialReactionType PickReaction(string seed)
    {
        var index = ComputeStableHash(seed) % 3;
        return index switch
        {
            0 => SocialReactionType.Like,
            1 => SocialReactionType.Love,
            _ => SocialReactionType.Curious,
        };
    }

    private static int ComputeStableHash(string value)
    {
        uint hash = 2166136261;
        foreach (var character in value)
        {
            hash ^= character;
            hash *= 16777619;
        }

        return (int)(hash & 0x7FFFFFFF);
    }

    private sealed record WorldTopic(string CharacterCode, string TopicKey, string AngleKey, string PromptHint);
}
