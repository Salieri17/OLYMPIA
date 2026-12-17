using Agora.Modules.Avatar.Domain;

namespace Agora.Modules.Avatar.Application.Abstractions;

public interface IAvatarRepository
{
    Task<IReadOnlyList<AvatarItem>> GetCatalogAsync(CancellationToken cancellationToken);

    Task<UserAvatar?> GetAvatarAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<InventoryItem>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken);

    Task AddAvatarAsync(UserAvatar avatar, CancellationToken cancellationToken);

    Task AddInventoryItemsAsync(IEnumerable<InventoryItem> items, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
