using Microsoft.EntityFrameworkCore;
using Synora.Application.Interfaces;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Authentication;

/// <summary>
/// Development-only helper to replace placeholder password hashes with real PBKDF2 hashes.
/// </summary>
public sealed class DevPasswordSeeder(
    AppDbContext dbContext,
    IPasswordHasherService passwordHasher,
    IDateTimeProvider dateTimeProvider)
{
    public async Task<int> ReplacePlaceholderHashesAsync(string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new ArgumentException("Password must be at least 8 characters long.", nameof(password));
        }

        var users = await dbContext.Users
            .Where(u => u.PasswordHash == PasswordHasherService.PlaceholderHash)
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
        {
            return 0;
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        foreach (var user in users)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            user.UpdatedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return users.Count;
    }
}
