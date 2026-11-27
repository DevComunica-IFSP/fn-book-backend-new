using FnBook.Application.DTOs;
using FnBook.Domain.Entities;

namespace FnBook.Application.Interfaces;

public interface IAccessTokenService
{
    AccessTokenDto CreateToken(User user);
}
