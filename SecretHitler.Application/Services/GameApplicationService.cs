using SecretHitler.Application.DTOs;
using SecretHitler.Application.Interfaces;
using SecretHitler.Application.Mappers;
using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Enums;
using SecretHitler.Domain.Interfaces;
using SecretHitler.Domain.Services;

namespace SecretHitler.Application.Services;

public sealed class GameApplicationService
{
    private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly IRoomRepository _rooms;
    private readonly SecretHitlerEngine _engine;
    private readonly IRandomProvider _rng;
    private readonly IGameEventBus _eventBus;

    public GameApplicationService(
        IRoomRepository rooms,
        SecretHitlerEngine engine,
        IRandomProvider rng,
        IGameEventBus eventBus)
    {
        _rooms = rooms;
        _engine = engine;
        _rng = rng;
        _eventBus = eventBus;
    }

    private string GenerateUniqueRoomCode()
    {
        Span<char> buffer = stackalloc char[4];
        for (int attempt = 0; attempt < 50; attempt++)
        {
            for (int i = 0; i < 4; i++)
            {
                buffer[i] = CodeChars[_rng.NextInt(CodeChars.Length)];
            }
            var code = new string(buffer);
            if (!_rooms.Exists(code)) return code;
        }
        return _rng.NewId()[..6].ToUpperInvariant();
    }

    public async Task<RoomSessionResult> CreateRoomAsync(string hostName, string? hostUserId = null)
    {
        var clean = hostName.Trim();
        if (string.IsNullOrEmpty(clean))
            return RoomSessionResult.Failure("error.invalid_name");

        var code = GenerateUniqueRoomCode();
        var (room, host) = _engine.CreateRoom(code, clean, hostUserId);
        _rooms.Add(room);
        await _eventBus.PublishRoomChangedAsync(room.RoomCode);
        return RoomSessionResult.Success(room.RoomCode, host.Id, host.Token);
    }

    public async Task<RoomSessionResult> JoinRoomAsync(string roomCode, string playerName, string? userId = null)
    {
        var code = roomCode.Trim().ToUpperInvariant();
        var room = _rooms.GetByCode(code);
        if (room is null)
            return RoomSessionResult.Failure("error.room_not_found");

        Player? existingByUser = null;
        if (!string.IsNullOrEmpty(userId))
        {
            lock (room.SyncRoot)
            {
                existingByUser = room.Players.FirstOrDefault(p => p.UserId == userId);
                if (existingByUser is not null)
                {
                    existingByUser.Connected = true;
                    room.LastActiveMs = _rng.NowMs();
                }
            }
        }

        if (existingByUser is not null)
        {
            await _eventBus.PublishRoomChangedAsync(room.RoomCode);
            return RoomSessionResult.Success(room.RoomCode, existingByUser.Id, existingByUser.Token);
        }

        Player? joined;
        DomainResult res;
        lock (room.SyncRoot)
        {
            (res, joined) = _engine.AddPlayer(room, playerName, isBot: false, userId: userId);
        }

        if (!res.Success || joined is null)
            return RoomSessionResult.Failure(res.ErrorCode ?? "error.join_failed");

        await _eventBus.PublishRoomChangedAsync(room.RoomCode);
        return RoomSessionResult.Success(room.RoomCode, joined.Id, joined.Token);
    }

    public async Task<RoomSessionResult> ReconnectAsync(string roomCode, string token, string? userId = null)
    {
        var code = roomCode.Trim().ToUpperInvariant();
        var room = _rooms.GetByCode(code);
        if (room is null)
            return RoomSessionResult.Failure("error.room_not_found");

        Player? player;
        lock (room.SyncRoot)
        {
            player = room.Players.FirstOrDefault(p =>
                (!string.IsNullOrEmpty(token) && p.Token == token) ||
                (!string.IsNullOrEmpty(userId) && p.UserId == userId));
            if (player is null)
                return RoomSessionResult.Failure("error.session_expired");
            player.Connected = true;
            room.LastActiveMs = _rng.NowMs();
        }

        await _eventBus.PublishRoomChangedAsync(room.RoomCode);
        return RoomSessionResult.Success(room.RoomCode, player.Id, player.Token);
    }

    public async Task SetConnectionStateAsync(string roomCode, string playerId, bool connected)
    {
        var room = _rooms.GetByCode(roomCode);
        if (room is null) return;

        bool changed = false;
        lock (room.SyncRoot)
        {
            var player = room.Players.FirstOrDefault(p => p.Id == playerId);
            if (player is not null && player.Connected != connected)
            {
                player.Connected = connected;
                changed = true;
            }
        }

        if (changed)
            await _eventBus.PublishRoomChangedAsync(roomCode);
    }

