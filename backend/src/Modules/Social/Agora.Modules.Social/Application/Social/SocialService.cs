using Agora.Modules.Ai.Application.Abstractions;
using Agora.Modules.Ai.Application.Contracts;
using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Application.Mapping;
using Agora.Modules.Social.Domain;
using Microsoft.Extensions.Logging;

namespace Agora.Modules.Social.Application.Social;

public sealed class SocialService(
    ISocialRepository repository,
    SocialAccountService accounts,
    SocialPostMapper mapper,
    IAiSocialTextService aiSocialText,
    TimeProvider timeProvider,
    ILogger<SocialService> logger)
{
    private const int MaxPostLength = 1000;
    private const int MaxCommentLength = 600;
    private const int MaxTopics = 3;

    public async Task<SocialResult<SocialPostResponse>> GetPostAsync(
        Guid viewerId,
        Guid postId,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(viewerId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(viewerId, post, null, cancellationToken));
    }

    public async Task<SocialResult<SocialPostResponse>> CreatePostAsync(
        Guid userId,
        CreatePostRequest request,
        CancellationToken cancellationToken)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        var errors = new Dictionary<string, string[]>();
        if (content.Length == 0)
        {
            errors["content"] = ["El contenido de la publicación es obligatorio."];
        }
        else if (content.Length > MaxPostLength)
        {
            errors["content"] = [$"La publicación no puede superar los {MaxPostLength} caracteres."];
        }

        var visibility = SocialPostVisibility.Public;
        if (!string.IsNullOrWhiteSpace(request.Visibility))
        {
            if (!SocialApiValues.TryParseVisibility(request.Visibility, out visibility))
            {
                errors["visibility"] = ["La visibilidad debe ser 'public' o 'followers'."];
            }
        }

        var topics = NormalizeTopics(request.Topics, errors);
        if (errors.Count > 0)
        {
            return SocialResult<SocialPostResponse>.Invalid(errors);
        }

        var now = timeProvider.GetUtcNow();
        var post = new SocialPost(
            Guid.NewGuid(),
            SocialAuthorType.User,
            userId,
            content,
            visibility,
            topics,
            false,
            "original",
            "user-original",
            "user-contributed",
            visibility == SocialPostVisibility.Public ? "public-feed" : "followers-only",
            "not_reviewed",
            null,
            null,
            null,
            now);
        await repository.AddPostAsync(post, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        await TryGenerateAiInteractionForPostAsync(userId, post, cancellationToken);
        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    public async Task<SocialResult<bool>> DeletePostAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null)
        {
            return SocialResult<bool>.NotFound("Publicación no encontrada.");
        }

        if (post.AuthorType != SocialAuthorType.User || post.AuthorId != userId)
        {
            return SocialResult<bool>.Forbidden("Solo puedes eliminar tus propias publicaciones.");
        }

        repository.RemovePost(post);
        await repository.SaveChangesAsync(cancellationToken);
        return SocialResult<bool>.Ok(true);
    }

    public async Task<SocialResult<SocialCommentsResponse>> GetCommentsAsync(
        Guid viewerId,
        Guid postId,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(viewerId, post, cancellationToken))
        {
            return SocialResult<SocialCommentsResponse>.NotFound("Publicación no encontrada.");
        }

        var comments = await repository.GetCommentsForPostAsync(postId, cancellationToken);
        return SocialResult<SocialCommentsResponse>.Ok(
            await mapper.MapCommentsAsync(viewerId, postId, comments, cancellationToken));
    }

    public async Task<SocialResult<SocialCommentResponse>> AddCommentAsync(
        Guid userId,
        Guid postId,
        AddCommentRequest request,
        CancellationToken cancellationToken)
    {
        var content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0 || content.Length > MaxCommentLength)
        {
            return SocialResult<SocialCommentResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["content"] = content.Length == 0
                    ? ["El comentario es obligatorio."]
                    : [$"El comentario no puede superar los {MaxCommentLength} caracteres."],
            });
        }

        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialCommentResponse>.NotFound("Publicación no encontrada.");
        }

        SocialComment? parentComment = null;
        if (request.ParentCommentId is not null)
        {
            parentComment = await repository.GetCommentAsync(request.ParentCommentId.Value, cancellationToken);
            if (parentComment is null || parentComment.PostId != postId)
            {
                return SocialResult<SocialCommentResponse>.Invalid(new Dictionary<string, string[]>
                {
                    ["parentCommentId"] = ["El comentario al que respondes no existe en esta publicación."],
                });
            }
        }

        var now = timeProvider.GetUtcNow();
        var comment = new SocialComment(
            Guid.NewGuid(),
            postId,
            SocialAuthorType.User,
            userId,
            request.ParentCommentId,
            content,
            false,
            "original",
            "user-original",
            "not_reviewed",
            null,
            null,
            null,
            now);
        await repository.AddCommentAsync(comment, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        await TryGenerateAiReplyAsync(userId, post, comment, parentComment, cancellationToken);

        var mapped = await mapper.MapCommentsAsync(userId, postId, [comment], cancellationToken);
        return SocialResult<SocialCommentResponse>.Ok(mapped.Items[0]);
    }

    public async Task<SocialResult<bool>> DeleteCommentAsync(
        Guid userId,
        Guid commentId,
        CancellationToken cancellationToken)
    {
        var comment = await repository.GetCommentAsync(commentId, cancellationToken);
        if (comment is null)
        {
            return SocialResult<bool>.NotFound("Comentario no encontrado.");
        }

        if (comment.AuthorType != SocialAuthorType.User || comment.AuthorId != userId)
        {
            return SocialResult<bool>.Forbidden("Solo puedes eliminar tus propios comentarios.");
        }

        repository.RemoveComment(comment);
        await repository.SaveChangesAsync(cancellationToken);
        return SocialResult<bool>.Ok(true);
    }

    public async Task<SocialResult<SocialPostResponse>> SetReactionAsync(
        Guid userId,
        Guid postId,
        ReactionRequest request,
        CancellationToken cancellationToken)
    {
        if (!SocialApiValues.TryParseReaction(request.Type, out var reactionType))
        {
            return SocialResult<SocialPostResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["type"] = ["La reacción debe ser 'like', 'love' o 'curious'."],
            });
        }

        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        var existing = await repository.GetReactionAsync(postId, SocialAuthorType.User, userId, cancellationToken);
        if (existing is not null && existing.Type == reactionType)
        {
            repository.RemoveReaction(existing);
        }
        else if (existing is not null)
        {
            existing.ChangeType(reactionType);
        }
        else
        {
            await repository.AddReactionAsync(
                new SocialPostReaction(postId, SocialAuthorType.User, userId, reactionType, timeProvider.GetUtcNow()),
                cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    public async Task<SocialResult<SocialPostResponse>> RemoveReactionAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        var existing = await repository.GetReactionAsync(postId, SocialAuthorType.User, userId, cancellationToken);
        if (existing is not null)
        {
            repository.RemoveReaction(existing);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    public async Task<SocialResult<SocialPostResponse>> SetSavedAsync(
        Guid userId,
        Guid postId,
        bool saved,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        var existing = await repository.GetSavedPostAsync(userId, postId, cancellationToken);
        if (saved && existing is null)
        {
            await repository.AddSavedPostAsync(
                new SocialSavedPost(postId, userId, timeProvider.GetUtcNow()),
                cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }
        else if (!saved && existing is not null)
        {
            repository.RemoveSavedPost(existing);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    public async Task<SocialResult<SocialPostResponse>> SetFeedbackAsync(
        Guid userId,
        Guid postId,
        FeedbackRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Signal))
        {
            return await RemoveFeedbackInternalAsync(userId, postId, cancellationToken);
        }

        if (!SocialApiValues.TryParseFeedback(request.Signal, out var signal))
        {
            return SocialResult<SocialPostResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["signal"] = ["La señal debe ser 'not-interested', 'too-easy', 'too-hard' o 'learn-more'."],
            });
        }

        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        var now = timeProvider.GetUtcNow();
        var existing = await repository.GetFeedbackAsync(userId, postId, cancellationToken);
        if (existing is not null)
        {
            existing.ChangeSignal(signal, now);
        }
        else
        {
            await repository.AddFeedbackAsync(new SocialPostFeedback(postId, userId, signal, now), cancellationToken);
        }

        await repository.SaveChangesAsync(cancellationToken);
        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    public Task<SocialResult<SocialPostResponse>> RemoveFeedbackAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken) =>
        RemoveFeedbackInternalAsync(userId, postId, cancellationToken);

    public async Task<SocialResult<SocialFollowStateResponse>> FollowAsync(
        Guid userId,
        FollowRequest request,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        if (!SocialApiValues.TryParseAuthorType(request.TargetType, out var targetType))
        {
            errors["targetType"] = ["El tipo de cuenta debe ser 'user' o 'character'."];
        }

        if (request.TargetId is null || request.TargetId == Guid.Empty)
        {
            errors["targetId"] = ["La cuenta a seguir es obligatoria."];
        }

        if (errors.Count > 0)
        {
            return SocialResult<SocialFollowStateResponse>.Invalid(errors);
        }

        var targetId = request.TargetId!.Value;
        if (targetType == SocialAuthorType.User && targetId == userId)
        {
            return SocialResult<SocialFollowStateResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["targetId"] = ["No puedes seguirte a ti mismo."],
            });
        }

        if (!await accounts.ExistsAsync(targetType, targetId, cancellationToken))
        {
            return SocialResult<SocialFollowStateResponse>.NotFound("Cuenta no encontrada.");
        }

        var existing = await repository.GetFollowAsync(userId, targetType, targetId, cancellationToken);
        if (existing is null)
        {
            await repository.AddFollowAsync(
                new SocialFollow(userId, targetType, targetId, timeProvider.GetUtcNow()),
                cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return SocialResult<SocialFollowStateResponse>.Ok(new SocialFollowStateResponse(
            SocialApiValues.ToApiValue(targetType),
            targetId,
            true));
    }

    public async Task<SocialResult<SocialFollowStateResponse>> UnfollowAsync(
        Guid userId,
        string? targetTypeValue,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        if (!SocialApiValues.TryParseAuthorType(targetTypeValue, out var targetType))
        {
            return SocialResult<SocialFollowStateResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["targetType"] = ["El tipo de cuenta debe ser 'user' o 'character'."],
            });
        }

        var existing = await repository.GetFollowAsync(userId, targetType, targetId, cancellationToken);
        if (existing is not null)
        {
            repository.RemoveFollow(existing);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return SocialResult<SocialFollowStateResponse>.Ok(new SocialFollowStateResponse(
            SocialApiValues.ToApiValue(targetType),
            targetId,
            false));
    }

    public async Task<IReadOnlyList<SocialAuthorResponse>> GetFollowingAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var following = await repository.GetFollowingAsync(userId, cancellationToken);
        var keys = following.Select(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId)).ToArray();
        var resolved = await accounts.ResolveAsync(keys, cancellationToken);
        return following
            .OrderByDescending(follow => follow.CreatedAt)
            .Select(follow => resolved[new SocialAuthorKey(follow.TargetType, follow.TargetId)])
            .ToArray();
    }

    public async Task<SocialDirectoryResponse> GetDirectoryAsync(
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        var characters = await accounts.GetCharactersAsync(cancellationToken);
        var recentProfiles = await accounts.GetRecentProfilesAsync(10, cancellationToken);
        var following = await repository.GetFollowingAsync(viewerId, cancellationToken);
        var followingSet = following
            .Select(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId))
            .ToHashSet();
        var follows = await repository.GetAllFollowsAsync(cancellationToken);
        var followerCounts = follows
            .GroupBy(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId))
            .ToDictionary(group => group.Key, group => group.Count());

        var items = new List<SocialDirectoryAccountResponse>(characters.Count + recentProfiles.Count);
        foreach (var character in characters)
        {
            var key = new SocialAuthorKey(SocialAuthorType.Character, character.Id);
            items.Add(new SocialDirectoryAccountResponse(
                character.Id,
                "character",
                character.Name,
                character.Role,
                character.Tagline,
                true,
                followingSet.Contains(key),
                followerCounts.GetValueOrDefault(key),
                SocialAccountService.MapAvatar(character)));
        }

        foreach (var profile in recentProfiles.Where(profile => profile.UserId != viewerId))
        {
            var key = new SocialAuthorKey(SocialAuthorType.User, profile.UserId);
            items.Add(new SocialDirectoryAccountResponse(
                profile.UserId,
                "user",
                profile.DisplayName,
                null,
                profile.Bio,
                false,
                followingSet.Contains(key),
                followerCounts.GetValueOrDefault(key),
                null));
        }

        return new SocialDirectoryResponse(items);
    }

    private async Task<SocialResult<SocialPostResponse>> RemoveFeedbackInternalAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken)
    {
        var post = await repository.GetPostAsync(postId, cancellationToken);
        if (post is null || !await CanViewPostAsync(userId, post, cancellationToken))
        {
            return SocialResult<SocialPostResponse>.NotFound("Publicación no encontrada.");
        }

        var existing = await repository.GetFeedbackAsync(userId, postId, cancellationToken);
        if (existing is not null)
        {
            repository.RemoveFeedback(existing);
            await repository.SaveChangesAsync(cancellationToken);
        }

        return SocialResult<SocialPostResponse>.Ok(await mapper.MapPostAsync(userId, post, null, cancellationToken));
    }

    private async Task<bool> CanViewPostAsync(
        Guid viewerId,
        SocialPost post,
        CancellationToken cancellationToken)
    {
        if (post.Visibility == SocialPostVisibility.Private)
        {
            return post.OwnerId == viewerId;
        }

        if (post.Visibility == SocialPostVisibility.Public)
        {
            return true;
        }

        if (post.AuthorType == SocialAuthorType.User && post.AuthorId == viewerId)
        {
            return true;
        }

        var follow = await repository.GetFollowAsync(viewerId, post.AuthorType, post.AuthorId, cancellationToken);
        return follow is not null;
    }

    private async Task TryGenerateAiInteractionForPostAsync(
        Guid userId,
        SocialPost post,
        CancellationToken cancellationToken)
    {
        try
        {
            var characters = await accounts.GetCharactersAsync(cancellationToken);
            if (characters.Count == 0)
            {
                return;
            }

            var chosen = ChooseCharacterForPost(post, characters);
            var author = await accounts.ResolveOneAsync(SocialAuthorType.User, userId, cancellationToken);
            var context = $"Publicación de {author?.DisplayName ?? "un miembro"}: {post.Content}";
            var generated = await aiSocialText.GenerateSocialCommentAsync(userId, chosen.Id, context, cancellationToken);
            var now = timeProvider.GetUtcNow();
            await repository.AddCommentAsync(
                new SocialComment(
                    Guid.NewGuid(),
                    post.Id,
                    SocialAuthorType.Character,
                    chosen.Id,
                    null,
                    generated.Content,
                    true,
                    "ai-generated",
                    "ai-character-comment",
                    "approved",
                    generated.Attribution,
                    generated.Provider,
                    generated.Model,
                    now),
                cancellationToken);
            var existingReaction = await repository.GetReactionAsync(
                post.Id,
                SocialAuthorType.Character,
                chosen.Id,
                cancellationToken);
            if (existingReaction is null)
            {
                await repository.AddReactionAsync(
                    new SocialPostReaction(
                        post.Id,
                        SocialAuthorType.Character,
                        chosen.Id,
                        SocialReactionType.Like,
                        now),
                    cancellationToken);
            }

            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "No se pudo generar la interacción IA para la publicación {PostId}.", post.Id);
        }
    }

    private async Task TryGenerateAiReplyAsync(
        Guid userId,
        SocialPost post,
        SocialComment userComment,
        SocialComment? parentComment,
        CancellationToken cancellationToken)
    {
        try
        {
            Guid? responderCharacterId = null;
            if (post.AuthorType == SocialAuthorType.Character)
            {
                responderCharacterId = post.AuthorId;
            }
            else if (parentComment is { AuthorType: SocialAuthorType.Character })
            {
                responderCharacterId = parentComment.AuthorId;
            }

            if (responderCharacterId is null)
            {
                return;
            }

            var postAuthor = await accounts.ResolveOneAsync(post.AuthorType, post.AuthorId, cancellationToken);
            var commenter = await accounts.ResolveOneAsync(SocialAuthorType.User, userId, cancellationToken);
            var context =
                $"Publicación de {postAuthor?.DisplayName ?? "Autor"}: {post.Content}\n" +
                $"Comentario de {commenter?.DisplayName ?? "un miembro"}: {userComment.Content}";
            var generated = await aiSocialText.GenerateSocialCommentAsync(
                userId,
                responderCharacterId.Value,
                context,
                cancellationToken);
            await repository.AddCommentAsync(
                new SocialComment(
                    Guid.NewGuid(),
                    post.Id,
                    SocialAuthorType.Character,
                    responderCharacterId.Value,
                    userComment.Id,
                    generated.Content,
                    true,
                    "ai-generated",
                    "ai-character-reply",
                    "approved",
                    generated.Attribution,
                    generated.Provider,
                    generated.Model,
                    timeProvider.GetUtcNow()),
                cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "No se pudo generar la respuesta IA al comentario en {PostId}.", post.Id);
        }
    }

    private static CharacterResponse ChooseCharacterForPost(
        SocialPost post,
        IReadOnlyList<CharacterResponse> characters)
    {
        var keywords = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["astra"] = ["astro", "estrella", "cielo", "universo", "planeta", "galaxia", "espacio", "orbita"],
            ["lumi"] = ["matem", "numero", "ecuacion", "algebra", "geometr", "calculo", "suma", "fraccion"],
            ["verso"] = ["historia", "filosof", "libro", "epoca", "siglo", "relato", "pensamiento"],
            ["bit"] = ["program", "codigo", "bug", "logica", "algoritmo", "software", "datos", "comput"],
            ["nova"] = ["fisica", "quimica", "energia", "experimento", "atomo", "fuerza", "luz", "molecula"],
            ["terra"] = ["biolog", "naturaleza", "planta", "celula", "ecosistema", "animal", "tierra", "hoja"],
            ["lingua"] = ["idioma", "lengua", "escritura", "palabra", "traduccion", "texto", "gramatic", "leer"],
            ["orion"] = ["estudio", "habito", "plan", "organizacion", "examen", "tiempo", "meta", "metodo"],
        };
        var haystack = $"{string.Join(' ', post.GetTopics())} {post.Content}";
        var normalized = NormalizeForMatch(haystack);
        CharacterResponse? best = null;
        var bestScore = 0;
        foreach (var character in characters)
        {
            if (!keywords.TryGetValue(character.Code, out var terms))
            {
                continue;
            }

            var score = terms.Count(term => normalized.Contains(term, StringComparison.Ordinal));
            if (score > bestScore)
            {
                bestScore = score;
                best = character;
            }
        }

        if (best is not null)
        {
            return best;
        }

        var hash = ComputeStableHash(post.Id.ToString("N"));
        return characters[hash % characters.Count];
    }

    private static string NormalizeForMatch(string value)
    {
        var decomposed = value.Normalize(System.Text.NormalizationForm.FormD);
        var builder = new System.Text.StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) !=
                System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString();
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

    private static IReadOnlyList<string> NormalizeTopics(
        IReadOnlyList<string>? rawTopics,
        IDictionary<string, string[]> errors)
    {
        if (rawTopics is null || rawTopics.Count == 0)
        {
            return [];
        }

        var topics = new List<string>();
        foreach (var raw in rawTopics)
        {
            var normalized = SocialApiValues.NormalizeTopic(raw);
            if (normalized.Length == 0)
            {
                if (!string.IsNullOrWhiteSpace(raw))
                {
                    errors["topics"] = ["Los temas deben tener al menos un carácter válido."];
                }

                continue;
            }

            if (!topics.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                topics.Add(normalized);
            }
        }

        if (topics.Count > MaxTopics)
        {
            errors["topics"] = [$"Puedes indicar como máximo {MaxTopics} temas."];
        }

        return topics;
    }
}
