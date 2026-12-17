namespace Agora.Modules.Avatar.Domain;

public sealed class InventoryItem
{
    public Guid UserId { get; private set; }

    public Guid ItemId { get; private set; }

    public DateTimeOffset AcquiredAt { get; private set; }

    public string Source { get; private set; } = "starter";

    private InventoryItem()
    {
    }

    public InventoryItem(Guid userId, Guid itemId, DateTimeOffset acquiredAt, string source = "starter")
    {
        UserId = userId;
        ItemId = itemId;
        AcquiredAt = acquiredAt;
        Source = source;
    }
}
