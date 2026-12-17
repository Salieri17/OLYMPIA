namespace Agora.Modules.Ai.Domain;

public sealed class AiUsageLog
{
    public Guid Id { get; private set; }

    public Guid? UserId { get; private set; }

    public AiCapability Capability { get; private set; }

    public string Provider { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public bool Success { get; private set; }

    public int LatencyMs { get; private set; }

    public long InputUnits { get; private set; }

    public long OutputUnits { get; private set; }

    public decimal CostEstimateUsd { get; private set; }

    public string? Error { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    private AiUsageLog()
    {
    }

    public AiUsageLog(
        Guid id,
        Guid? userId,
        AiCapability capability,
        string provider,
        string model,
        bool success,
        int latencyMs,
        long inputUnits,
        long outputUnits,
        decimal costEstimateUsd,
        string? error,
        DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Capability = capability;
        Provider = provider;
        Model = model;
        Success = success;
        LatencyMs = latencyMs;
        InputUnits = inputUnits;
        OutputUnits = outputUnits;
        CostEstimateUsd = costEstimateUsd;
        Error = error is { Length: > 500 } ? error[..500] : error;
        CreatedAt = createdAt;
    }
}
