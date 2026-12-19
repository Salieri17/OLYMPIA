namespace Agora.Modules.Social.Application.Contracts;

public sealed record SocialCharacterAvatarResponse(
    string BodyCode,
    string FaceCode,
    string OutfitCode,
    string? HatCode,
    string? AccessoryCode,
    string? BackpackCode,
    string? EffectCode,
    string BodyColor,
    string OutfitColor,
    string Material,
    string Animation);

public sealed record SocialAuthorResponse(
    Guid Id,
    string Type,
    string DisplayName,
    string? Role,
    bool IsAi,
    SocialCharacterAvatarResponse? Avatar);

public sealed record SocialReactionCountsResponse(int Like, int Love, int Curious);

public sealed record SocialPostResponse(
    Guid Id,
    SocialAuthorResponse Author,
    string Content,
    string Visibility,
    IReadOnlyList<string> Topics,
    bool IsAiGenerated,
    string SourceType,
    string Provenance,
    string License,
    string Permissions,
    string ModerationStatus,
    string? Attribution,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool IsAuthor,
    bool IsFollowingAuthor,
    bool IsSaved,
    string? ViewerReaction,
    string? ViewerFeedback,
    SocialReactionCountsResponse ReactionCounts,
    int ReactionTotal,
    int CommentCount,
    string? FeedReason,
    string Kind,
    Guid? LessonId,
    int? LessonNumber,
    string? LessonTitle,
    string? AnswerPrompt,
    string? ViewerAnswer,
    int? ViewerAnswerScore,
    int? ViewerAnswerBestScore,
    string? ViewerAnswerFeedback,
    int ViewerAnswerAttempts);

public sealed record SocialCommentResponse(
    Guid Id,
    Guid PostId,
    SocialAuthorResponse Author,
    Guid? ParentCommentId,
    string Content,
    bool IsAiGenerated,
    string? Attribution,
    string SourceType,
    string ModerationStatus,
    DateTimeOffset CreatedAt,
    bool IsAuthor);

public sealed record SocialLessonProgressResponse(
    Guid? LessonId,
    int? LessonNumber,
    int? TotalLessons,
    string? Title,
    int Score,
    bool Completed,
    int Attempts,
    int? NextLessonNumber,
    string? NextLessonTitle,
    string? SourceDocumentTitle);

public sealed record SocialTopicFilterResponse(
    string Query,
    string Status,
    string Message,
    int? LessonNumber,
    string? LessonTitle);

public sealed record SocialFeedResponse(
    IReadOnlyList<SocialPostResponse> Items,
    int Offset,
    int Limit,
    int Total,
    int? NextOffset,
    SocialLessonProgressResponse? LessonProgress,
    SocialTopicFilterResponse? TopicFilter);

public sealed record SocialCommentsResponse(
    IReadOnlyList<SocialCommentResponse> Items,
    int Total);

public sealed record SocialFollowStateResponse(
    string TargetType,
    Guid TargetId,
    bool Following);

public sealed record SocialDirectoryAccountResponse(
    Guid Id,
    string Type,
    string DisplayName,
    string? Role,
    string? Bio,
    bool IsAi,
    bool IsFollowing,
    int FollowerCount,
    SocialCharacterAvatarResponse? Avatar);

public sealed record SocialDirectoryResponse(IReadOnlyList<SocialDirectoryAccountResponse> Accounts);

public sealed record CreatePostRequest(string? Content, string? Visibility, IReadOnlyList<string>? Topics);

public sealed record AddCommentRequest(string? Content, Guid? ParentCommentId);

public sealed record ReactionRequest(string? Type);

public sealed record FeedbackRequest(string? Signal);

public sealed record FollowRequest(string? TargetType, Guid? TargetId);

public sealed record AnswerRequest(string? Content);

public sealed record SocialAnswerResultResponse(
    Guid PostId,
    int Score,
    int BestScore,
    int Attempts,
    string Feedback,
    Guid? LessonId,
    int LessonScore,
    bool LessonCompleted,
    int? NextLessonNumber,
    string? NextLessonTitle);