    public ClientGameStateDto? GetStateForPlayer(string roomCode, string playerId)
    {
        var room = _rooms.GetByCode(roomCode);
        if (room is null) return null;

        lock (room.SyncRoot)
        {
            if (room.Players.All(p => p.Id != playerId)) return null;
            return GameStateMapper.ToClientState(room, playerId);
        }
    }

    public Task<ActionResult> AddBotAsync(string roomCode, string requesterId) =>
        ExecuteOnRoomAsync(roomCode, room =>
        {
            var requester = room.Players.FirstOrDefault(p => p.Id == requesterId);
            if (requester is null || !requester.IsHost)
                return DomainResult.Fail("error.not_host");

            int botNum = 1;
            while (room.Players.Any(p => p.Name == $"Bot {botNum}")) botNum++;
            var (res, _) = _engine.AddPlayer(room, $"Bot {botNum}", isBot: true);
            return res;
        });

    public Task<ActionResult> RemovePlayerAsync(string roomCode, string requesterId, string targetId) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.RemoveLobbyPlayer(room, requesterId, targetId));

    public Task<ActionResult> SetTurnDurationAsync(string roomCode, string requesterId, int seconds) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.SetTurnDuration(room, requesterId, seconds));

    public Task<ActionResult> StartGameAsync(string roomCode, string requesterId) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.StartGame(room, requesterId));

    public Task<ActionResult> ResetToLobbyAsync(string roomCode, string requesterId) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.ResetToLobby(room, requesterId));

    public Task<ActionResult> NominateChancellorAsync(string roomCode, string playerId, string targetId) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.NominateChancellor(room, playerId, targetId));

    public Task<ActionResult> CastVoteAsync(string roomCode, string playerId, VoteChoice vote) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.CastVote(room, playerId, vote));

    public Task<ActionResult> PresidentDiscardAsync(string roomCode, string playerId, int index) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.PresidentDiscard(room, playerId, index));

    public Task<ActionResult> ChancellorEnactAsync(string roomCode, string playerId, int index) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.ChancellorEnact(room, playerId, index));

    public Task<ActionResult> ProposeVetoAsync(string roomCode, string playerId) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.ProposeVeto(room, playerId));

    public Task<ActionResult> RespondVetoAsync(string roomCode, string playerId, bool accept) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.RespondVeto(room, playerId, accept));

    public Task<ActionResult> ExecuteExecutiveChoiceAsync(string roomCode, string playerId, string? targetId = null) =>
        ExecuteOnRoomAsync(roomCode, room => _engine.ExecuteExecutiveChoice(room, playerId, targetId));

    public Task<ActionResult> SendChatAsync(string roomCode, string playerId, string text) =>
        ExecuteOnRoomAsync(roomCode, room =>
        {
            var sender = room.Players.FirstOrDefault(p => p.Id == playerId);
            if (sender is null) return DomainResult.Fail("error.player_not_found");

            var clean = text.Trim();
            if (clean.Length > 300) clean = clean[..300];
            if (string.IsNullOrEmpty(clean)) return DomainResult.Fail("error.invalid_message");

            room.Chat.Add(new ChatMessage
            {
                Id = _rng.NewId("chat_"),
                SenderId = sender.Id,
                SenderName = sender.Name,
                Text = clean,
                TimestampMs = _rng.NowMs()
            });
            if (room.Chat.Count > 150) room.Chat.RemoveAt(0);
            room.LastActiveMs = _rng.NowMs();
            return DomainResult.Ok();
        });

    public async Task ProcessPeriodicTickAsync()
    {
        var now = _rng.NowMs();
        foreach (var room in _rooms.GetAll())
        {
            bool changed = false;
            lock (room.SyncRoot)
            {
                if (room.Phase == GamePhase.VoteResult &&
                    room.VoteResultDeadlineMs is not null &&
                    now >= room.VoteResultDeadlineMs.Value)
                {
                    _engine.ResolveVoteResult(room);
                    changed = true;
                }
                else if (_engine.HandleTurnTimeout(room))
                {
                    changed = true;
                }
                else if (RunBotStepIfReady(room, now))
                {
                    changed = true;
                }

                bool anyConnectedHuman = room.Players.Any(p => !p.IsBot && p.Connected);
                if (!anyConnectedHuman && now - room.LastActiveMs > 4L * 60 * 60 * 1000)
                {
                    _rooms.Remove(room.RoomCode);
                    continue;
                }
            }

            if (changed)
            {
                await _eventBus.PublishRoomChangedAsync(room.RoomCode);
            }
        }
    }

    private bool RunBotStepIfReady(Room room, long now)
    {
        if (room.Phase is GamePhase.Lobby or GamePhase.GameOver or GamePhase.VoteResult)
            return false;
        if (!room.Players.Any(p => p.IsBot))
            return false;
        // Brief natural pause after last activity so humans see state transitions
        if (now - room.LastActiveMs < 850)
            return false;

        if (room.Phase == GamePhase.Nomination)
        {
            var pres = room.Players.FirstOrDefault(p => p.Id == room.PresidentId);
            if (pres?.IsBot == true)
            {
                var eligible = SecretHitlerEngine.GetEligibleChancellorIds(room);
                if (eligible.Count > 0)
                {
                    _engine.NominateChancellor(room, pres.Id, eligible[_rng.NextInt(eligible.Count)]);
                    return true;
                }
            }
        }
        else if (room.Phase == GamePhase.Voting)
        {
            bool anyVoted = false;
            foreach (var p in SecretHitlerEngine.GetAlivePlayers(room))
            {
                if (p.IsBot && !p.HasVoted)
                {
                    var vote = _rng.NextInt(100) < 72 ? VoteChoice.Ja : VoteChoice.Nein;
                    _engine.CastVote(room, p.Id, vote);
                    anyVoted = true;
                }
            }
            return anyVoted;
        }
        else if (room.Phase == GamePhase.LegislativePresident)
        {
            var pres = room.Players.FirstOrDefault(p => p.Id == room.PresidentId);
            if (pres?.IsBot == true && room.PresidentCards.Count > 0)
            {
                var prefer = pres.Party == Party.Liberal ? PolicyType.Liberal : PolicyType.Fascist;
                int discardIdx = room.PresidentCards.FindIndex(c => c != prefer);
                _engine.PresidentDiscard(room, pres.Id, discardIdx != -1 ? discardIdx : 0);
                return true;
            }
        }
        else if (room.Phase == GamePhase.LegislativeChancellor)
        {
            var chan = room.Players.FirstOrDefault(p => p.Id == room.ChancellorId);
            if (chan?.IsBot == true && room.ChancellorCards.Count > 0)
            {
                var prefer = chan.Party == Party.Liberal ? PolicyType.Liberal : PolicyType.Fascist;
                int enactIdx = room.ChancellorCards.FindIndex(c => c == prefer);
                _engine.ChancellorEnact(room, chan.Id, enactIdx != -1 ? enactIdx : 0);
                return true;
            }
        }
        else if (room.Phase == GamePhase.LegislativeVeto)
        {
            var pres = room.Players.FirstOrDefault(p => p.Id == room.PresidentId);
            if (pres?.IsBot == true)
            {
                _engine.RespondVeto(room, pres.Id, _rng.NextInt(2) == 0);
                return true;
            }
        }
        else if (room.Phase == GamePhase.ExecutiveAction)
        {
            var pres = room.Players.FirstOrDefault(p => p.Id == room.PresidentId);
            if (pres?.IsBot == true)
            {
                if (room.ExecutiveStep == ExecutiveStep.Reveal)
                {
                    _engine.ExecuteExecutiveChoice(room, pres.Id);
                    return true;
                }
                var candidates = SecretHitlerEngine.GetAlivePlayers(room)
                    .Where(p => p.Id != pres.Id && (room.PendingPower != ExecutivePower.Investigate || !p.WasInvestigated))
                    .ToList();
                if (candidates.Count > 0)
                {
                    _engine.ExecuteExecutiveChoice(room, pres.Id, candidates[_rng.NextInt(candidates.Count)].Id);
                    return true;
                }
            }
        }

        return false;
    }

    private async Task<ActionResult> ExecuteOnRoomAsync(string roomCode, Func<Room, DomainResult> action)
    {
        var room = _rooms.GetByCode(roomCode);
        if (room is null)
            return ActionResult.Failure("error.room_not_found");

        DomainResult res;
        lock (room.SyncRoot)
        {
            res = action(room);
        }

        if (!res.Success)
            return ActionResult.Failure(res.ErrorCode ?? "error.unknown");

        await _eventBus.PublishRoomChangedAsync(room.RoomCode);
        return ActionResult.Success();
    }
}
