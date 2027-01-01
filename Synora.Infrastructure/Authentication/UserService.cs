using Microsoft.EntityFrameworkCore;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Users;
using Synora.Application.Interfaces;
using Synora.Domain.Entities;
using Synora.Domain.Enums;
using Synora.Domain.Exceptions;
using Synora.Infrastructure.Persistence;

namespace Synora.Infrastructure.Authentication;

public sealed class UserService(
    AppDbContext dbContext,
    IPasswordHasherService passwordHasher,
    IDateTimeProvider dateTimeProvider) : IUserService
{
    public async Task<UserDto> GetByIdAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        return UserMapper.ToDto(user);
    }

    public async Task<UserDto> UpdateOwnProfileAsync(
        long userId,
        UpdateOwnProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return UserMapper.ToDto(user);
    }

    public async Task ChangePasswordAsync(
        long userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        if (!passwordHasher.VerifyPassword(user, user.PasswordHash, request.CurrentPassword))
        {
            throw new BadRequestException("Current password is incorrect.");
        }

        var now = dateTimeProvider.UnspecifiedUtcNow;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = now;

        await RevokeAllActiveTokensAsync(userId, now, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<PagedResultDto<UserDto>> GetPagedAsync(
        UserQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var usersQuery = dbContext.Users.AsNoTracking().AsQueryable();

        if (query.Role.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.Role == query.Role.Value);
        }

        if (query.AccountStatus.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.AccountStatus == query.AccountStatus.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            usersQuery = usersQuery.Where(u =>
                u.FirstName.ToLower().Contains(term) ||
                u.LastName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                u.UniversityId.ToLower().Contains(term));
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);

        var items = await usersQuery
            .OrderBy(u => u.UserId)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserDto(
                u.UserId,
                u.FirstName,
                u.LastName,
                u.UniversityId,
                u.Email,
                u.Role,
                u.AccountStatus,
                u.CreatedAt,
                u.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResultDto<UserDto>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<PagedResultDto<UserDto>> GetPendingAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        return GetPagedAsync(new UserQueryParameters
        {
            Page = page,
            PageSize = pageSize,
            AccountStatus = AccountStatus.PendingApproval
        }, cancellationToken);
    }

    public async Task<UserDto> AdminCreateAsync(
        AdminCreateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Role))
        {
            throw new BadRequestException("Invalid user role.");
        }

        if (!Enum.IsDefined(request.AccountStatus))
        {
            throw new BadRequestException("Invalid account status.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUniversityId = request.UniversityId.Trim();

        if (await dbContext.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken))
        {
            throw new ConflictException("An account with this email already exists.");
        }

        if (await dbContext.Users.AnyAsync(u => u.UniversityId == normalizedUniversityId, cancellationToken))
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
            AccountStatus = request.AccountStatus,
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        return UserMapper.ToDto(user);
    }

    public async Task<UserDto> AdminUpdateAsync(
        long userId,
        AdminUpdateUserRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Role))
        {
            throw new BadRequestException("Invalid user role.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedUniversityId = request.UniversityId.Trim();

        if (await dbContext.Users.AnyAsync(u => u.UserId != userId && u.Email.ToLower() == normalizedEmail, cancellationToken))
        {
            throw new ConflictException("Another account with this email already exists.");
        }

        if (await dbContext.Users.AnyAsync(u => u.UserId != userId && u.UniversityId == normalizedUniversityId, cancellationToken))
        {
            throw new ConflictException("Another account with this university ID already exists.");
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.Email = normalizedEmail;
        user.UniversityId = normalizedUniversityId;
        user.Role = request.Role;
        user.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return UserMapper.ToDto(user);
    }

    public async Task<UserDto> UpdateStatusAsync(
        long userId,
        AccountStatus status,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            throw new BadRequestException("Invalid account status.");
        }

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        var now = dateTimeProvider.UnspecifiedUtcNow;
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        user.AccountStatus = status;
        user.UpdatedAt = now;

        if (status != AccountStatus.Active)
        {
            await RevokeAllActiveTokensAsync(userId, now, cancellationToken);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return UserMapper.ToDto(user);
    }

    public async Task<UserDto> ApproveAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        if (user.AccountStatus != AccountStatus.PendingApproval)
        {
            throw new ConflictException($"Only accounts pending approval can be approved. Current status: {user.AccountStatus}.");
        }

        user.AccountStatus = AccountStatus.Active;
        user.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return UserMapper.ToDto(user);
    }

    public async Task<UserDto> RejectAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException($"User with ID {userId} was not found.");

        if (user.AccountStatus != AccountStatus.PendingApproval)
        {
            throw new ConflictException($"Only accounts pending approval can be rejected. Current status: {user.AccountStatus}.");
        }

        user.AccountStatus = AccountStatus.Rejected;
        user.UpdatedAt = dateTimeProvider.UnspecifiedUtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return UserMapper.ToDto(user);
    }

    private async Task RevokeAllActiveTokensAsync(long userId, DateTime now, CancellationToken cancellationToken)
    {
        var tokens = await dbContext.RefreshTokens
            .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.RevokedAt = now;
        }
    }
}
