using Synora.Application.DTOs.Auth;
using Synora.Application.DTOs.Common;
using Synora.Application.DTOs.Users;
using Synora.Domain.Entities;
using Synora.Domain.Enums;

namespace Synora.Application.Interfaces;

public interface IPasswordHasherService
{
    string HashPassword(User user, string password);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}

public interface ITokenService
{
    (string Token, DateTime ExpiresAtUtc) CreateAccessToken(User user);
    string GenerateRefreshToken();
    string HashRefreshToken(string rawRefreshToken);
    int RefreshTokenExpirationDays { get; }
}

public interface ICurrentUserService
{
    long? UserId { get; }
    UserRole? Role { get; }
    bool IsAuthenticated { get; }
}

public interface IAuthService
{
    Task<UserDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> RefreshAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default);
    Task LogoutAsync(LogoutRequestDto request, CancellationToken cancellationToken = default);
    Task LogoutAllAsync(long userId, CancellationToken cancellationToken = default);
}

public interface IUserService
{
    Task<UserDto> GetByIdAsync(long userId, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateOwnProfileAsync(long userId, UpdateOwnProfileRequestDto request, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(long userId, ChangePasswordRequestDto request, CancellationToken cancellationToken = default);
    Task<PagedResultDto<UserDto>> GetPagedAsync(UserQueryParameters query, CancellationToken cancellationToken = default);
    Task<PagedResultDto<UserDto>> GetPendingAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<UserDto> AdminCreateAsync(AdminCreateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> AdminUpdateAsync(long userId, AdminUpdateUserRequestDto request, CancellationToken cancellationToken = default);
    Task<UserDto> UpdateStatusAsync(long userId, AccountStatus status, CancellationToken cancellationToken = default);
    Task<UserDto> ApproveAsync(long userId, CancellationToken cancellationToken = default);
    Task<UserDto> RejectAsync(long userId, CancellationToken cancellationToken = default);
}
