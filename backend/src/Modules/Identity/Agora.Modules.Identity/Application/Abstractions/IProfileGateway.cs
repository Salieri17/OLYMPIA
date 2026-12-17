namespace Agora.Modules.Identity.Application.Abstractions;

/// <summary>
/// Contrato de aplicación que Identity usa para aprovisionar y consultar
/// el perfil sin acceder directamente a las tablas del módulo Profiles.
/// </summary>
public interface IProfileGateway
{
    Task EnsureProfileAsync(Guid userId, string displayName, CancellationToken cancellationToken);

    Task<string?> GetDisplayNameAsync(Guid userId, CancellationToken cancellationToken);
}
