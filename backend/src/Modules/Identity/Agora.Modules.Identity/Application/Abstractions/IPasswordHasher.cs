using Agora.Modules.Identity.Domain;

namespace Agora.Modules.Identity.Application.Abstractions;

public enum PasswordVerificationOutcome
{
    Failed = 0,
    Success = 1,
    SuccessRehashNeeded = 2,
}

public interface IPasswordHasher
{
    string Hash(User user, string password);

    PasswordVerificationOutcome VerifyHashedPassword(User user, string passwordHash, string password);
}
