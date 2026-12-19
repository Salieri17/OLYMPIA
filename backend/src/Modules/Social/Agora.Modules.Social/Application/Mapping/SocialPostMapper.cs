using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Application.Accounts;
using Agora.Modules.Social.Application.Common;
using Agora.Modules.Social.Application.Contracts;
using Agora.Modules.Social.Domain;

namespace Agora.Modules.Social.Application.Mapping;

public sealed class SocialPostMapper(
    ISocialRepository repository,
    SocialAccountService accounts)
{
    public async Task<SocialPostResponse> MapPostAsync(
        Guid viewerId,
        SocialPost post,
        string? feedReason,
        CancellationToken cancellationToken)
    {
        var mapped = await MapPostsAsync(viewerId, [post], feedReason is null ? null : new Dictionary<Guid, string> { [post.Id] = feedReason }, cancellationToken);
        return mapped[0];
    }

    public async Task<IReadOnlyList<SocialPostResponse>> MapPostsAsync(
        Guid viewerId,
        IReadOnlyList<SocialPost> posts,
        IReadOnlyDictionary<Guid, string>? feedReasons,
        CancellationToken cancellationToken)
    {
        if (posts.Count == 0)
        {
            return [];
        }

        var postIds = posts.Select(post => post.Id).Distinct().ToArray();
        var authorKeys = posts
            .Select(post => new SocialAuthorKey(post.AuthorType, post.AuthorId))
            .Append(new SocialAuthorKey(SocialAuthorType.User, viewerId));
        var authors = await accounts.ResolveAsync(authorKeys, cancellationToken);
        var following = await repository.GetFollowingAsync(viewerId, cancellationToken);
        var followingSet = following
            .Select(follow => new SocialAuthorKey(follow.TargetType, follow.TargetId))
            .ToHashSet();
        var reactions = await repository.GetReactionsForPostsAsync(postIds, cancellationToken);
        var comments = await repository.GetCommentsForPostsAsync(postIds, cancellationToken);
        var userReactions = reactions
            .Where(reaction => reaction.ActorType == SocialAuthorType.User && reaction.ActorId == viewerId)
            .ToDictionary(reaction => reaction.PostId);
        var savedPosts = await repository.GetSavedPostsByUserAsync(viewerId, cancellationToken);
        var savedIds = savedPosts.Select(saved => saved.PostId).ToHashSet();
        var feedbacks = await repository.GetFeedbackByUserAsync(viewerId, cancellationToken);
        var feedbackByPost = feedbacks.ToDictionary(feedback => feedback.PostId);
        var answersByPost = (await repository.GetPostAnswersByUserAsync(viewerId, postIds, cancellationToken))
            .ToDictionary(answer => answer.PostId);
        var lessonsById = new Dictionary<Guid, SocialLesson>();
        foreach (var lessonId in posts
                     .Where(post => post.LessonId is not null)
                     .Select(post => post.LessonId!.Value)
                     .Distinct())
        {
            var lesson = await repository.GetLessonAsync(lessonId, cancellationToken);
            if (lesson is not null && lesson.OwnerId == viewerId)
            {
                lessonsById[lessonId] = lesson;
            }
        }

        var reactionCounts = reactions
            .GroupBy(reaction => reaction.PostId)
            .ToDictionary(
                group => group.Key,
                group => new SocialPostReactionCounts(
                    group.Key,
                    group.Count(reaction => reaction.Type == SocialReactionType.Like),
                    group.Count(reaction => reaction.Type == SocialReactionType.Love),
                    group.Count(reaction => reaction.Type == SocialReactionType.Curious)));
        var commentCounts = comments
            .GroupBy(comment => comment.PostId)
            .ToDictionary(group => group.Key, group => group.Count());

        var results = new List<SocialPostResponse>(posts.Count);
        foreach (var post in posts)
        {
            var authorKey = new SocialAuthorKey(post.AuthorType, post.AuthorId);
            if (!authors.TryGetValue(authorKey, out var author))
            {
                author = new SocialAuthorResponse(post.AuthorId, "user", "Usuario", null, false, null);
            }

            var counts = reactionCounts.TryGetValue(post.Id, out var foundCounts)
                ? foundCounts
                : new SocialPostReactionCounts(post.Id, 0, 0, 0);
            userReactions.TryGetValue(post.Id, out var viewerReaction);
            feedbackByPost.TryGetValue(post.Id, out var viewerFeedback);
            answersByPost.TryGetValue(post.Id, out var viewerAnswer);
            SocialLesson? lesson = null;
            if (post.LessonId is not null)
            {
                lessonsById.TryGetValue(post.LessonId.Value, out lesson);
            }

            var isAuthor = post.AuthorType == SocialAuthorType.User && post.AuthorId == viewerId;
            var isFollowingAuthor = !isAuthor && followingSet.Contains(authorKey);

            results.Add(new SocialPostResponse(
                post.Id,
                author,
                post.Content,
                SocialApiValues.ToApiValue(post.Visibility),
                post.GetTopics(),
                post.IsAiGenerated,
                post.SourceType,
                post.Provenance,
                post.License,
                post.Permissions,
                post.ModerationStatus,
                post.Attribution,
                post.CreatedAt,
                post.UpdatedAt,
                isAuthor,
                isFollowingAuthor,
                savedIds.Contains(post.Id),
                viewerReaction is null ? null : SocialApiValues.ToApiValue(viewerReaction.Type),
                viewerFeedback is null ? null : SocialApiValues.ToApiValue(viewerFeedback.Signal),
                new SocialReactionCountsResponse(counts.Like, counts.Love, counts.Curious),
                counts.Like + counts.Love + counts.Curious,
                commentCounts.TryGetValue(post.Id, out var commentCount) ? commentCount : 0,
                feedReasons is not null && feedReasons.TryGetValue(post.Id, out var reason) ? reason : null,
                post.Kind,
                lesson?.Id,
                lesson?.LessonNumber,
                lesson?.Title,
                post.AnswerPrompt,
                viewerAnswer?.Content,
                viewerAnswer?.LastScore,
                viewerAnswer?.BestScore,
                viewerAnswer?.Feedback,
                viewerAnswer?.Attempts ?? 0));
        }

        return results;
    }

    public async Task<SocialCommentsResponse> MapCommentsAsync(
        Guid viewerId,
        Guid postId,
        IReadOnlyList<SocialComment> comments,
        CancellationToken cancellationToken)
    {
        var authorKeys = comments
            .Select(comment => new SocialAuthorKey(comment.AuthorType, comment.AuthorId))
            .ToArray();
        var authors = await accounts.ResolveAsync(authorKeys, cancellationToken);
        var items = comments
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Select(comment =>
            {
                var key = new SocialAuthorKey(comment.AuthorType, comment.AuthorId);
                if (!authors.TryGetValue(key, out var author))
                {
                    author = new SocialAuthorResponse(comment.AuthorId, "user", "Usuario", null, false, null);
                }

                return new SocialCommentResponse(
                    comment.Id,
                    comment.PostId,
                    author,
                    comment.ParentCommentId,
                    comment.Content,
                    comment.IsAiGenerated,
                    comment.Attribution,
                    comment.SourceType,
                    comment.ModerationStatus,
                    comment.CreatedAt,
                    comment.AuthorType == SocialAuthorType.User && comment.AuthorId == viewerId);
            })
            .ToArray();

        return new SocialCommentsResponse(items, items.Length);
    }
}
