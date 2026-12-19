using Agora.Modules.Social.Application.Abstractions;
using Agora.Modules.Social.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Social.Infrastructure.Persistence;

internal sealed class SocialRepository(SocialDbContext dbContext) : ISocialRepository
{
    public Task<SocialPost?> GetPostAsync(Guid postId, CancellationToken cancellationToken) =>
        dbContext.Posts.SingleOrDefaultAsync(post => post.Id == postId, cancellationToken);

    public async Task AddPostAsync(SocialPost post, CancellationToken cancellationToken) =>
        await dbContext.Posts.AddAsync(post, cancellationToken);

    public void RemovePost(SocialPost post) => dbContext.Posts.Remove(post);

    public async Task<IReadOnlyList<SocialPost>> GetRecentPostsAsync(int take, CancellationToken cancellationToken) =>
        await dbContext.Posts
            .AsNoTracking()
            .OrderByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SocialPost>> GetPostsByIdsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Posts
            .AsNoTracking()
            .Where(post => postIds.Contains(post.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<SocialComment?> GetCommentAsync(Guid commentId, CancellationToken cancellationToken) =>
        dbContext.Comments.SingleOrDefaultAsync(comment => comment.Id == commentId, cancellationToken);

    public async Task AddCommentAsync(SocialComment comment, CancellationToken cancellationToken) =>
        await dbContext.Comments.AddAsync(comment, cancellationToken);

    public void RemoveComment(SocialComment comment) => dbContext.Comments.Remove(comment);

    public async Task<IReadOnlyList<SocialComment>> GetCommentsForPostAsync(
        Guid postId,
        CancellationToken cancellationToken) =>
        await dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.PostId == postId)
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SocialComment>> GetCommentsForPostsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Comments
            .AsNoTracking()
            .Where(comment => postIds.Contains(comment.PostId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SocialComment>> GetCommentsByAuthorAsync(
        SocialAuthorType authorType,
        Guid authorId,
        CancellationToken cancellationToken) =>
        await dbContext.Comments
            .AsNoTracking()
            .Where(comment => comment.AuthorType == authorType && comment.AuthorId == authorId)
            .ToListAsync(cancellationToken);

    public Task<SocialPostReaction?> GetReactionAsync(
        Guid postId,
        SocialAuthorType actorType,
        Guid actorId,
        CancellationToken cancellationToken) =>
        dbContext.Reactions.SingleOrDefaultAsync(
            reaction => reaction.PostId == postId &&
                        reaction.ActorType == actorType &&
                        reaction.ActorId == actorId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialPostReaction>> GetReactionsForPostsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Reactions
            .AsNoTracking()
            .Where(reaction => postIds.Contains(reaction.PostId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SocialPostReaction>> GetReactionsByActorAsync(
        SocialAuthorType actorType,
        Guid actorId,
        CancellationToken cancellationToken) =>
        await dbContext.Reactions
            .AsNoTracking()
            .Where(reaction => reaction.ActorType == actorType && reaction.ActorId == actorId)
            .ToListAsync(cancellationToken);

    public async Task AddReactionAsync(SocialPostReaction reaction, CancellationToken cancellationToken) =>
        await dbContext.Reactions.AddAsync(reaction, cancellationToken);

    public void RemoveReaction(SocialPostReaction reaction) => dbContext.Reactions.Remove(reaction);

    public Task<SocialSavedPost?> GetSavedPostAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken) =>
        dbContext.SavedPosts.SingleOrDefaultAsync(
            saved => saved.UserId == userId && saved.PostId == postId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialSavedPost>> GetSavedPostsByUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.SavedPosts
            .AsNoTracking()
            .Where(saved => saved.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddSavedPostAsync(SocialSavedPost savedPost, CancellationToken cancellationToken) =>
        await dbContext.SavedPosts.AddAsync(savedPost, cancellationToken);

    public void RemoveSavedPost(SocialSavedPost savedPost) => dbContext.SavedPosts.Remove(savedPost);

    public Task<SocialPostFeedback?> GetFeedbackAsync(
        Guid userId,
        Guid postId,
        CancellationToken cancellationToken) =>
        dbContext.Feedback.SingleOrDefaultAsync(
            feedback => feedback.UserId == userId && feedback.PostId == postId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialPostFeedback>> GetFeedbackByUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.Feedback
            .AsNoTracking()
            .Where(feedback => feedback.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddFeedbackAsync(SocialPostFeedback feedback, CancellationToken cancellationToken) =>
        await dbContext.Feedback.AddAsync(feedback, cancellationToken);

    public void RemoveFeedback(SocialPostFeedback feedback) => dbContext.Feedback.Remove(feedback);

    public Task<SocialFollow?> GetFollowAsync(
        Guid followerUserId,
        SocialAuthorType targetType,
        Guid targetId,
        CancellationToken cancellationToken) =>
        dbContext.Follows.SingleOrDefaultAsync(
            follow => follow.FollowerUserId == followerUserId &&
                      follow.TargetType == targetType &&
                      follow.TargetId == targetId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialFollow>> GetFollowingAsync(
        Guid followerUserId,
        CancellationToken cancellationToken) =>
        await dbContext.Follows
            .AsNoTracking()
            .Where(follow => follow.FollowerUserId == followerUserId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SocialFollow>> GetAllFollowsAsync(CancellationToken cancellationToken) =>
        await dbContext.Follows.AsNoTracking().ToListAsync(cancellationToken);

    public async Task AddFollowAsync(SocialFollow follow, CancellationToken cancellationToken) =>
        await dbContext.Follows.AddAsync(follow, cancellationToken);

    public void RemoveFollow(SocialFollow follow) => dbContext.Follows.Remove(follow);

    public async Task<IReadOnlyList<SocialLesson>> GetLessonsByOwnerAsync(
        Guid ownerId,
        CancellationToken cancellationToken) =>
        await dbContext.Lessons
            .Where(lesson => lesson.OwnerId == ownerId)
            .OrderBy(lesson => lesson.LessonNumber)
            .ToListAsync(cancellationToken);

    public Task<SocialLesson?> GetLessonAsync(Guid lessonId, CancellationToken cancellationToken) =>
        dbContext.Lessons.SingleOrDefaultAsync(lesson => lesson.Id == lessonId, cancellationToken);

    public async Task AddLessonAsync(SocialLesson lesson, CancellationToken cancellationToken) =>
        await dbContext.Lessons.AddAsync(lesson, cancellationToken);

    public void RemoveLessons(IEnumerable<SocialLesson> lessons) => dbContext.Lessons.RemoveRange(lessons);

    public Task<SocialLessonProgress?> GetLessonProgressAsync(
        Guid lessonId,
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.LessonProgress.SingleOrDefaultAsync(
            progress => progress.LessonId == lessonId && progress.UserId == userId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialLessonProgress>> GetLessonProgressByUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.LessonProgress
            .AsNoTracking()
            .Where(progress => progress.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddLessonProgressAsync(
        SocialLessonProgress progress,
        CancellationToken cancellationToken) =>
        await dbContext.LessonProgress.AddAsync(progress, cancellationToken);

    public async Task<IReadOnlyList<SocialPost>> GetPostsByLessonAsync(
        Guid lessonId,
        CancellationToken cancellationToken) =>
        await dbContext.Posts
            .AsNoTracking()
            .Where(post => post.LessonId == lessonId)
            .OrderBy(post => post.SortOrder)
            .ThenBy(post => post.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SocialPost>> GetPostsByLessonsAsync(
        IReadOnlyCollection<Guid> lessonIds,
        CancellationToken cancellationToken)
    {
        if (lessonIds.Count == 0)
        {
            return [];
        }

        return await dbContext.Posts
            .AsNoTracking()
            .Where(post => post.LessonId != null && lessonIds.Contains(post.LessonId.Value))
            .ToListAsync(cancellationToken);
    }

    public Task<SocialPostAnswer?> GetPostAnswerAsync(
        Guid postId,
        Guid userId,
        CancellationToken cancellationToken) =>
        dbContext.PostAnswers.SingleOrDefaultAsync(
            answer => answer.PostId == postId && answer.UserId == userId,
            cancellationToken);

    public async Task<IReadOnlyList<SocialPostAnswer>> GetPostAnswersByUserAsync(
        Guid userId,
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken)
    {
        if (postIds.Count == 0)
        {
            return [];
        }

        return await dbContext.PostAnswers
            .AsNoTracking()
            .Where(answer => answer.UserId == userId && postIds.Contains(answer.PostId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddPostAnswerAsync(SocialPostAnswer answer, CancellationToken cancellationToken) =>
        await dbContext.PostAnswers.AddAsync(answer, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
