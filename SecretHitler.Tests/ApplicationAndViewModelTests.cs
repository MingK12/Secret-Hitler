using SecretHitler.Application.DTOs;
using SecretHitler.Application.Services;
using SecretHitler.Domain.Enums;
using SecretHitler.Domain.Services;
using SecretHitler.Infrastructure.Persistence;
using SecretHitler.Infrastructure.Security;
using SecretHitler.Infrastructure.Services;
using SecretHitler.Web.Services;
using SecretHitler.Web.ViewModels;
using Xunit;

namespace SecretHitler.Tests;

internal sealed class StubBrowserInteropService : IBrowserInteropService
{
    private readonly AuthApplicationService? _auth;

    public StubBrowserInteropService(AuthApplicationService? auth = null)
    {
        _auth = auth;
    }

    public StoredSession? Session { get; set; }
    public string Lang { get; set; } = "pt";
    public bool Muted { get; set; }
    public AuthUserDto? CurrentUser { get; set; }
    public List<string> SoundsPlayed { get; } = new();

    public Task<StoredSession?> LoadSessionAsync() => Task.FromResult(Session);
    public Task SaveSessionAsync(StoredSession? session) { Session = session; return Task.CompletedTask; }
    public Task<string> LoadLanguageAsync() => Task.FromResult(Lang);
    public Task SaveLanguageAsync(string lang) { Lang = lang; return Task.CompletedTask; }
    public Task<bool> IsMutedAsync() => Task.FromResult(Muted);
    public Task SetMutedAsync(bool muted) { Muted = muted; return Task.CompletedTask; }
    public Task PlaySoundAsync(string kind) { SoundsPlayed.Add(kind); return Task.CompletedTask; }
    public Task<bool> CopyTextAsync(string text) => Task.FromResult(true);
    public Task ReplaceUrlAsync(string relativeUrl) => Task.CompletedTask;

    public Task<AuthUserDto?> GetCurrentUserAsync() => Task.FromResult(CurrentUser);

    public Task<AuthResult> RegisterAsync(string username, string password)
    {
        if (_auth is null) return Task.FromResult(AuthResult.Success(new AuthUserDto("u_1", username), "tok"));
        var res = _auth.Register(username, password);
        if (res.Ok) CurrentUser = res.User;
        return Task.FromResult(res);
    }

    public Task<AuthResult> LoginAsync(string username, string password)
    {
        if (_auth is null) return Task.FromResult(AuthResult.Success(new AuthUserDto("u_1", username), "tok"));
        var res = _auth.Login(username, password);
        if (res.Ok) CurrentUser = res.User;
        return Task.FromResult(res);
    }

    public Task LogoutAsync()
    {
        CurrentUser = null;
        return Task.CompletedTask;
    }
}

public sealed class ApplicationAndViewModelTests
{
    private static string CreateTempDataDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"sh_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        return dir;
    }

    [Fact]
    public void AuthServiceRegistersPersistsLogsInAndValidatesHmacToken()
    {
        var tempDir = CreateTempDataDir();
        try
        {
            var rng = new SystemRandomProvider();
            var hasher = new Pbkdf2PasswordHasher();
            var tokens = new HmacAuthTokenService(tempDir, "test-secret-phrase");
            var repo = new JsonFileUserRepository(tempDir);
            var auth = new AuthApplicationService(repo, hasher, tokens, rng);

            var reg = auth.Register("Goncalo", "1234");
            Assert.True(reg.Ok);
            Assert.NotNull(reg.User);
            Assert.NotNull(reg.Token);

            // Duplicate username rejected
            var dup = auth.Register("goncalo", "9999");
            Assert.False(dup.Ok);
            Assert.Equal("error.auth_username_taken", dup.ErrorCode);

            // Wrong password rejected
            var bad = auth.Login("Goncalo", "0000");
            Assert.False(bad.Ok);
            Assert.Equal("error.auth_invalid_credentials", bad.ErrorCode);

            // Reload from JSON file in a new repository instance
            var repoReloaded = new JsonFileUserRepository(tempDir);
            var authReloaded = new AuthApplicationService(repoReloaded, hasher, tokens, rng);
            var login = authReloaded.Login("Goncalo", "1234");
            Assert.True(login.Ok);
            Assert.Equal(reg.User!.Id, login.User!.Id);

            // Token validation + tamper check
            var validated = authReloaded.ValidateSession(login.Token);
            Assert.NotNull(validated);
            Assert.Equal("Goncalo", validated!.Username);
            Assert.Null(authReloaded.ValidateSession(login.Token + "tampered"));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ViewModelAuthenticatesCreatesRoomAddsBotsStartsGameAndReconnects()
    {
        var tempDir = CreateTempDataDir();
        try
        {
            var rng = new SystemRandomProvider();
            var repo = new InMemoryRoomRepository();
            var bus = new InMemoryGameEventBus();
            var engine = new SecretHitlerEngine(rng);
            var app = new GameApplicationService(repo, engine, rng, bus);
            var auth = new AuthApplicationService(
                new JsonFileUserRepository(tempDir),
                new Pbkdf2PasswordHasher(),
                new HmacAuthTokenService(tempDir, "vm-secret"),
                rng);

            var browser = new StubBrowserInteropService(auth);
            await using var vm = new GameViewModel(app, bus, browser);
            await vm.InitializeAsync(null);
            Assert.False(vm.IsAuthenticated);

            // Register via ViewModel
            vm.IsRegisterMode = true;
            vm.AuthUsernameInput = "Gonçalo";
            vm.AuthPasswordInput = "4321";
            await vm.SubmitAuthAsync();

            Assert.True(vm.IsAuthenticated);
            Assert.Equal("Gonçalo", vm.CurrentUser!.Username);

            await vm.CreateRoomAsync();
            Assert.True(vm.IsInRoom);
            Assert.True(vm.IsLobby);
            Assert.True(vm.IsHost);

            for (int i = 0; i < 4; i++)
            {
                await vm.AddBotAsync();
            }
            Assert.Equal(5, vm.State!.Players.Count);

            await vm.StartGameAsync();
            Assert.Equal(GamePhase.Nomination, vm.State!.Phase);
            Assert.NotNull(vm.State.Self.Role);

            // Reconnect via stored session + authenticated user
            var browser2 = new StubBrowserInteropService(auth)
            {
                Session = browser.Session,
                CurrentUser = vm.CurrentUser
            };
            await using var vmReconnected = new GameViewModel(app, bus, browser2);
            await vmReconnected.InitializeAsync(browser.Session!.RoomCode);

            Assert.True(vmReconnected.IsInRoom);
            Assert.Equal(vm.State.RoomCode, vmReconnected.State!.RoomCode);
            Assert.Equal(vm.State.Self.Role, vmReconnected.State.Self.Role);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ViewModelTogglesLanguageAndMute()
    {
        var rng = new SystemRandomProvider();
        var app = new GameApplicationService(
            new InMemoryRoomRepository(),
            new SecretHitlerEngine(rng),
            rng,
            new InMemoryGameEventBus());
        var browser = new StubBrowserInteropService();
        await using var vm = new GameViewModel(app, new InMemoryGameEventBus(), browser);

        await vm.InitializeAsync(null);
        Assert.Equal("pt", vm.Lang);

        await vm.ToggleLanguageAsync();
        Assert.Equal("en", vm.Lang);
        Assert.Equal("en", browser.Lang);

        await vm.ToggleMuteAsync();
        Assert.True(vm.IsMuted);
        Assert.True(browser.Muted);
    }
}
