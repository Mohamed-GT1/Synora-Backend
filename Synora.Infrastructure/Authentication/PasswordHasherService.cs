using Microsoft.AspNetCore.Identity;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Authentication;

public sealed class PasswordHasherService : IPasswordHasherService
{
    public const string PlaceholderHash = "TEMP_HASH_REPLACE_BEFORE_LOGIN";

    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string password)
    {
        return _hasher.HashPassword(user, password);
    }

    public bool VerifyPassword(User user, string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(hashedPassword) || hashedPassword == PlaceholderHash)
        {
            return false;
        }

        try
        {
            var result = _hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
            return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
