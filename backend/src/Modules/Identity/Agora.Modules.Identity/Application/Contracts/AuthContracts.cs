namespace Agora.Modules.Identity.Application.Contracts;

public sealed record RegisterRequest(string? Email, string? Password, string? DisplayName);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record AuthUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record AdminUserResponse(
    Guid Id,
    string Email,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyList<string> Roles);
