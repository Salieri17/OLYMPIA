namespace Agora.Modules.Identity.Domain;

public sealed class RolePermission
{
    public Guid RoleId { get; private set; }

    public string Permission { get; private set; } = string.Empty;

    private RolePermission()
    {
    }

    public RolePermission(Guid roleId, string permission)
    {
        RoleId = roleId;
        Permission = permission;
    }
}
