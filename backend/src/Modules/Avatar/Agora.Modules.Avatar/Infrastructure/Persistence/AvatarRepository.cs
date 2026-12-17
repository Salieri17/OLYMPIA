using Agora.Modules.Avatar.Application.Abstractions;
using Agora.Modules.Avatar.Domain;
using Microsoft.EntityFrameworkCore;

namespace Agora.Modules.Avatar.Infrastructure.Persistence;

internal sealed class AvatarRepository(AvatarDbContext dbContext) : IAvatarRepository
{
    public async Task<IReadOnlyList<AvatarItem>> GetCatalogAsync(CancellationToken cancellationToken) =>
        await dbContext.AvatarItems.AsNoTracking().ToListAsync(cancellationToken);

    public Task<UserAvatar?> GetAvatarAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Avatars.SingleOrDefaultAsync(avatar => avatar.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await dbContext.InventoryItems
            .AsNoTracking()
            .Where(item => item.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddAvatarAsync(UserAvatar avatar, CancellationToken cancellationToken) =>
        await dbContext.Avatars.AddAsync(avatar, cancellationToken);

    public async Task AddInventoryItemsAsync(
        IEnumerable<InventoryItem> items,
        CancellationToken cancellationToken) =>
        await dbContext.InventoryItems.AddRangeAsync(items, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
