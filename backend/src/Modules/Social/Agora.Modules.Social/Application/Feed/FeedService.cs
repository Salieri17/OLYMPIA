using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Application.Lessons;
using Agora.Modules.Social.Application.Mapping;
using Agora.Modules.Social.Domain;

namespace Agora.Modules.Social.Application.Feed;

public sealed class FeedService(
    ISocialRepository repository,
    SocialPostMapper mapper,
    LessonService lessonService)
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 50;

    public async Task<SocialResult<SocialFeedResponse>> GetFeedAsync(
        Guid viewerId,
        string? type,
        int? offset,
        int? limit,
        string? topic,
        CancellationToken cancellationToken)
    {
        var feedType = type?.Trim().ToLowerInvariant() ?? "for-you";
        if (feedType is not ("for-you" or "following" or "world"))
        {
            return SocialResult<SocialFeedResponse>.Invalid(new Dictionary<string, string[]>
            {
                ["type"] = ["El feed debe ser 'for-you', 'following' o 'world'."],
            });
        }

        var effectiveOffset = Math.Max(0, offset ?? 0);
        var effectiveLimit = limit is null or < 1 ? DefaultLimit : Math.Min(MaxLimit, limit.Value);

        if (feedType == "following")
        {
            return await GetFollowingFeedAsync(viewerId, effectiveOffset, effectiveLimit, cancellationToken);
        }

        if (feedType == "world")
        {
            return await GetWorldFeedAsync(viewerId, effectiveOffset, effectiveLimit, cancellationToken);
        }

        return await GetForYouFeedAsync(viewerId, effectiveOffset, effectiveLimit, topic, cancellationToken);
    }

    public async Task<IReadOnlyList<SocialPostResponse>> GetSavedAsync(
        Guid viewerId,
        CancellationToken cancellationToken)
    {
        var saved = await repository.GetSavedPostsByUserAsync(viewerId, cancellationToken);
        if (saved.Count == 0)
        {
            return [];
        }

        var savedById = saved.ToDictionary(item => item.PostId, item => item.CreatedAt);
        var posts = await repository.GetPostsByIdsAsync(savedById.Keys.ToArray(), cancellationToken);
        var following = await repository.GetFollowingAsync(viewerId, cancellationToken);
        var followingSet = following
            .Select(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId))
            .ToHashSet();
        var visible = posts
            .Where(post => savedById.ContainsKey(post.Id))
            .Where(post => IsVisible(post, viewerId, followingSet))
            .OrderByDescending(post => savedById[post.Id])
            .ToArray();
        return await mapper.MapPostsAsync(viewerId, visible, null, cancellationToken);
    }

    private async Task<SocialResult<SocialFeedResponse>> GetFollowingFeedAsync(
        Guid viewerId,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var following = await repository.GetFollowingAsync(viewerId, cancellationToken);
        var followingSet = following
            .Select(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId))
            .ToHashSet();
        var posts = await repository.GetRecentPostsAsync(500, cancellationToken);
        var followingPosts = posts
            .Where(post => post.Visibility != SocialPostVisibility.Private)
            .Where(post => followingSet.Contains(new SocialAuthorKey(post.AuthorType, post.AuthorId)))
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .ToArray();
        var total = followingPosts.Length;
        var page = followingPosts.Skip(offset).Take(limit).ToArray();
        var reasons = page.ToDictionary(post => post.Id, _ => "De una cuenta que sigues");
        var mapped = await mapper.MapPostsAsync(viewerId, page, reasons, cancellationToken);
        var nextOffset = offset + page.Length < total ? offset + page.Length : (int?)null;
        return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
            mapped,
            offset,
            limit,
            total,
            nextOffset,
            null,
            null));
    }

    private async Task<SocialResult<SocialFeedResponse>> GetWorldFeedAsync(
        Guid viewerId,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var posts = await repository.GetRecentPostsAsync(500, cancellationToken);
        var worldPosts = posts
            .Where(post => post.Visibility == SocialPostVisibility.Public &&
                           post.AuthorType == SocialAuthorType.Character)
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .ToArray();
        var total = worldPosts.Length;
        var page = worldPosts.Skip(offset).Take(limit).ToArray();
        var reasons = page.ToDictionary(post => post.Id, _ => "Actividad del mundo IA");
        var mapped = await mapper.MapPostsAsync(viewerId, page, reasons, cancellationToken);
        var nextOffset = offset + page.Length < total ? offset + page.Length : (int?)null;
        return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
            mapped,
            offset,
            limit,
            total,
            nextOffset,
            null,
            null));
    }

    private async Task<SocialResult<SocialFeedResponse>> GetForYouFeedAsync(
        Guid viewerId,
        int offset,
        int limit,
        string? topic,
        CancellationToken cancellationToken)
    {
        var state = await lessonService.SyncAndPrepareAsync(viewerId, cancellationToken);
        var lessonProgress = BuildLessonProgress(state);
        var trimmedTopic = topic?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedTopic))
        {
            return await FilterByTopicAsync(viewerId, offset, limit, trimmedTopic, state, lessonProgress, cancellationToken);
        }

        if (state.UnlockedLessons.Count == 0)
        {
            return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
                [],
                offset,
                limit,
                0,
                null,
                null,
                null));
        }

        var unlockedPosts = await repository.GetPostsByLessonsAsync(
            state.UnlockedLessons.Select(lesson => lesson.Id).ToArray(),
            cancellationToken);
        var lessonNumbers = state.UnlockedLessons.ToDictionary(lesson => lesson.Id, lesson => lesson.LessonNumber);
        var ordered = unlockedPosts
            .OrderBy(post => post.LessonId is not null ? lessonNumbers.GetValueOrDefault(post.LessonId.Value) : 0)
            .ThenBy(post => post.SortOrder)
            .ThenBy(post => post.CreatedAt)
            .ToArray();
        var total = ordered.Length;
        var page = ordered.Skip(offset).Take(limit).ToArray();
        var mapped = await mapper.MapPostsAsync(viewerId, page, null, cancellationToken);
        var nextOffset = offset + page.Length < total ? offset + page.Length : (int?)null;
        return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
            mapped,
            offset,
            limit,
            total,
            nextOffset,
            lessonProgress,
            null));
    }

    private async Task<SocialResult<SocialFeedResponse>> FilterByTopicAsync(
        Guid viewerId,
        int offset,
        int limit,
        string query,
        LessonFeedState state,
        SocialLessonProgressResponse? lessonProgress,
        CancellationToken cancellationToken)
    {
        var tokens = LessonKeywordExtractor.NormalizeForSearch(query)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(token => token.Length >= 2)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var matchedLessons = tokens.Length == 0
            ? []
            : state.Lessons
                .Where(lesson =>
                {
                    var searchable = LessonKeywordExtractor.NormalizeForSearch(
                        $"{lesson.Title} {lesson.TopicKey} {string.Join(' ', lesson.GetKeywords())} {lesson.SourceExcerpt}");
                    return tokens.All(token => searchable.Contains(token, StringComparison.Ordinal));
                })
                .OrderBy(lesson => lesson.LessonNumber)
                .ToArray();

        if (matchedLessons.Length == 0)
        {
            var notFound = new SocialTopicFilterResponse(
                query,
                "not_found",
                $"No encontré «{query}» en tus documentos privados. Probá con otro término o revisá cómo aparece en el material.",
                null,
                null);
            return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
                [],
                offset,
                limit,
                0,
                null,
                lessonProgress,
                notFound));
        }

        var currentNumber = state.CurrentLesson?.LessonNumber ?? 0;
        var accessibleMatches = matchedLessons
            .Where(lesson => lesson.LessonNumber <= currentNumber)
            .ToArray();
        if (accessibleMatches.Length == 0)
        {
            var firstLocked = matchedLessons[0];
            var locked = new SocialTopicFilterResponse(
                query,
                "locked",
                $"Ese tema pertenece a una lección más avanzada (Lección {firstLocked.LessonNumber} · {firstLocked.Title}). Para avanzar, primero completá la lección actual.",
                firstLocked.LessonNumber,
                firstLocked.Title);
            return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
                [],
                offset,
                limit,
                0,
                null,
                lessonProgress,
                locked));
        }

        var lessonIds = accessibleMatches.Select(lesson => lesson.Id).ToArray();
        var posts = await repository.GetPostsByLessonsAsync(lessonIds, cancellationToken);
        var lessonNumbers = accessibleMatches.ToDictionary(lesson => lesson.Id, lesson => lesson.LessonNumber);
        var ordered = posts
            .Where(post => post.LessonId is not null)
            .OrderBy(post => lessonNumbers.GetValueOrDefault(post.LessonId!.Value))
            .ThenBy(post => post.SortOrder)
            .ThenBy(post => post.CreatedAt)
            .ToArray();
        var total = ordered.Length;
        var page = ordered.Skip(offset).Take(limit).ToArray();
        var mapped = await mapper.MapPostsAsync(viewerId, page, null, cancellationToken);
        var nextOffset = offset + page.Length < total ? offset + page.Length : (int?)null;
        var firstAccessible = accessibleMatches[0];
        var numbersMessage = string.Join(", ", accessibleMatches.Select(lesson => lesson.LessonNumber));
        var matched = new SocialTopicFilterResponse(
            query,
            "matched",
            $"Mostrando publicaciones de la lección {numbersMessage} relacionadas con «{query}».",
            firstAccessible.LessonNumber,
            firstAccessible.Title);
        return SocialResult<SocialFeedResponse>.Ok(new SocialFeedResponse(
            mapped,
            offset,
            limit,
            total,
            nextOffset,
            lessonProgress,
            matched));
    }

    private static SocialLessonProgressResponse? BuildLessonProgress(LessonFeedState state)
    {
        if (state.CurrentLesson is null)
        {
            return null;
        }

        var current = state.CurrentLesson;
        state.ProgressByLesson.TryGetValue(current.Id, out var progress);
        var next = state.Lessons
            .Where(lesson => lesson.LessonNumber > current.LessonNumber)
            .OrderBy(lesson => lesson.LessonNumber)
            .FirstOrDefault();
        return new SocialLessonProgressResponse(
            current.Id,
            current.LessonNumber,
            state.Lessons.Count,
            current.Title,
            progress?.Score ?? 0,
            progress?.Completed ?? false,
            progress?.Attempts ?? 0,
            next?.LessonNumber,
            next?.Title,
            current.DocumentTitle);
    }

    private static bool IsVisible(
        SocialPost post,
        Guid viewerId,
        IReadOnlySet<SocialAuthorKey> followingSet)
    {
        if (post.Visibility == SocialPostVisibility.Private)
        {
            return post.OwnerId == viewerId;
        }

        if (post.AuthorType == SocialAuthorType.User && post.AuthorId == viewerId)
        {
            return true;
        }

        if (post.Visibility == SocialPostVisibility.Public)
        {
            return true;
        }

        return followingSet.Contains(new SocialAuthorKey(post.AuthorType, post.AuthorId));
    }
}
