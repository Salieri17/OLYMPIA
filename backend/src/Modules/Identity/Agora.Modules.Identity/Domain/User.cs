namespace Agora.Modules.Identity.Domain;

public sealed class User
{
    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string NormalizedEmail { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? LastLoginAt { get; private set; }

    public List<UserRole> UserRoles { get; private set; } = [];

    private User()
    {
    }

    public User(Guid id, string email, string normalizedEmail, DateTimeOffset createdAt)
    {
        Id = id;
        Email = email;
        NormalizedEmail = normalizedEmail;
        Status = UserStatus.Active;
        CreatedAt = createdAt;
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
    }

    public void RecordLogin(DateTimeOffset timestamp)
    {
        LastLoginAt = timestamp;
    }

    public void AssignRole(Guid roleId)
    {
        if (UserRoles.All(userRole => userRole.RoleId != roleId))
        {
            UserRoles.Add(new UserRole(Id, roleId));
        }
    }

    public void Disable()
    {
        Status = UserStatus.Disabled;
    }

    public void Enable()
    {
        Status = UserStatus.Active;
    }
}
