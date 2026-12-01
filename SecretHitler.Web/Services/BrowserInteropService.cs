using System.Text.Json;
using Microsoft.JSInterop;
using SecretHitler.Application.DTOs;

namespace SecretHitler.Web.Services;

public sealed class BrowserInteropService : IBrowserInteropService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNameCaseInsensitive = true };
    private readonly IJSRuntime _js;

    public BrowserInteropService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<StoredSession?> LoadSessionAsync()
    {
        try
        {
            var json = await _js.InvokeAsync<string?>("shInterop.getStorage", "sh_session_v1");
            if (string.IsNullOrWhiteSpace(json)) return null;
            return JsonSerializer.Deserialize<StoredSession>(json);
        }
        catch
        {
            return null;
        }
    }

    public async Task SaveSessionAsync(StoredSession? session)
    {
        try
        {
            if (session is null)
                await _js.InvokeVoidAsync("shInterop.removeStorage", "sh_session_v1");
            else
                await _js.InvokeVoidAsync("shInterop.setStorage", "sh_session_v1", JsonSerializer.Serialize(session));
        }
        catch { }
    }

    public async Task<string> LoadLanguageAsync()
    {
        try
        {
            var val = await _js.InvokeAsync<string?>("shInterop.getStorage", "sh_lang");
            return val == "en" ? "en" : "pt";
        }
        catch
        {
            return "pt";
        }
    }

    public async Task SaveLanguageAsync(string lang)
    {
        try { await _js.InvokeVoidAsync("shInterop.setStorage", "sh_lang", lang); } catch { }
    }

    public async Task<bool> IsMutedAsync()
    {
        try { return await _js.InvokeAsync<string?>("shInterop.getStorage", "sh_muted") == "1"; }
        catch { return false; }
    }

    public async Task SetMutedAsync(bool muted)
    {
        try { await _js.InvokeVoidAsync("shInterop.setStorage", "sh_muted", muted ? "1" : "0"); } catch { }
    }

    public async Task PlaySoundAsync(string kind)
    {
        try { await _js.InvokeVoidAsync("shInterop.playSound", kind); } catch { }
    }

    public async Task<bool> CopyTextAsync(string text)
    {
        try { return await _js.InvokeAsync<bool>("shInterop.copyText", text); }
        catch { return false; }
    }

    public async Task ReplaceUrlAsync(string relativeUrl)
    {
        try { await _js.InvokeVoidAsync("shInterop.replaceUrl", relativeUrl); } catch { }
    }

    public async Task<AuthUserDto?> GetCurrentUserAsync()
    {
        try
        {
            var res = await _js.InvokeAsync<AuthMePayload?>("shInterop.authMe");
            return res?.User;
        }
        catch
        {
            return null;
        }
    }

    public Task<AuthResult> RegisterAsync(string username, string password) =>
        CallAuthEndpointAsync("shInterop.authPost", "/api/auth/register", username, password);

    public Task<AuthResult> LoginAsync(string username, string password) =>
        CallAuthEndpointAsync("shInterop.authPost", "/api/auth/login", username, password);

    public async Task LogoutAsync()
    {
        try { await _js.InvokeVoidAsync("shInterop.authLogout"); } catch { }
    }

    private async Task<AuthResult> CallAuthEndpointAsync(string fn, string url, string username, string password)
    {
        try
        {
            var res = await _js.InvokeAsync<AuthEndpointPayload?>(fn, url, username, password);
            if (res is null) return AuthResult.Failure("error.unknown");
            return res.Ok && res.User is not null
                ? AuthResult.Success(res.User, string.Empty)
                : AuthResult.Failure(res.ErrorCode ?? "error.auth_invalid_credentials");
        }
        catch
        {
            return AuthResult.Failure("error.unknown");
        }
    }

    private sealed record AuthMePayload(AuthUserDto? User);
    private sealed record AuthEndpointPayload(bool Ok, string? ErrorCode, AuthUserDto? User);
}
