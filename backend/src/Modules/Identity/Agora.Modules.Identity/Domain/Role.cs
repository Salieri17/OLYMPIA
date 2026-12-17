namespace Agora.Modules.Identity.Domain;

public sealed class Role
{
    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public List<RolePermission> RolePermissions { get; private set; } = [];

    private Role()
    {
    }

    public Role(Guid id, string name, string description)
    {
        Id = id;
        Name = name;
        Description = description;
    }

    public void Grant(string permission)
    {
        if (RolePermissions.All(rolePermission => rolePermission.Permission != permission))
        {
            RolePermissions.Add(new RolePermission(Id, permission));
        }
    }

    public void Revoke(string permission)
    {
        RolePermissions.RemoveAll(rolePermission => rolePermission.Permission == permission);
    }
}
