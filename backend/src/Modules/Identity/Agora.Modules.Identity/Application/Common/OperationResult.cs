namespace Agora.Modules.Identity.Application.Common;

public enum OperationStatus
{
    Ok = 0,
    Invalid = 1,
    Conflict = 2,
    Unauthorized = 3,
}

public sealed record OperationResult<T>(
    OperationStatus Status,
    T? Value,
    IReadOnlyDictionary<string, string[]> Errors,
    string? Message)
{
    public bool Succeeded => Status == OperationStatus.Ok;

    public static OperationResult<T> Ok(T value) =>
        new(OperationStatus.Ok, value, new Dictionary<string, string[]>(), null);

    public static OperationResult<T> Invalid(IReadOnlyDictionary<string, string[]> errors, string? message = null) =>
        new(OperationStatus.Invalid, default, errors, message);

    public static OperationResult<T> Conflict(string field, string message) =>
        new(
            OperationStatus.Conflict,
            default,
            new Dictionary<string, string[]> { [field] = [message] },
            message);

    public static OperationResult<T> Unauthorized(string message) =>
        new(OperationStatus.Unauthorized, default, new Dictionary<string, string[]>(), message);
}
