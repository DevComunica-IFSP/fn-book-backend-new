using FnBook.Application.DTOs;
using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Domain.Entities;

namespace FnBook.Application.Mappings;

public static class UserMapping
{
    public static UserResponseDto ToResponseDto(this User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        Email = user.Email,
        ProfilePicture = user.ProfilePicture,
        BirthDate = user.BirthDate,
        StateId = user.StateId,
        UserType = user.UserType,
        ContributorScore = user.ContributorScore,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };

    public static PublicUserDto ToPublicDto(this User user) => new()
    {
        Id = user.Id,
        Name = user.Name,
        ProfilePicture = user.ProfilePicture,
        StateId = user.StateId,
        UserType = user.UserType,
        ContributorScore = user.ContributorScore
    };

    public static User ToEntity(this CreateUserDto dto) => new()
    {
        Id = Guid.NewGuid(),
        Name = dto.Name.Trim(),
        Email = UserRules.NormalizeEmail(dto.Email),
        PasswordHash = string.Empty,
        ProfilePicture = dto.ProfilePicture,
        BirthDate = dto.BirthDate,
        StateId = dto.StateId,
        UserType = Roles.User,
        CreatedAt = DateTime.UtcNow
    };

    public static void ApplyUpdate(this User user, UpdateUserDto dto)
    {
        user.Name = dto.Name.Trim();
        user.Email = UserRules.NormalizeEmail(dto.Email);
        user.ProfilePicture = dto.ProfilePicture;
        user.BirthDate = dto.BirthDate;
        user.StateId = dto.StateId;
        user.UpdatedAt = DateTime.UtcNow;
    }
}
