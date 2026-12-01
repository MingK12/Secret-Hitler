using SecretHitler.Application.DTOs;
using SecretHitler.Application.Interfaces;
using SecretHitler.Application.Services;
using SecretHitler.Domain.Enums;
using SecretHitler.Web.Localization;
using SecretHitler.Web.Services;

namespace SecretHitler.Web.ViewModels;

public sealed class GameViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly GameApplicationService _app;
    private readonly IGameEventBus _eventBus;
    private readonly IBrowserInteropService _browser;

    private IDisposable? _roomSubscription;
    private PeriodicTimer? _countdownTimer;
    private CancellationTokenSource? _countdownCts;

    private string? _roomCode;
    private string? _playerId;
    private ClientGameStateDto? _state;
    private ClientGameStateDto? _prevState;

    private string _nameInput = string.Empty;
    private string _roomInput = string.Empty;
    private string _lang = "pt";
    private bool _isMuted;
    private bool _isBusy;
    private bool _isReconnecting;
    private bool _showRules;
    private bool _showSecretRole;
    private bool _copiedInvite;
    private string? _errorMessage;
    private string _chatDraft = string.Empty;
    private string _activeSidebarTab = "history";
    private int _unreadChatCount;
    private int _lastSeenChatCount;
    private int? _remainingSeconds;

    private AuthUserDto? _currentUser;
    private string _authUsernameInput = string.Empty;
    private string _authPasswordInput = string.Empty;
    private bool _isRegisterMode;
    private string? _authErrorMessage;

    public GameViewModel(
        GameApplicationService app,
        IGameEventBus eventBus,
        IBrowserInteropService browser)
    {
        _app = app;
        _eventBus = eventBus;
        _browser = browser;
    }

    public event Action? StateChanged;

    public string NameInput { get => _nameInput; set => SetProperty(ref _nameInput, value); }
    public string RoomInput { get => _roomInput; set => SetProperty(ref _roomInput, value.ToUpperInvariant()); }
    public string Lang { get => _lang; private set => SetProperty(ref _lang, value); }
    public bool IsMuted { get => _isMuted; private set => SetProperty(ref _isMuted, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public bool IsReconnecting { get => _isReconnecting; private set => SetProperty(ref _isReconnecting, value); }
    public bool ShowRules { get => _showRules; set { if (SetProperty(ref _showRules, value)) NotifyView(); } }
    public bool ShowSecretRole { get => _showSecretRole; private set => SetProperty(ref _showSecretRole, value); }
    public bool CopiedInvite { get => _copiedInvite; private set => SetProperty(ref _copiedInvite, value); }
    public string? ErrorMessage { get => _errorMessage; set { if (SetProperty(ref _errorMessage, value)) NotifyView(); } }
    public string ChatDraft { get => _chatDraft; set => SetProperty(ref _chatDraft, value); }
    public string ActiveSidebarTab { get => _activeSidebarTab; private set => SetProperty(ref _activeSidebarTab, value); }
    public int UnreadChatCount { get => _unreadChatCount; private set => SetProperty(ref _unreadChatCount, value); }
    public int? RemainingSeconds { get => _remainingSeconds; private set => SetProperty(ref _remainingSeconds, value); }

    public ClientGameStateDto? State
    {
        get => _state;
        private set => SetProperty(ref _state, value);
    }

    public AuthUserDto? CurrentUser { get => _currentUser; private set => SetProperty(ref _currentUser, value); }
    public string AuthUsernameInput { get => _authUsernameInput; set => SetProperty(ref _authUsernameInput, value); }
    public string AuthPasswordInput { get => _authPasswordInput; set => SetProperty(ref _authPasswordInput, value); }
    public bool IsRegisterMode { get => _isRegisterMode; set { if (SetProperty(ref _isRegisterMode, value)) NotifyView(); } }
    public string? AuthErrorMessage { get => _authErrorMessage; set { if (SetProperty(ref _authErrorMessage, value)) NotifyView(); } }
    public bool IsAuthenticated => CurrentUser is not null;

    public bool IsInRoom => State is not null;
    public bool IsLobby => State?.Phase == GamePhase.Lobby;
    public bool IsActiveGame => State is not null && State.Phase != GamePhase.Lobby;
    public PublicPlayerDto? Me => State?.Players.FirstOrDefault(p => p.Id == _playerId);
    public bool IsHost => Me?.IsHost == true;
    public bool IsPresident => State is not null && _playerId == State.PresidentId;
    public bool IsChancellor => State is not null && _playerId == State.ChancellorId;

    public string T(string key) => GameLocalizer.T(Lang, key);

    public async Task InitializeAsync(string? urlRoomCode)
    {
        Lang = await _browser.LoadLanguageAsync();
        IsMuted = await _browser.IsMutedAsync();

        if (!string.IsNullOrWhiteSpace(urlRoomCode))
        {
            RoomInput = urlRoomCode.Trim().ToUpperInvariant();
        }

        CurrentUser = await _browser.GetCurrentUserAsync();
        if (CurrentUser is not null)
        {
            NameInput = CurrentUser.Username;
        }

        var session = await _browser.LoadSessionAsync();
        if (CurrentUser is not null && session is not null)
        {
            if (string.IsNullOrWhiteSpace(urlRoomCode) ||
                urlRoomCode.Trim().Equals(session.RoomCode, StringComparison.OrdinalIgnoreCase))
            {
                IsReconnecting = true;
                NotifyView();
                var res = await _app.ReconnectAsync(session.RoomCode, session.Token, CurrentUser.Id);
                IsReconnecting = false;
                if (res.Ok && res.RoomCode is not null && res.PlayerId is not null)
                {
                    AttachToRoom(res.RoomCode, res.PlayerId);
                    RefreshState();
                }
                else
                {
                    await _browser.SaveSessionAsync(null);
                }
            }
        }
        else if (CurrentUser is not null && !string.IsNullOrWhiteSpace(urlRoomCode))
        {
            // Try user-based reconnect if opening ?room=XXXX from another device while logged in
            var res = await _app.ReconnectAsync(urlRoomCode, string.Empty, CurrentUser.Id);
            if (res.Ok && res.RoomCode is not null && res.PlayerId is not null && res.Token is not null)
            {
                await _browser.SaveSessionAsync(new StoredSession(res.RoomCode, res.PlayerId, res.Token, CurrentUser.Username));
                AttachToRoom(res.RoomCode, res.PlayerId);
                RefreshState();
            }
        }

        StartCountdownLoop();
        NotifyView();
    }

    public void ToggleAuthMode()
    {
        IsRegisterMode = !IsRegisterMode;
        AuthErrorMessage = null;
        NotifyView();
    }

    public async Task SubmitAuthAsync()
    {
        AuthErrorMessage = null;
        IsBusy = true;
        NotifyView();

        var res = IsRegisterMode
            ? await _browser.RegisterAsync(AuthUsernameInput, AuthPasswordInput)
            : await _browser.LoginAsync(AuthUsernameInput, AuthPasswordInput);

        IsBusy = false;

        if (!res.Ok || res.User is null)
        {
            AuthErrorMessage = GameLocalizer.TranslateError(Lang, res.ErrorCode ?? "error.auth_invalid_credentials");
            NotifyView();
            return;
        }

        await _browser.PlaySoundAsync("click");
        CurrentUser = res.User;
        NameInput = res.User.Username;
        AuthPasswordInput = string.Empty;

        // If user arrived via ?room=XXXX and is already seated in that room, restore them
        if (!string.IsNullOrWhiteSpace(RoomInput))
        {
            var recon = await _app.ReconnectAsync(RoomInput, string.Empty, CurrentUser.Id);
            if (recon.Ok && recon.RoomCode is not null && recon.PlayerId is not null && recon.Token is not null)
            {
                await _browser.SaveSessionAsync(new StoredSession(recon.RoomCode, recon.PlayerId, recon.Token, CurrentUser.Username));
                AttachToRoom(recon.RoomCode, recon.PlayerId);
                RefreshState();
                return;
            }
        }

        NotifyView();
    }

    public async Task LogoutAsync()
    {
        if (IsInRoom)
        {
            await LeaveRoomAsync();
        }
        await _browser.LogoutAsync();
        CurrentUser = null;
        NameInput = string.Empty;
        AuthPasswordInput = string.Empty;
        NotifyView();
    }

    public async Task CreateRoomAsync()
    {
        if (CurrentUser is null) return;
        ErrorMessage = null;
        IsBusy = true;
        NotifyView();

        var res = await _app.CreateRoomAsync(CurrentUser.Username, CurrentUser.Id);
        IsBusy = false;

        if (!res.Ok || res.RoomCode is null || res.PlayerId is null || res.Token is null)
        {
            ErrorMessage = GameLocalizer.TranslateError(Lang, res.ErrorCode ?? "error.invalid_name");
            NotifyView();
            return;
        }

        await _browser.PlaySoundAsync("click");
        await _browser.SaveSessionAsync(new StoredSession(res.RoomCode, res.PlayerId, res.Token, CurrentUser.Username));
        await _browser.ReplaceUrlAsync($"/?room={res.RoomCode}");
        AttachToRoom(res.RoomCode, res.PlayerId);
        RefreshState();
    }

    public async Task JoinRoomAsync()
    {
        if (CurrentUser is null) return;
        ErrorMessage = null;
        IsBusy = true;
        NotifyView();

        var res = await _app.JoinRoomAsync(RoomInput, CurrentUser.Username, CurrentUser.Id);
        IsBusy = false;

        if (!res.Ok || res.RoomCode is null || res.PlayerId is null || res.Token is null)
        {
            ErrorMessage = GameLocalizer.TranslateError(Lang, res.ErrorCode ?? "error.room_not_found");
            NotifyView();
            return;
        }

        await _browser.PlaySoundAsync("click");
        await _browser.SaveSessionAsync(new StoredSession(res.RoomCode, res.PlayerId, res.Token, CurrentUser.Username));
        await _browser.ReplaceUrlAsync($"/?room={res.RoomCode}");
        AttachToRoom(res.RoomCode, res.PlayerId);
        RefreshState();
    }

    public async Task LeaveRoomAsync()
    {
        if (_roomCode is not null && _playerId is not null)
        {
            if (State?.Phase == GamePhase.Lobby)
            {
                await _app.RemovePlayerAsync(_roomCode, _playerId, _playerId);
            }
            else
            {
                await _app.SetConnectionStateAsync(_roomCode, _playerId, false);
            }
        }

        DetachFromRoom();
        await _browser.SaveSessionAsync(null);
        await _browser.ReplaceUrlAsync("/");
        State = null;
        _prevState = null;
        ShowSecretRole = false;
        NotifyView();
    }

    public Task AddBotAsync() => RunRoomActionAsync(() => _app.AddBotAsync(_roomCode!, _playerId!));
    public Task RemovePlayerAsync(string targetId) => RunRoomActionAsync(() => _app.RemovePlayerAsync(_roomCode!, _playerId!, targetId));
    public Task SetTurnDurationAsync(int seconds) => RunRoomActionAsync(() => _app.SetTurnDurationAsync(_roomCode!, _playerId!, seconds));
    public Task StartGameAsync() => RunRoomActionAsync(() => _app.StartGameAsync(_roomCode!, _playerId!));
    public Task ResetToLobbyAsync() => RunRoomActionAsync(() => _app.ResetToLobbyAsync(_roomCode!, _playerId!));
    public Task NominateChancellorAsync(string targetId) => RunRoomActionAsync(() => _app.NominateChancellorAsync(_roomCode!, _playerId!, targetId));
    public Task VoteAsync(VoteChoice vote) => RunRoomActionAsync(() => _app.CastVoteAsync(_roomCode!, _playerId!, vote));
    public Task PresidentDiscardAsync(int index) => RunRoomActionAsync(() => _app.PresidentDiscardAsync(_roomCode!, _playerId!, index));
    public Task ChancellorEnactAsync(int index) => RunRoomActionAsync(() => _app.ChancellorEnactAsync(_roomCode!, _playerId!, index));
    public Task ProposeVetoAsync() => RunRoomActionAsync(() => _app.ProposeVetoAsync(_roomCode!, _playerId!));
    public Task RespondVetoAsync(bool accept) => RunRoomActionAsync(() => _app.RespondVetoAsync(_roomCode!, _playerId!, accept));
    public Task ExecutePowerAsync(string? targetId = null) => RunRoomActionAsync(() => _app.ExecuteExecutiveChoiceAsync(_roomCode!, _playerId!, targetId));

    public async Task SendChatAsync()
    {
        if (_roomCode is null || _playerId is null) return;
        var text = ChatDraft.Trim();
        if (string.IsNullOrEmpty(text)) return;

        ChatDraft = string.Empty;
        await _app.SendChatAsync(_roomCode, _playerId, text);
    }

    public async Task ToggleLanguageAsync()
    {
        Lang = Lang == "pt" ? "en" : "pt";
        await _browser.SaveLanguageAsync(Lang);
        NotifyView();
    }

    public async Task ToggleMuteAsync()
    {
        IsMuted = !IsMuted;
        await _browser.SetMutedAsync(IsMuted);
        NotifyView();
    }

    public void ToggleSecretRole()
    {
        ShowSecretRole = !ShowSecretRole;
        NotifyView();
    }

    public void SetSidebarTab(string tab)
    {
        ActiveSidebarTab = tab;
        if (tab == "chat")
        {
            UnreadChatCount = 0;
            _lastSeenChatCount = State?.Chat.Count ?? 0;
        }
        NotifyView();
    }

    public async Task CopyInviteLinkAsync(string baseUri)
    {
        if (_roomCode is null) return;
        var url = $"{baseUri.TrimEnd('/')}/?room={_roomCode}";
        await _browser.CopyTextAsync(url);
        CopiedInvite = true;
        NotifyView();
        _ = Task.Delay(2000).ContinueWith(_ =>
        {
            CopiedInvite = false;
            NotifyView();
        });
    }

    public bool IsEligibleChancellor(PublicPlayerDto player)
    {
        if (State is null || !player.Alive) return false;
        int aliveCount = State.Players.Count(p => p.Alive);
        if (player.Id == State.PresidentId) return false;
        if (player.Id == State.LastChancellorId) return false;
        if (aliveCount > 5 && player.Id == State.LastPresidentId) return false;
        return true;
    }

    public bool IsEligibleExecutiveTarget(PublicPlayerDto player)
    {
        if (State is null || !player.Alive || player.Id == State.PresidentId) return false;
        if (State.PendingPower == ExecutivePower.Investigate && player.WasInvestigated) return false;
        return true;
    }

    private async Task RunRoomActionAsync(Func<Task<ActionResult>> action)
    {
        if (_roomCode is null || _playerId is null) return;
        ErrorMessage = null;
        await _browser.PlaySoundAsync("click");
        var res = await action();
        if (!res.Ok && res.ErrorCode is not null)
        {
            ErrorMessage = GameLocalizer.TranslateError(Lang, res.ErrorCode);
            NotifyView();
        }
    }

    private void AttachToRoom(string roomCode, string playerId)
    {
        DetachFromRoom();
        _roomCode = roomCode;
        _playerId = playerId;
        _roomSubscription = _eventBus.Subscribe(roomCode, () =>
        {
            RefreshState();
            return Task.CompletedTask;
        });
    }

    private void DetachFromRoom()
    {
        _roomSubscription?.Dispose();
        _roomSubscription = null;
        _roomCode = null;
        _playerId = null;
    }

    public void RefreshState()
    {
        if (_roomCode is null || _playerId is null) return;
        var next = _app.GetStateForPlayer(_roomCode, _playerId);
        if (next is null)
        {
            // Player was kicked from lobby
            DetachFromRoom();
            _ = _browser.SaveSessionAsync(null);
            _ = _browser.ReplaceUrlAsync("/");
            State = null;
            _prevState = null;
            NotifyView();
            return;
        }

        if (_prevState is not null)
        {
            _ = TriggerSoundEffectsAsync(_prevState, next);
        }
        else if (next.Phase != GamePhase.Lobby)
        {
            ShowSecretRole = false;
        }

        if (ActiveSidebarTab == "chat")
        {
            _lastSeenChatCount = next.Chat.Count;
            UnreadChatCount = 0;
        }
        else if (next.Chat.Count > _lastSeenChatCount)
        {
            UnreadChatCount = next.Chat.Count - _lastSeenChatCount;
        }

        _prevState = next;
        State = next;
        UpdateRemainingSeconds();
        NotifyView();
    }

    private async Task TriggerSoundEffectsAsync(ClientGameStateDto prev, ClientGameStateDto next)
    {
        if (prev.Phase != GamePhase.VoteResult && next.Phase == GamePhase.VoteResult)
            await _browser.PlaySoundAsync("vote_reveal");
        else if (next.LiberalPolicies > prev.LiberalPolicies)
            await _browser.PlaySoundAsync("liberal_policy");
        else if (next.FascistPolicies > prev.FascistPolicies)
            await _browser.PlaySoundAsync("fascist_policy");
        else if (next.Players.Count(p => !p.Alive) > prev.Players.Count(p => !p.Alive))
            await _browser.PlaySoundAsync("gunshot");
        else if (prev.Phase != GamePhase.GameOver && next.Phase == GamePhase.GameOver)
            await _browser.PlaySoundAsync(next.Winner == next.Self.Party ? "victory" : "defeat");
        else if (
            (next.Phase == GamePhase.Nomination && next.PresidentId == _playerId && prev.Phase != GamePhase.Nomination) ||
            (next.Phase == GamePhase.LegislativePresident && next.PresidentId == _playerId && prev.Phase != GamePhase.LegislativePresident) ||
            (next.Phase == GamePhase.LegislativeChancellor && next.ChancellorId == _playerId && prev.Phase != GamePhase.LegislativeChancellor))
        {
            await _browser.PlaySoundAsync("notify");
        }
    }

    private void StartCountdownLoop()
    {
        _countdownCts = new CancellationTokenSource();
        _countdownTimer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        _ = Task.Run(async () =>
        {
            try
            {
                while (await _countdownTimer.WaitForNextTickAsync(_countdownCts.Token))
                {
                    if (State?.TurnDeadlineMs is not null)
                    {
                        UpdateRemainingSeconds();
                        NotifyView();
                    }
                    else if (RemainingSeconds is not null)
                    {
                        RemainingSeconds = null;
                        NotifyView();
                    }
                }
            }
            catch (OperationCanceledException) { }
        });
    }

    private void UpdateRemainingSeconds()
    {
        if (State?.TurnDeadlineMs is null)
        {
            RemainingSeconds = null;
            return;
        }
        long diffMs = State.TurnDeadlineMs.Value - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        RemainingSeconds = (int)Math.Max(0, Math.Ceiling(diffMs / 1000.0));
    }

    private void NotifyView() => StateChanged?.Invoke();

    public async ValueTask DisposeAsync()
    {
        _countdownCts?.Cancel();
        _countdownTimer?.Dispose();
        _countdownCts?.Dispose();

        if (_roomCode is not null && _playerId is not null)
        {
            await _app.SetConnectionStateAsync(_roomCode, _playerId, false);
        }
        DetachFromRoom();
    }
}
