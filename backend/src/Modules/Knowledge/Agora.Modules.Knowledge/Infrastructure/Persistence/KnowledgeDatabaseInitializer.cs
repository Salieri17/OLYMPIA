using Agora.Modules.Knowledge.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Knowledge.Infrastructure.Persistence;

public static class KnowledgeDatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<KnowledgeDbContext>();

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS vector;", cancellationToken);
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        var staleCutoff = DateTimeOffset.UtcNow.AddMinutes(-5);
        var staleDocuments = await dbContext.Documents
            .Where(document =>
                document.Status == KnowledgeDocumentStatus.Processing &&
                document.UpdatedAt < staleCutoff)
            .ToListAsync(cancellationToken);
        if (staleDocuments.Count > 0)
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var document in staleDocuments)
            {
                document.MarkFailed(
                    "El procesamiento se interrumpió o superó el tiempo máximo. Puedes reintentarlo o dividir el documento en archivos más ligeros.",
                    now);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
