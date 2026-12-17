namespace Agora.Modules.Ai.Application.Common;

public enum AiResultStatus
{
    Ok = 0,
    Invalid = 1,
    NotFound = 2,
    BadGateway = 3,
}

public sealed record AiResult<T>(
    AiResultStatus Status,
    T? Value,
    IReadOnlyDictionary<string, string[]> Errors,
    string? Message)
{
    public bool Succeeded => Status == AiResultStatus.Ok;

    public static AiResult<T> Ok(T value) =>
        new(AiResultStatus.Ok, value, new Dictionary<string, string[]>(), null);

    public static AiResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(AiResultStatus.Invalid, default, errors, null);

    public static AiResult<T> NotFound(string message) =>
        new(AiResultStatus.NotFound, default, new Dictionary<string, string[]>(), message);

    public static AiResult<T> BadGateway(string message) =>
        new(AiResultStatus.BadGateway, default, new Dictionary<string, string[]>(), message);
}
