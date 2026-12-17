using Agora.Modules.Knowledge.Application.Abstractions;

namespace Agora.Modules.Knowledge.Infrastructure.Storage;

public sealed class LocalDocumentStorage : IDocumentStorage
{
    private readonly string _rootPath;

    public LocalDocumentStorage(string rootPath)
    {
        _rootPath = Path.GetFullPath(rootPath);
        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(
        Guid ownerId,
        Guid documentId,
        Stream content,
        CancellationToken cancellationToken)
    {
        var ownerFolder = ownerId.ToString("N");
        var storageKey = $"{ownerFolder}/{documentId:N}.bin";
        var fullPath = ResolvePath(ownerId, storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var destination = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await content.CopyToAsync(destination, cancellationToken);
        return storageKey;
    }

    public Task<Stream> OpenReadAsync(Guid ownerId, string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(ownerId, storageKey);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("No se encontró el archivo almacenado del documento.", fullPath);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(Guid ownerId, string storageKey, CancellationToken cancellationToken)
    {
        var fullPath = ResolvePath(ownerId, storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory) &&
            !Directory.EnumerateFileSystemEntries(directory).Any())
        {
            Directory.Delete(directory);
        }

        return Task.CompletedTask;
    }

    private string ResolvePath(Guid ownerId, string storageKey)
    {
        var normalizedKey = storageKey.Replace('\\', '/');
        var ownerSegment = ownerId.ToString("N");
        if (normalizedKey.Contains("..", StringComparison.Ordinal) ||
            !normalizedKey.StartsWith(ownerSegment + "/", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("La clave de almacenamiento no pertenece al propietario.");
        }

        var fullPath = Path.GetFullPath(
            Path.Combine(_rootPath, normalizedKey.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Ruta de almacenamiento no permitida.");
        }

        return fullPath;
    }
}
