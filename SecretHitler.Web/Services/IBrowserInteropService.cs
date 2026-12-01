using SecretHitler.Application.DTOs;

namespace SecretHitler.Web.Services;

public sealed record StoredSession(string RoomCode, string PlayerId, string Token, string Name);

public interface IBrowserInteropService
{
    Task<StoredSession?> LoadSessionAsync();
    Task SaveSessionAsync(StoredSession? session);
    Task<string> LoadLanguageAsync();
    Task SaveLanguageAsync(string lang);
    Task<bool> IsMutedAsync();
    Task SetMutedAsync(bool muted);
    Task PlaySoundAsync(string kind);
    Task<bool> CopyTextAsync(string text);
    Task ReplaceUrlAsync(string relativeUrl);

    Task<AuthUserDto?> GetCurrentUserAsync();
    Task<AuthResult> RegisterAsync(string username, string password);
    Task<AuthResult> LoginAsync(string username, string password);
    Task LogoutAsync();
}
