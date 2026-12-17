namespace Agora.Modules.Avatar.Domain;

public sealed class AvatarItem
{
    public Guid Id { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public AvatarSlot Slot { get; private set; }

    public bool IsStarter { get; private set; }

    private AvatarItem()
    {
    }

    public AvatarItem(
        Guid id,
        string code,
        string name,
        string description,
        AvatarSlot slot,
        bool isStarter)
    {
        Id = id;
        Code = code;
        Name = name;
        Description = description;
        Slot = slot;
        IsStarter = isStarter;
    }
}
