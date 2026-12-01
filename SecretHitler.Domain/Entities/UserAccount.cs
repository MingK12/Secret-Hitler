namespace SecretHitler.Domain.Entities;

public sealed class UserAccount
{
    public string Id { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public string PasswordSalt { get; init; } = string.Empty;
    public long CreatedAtMs { get; init; }
}
