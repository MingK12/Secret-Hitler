using SecretHitler.Application.DTOs;

namespace SecretHitler.Application.Interfaces;

public interface IAuthTokenService
{
    string CreateToken(AuthUserDto user);
    AuthUserDto? ValidateToken(string? token);
}
