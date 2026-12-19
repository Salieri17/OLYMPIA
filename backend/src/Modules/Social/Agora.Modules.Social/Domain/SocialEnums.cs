namespace Agora.Modules.Social.Domain;

public enum SocialAuthorType
{
    User = 0,
    Character = 1,
}

public enum SocialPostVisibility
{
    Public = 0,
    Followers = 1,
    Private = 2,
}

public enum SocialReactionType
{
    Like = 0,
    Love = 1,
    Curious = 2,
}

public enum SocialFeedbackSignal
{
    NotInterested = 0,
    TooEasy = 1,
    TooHard = 2,
    LearnMore = 3,
}

public static class SocialPostKinds
{
    public const string Discussion = "discussion";
    public const string Concept = "concept";
    public const string Curiosity = "curiosity";
    public const string Question = "question";
    public const string Challenge = "challenge";

    public static readonly string[] LessonKinds = [Concept, Curiosity, Question, Challenge];
}
