namespace Agora.Modules.Profiles.Domain;

public sealed class Profile
{
    public Guid UserId { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public string? Bio { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    private Profile()
    {
    }

    public Profile(Guid userId, string displayName, string? bio, DateTimeOffset createdAt)
    {
        UserId = userId;
        DisplayName = displayName;
        Bio = bio;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public void Update(string displayName, string? bio, DateTimeOffset updatedAt)
    {
        DisplayName = displayName;
        Bio = bio;
        UpdatedAt = updatedAt;
    }
}
