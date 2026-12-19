using Agora.Modules.Social.Domain;

namespace Agora.Modules.Social.Application.Abstractions;

public sealed record SocialViewerPostState(
    Guid PostId,
    SocialReactionType? Reaction,
    bool IsSaved,
    SocialFeedbackSignal? Feedback);

public sealed record SocialPostReactionCounts(Guid PostId, int Like, int Love, int Curious);

public interface ISocialRepository
{
    Task<SocialPost?> GetPostAsync(Guid postId, CancellationToken cancellationToken);

    Task AddPostAsync(SocialPost post, CancellationToken cancellationToken);

    void RemovePost(SocialPost post);

    Task<IReadOnlyList<SocialPost>> GetRecentPostsAsync(int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPost>> GetPostsByIdsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken);

    Task<SocialComment?> GetCommentAsync(Guid commentId, CancellationToken cancellationToken);

    Task AddCommentAsync(SocialComment comment, CancellationToken cancellationToken);

    void RemoveComment(SocialComment comment);

    Task<IReadOnlyList<SocialComment>> GetCommentsForPostAsync(Guid postId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialComment>> GetCommentsForPostsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialComment>> GetCommentsByAuthorAsync(
        SocialAuthorType authorType,
        Guid authorId,
        CancellationToken cancellationToken);

    Task<SocialPostReaction?> GetReactionAsync(
        Guid postId,
        SocialAuthorType actorType,
        Guid actorId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPostReaction>> GetReactionsForPostsAsync(
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPostReaction>> GetReactionsByActorAsync(
        SocialAuthorType actorType,
        Guid actorId,
        CancellationToken cancellationToken);

    Task AddReactionAsync(SocialPostReaction reaction, CancellationToken cancellationToken);

    void RemoveReaction(SocialPostReaction reaction);

    Task<SocialSavedPost?> GetSavedPostAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialSavedPost>> GetSavedPostsByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task AddSavedPostAsync(SocialSavedPost savedPost, CancellationToken cancellationToken);

    void RemoveSavedPost(SocialSavedPost savedPost);

    Task<SocialPostFeedback?> GetFeedbackAsync(Guid userId, Guid postId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPostFeedback>> GetFeedbackByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task AddFeedbackAsync(SocialPostFeedback feedback, CancellationToken cancellationToken);

    void RemoveFeedback(SocialPostFeedback feedback);

    Task<SocialFollow?> GetFollowAsync(
        Guid followerUserId,
        SocialAuthorType targetType,
        Guid targetId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialFollow>> GetFollowingAsync(Guid followerUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialFollow>> GetAllFollowsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialLesson>> GetLessonsByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<SocialLesson?> GetLessonAsync(Guid lessonId, CancellationToken cancellationToken);

    Task AddLessonAsync(SocialLesson lesson, CancellationToken cancellationToken);

    void RemoveLessons(IEnumerable<SocialLesson> lessons);

    Task<SocialLessonProgress?> GetLessonProgressAsync(
        Guid lessonId,
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialLessonProgress>> GetLessonProgressByUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task AddLessonProgressAsync(SocialLessonProgress progress, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPost>> GetPostsByLessonAsync(Guid lessonId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPost>> GetPostsByLessonsAsync(
        IReadOnlyCollection<Guid> lessonIds,
        CancellationToken cancellationToken);

    Task<SocialPostAnswer?> GetPostAnswerAsync(Guid postId, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SocialPostAnswer>> GetPostAnswersByUserAsync(
        Guid userId,
        IReadOnlyCollection<Guid> postIds,
        CancellationToken cancellationToken);

    Task AddPostAnswerAsync(SocialPostAnswer answer, CancellationToken cancellationToken);

    Task AddFollowAsync(SocialFollow follow, CancellationToken cancellationToken);

    void RemoveFollow(SocialFollow follow);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
