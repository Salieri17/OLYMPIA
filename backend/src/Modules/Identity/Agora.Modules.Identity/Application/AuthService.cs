using System.Net.Mail;
using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Identity.Application.Common;
using Agora.Modules.Identity.Application.Contracts;
using Agora.Modules.Identity.Domain;

namespace Agora.Modules.Identity.Application;

public sealed class AuthService(
    IUserRepository users,
    IRoleRepository roles,
    IPasswordHasher passwordHasher,
    IProfileGateway profiles,
    TimeProvider timeProvider)
{
    private const int MinPasswordLength = 8;
    private const int MaxPasswordLength = 128;
    private const int MinDisplayNameLength = 2;
    private const int MaxDisplayNameLength = 60;
    private const int MaxEmailLength = 254;

    public async Task<OperationResult<AuthUserResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var errors = ValidateRegistration(request);
        if (errors.Count > 0)
        {
            return OperationResult<AuthUserResponse>.Invalid(errors);
        }

        var email = request.Email!.Trim().ToLowerInvariant();
        var displayName = request.DisplayName!.Trim();
        var normalizedEmail = NormalizeEmail(email);

        if (await users.ExistsByNormalizedEmailAsync(normalizedEmail, cancellationToken))
        {
            return OperationResult<AuthUserResponse>.Conflict(
                "email",
                "Ya existe una cuenta con ese correo electrónico.");
        }

        var memberRole = await roles.GetByNameAsync(Roles.Member, cancellationToken)
            ?? throw new InvalidOperationException("El rol Member no está inicializado.");

        var user = new User(Guid.NewGuid(), email, normalizedEmail, timeProvider.GetUtcNow());
        user.SetPasswordHash(passwordHasher.Hash(user, request.Password!));
        user.AssignRole(memberRole.Id);

        await users.AddAsync(user, cancellationToken);
        await users.SaveChangesAsync(cancellationToken);
        await profiles.EnsureProfileAsync(user.Id, displayName, cancellationToken);

        return OperationResult<AuthUserResponse>.Ok(await BuildAuthUserAsync(user, cancellationToken));
    }

    public async Task<OperationResult<AuthUserResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var errors = ValidateLogin(request);
        if (errors.Count > 0)
        {
            return OperationResult<AuthUserResponse>.Invalid(errors);
        }

        var normalizedEmail = NormalizeEmail(request.Email!);
        var user = await users.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return OperationResult<AuthUserResponse>.Unauthorized("Correo o contraseña incorrectos.");
        }

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password!);
        if (verification == PasswordVerificationOutcome.Failed)
        {
            return OperationResult<AuthUserResponse>.Unauthorized("Correo o contraseña incorrectos.");
        }

        if (verification == PasswordVerificationOutcome.SuccessRehashNeeded)
        {
            user.SetPasswordHash(passwordHasher.Hash(user, request.Password!));
        }

        user.RecordLogin(timeProvider.GetUtcNow());
        await users.SaveChangesAsync(cancellationToken);

        return OperationResult<AuthUserResponse>.Ok(await BuildAuthUserAsync(user, cancellationToken));
    }

    public async Task<AuthUserResponse?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null || user.Status != UserStatus.Active)
        {
            return null;
        }

        return await BuildAuthUserAsync(user, cancellationToken);
    }

    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var allUsers = await users.GetAllAsync(cancellationToken);
        var allRoles = await roles.GetAllAsync(cancellationToken);
        var roleNames = allRoles.ToDictionary(role => role.Id, role => role.Name);

        return allUsers
            .OrderBy(user => user.CreatedAt)
            .Select(user => new AdminUserResponse(
                user.Id,
                user.Email,
                user.Status.ToString().ToLowerInvariant(),
                user.CreatedAt,
                user.UserRoles
                    .Select(userRole => roleNames.GetValueOrDefault(userRole.RoleId))
                    .Where(name => name is not null)
                    .Cast<string>()
                    .Order(StringComparer.Ordinal)
                    .ToArray()))
            .ToArray();
    }

    private async Task<AuthUserResponse> BuildAuthUserAsync(User user, CancellationToken cancellationToken)
    {
        var roleIds = user.UserRoles.Select(userRole => userRole.RoleId).ToArray();
        var userRoles = await roles.GetByIdsAsync(roleIds, cancellationToken);
        var permissions = userRoles
            .SelectMany(role => role.RolePermissions)
            .Select(rolePermission => rolePermission.Permission)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var displayName = await profiles.GetDisplayNameAsync(user.Id, cancellationToken) ?? user.Email;

        return new AuthUserResponse(
            user.Id,
            user.Email,
            displayName,
            userRoles.Select(role => role.Name).Order(StringComparer.Ordinal).ToArray(),
            permissions);
    }

    private static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    private static Dictionary<string, string[]> ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        var email = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            errors["email"] = ["El correo electrónico es obligatorio."];
        }
        else if (email.Length > MaxEmailLength || !MailAddress.TryCreate(email, out var parsed) ||
                 !string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase))
        {
            errors["email"] = ["Introduce un correo electrónico válido."];
        }

        var password = request.Password;
        if (string.IsNullOrEmpty(password))
        {
            errors["password"] = ["La contraseña es obligatoria."];
        }
        else if (password.Length is < MinPasswordLength or > MaxPasswordLength)
        {
            errors["password"] =
                [$"La contraseña debe tener entre {MinPasswordLength} y {MaxPasswordLength} caracteres."];
        }
        else if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            errors["password"] = ["La contraseña debe incluir al menos una letra y un número."];
        }

        var displayName = request.DisplayName?.Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            errors["displayName"] = ["El nombre visible es obligatorio."];
        }
        else if (displayName.Length is < MinDisplayNameLength or > MaxDisplayNameLength)
        {
            errors["displayName"] =
                [$"El nombre visible debe tener entre {MinDisplayNameLength} y {MaxDisplayNameLength} caracteres."];
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateLogin(LoginRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            errors["email"] = ["El correo electrónico es obligatorio."];
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            errors["password"] = ["La contraseña es obligatoria."];
        }

        return errors;
    }
}
