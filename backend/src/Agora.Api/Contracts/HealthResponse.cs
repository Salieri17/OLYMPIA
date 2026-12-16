namespace Agora.Api.Contracts;

/// <summary>
/// Contrato público de los endpoints de salud. No expone detalles internos
/// ni mensajes de excepción.
/// </summary>
public sealed record HealthResponse(
    string Status,
    Dictionary<string, string> Checks,
    DateTimeOffset Timestamp);
