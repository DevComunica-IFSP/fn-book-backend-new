using System.ComponentModel.DataAnnotations;
using FnBook.Application.DTOs;
using FnBook.Application.Interfaces;
using FnBook.Application.Mappings;
using FnBook.Application.Security;
using FnBook.Application.Validation;
using FnBook.Domain.Interfaces;

namespace FnBook.Application.Services;

public class UserService : IUserService
{
    private const string EmailInUse = "Email já está em uso";

    private readonly IUserRepository _userRepository;
    private readonly IPasswordHashService _passwordHashService;

    public UserService(IUserRepository userRepository, IPasswordHashService passwordHashService)
    {
        _userRepository = userRepository;
        _passwordHashService = passwordHashService;
    }

    public async Task<IEnumerable<UserResponseDto>> GetAllAsync() =>
        (await _userRepository.GetAllAsync()).Select(u => u.ToResponseDto());

    public async Task<IEnumerable<PublicUserDto>> GetAllPublicAsync() =>
        (await _userRepository.GetAllAsync()).Select(u => u.ToPublicDto());

    public async Task<UserResponseDto?> GetByIdAsync(Guid id) =>
        (await _userRepository.GetByIdAsync(id))?.ToResponseDto();

    public async Task<PublicUserDto?> GetPublicByIdAsync(Guid id) =>
        (await _userRepository.GetByIdAsync(id))?.ToPublicDto();

    public async Task<UserResponseDto> CreateAsync(CreateUserDto dto)
    {
        DtoValidator.Validate(dto);

        var user = dto.ToEntity();
        if (await _userRepository.ExistsByEmailAsync(user.Email))
            throw new ValidationException(EmailInUse);

        user.PasswordHash = _passwordHashService.Hash(dto.Password);
        return (await _userRepository.CreateAsync(user)).ToResponseDto();
    }

    public async Task<UserResponseDto?> UpdateAsync(Guid id, UpdateUserDto dto, Actor actor)
    {
        actor.EnsureCanManage(id);
        DtoValidator.Validate(dto);

        var user = await _userRepository.GetByIdAsync(id);
        if (user is null)
            return null;

        if (await _userRepository.ExistsByEmailAsync(UserRules.NormalizeEmail(dto.Email), id))
            throw new ValidationException(EmailInUse);

        user.ApplyUpdate(dto);
        return (await _userRepository.UpdateAsync(user)).ToResponseDto();
    }

    public async Task<UserResponseDto?> UpdateRoleAsync(Guid id, UpdateUserRoleDto dto, Actor actor)
    {
        if (!actor.IsAdmin)
            throw new ForbiddenAccessException();

        DtoValidator.Validate(dto);
        if (!Roles.IsValid(dto.UserType))
            throw new ValidationException($"Perfil inválido. Valores aceitos: {string.Join(", ", Roles.All)}.");

        var user = await _userRepository.GetByIdAsync(id);
        if (user is null)
            return null;

        user.UserType = dto.UserType;
        user.UpdatedAt = DateTime.UtcNow;
        return (await _userRepository.UpdateAsync(user)).ToResponseDto();
    }

    public async Task<bool> DeleteAsync(Guid id, Actor actor)
    {
        actor.EnsureCanManage(id);
        return await _userRepository.DeleteAsync(id);
    }
}
