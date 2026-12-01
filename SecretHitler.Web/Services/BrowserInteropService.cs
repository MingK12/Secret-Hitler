using System.Text.Json;
using Microsoft.JSInterop;

namespace SecretHitler.Web.Services;

public sealed class BrowserInteropService : IBrowserInteropService
{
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
            {
                await _js.InvokeVoidAsync("shInterop.removeStorage", "sh_session_v1");
            }
            else
            {
                var json = JsonSerializer.Serialize(session);
                await _js.InvokeVoidAsync("shInterop.setStorage", "sh_session_v1", json);
            }
        }
        catch
        {
            // Ignore during prerender or disconnect
        }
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
        try
        {
            await _js.InvokeVoidAsync("shInterop.setStorage", "sh_lang", lang);
        }
        catch { }
    }

    public async Task<bool> IsMutedAsync()
    {
        try
        {
            var val = await _js.InvokeAsync<string?>("shInterop.getStorage", "sh_muted");
            return val == "1";
        }
        catch
        {
            return false;
        }
    }

    public async Task SetMutedAsync(bool muted)
    {
        try
        {
            await _js.InvokeVoidAsync("shInterop.setStorage", "sh_muted", muted ? "1" : "0");
        }
        catch { }
    }

    public async Task PlaySoundAsync(string kind)
    {
        try
        {
            await _js.InvokeVoidAsync("shInterop.playSound", kind);
        }
        catch { }
    }

    public async Task<bool> CopyTextAsync(string text)
    {
        try
        {
            return await _js.InvokeAsync<bool>("shInterop.copyText", text);
        }
        catch
        {
            return false;
        }
    }

    public async Task ReplaceUrlAsync(string relativeUrl)
    {
        try
        {
            await _js.InvokeVoidAsync("shInterop.replaceUrl", relativeUrl);
        }
        catch { }
    }
}
