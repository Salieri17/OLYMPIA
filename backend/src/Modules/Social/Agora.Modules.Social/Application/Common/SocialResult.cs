namespace Agora.Modules.Social.Application.Common;

public enum SocialResultStatus
{
    Ok = 0,
    Invalid = 1,
    NotFound = 2,
    Forbidden = 3,
}

public sealed record SocialResult<T>(
    SocialResultStatus Status,
    T? Value,
    IReadOnlyDictionary<string, string[]> Errors,
    string? Message)
{
    public bool Succeeded => Status == SocialResultStatus.Ok;

    public static SocialResult<T> Ok(T value) =>
        new(SocialResultStatus.Ok, value, new Dictionary<string, string[]>(), null);

    public static SocialResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(SocialResultStatus.Invalid, default, errors, null);

    public static SocialResult<T> NotFound(string message) =>
        new(SocialResultStatus.NotFound, default, new Dictionary<string, string[]>(), message);

    public static SocialResult<T> Forbidden(string message) =>
        new(SocialResultStatus.Forbidden, default, new Dictionary<string, string[]>(), message);
}
