namespace Agora.Modules.Identity.Domain;

public static class Roles
{
    public const string Member = "Member";
    public const string Admin = "Admin";
}

public static class Permissions
{
    public const string ClaimType = "permission";

    public const string ProfileRead = "profile:read";
    public const string ProfileUpdate = "profile:update";
    public const string AvatarRead = "avatar:read";
    public const string AvatarUpdate = "avatar:update";
    public const string KnowledgeRead = "knowledge:read";
    public const string KnowledgeUpdate = "knowledge:update";
    public const string AiRead = "ai:read";
    public const string AiUse = "ai:use";
    public const string SocialRead = "social:read";
    public const string SocialWrite = "social:write";
    public const string AdminUsersRead = "admin:users:read";

    public static readonly IReadOnlyList<string> Member =
    [
        ProfileRead, ProfileUpdate, AvatarRead, AvatarUpdate, KnowledgeRead, KnowledgeUpdate,
        AiRead, AiUse, SocialRead, SocialWrite,
    ];

    public static readonly IReadOnlyList<string> Admin =
    [
        ProfileRead, ProfileUpdate, AvatarRead, AvatarUpdate, KnowledgeRead, KnowledgeUpdate,
        AiRead, AiUse, SocialRead, SocialWrite, AdminUsersRead,
    ];
}
