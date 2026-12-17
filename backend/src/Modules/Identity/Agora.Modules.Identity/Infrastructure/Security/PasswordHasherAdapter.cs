using Agora.Modules.Identity.Application.Abstractions;
using Agora.Modules.Identity.Domain;
using Microsoft.AspNetCore.Identity;

namespace Agora.Modules.Identity.Infrastructure.Security;

internal sealed class PasswordHasherAdapter : IPasswordHasher
{
    private readonly PasswordHasher<User> _inner = new();

    public string Hash(User user, string password) => _inner.HashPassword(user, password);

    public PasswordVerificationOutcome VerifyHashedPassword(User user, string passwordHash, string password) =>
        _inner.VerifyHashedPassword(user, passwordHash, password) switch
        {
            PasswordVerificationResult.Success => PasswordVerificationOutcome.Success,
            PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationOutcome.SuccessRehashNeeded,
            _ => PasswordVerificationOutcome.Failed,
        };
}
