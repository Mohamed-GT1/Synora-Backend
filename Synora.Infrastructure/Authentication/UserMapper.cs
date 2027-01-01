using Synora.Application.DTOs.Users;
using Synora.Domain.Entities;

namespace Synora.Infrastructure.Authentication;

internal static class UserMapper
{
    public static UserDto ToDto(User user) => new(
        user.UserId,
        user.FirstName,
        user.LastName,
        user.UniversityId,
        user.Email,
        user.Role,
        user.AccountStatus,
        user.CreatedAt,
        user.UpdatedAt);
}
