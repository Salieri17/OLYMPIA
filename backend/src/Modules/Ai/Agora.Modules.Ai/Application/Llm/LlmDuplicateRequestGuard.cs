using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Agora.Modules.Ai.Application.Abstractions;

namespace Agora.Modules.Ai.Application.Llm;

/// <summary>
/// Coalesce solicitudes idénticas concurrentes para evitar llamadas duplicadas al
/// proveedor. No cachea respuestas entre llamadas secuenciales: la misma entrada
/// solo comparte la petición mientras está en curso.
/// </summary>
public sealed class LlmDuplicateRequestGuard
{
    private readonly ConcurrentDictionary<string, Lazy<Task<LlmResponse>>> _inFlight = new(StringComparer.Ordinal);

    public Task<LlmResponse> CoalesceAsync(
        string key,
        Func<CancellationToken, Task<LlmResponse>> operation,
        CancellationToken cancellationToken)
    {
        var lazy = _inFlight.GetOrAdd(
            key,
            _ => new Lazy<Task<LlmResponse>>(
                () => ExecuteAndRemoveAsync(key, operation, cancellationToken),
                LazyThreadSafetyMode.ExecutionAndPublication));
        return lazy.Value.WaitAsync(cancellationToken);
    }

    public static string BuildKey(string providerId, LlmRequest request)
    {
        var builder = new StringBuilder();
        builder.Append(providerId).Append('|')
            .Append(request.Task).Append('|')
            .Append(request.ResponseFormat).Append('|')
            .Append(request.JsonSchema ?? string.Empty).Append('|')
            .Append(request.Temperature?.ToString("R", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty).Append('|')
            .Append(request.MaxOutputTokens?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
        foreach (var message in request.Messages)
        {
            builder.Append('|').Append(message.Role).Append(':').Append(message.Content);
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(hash);
    }

    private async Task<LlmResponse> ExecuteAndRemoveAsync(
        string key,
        Func<CancellationToken, Task<LlmResponse>> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            return await operation(cancellationToken);
        }
        finally
        {
            _inFlight.TryRemove(key, out _);
        }
    }
}
