using SecretHitler.Application.DTOs;
using SecretHitler.Application.Interfaces;
using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Interfaces;

namespace SecretHitler.Application.Services;

public sealed class AuthApplicationService
{
    private const int MaxUsersSafetyCap = 5000;

    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly IAuthTokenService _tokens;
    private readonly IRandomProvider _rng;

    public AuthApplicationService(
        IUserRepository users,
        IPasswordHasher hasher,
        IAuthTokenService tokens,
        IRandomProvider rng)
    {
        _users = users;
        _hasher = hasher;
        _tokens = tokens;
        _rng = rng;
    }

    public AuthResult Register(string username, string password)
    {
        var cleanName = username.Trim();
        if (cleanName.Length < 2 || cleanName.Length > 20)
            return AuthResult.Failure("error.auth_username_length");

        if (string.IsNullOrWhiteSpace(password) || password.Length < 4 || password.Length > 64)
            return AuthResult.Failure("error.auth_password_length");

        if (_users.Count() >= MaxUsersSafetyCap)
            return AuthResult.Failure("error.auth_user_limit");

        if (_users.GetByUsername(cleanName) is not null)
            return AuthResult.Failure("error.auth_username_taken");

        var (hash, salt) = _hasher.Hash(password);
        var account = new UserAccount
        {
            Id = _rng.NewId("u_"),
            Username = cleanName,
            PasswordHash = hash,
            PasswordSalt = salt,
            CreatedAtMs = _rng.NowMs()
        };

        if (!_users.TryAdd(account))
            return AuthResult.Failure("error.auth_username_taken");

        var dto = new AuthUserDto(account.Id, account.Username);
        return AuthResult.Success(dto, _tokens.CreateToken(dto));
    }

    public AuthResult Login(string username, string password)
    {
        var cleanName = username.Trim();
        if (string.IsNullOrEmpty(cleanName) || string.IsNullOrEmpty(password))
            return AuthResult.Failure("error.auth_invalid_credentials");

        var account = _users.GetByUsername(cleanName);
        if (account is null || !_hasher.Verify(password, account.PasswordHash, account.PasswordSalt))
            return AuthResult.Failure("error.auth_invalid_credentials");

        var dto = new AuthUserDto(account.Id, account.Username);
        return AuthResult.Success(dto, _tokens.CreateToken(dto));
    }

    public AuthUserDto? ValidateSession(string? token)
    {
        var parsed = _tokens.ValidateToken(token);
        if (parsed is null) return null;

        // If user exists in store, return canonical username; if store was wiped on free ephemeral container,
        // stateless HMAC signature still validates identity without forcing logout!
        var existing = _users.GetById(parsed.Id);
        return existing is not null
            ? new AuthUserDto(existing.Id, existing.Username)
            : parsed;
    }
}
