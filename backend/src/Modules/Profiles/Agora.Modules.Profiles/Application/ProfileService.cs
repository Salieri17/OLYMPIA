using Agora.Modules.Profiles.Application.Abstractions;
using Agora.Modules.Profiles.Application.Contracts;
using Agora.Modules.Profiles.Domain;

namespace Agora.Modules.Profiles.Application;

public sealed record ProfileUpdateResult(
    ProfileResponse? Profile,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => Profile is not null;

    public static ProfileUpdateResult Success(ProfileResponse profile) =>
        new(profile, new Dictionary<string, string[]>());

    public static ProfileUpdateResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(null, errors);

    public static ProfileUpdateResult NotFound() =>
        new(null, new Dictionary<string, string[]>());
}

public sealed class ProfileService(IProfileRepository profiles, TimeProvider timeProvider)
{
    private const int MinDisplayNameLength = 2;
    private const int MaxDisplayNameLength = 60;
    private const int MaxBioLength = 280;

    public async Task<ProfileResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        return profile is null ? null : Map(profile);
    }

    public async Task<ProfileUpdateResult> UpdateAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return ProfileUpdateResult.Invalid(errors);
        }

        var profile = await profiles.GetByUserIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            return ProfileUpdateResult.NotFound();
        }

        var displayName = request.DisplayName!.Trim();
        var bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();
        profile.Update(displayName, bio, timeProvider.GetUtcNow());
        await profiles.SaveChangesAsync(cancellationToken);

        return ProfileUpdateResult.Success(Map(profile));
    }

    private static ProfileResponse Map(Profile profile) =>
        new(
            profile.UserId,
            profile.DisplayName,
            profile.Bio,
            profile.CreatedAt,
            profile.UpdatedAt);

    private static Dictionary<string, string[]> Validate(UpdateProfileRequest request)
    {
        var errors = new Dictionary<string, string[]>();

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

        var bio = request.Bio?.Trim();
        if (bio is { Length: > MaxBioLength })
        {
            errors["bio"] = [$"La biografía no puede superar los {MaxBioLength} caracteres."];
        }

        return errors;
    }
}
