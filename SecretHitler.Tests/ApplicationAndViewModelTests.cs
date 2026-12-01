using SecretHitler.Application.Services;
using SecretHitler.Domain.Enums;
using SecretHitler.Domain.Services;
using SecretHitler.Infrastructure.Persistence;
using SecretHitler.Infrastructure.Services;
using SecretHitler.Web.Services;
using SecretHitler.Web.ViewModels;
using Xunit;

namespace SecretHitler.Tests;

internal sealed class StubBrowserInteropService : IBrowserInteropService
{
    public StoredSession? Session { get; set; }
    public string Lang { get; set; } = "pt";
    public bool Muted { get; set; }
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
}

public sealed class ApplicationAndViewModelTests
{
    [Fact]
    public async Task ViewModelCreatesRoomAddsBotsStartsGameAndReconnects()
    {
        var rng = new SystemRandomProvider();
        var repo = new InMemoryRoomRepository();
        var bus = new InMemoryGameEventBus();
        var engine = new SecretHitlerEngine(rng);
        var app = new GameApplicationService(repo, engine, rng, bus);

        var browser = new StubBrowserInteropService();
        await using var vm = new GameViewModel(app, bus, browser);
        await vm.InitializeAsync(null);

        vm.NameInput = "Gonçalo";
        await vm.CreateRoomAsync();

        Assert.True(vm.IsInRoom);
        Assert.True(vm.IsLobby);
        Assert.True(vm.IsHost);
        Assert.NotNull(browser.Session);

        for (int i = 0; i < 4; i++)
        {
            await vm.AddBotAsync();
        }
        Assert.Equal(5, vm.State!.Players.Count);

        await vm.StartGameAsync();
        Assert.Equal(GamePhase.Nomination, vm.State!.Phase);
        Assert.NotNull(vm.State.Self.Role);

        // Simulate second tab / reconnection using stored session
        var browser2 = new StubBrowserInteropService { Session = browser.Session };
        await using var vmReconnected = new GameViewModel(app, bus, browser2);
        await vmReconnected.InitializeAsync(browser.Session!.RoomCode);

        Assert.True(vmReconnected.IsInRoom);
        Assert.Equal(vm.State.RoomCode, vmReconnected.State!.RoomCode);
        Assert.Equal(vm.State.Self.Role, vmReconnected.State.Self.Role);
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
