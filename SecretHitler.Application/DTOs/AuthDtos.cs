namespace SecretHitler.Application.DTOs;

public sealed record AuthUserDto(string Id, string Username);

public sealed record AuthResult(
    bool Ok,
    string? ErrorCode = null,
    AuthUserDto? User = null,
    string? Token = null)
{
    public static AuthResult Success(AuthUserDto user, string token) =>
        new(true, null, user, token);

    public static AuthResult Failure(string errorCode) =>
        new(false, errorCode);
}
