using System.ComponentModel.DataAnnotations;
using FnBook.Application.Validation;

namespace FnBook.Application.DTOs;

public record CreateUserDto
{
    [Required]
    [StringLength(UserRules.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [UserEmail]
    public string Email { get; init; } = string.Empty;

    [NewPassword]
    public string Password { get; init; } = string.Empty;

    [StringLength(UserRules.ProfilePictureMaxLength,
        ErrorMessage = "A foto de perfil deve ser um link com até 500 caracteres.")]
    public string? ProfilePicture { get; init; }

    [BirthDate]
    public DateOnly? BirthDate { get; init; }

    public Guid? StateId { get; init; }
}

public record UpdateUserDto
{
    [Required]
    [StringLength(UserRules.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [UserEmail]
    public string Email { get; init; } = string.Empty;

    [StringLength(UserRules.ProfilePictureMaxLength,
        ErrorMessage = "A foto de perfil deve ser um link com até 500 caracteres.")]
    public string? ProfilePicture { get; init; }

    [BirthDate]
    public DateOnly? BirthDate { get; init; }

    public Guid? StateId { get; init; }
}

public record UpdateUserRoleDto
{
    [Required]
    public string UserType { get; init; } = string.Empty;
}

public record UserResponseDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? ProfilePicture { get; init; }
    public DateOnly? BirthDate { get; init; }
    public Guid? StateId { get; init; }
    public string UserType { get; init; } = string.Empty;
    public int ContributorScore { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}

public record PublicUserDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? ProfilePicture { get; init; }
    public Guid? StateId { get; init; }
    public string UserType { get; init; } = string.Empty;
    public int ContributorScore { get; init; }
}
