namespace Agora.Modules.Profiles.Application.Contracts;

public sealed record ProfileResponse(
    Guid UserId,
    string DisplayName,
    string? Bio,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateProfileRequest(string? DisplayName, string? Bio);
