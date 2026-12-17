using System.Collections.Concurrent;
using Agora.Modules.Ai.Application.Abstractions;

namespace Agora.Modules.Ai.Infrastructure.Providers;

/// <summary>
/// Carga las reglas de comportamiento en Markdown desde el backend: una carpeta
/// Shared con reglas comunes y una carpeta Characters con un archivo por personaje.
/// Los archivos se copian al directorio de salida del proyecto Ai.
/// </summary>
public sealed class FileCharacterPromptCatalog : ICharacterPromptCatalog
{
    private readonly string _rootPath;
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.OrdinalIgnoreCase);

    public FileCharacterPromptCatalog(string rootPath)
    {
        _rootPath = Directory.Exists(rootPath)
            ? rootPath
            : Path.Combine(AppContext.BaseDirectory, "Prompts");
    }

    public string GetBehaviorPrompt(string characterCode) =>
        _cache.GetOrAdd(characterCode, LoadPrompt);

    private string LoadPrompt(string characterCode)
    {
        var safeCode = new string(characterCode
            .Where(character => char.IsLetterOrDigit(character) || character is '-' or '_')
            .ToArray());
        var shared = ReadFile("Shared", "rules.md");
        var character = ReadFile("Characters", $"{safeCode}.md");
        var parts = new[] { shared, character }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .ToArray();
        return string.Join("\n\n", parts);
    }

    private string ReadFile(string folder, string fileName)
    {
        var path = Path.Combine(_rootPath, folder, fileName);
        return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
    }
}
