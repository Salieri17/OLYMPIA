namespace Agora.Modules.Knowledge.Application;

public sealed class KnowledgeOptions
{
    public long MaxFileSizeBytes { get; set; } = KnowledgeLimits.DefaultMaxFileSizeBytes;
}

public static class KnowledgeLimits
{
    public const long DefaultMaxFileSizeBytes = 100 * 1024 * 1024;
    public const int MaxTitleLength = 160;
    public const int MaxLicenseLength = 100;
    public const int MaxQueryLength = 500;
    public const int DefaultSearchLimit = 5;
    public const int MaxSearchLimit = 20;

    public static readonly IReadOnlyDictionary<string, string> AllowedExtensions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".txt"] = "text/plain",
            [".md"] = "text/markdown",
            [".markdown"] = "text/markdown",
            [".pdf"] = "application/pdf",
        };
}
