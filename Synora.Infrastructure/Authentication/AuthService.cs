using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Auth;
using Synora.Application.DTOs.Users;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Authentication;

public sealed class AuthService(
    AppDbContext dbContext,
    IPasswordHasherService passwordHasher,
    ITokenService tokenService,
    IDateTimeProvider dateTimeProvider) : IAuthService
{
    public async Task<UserDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.Role is not (UserRole.Student or UserRole.Professor))
        {
            throw new BadRequestException("Self-registration is allowed only for Student or Professor accounts.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUniversityId = request.UniversityId.Trim();

        var emailExists = await dbContext.Users
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);
        if (emailExists)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var universityIdExists = await dbContext.Users
            .AnyAsync(u => u.UniversityId == normalizedUniversityId, cancellationToken);
        if (universityIdExists)
        {
            throw new ConflictException("An account with this university ID already exists.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            UniversityId = normalizedUniversityId,
            Email = normalizedEmail,
            Role = request.Role,
            AccountStatus = AccountStatus.PendingApproval,
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return UserMapper.ToDto(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        if (user.PasswordHash == PasswordHasherService.PlaceholderHash)
        {
            throw new UnauthorizedAppException(
                "This account password has not been initialized yet. Replace the placeholder password hash before logging in.");
        }

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        EnsureAccountIsActive(user.AccountStatus);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new UnauthorizedAppException("Refresh token is required.");
        }

        var incomingHash = tokenService.HashRefreshToken(request.RefreshToken);
        var now = dateTimeProvider.UnspecifiedUtcNow;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existingToken = await dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == incomingHash, cancellationToken);

        if (existingToken is null)
        {
            throw new UnauthorizedAppException("Invalid refresh token.");
        }

        // Reuse detection: revoked token presented again -> revoke all active tokens for this user.
        if (existingToken.RevokedAt is not null)
        {
            var activeTokens = await dbContext.RefreshTokens
                .Where(rt => rt.UserId == existingToken.UserId && rt.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            throw new UnauthorizedAppException("Refresh token has been revoked. Please log in again.");
        }

        if (existingToken.ExpiresAt <= now)
        {
            existingToken.RevokedAt = now;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            throw new UnauthorizedAppException("Refresh token has expired. Please log in again.");
        }

        EnsureAccountIsActive(existingToken.User.AccountStatus);

        var rawNewRefreshToken = tokenService.GenerateRefreshToken();
        var newRefreshHash = tokenService.HashRefreshToken(rawNewRefreshToken);
        var newRefreshExpires = now.AddDays(tokenService.RefreshTokenExpirationDays);

        existingToken.RevokedAt = now;
        existingToken.ReplacedByTokenHash = newRefreshHash;

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = existingToken.UserId,
            TokenHash = newRefreshHash,
            CreatedAt = now,
            ExpiresAt = newRefreshExpires
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var (accessToken, accessExpiresUtc) = tokenService.CreateAccessToken(existingToken.User);

        return new AuthResponseDto(
            accessToken,
            accessExpiresUtc,
            rawNewRefreshToken,
            DateTime.SpecifyKind(newRefreshExpires, DateTimeKind.Utc),
            UserMapper.ToDto(existingToken.User));
    }

    public async Task LogoutAsync(LogoutRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return;
        }

        var hash = tokenService.HashRefreshToken(request.RefreshToken);
        var token = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == hash, cancellationToken);

        if (token is not null && token.RevokedAt is null)
        {
            token.RevokedAt = dateTimeProvider.UnspecifiedUtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task LogoutAllAsync(long userId, CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UnspecifiedUtcNow;
        var activeTokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (activeTokens.Count == 0)
        {
            return;
        }

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<AuthResponseDto> IssueTokensAsync(User user, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UnspecifiedUtcNow;
        var (accessToken, accessExpiresUtc) = tokenService.CreateAccessToken(user);

        var rawRefreshToken = tokenService.GenerateRefreshToken();
        var refreshHash = tokenService.HashRefreshToken(rawRefreshToken);
        var refreshExpires = now.AddDays(tokenService.RefreshTokenExpirationDays);

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.UserId,
            TokenHash = refreshHash,
            CreatedAt = now,
            ExpiresAt = refreshExpires
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponseDto(
            accessToken,
            accessExpiresUtc,
            rawRefreshToken,
            DateTime.SpecifyKind(refreshExpires, DateTimeKind.Utc),
            UserMapper.ToDto(user));
    }

    private static void EnsureAccountIsActive(AccountStatus status)
    {
        switch (status)
        {
            case AccountStatus.Active:
                return;
            case AccountStatus.PendingApproval:
                throw new ForbiddenException("Your account is pending administrator approval.");
            case AccountStatus.Rejected:
                throw new ForbiddenException("Your registration request was rejected.");
            case AccountStatus.Suspended:
                throw new ForbiddenException("Your account has been suspended.");
            case AccountStatus.Deactivated:
                throw new ForbiddenException("Your account has been deactivated.");
            default:
                throw new ForbiddenException("Your account is not permitted to sign in.");
        }
    }
}
