namespace Agora.Modules.Social.Application.World;

public sealed class SocialWorldFeedOptions
{
    public bool Enabled { get; set; }

    public int InitialDelaySeconds { get; set; } = 20;

    public int IntervalMinutes { get; set; } = 180;

    public int CheckIntervalMinutes { get; set; } = 5;

    public int MaxPostsPerDay { get; set; } = 4;

    public int RecentWindow { get; set; } = 40;
}
