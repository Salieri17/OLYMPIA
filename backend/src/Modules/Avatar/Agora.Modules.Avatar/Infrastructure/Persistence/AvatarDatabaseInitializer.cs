using Agora.Modules.Avatar.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Agora.Modules.Avatar.Infrastructure.Persistence;

public static class AvatarDatabaseInitializer
{
    private static readonly AvatarItem[] StarterCatalog =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111101"), "body-round", "Redondo", "Silueta suave y amigable.", AvatarSlot.Body, true),
        new(Guid.Parse("11111111-1111-1111-1111-111111111102"), "body-tall", "Estilizado", "Silueta alta y expresiva.", AvatarSlot.Body, true),
        new(Guid.Parse("11111111-1111-1111-1111-111111111103"), "body-compact", "Compacto", "Silueta compacta y versátil.", AvatarSlot.Body, true),
        new(Guid.Parse("22222222-2222-2222-2222-222222222201"), "face-smile", "Sonrisa", "Expresión abierta y cercana.", AvatarSlot.Face, true),
        new(Guid.Parse("22222222-2222-2222-2222-222222222202"), "face-wink", "Guiño", "Un toque divertido y cómplice.", AvatarSlot.Face, true),
        new(Guid.Parse("22222222-2222-2222-2222-222222222203"), "face-calm", "Sereno", "Expresión tranquila y atenta.", AvatarSlot.Face, true),
        new(Guid.Parse("33333333-3333-3333-3333-333333333301"), "outfit-explorer", "Explorador", "Chaqueta ligera para descubrir ideas.", AvatarSlot.Outfit, true),
        new(Guid.Parse("33333333-3333-3333-3333-333333333302"), "outfit-student", "Estudiante", "Conjunto cómodo para aprender.", AvatarSlot.Outfit, true),
        new(Guid.Parse("33333333-3333-3333-3333-333333333303"), "outfit-creator", "Creador", "Delantal creativo para compartir.", AvatarSlot.Outfit, true),
        new(Guid.Parse("44444444-4444-4444-4444-444444444401"), "hat-cap", "Gorra", "Gorra casual con visera.", AvatarSlot.Hat, true),
        new(Guid.Parse("44444444-4444-4444-4444-444444444402"), "hat-beret", "Boina", "Boina suave de aire artístico.", AvatarSlot.Hat, true),
        new(Guid.Parse("44444444-4444-4444-4444-444444444403"), "hat-crown", "Corona de ideas", "Objeto desbloqueable reservado para fases futuras.", AvatarSlot.Hat, false),
        new(Guid.Parse("55555555-5555-5555-5555-555555555501"), "accessory-glasses", "Gafas redondas", "Gafas de montura fina.", AvatarSlot.Accessory, true),
        new(Guid.Parse("55555555-5555-5555-5555-555555555502"), "accessory-scarf", "Pañuelo", "Pañuelo ligero al cuello.", AvatarSlot.Accessory, true),
        new(Guid.Parse("66666666-6666-6666-6666-666666666601"), "backpack-satchel", "Mochila urbana", "Mochila compacta para el día a día.", AvatarSlot.Backpack, true),
        new(Guid.Parse("66666666-6666-6666-6666-666666666602"), "backpack-trail", "Mochila de ruta", "Mochila amplia para explorar.", AvatarSlot.Backpack, true),
        new(Guid.Parse("77777777-7777-7777-7777-777777777701"), "effect-sparkles", "Destellos", "Pequeñas chispas alrededor del personaje.", AvatarSlot.Effect, true),
        new(Guid.Parse("77777777-7777-7777-7777-777777777702"), "effect-orbit", "Órbita", "Aro luminoso que acompaña al personaje.", AvatarSlot.Effect, true),
    ];

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AvatarDbContext>();

        if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        var existingCodes = await dbContext.AvatarItems
            .Select(item => item.Code)
            .ToListAsync(cancellationToken);
        var existingSet = existingCodes.ToHashSet(StringComparer.Ordinal);
        var missing = StarterCatalog.Where(item => !existingSet.Contains(item.Code)).ToArray();
        if (missing.Length > 0)
        {
            await dbContext.AvatarItems.AddRangeAsync(missing, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
