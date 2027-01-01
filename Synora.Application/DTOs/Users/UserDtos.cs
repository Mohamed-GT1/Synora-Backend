using System.ComponentModel.DataAnnotations;
using Synora.Domain.Enums;

namespace Synora.Application.DTOs.Users;

public sealed record UserDto(
    long UserId,
    string FirstName,
    string LastName,
    string UniversityId,
    string Email,
    UserRole Role,
    AccountStatus AccountStatus,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class UpdateOwnProfileRequestDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequestDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class AdminCreateUserRequestDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string UniversityId { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(128)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }

    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
}

public sealed class AdminUpdateUserRequestDto
{
    [Required, MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string UniversityId { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public UserRole Role { get; set; }
}

public sealed class UpdateAccountStatusRequestDto
{
    [Required]
    public AccountStatus AccountStatus { get; set; }
}

public sealed class UserQueryParameters
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;

    public UserRole? Role { get; set; }
    public AccountStatus? AccountStatus { get; set; }
    public string? Search { get; set; }
}
