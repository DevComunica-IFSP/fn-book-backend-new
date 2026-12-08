using FnBook.Application.DTOs;
using FnBook.Application.Security;

namespace FnBook.Application.Interfaces;

public interface IUserService
{
    Task<IEnumerable<UserResponseDto>> GetAllAsync();
    Task<IEnumerable<PublicUserDto>> GetAllPublicAsync();
    Task<UserResponseDto?> GetByIdAsync(Guid id);
    Task<PublicUserDto?> GetPublicByIdAsync(Guid id);
    Task<UserResponseDto> CreateAsync(CreateUserDto dto);
    Task<UserResponseDto?> UpdateAsync(Guid id, UpdateUserDto dto, Actor actor);
    Task<UserResponseDto?> UpdateRoleAsync(Guid id, UpdateUserRoleDto dto, Actor actor);
    Task<bool> DeleteAsync(Guid id, Actor actor);
}
