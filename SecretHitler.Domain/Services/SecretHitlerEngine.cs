using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Enums;
using SecretHitler.Domain.Interfaces;

namespace SecretHitler.Domain.Services;

public sealed record DomainResult(bool Success, string? ErrorCode = null)
{
    public static DomainResult Ok() => new(true);
    public static DomainResult Fail(string errorCode) => new(false, errorCode);
}

public sealed class SecretHitlerEngine
{
    private readonly IRandomProvider _rng;

    public SecretHitlerEngine(IRandomProvider rng)
    {
        _rng = rng;
    }

    public List<T> Shuffle<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.NextInt(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    public static (int Liberal, int Fascist, int Hitler) GetRoleDistribution(int playerCount) => playerCount switch
    {
        5 => (3, 1, 1),
        6 => (4, 1, 1),
        7 => (4, 2, 1),
        8 => (5, 2, 1),
        9 => (5, 3, 1),
        10 => (6, 3, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(playerCount), "Player count must be between 5 and 10.")
    };

    public static ExecutivePower GetPowerForFascistSlot(int startingPlayerCount, int fascistSlot)
    {
        if (fascistSlot <= 0 || fascistSlot >= 6) return ExecutivePower.None;

        if (startingPlayerCount <= 6)
        {
            return fascistSlot switch
            {
                3 => ExecutivePower.PolicyPeek,
                4 or 5 => ExecutivePower.Execution,
                _ => ExecutivePower.None
            };
        }

        if (startingPlayerCount <= 8)
        {
            return fascistSlot switch
            {
                2 => ExecutivePower.Investigate,
                3 => ExecutivePower.SpecialElection,
                4 or 5 => ExecutivePower.Execution,
                _ => ExecutivePower.None
            };
        }

        return fascistSlot switch
        {
            1 or 2 => ExecutivePower.Investigate,
            3 => ExecutivePower.SpecialElection,
            4 or 5 => ExecutivePower.Execution,
            _ => ExecutivePower.None
        };
    }

    public (Room Room, Player Host) CreateRoom(string roomCode, string hostName, string? hostUserId = null)
    {
        var cleanName = hostName.Trim();
        if (cleanName.Length > 20) cleanName = cleanName[..20];
        if (string.IsNullOrEmpty(cleanName)) cleanName = "Anfitrião";

        var host = new Player
        {
            Id = _rng.NewId("p_"),
            UserId = hostUserId,
            Token = _rng.NewId("tok_"),
            Name = cleanName,
            IsHost = true,
            IsBot = false,
            Connected = true,
            Alive = true
        };

        var room = new Room
        {
            RoomCode = roomCode.ToUpperInvariant(),
            Phase = GamePhase.Lobby,
            Players = new List<Player> { host },
            LastActiveMs = _rng.NowMs()
        };

        AddLog(room, LogType.System, "log.room_created", new()
        {
            ["code"] = room.RoomCode,
            ["host"] = host.Name
        });

        return (room, host);
    }

    public void AddLog(Room room, LogType type, string key, Dictionary<string, string>? @params = null)
    {
        room.Logs.Add(new LogEntry
        {
            Id = _rng.NewId("log_"),
            TimestampMs = _rng.NowMs(),
            Type = type,
            Key = key,
            Params = @params ?? new()
        });
        if (room.Logs.Count > 200)
        {
            room.Logs.RemoveAt(0);
        }
    }

    public (DomainResult Result, Player? Player) AddPlayer(Room room, string name, bool isBot = false, string? userId = null)
    {
        if (room.Phase != GamePhase.Lobby)
            return (DomainResult.Fail("error.game_already_started"), null);

        if (room.Players.Count >= 10)
            return (DomainResult.Fail("error.room_full"), null);

        var cleanName = name.Trim();
        if (cleanName.Length > 20) cleanName = cleanName[..20];
        if (string.IsNullOrEmpty(cleanName))
            return (DomainResult.Fail("error.invalid_name"), null);

        if (room.Players.Any(p => p.Name.Equals(cleanName, StringComparison.OrdinalIgnoreCase)))
            return (DomainResult.Fail("error.name_taken"), null);

        var player = new Player
        {
            Id = _rng.NewId("p_"),
            UserId = userId,
            Token = _rng.NewId("tok_"),
            Name = cleanName,
            IsHost = false,
            IsBot = isBot,
            Connected = true,
            Alive = true
        };

        room.Players.Add(player);
        room.LastActiveMs = _rng.NowMs();
        AddLog(room, LogType.System, "log.player_joined", new() { ["name"] = player.Name });
        return (DomainResult.Ok(), player);
    }

    public DomainResult RemoveLobbyPlayer(Room room, string requesterId, string targetId)
    {
        if (room.Phase != GamePhase.Lobby)
            return DomainResult.Fail("error.game_already_started");

        var requester = room.Players.FirstOrDefault(p => p.Id == requesterId);
        if (requester is null || (!requester.IsHost && requesterId != targetId))
            return DomainResult.Fail("error.not_host");

        var idx = room.Players.FindIndex(p => p.Id == targetId);
        if (idx == -1) return DomainResult.Fail("error.player_not_found");

        var removed = room.Players[idx];
        room.Players.RemoveAt(idx);

        if (removed.IsHost && room.Players.Count > 0)
        {
            var nextHost = room.Players.FirstOrDefault(p => !p.IsBot) ?? room.Players[0];
            nextHost.IsHost = true;
        }

        room.LastActiveMs = _rng.NowMs();
        AddLog(room, LogType.System, "log.player_left", new() { ["name"] = removed.Name });
        return DomainResult.Ok();
    }

    public DomainResult SetTurnDuration(Room room, string requesterId, int seconds)
    {
        var requester = room.Players.FirstOrDefault(p => p.Id == requesterId);
        if (requester is null || !requester.IsHost)
            return DomainResult.Fail("error.not_host");

        if (room.Phase != GamePhase.Lobby)
            return DomainResult.Fail("error.game_already_started");

        int[] allowed = [0, 45, 60, 90, 120];
        room.TurnDurationSeconds = allowed.Contains(seconds) ? seconds : 0;
        room.LastActiveMs = _rng.NowMs();
        return DomainResult.Ok();
    }

    public DomainResult StartGame(Room room, string requesterId)
    {
        var requester = room.Players.FirstOrDefault(p => p.Id == requesterId);
        if (requester is null || !requester.IsHost)
            return DomainResult.Fail("error.not_host");

        if (room.Phase != GamePhase.Lobby && room.Phase != GamePhase.GameOver)
            return DomainResult.Fail("error.game_already_started");

        if (room.Players.Count < 5 || room.Players.Count > 10)
            return DomainResult.Fail("error.invalid_player_count");

        room.Players = Shuffle(room.Players);
        var (libCount, fasCount, hitCount) = GetRoleDistribution(room.Players.Count);

        var roles = Enumerable.Repeat(Role.Liberal, libCount)
            .Concat(Enumerable.Repeat(Role.Fascist, fasCount))
            .Concat(Enumerable.Repeat(Role.Hitler, hitCount));

        var shuffledRoles = Shuffle(roles);
        for (int i = 0; i < room.Players.Count; i++)
        {
            var p = room.Players[i];
            p.Role = shuffledRoles[i];
            p.Party = shuffledRoles[i] == Role.Liberal ? Party.Liberal : Party.Fascist;
            p.Alive = true;
            p.HasVoted = false;
            p.CurrentVote = null;
            p.LastVote = null;
            p.WasInvestigated = false;
        }

        room.StartingPlayerCount = room.Players.Count;
        room.Round = 1;
        room.RegularPresidentIndex = 0;
        room.PresidentIndex = 0;
        room.PresidentId = room.Players[0].Id;
        room.ChancellorId = null;
        room.NominatedChancellorId = null;
        room.LastPresidentId = null;
        room.LastChancellorId = null;
        room.LiberalPolicies = 0;
        room.FascistPolicies = 0;
        room.ElectionTracker = 0;

        room.DrawPile = Shuffle(
            Enumerable.Repeat(PolicyType.Liberal, 6).Concat(Enumerable.Repeat(PolicyType.Fascist, 11)));
        room.DiscardPile.Clear();
        room.PresidentCards.Clear();
        room.ChancellorCards.Clear();
        room.PeekCards.Clear();
        room.InvestigateResult = null;
        room.VetoUnlocked = false;
        room.VetoRejectedThisTurn = false;
        room.PendingPower = ExecutivePower.None;
        room.ExecutiveStep = null;
        room.SpecialElectionCallerId = null;
        room.Winner = null;
        room.WinReason = null;
        room.LastEnactedPolicy = null;
        room.LastVoteSummary = null;
        room.VoteResultDeadlineMs = null;
        room.Phase = GamePhase.Nomination;
        room.LastActiveMs = _rng.NowMs();

        AddLog(room, LogType.System, "log.game_started", new()
        {
            ["count"] = room.Players.Count.ToString(),
            ["president"] = room.Players[0].Name
        });

        UpdateDeadline(room);
        return DomainResult.Ok();
    }

    public DomainResult ResetToLobby(Room room, string requesterId)
    {
        var requester = room.Players.FirstOrDefault(p => p.Id == requesterId);
        if (requester is null || !requester.IsHost)
            return DomainResult.Fail("error.not_host");

        room.Phase = GamePhase.Lobby;
        room.Round = 0;
        room.StartingPlayerCount = 0;
        room.PresidentId = null;
        room.ChancellorId = null;
        room.NominatedChancellorId = null;
        room.LastPresidentId = null;
        room.LastChancellorId = null;
        room.LiberalPolicies = 0;
        room.FascistPolicies = 0;
        room.ElectionTracker = 0;
        room.DrawPile.Clear();
        room.DiscardPile.Clear();
        room.PresidentCards.Clear();
        room.ChancellorCards.Clear();
        room.PeekCards.Clear();
        room.InvestigateResult = null;
        room.VetoUnlocked = false;
        room.VetoRejectedThisTurn = false;
        room.PendingPower = ExecutivePower.None;
        room.ExecutiveStep = null;
        room.SpecialElectionCallerId = null;
        room.Winner = null;
        room.WinReason = null;
        room.TurnDeadlineMs = null;
        room.VoteResultDeadlineMs = null;
        room.LastEnactedPolicy = null;
        room.LastVoteSummary = null;

        foreach (var p in room.Players)
        {
            p.Alive = true;
            p.Role = null;
            p.Party = null;
            p.HasVoted = false;
            p.CurrentVote = null;
            p.LastVote = null;
            p.WasInvestigated = false;
        }

        room.LastActiveMs = _rng.NowMs();
        AddLog(room, LogType.System, "log.returned_to_lobby");
        return DomainResult.Ok();
    }

    public static List<Player> GetAlivePlayers(Room room) => room.Players.Where(p => p.Alive).ToList();

    public static List<string> GetEligibleChancellorIds(Room room)
    {
        var alive = GetAlivePlayers(room);
        int aliveCount = alive.Count;
        return alive
            .Where(p =>
                p.Id != room.PresidentId &&
                p.Id != room.LastChancellorId &&
                (aliveCount <= 5 || p.Id != room.LastPresidentId))
            .Select(p => p.Id)
            .ToList();
    }

    public void EnsureDrawPile(Room room, int minCards = 3)
    {
        if (room.DrawPile.Count < minCards)
        {
            var combined = room.DrawPile.Concat(room.DiscardPile);
            room.DrawPile = Shuffle(combined);
            room.DiscardPile.Clear();
            AddLog(room, LogType.System, "log.deck_reshuffled", new()
            {
                ["count"] = room.DrawPile.Count.ToString()
            });
        }
    }

    public DomainResult NominateChancellor(Room room, string playerId, string targetId)
    {
        if (room.Phase != GamePhase.Nomination)
            return DomainResult.Fail("error.invalid_phase");
        if (room.PresidentId != playerId)
            return DomainResult.Fail("error.not_president");

        var eligible = GetEligibleChancellorIds(room);
        if (!eligible.Contains(targetId))
            return DomainResult.Fail("error.ineligible_chancellor");

        var pres = room.Players.First(p => p.Id == playerId);
        var target = room.Players.First(p => p.Id == targetId);

        room.NominatedChancellorId = targetId;
        room.Phase = GamePhase.Voting;
        foreach (var p in room.Players)
        {
            p.HasVoted = false;
            p.CurrentVote = null;
        }

        room.LastActiveMs = _rng.NowMs();
        AddLog(room, LogType.Election, "log.nominated", new()
        {
            ["president"] = pres.Name,
            ["chancellor"] = target.Name
        });
        UpdateDeadline(room);
        return DomainResult.Ok();
    }

    public DomainResult CastVote(Room room, string playerId, VoteChoice vote)
    {
        if (room.Phase != GamePhase.Voting)
            return DomainResult.Fail("error.invalid_phase");

        var player = room.Players.FirstOrDefault(p => p.Id == playerId);
        if (player is null || !player.Alive)
            return DomainResult.Fail("error.cannot_vote");

        player.CurrentVote = vote;
        player.HasVoted = true;
        room.LastActiveMs = _rng.NowMs();

        if (GetAlivePlayers(room).All(p => p.HasVoted && p.CurrentVote is not null))
        {
            TallyVotes(room);
        }

        return DomainResult.Ok();
    }

    public void TallyVotes(Room room)
    {
        if (room.Phase != GamePhase.Voting) return;

        int jaCount = 0;
        int neinCount = 0;
        var votes = new Dictionary<string, VoteChoice>();

        foreach (var p in room.Players)
        {
            if (p.Alive)
            {
                var choice = p.CurrentVote ?? VoteChoice.Nein;
                votes[p.Id] = choice;
                p.LastVote = choice;
                if (choice == VoteChoice.Ja) jaCount++;
                else neinCount++;
            }
            else
            {
                p.LastVote = null;
            }
        }

        bool passed = jaCount > neinCount;
        var pres = room.Players.First(p => p.Id == room.PresidentId);
        var nom = room.Players.First(p => p.Id == room.NominatedChancellorId);

        room.LastVoteSummary = new VoteSummary
        {
            PresidentId = pres.Id,
            PresidentName = pres.Name,
            ChancellorId = nom.Id,
            ChancellorName = nom.Name,
            JaCount = jaCount,
            NeinCount = neinCount,
            Passed = passed,
            Votes = votes
        };

        AddLog(room, LogType.Election, passed ? "log.vote_passed" : "log.vote_failed", new()
        {
            ["president"] = pres.Name,
            ["chancellor"] = nom.Name,
            ["ja"] = jaCount.ToString(),
            ["nein"] = neinCount.ToString()
        });

        room.Phase = GamePhase.VoteResult;
        room.TurnDeadlineMs = null;
        room.VoteResultDeadlineMs = _rng.NowMs() + 3500;
    }

    public void ResolveVoteResult(Room room)
    {
        if (room.Phase != GamePhase.VoteResult || room.LastVoteSummary is null) return;
        room.VoteResultDeadlineMs = null;

        if (room.LastVoteSummary.Passed)
        {
            var nom = room.Players.First(p => p.Id == room.NominatedChancellorId);
            room.ChancellorId = nom.Id;
            room.NominatedChancellorId = null;
            room.LastPresidentId = room.PresidentId;
            room.LastChancellorId = room.ChancellorId;

            if (room.FascistPolicies >= 3)
            {
                if (nom.Role == Role.Hitler)
                {
                    FinishGame(room, Party.Fascist, WinReason.HitlerChancellor);
                    return;
                }
                AddLog(room, LogType.Election, "log.chancellor_not_hitler", new()
                {
                    ["chancellor"] = nom.Name
                });
            }

            EnsureDrawPile(room, 3);
            room.PresidentCards = room.DrawPile.Take(3).ToList();
            room.DrawPile.RemoveRange(0, 3);
            room.Phase = GamePhase.LegislativePresident;
            UpdateDeadline(room);
        }
        else
        {
            room.NominatedChancellorId = null;
            room.ElectionTracker++;
            if (room.ElectionTracker >= 3)
            {
                TriggerChaos(room);
            }
            else
            {
                AdvanceToNextPresident(room);
            }
        }
    }

    public DomainResult PresidentDiscard(Room room, string playerId, int discardIndex)
    {
        if (room.Phase != GamePhase.LegislativePresident)
            return DomainResult.Fail("error.invalid_phase");
        if (room.PresidentId != playerId)
            return DomainResult.Fail("error.not_president");
        if (discardIndex < 0 || discardIndex >= room.PresidentCards.Count)
            return DomainResult.Fail("error.invalid_card_index");

        var discarded = room.PresidentCards[discardIndex];
        room.PresidentCards.RemoveAt(discardIndex);
        room.DiscardPile.Add(discarded);
        room.ChancellorCards = room.PresidentCards.ToList();
        room.PresidentCards.Clear();
        room.Phase = GamePhase.LegislativeChancellor;
        room.LastActiveMs = _rng.NowMs();
        UpdateDeadline(room);
        return DomainResult.Ok();
    }

    public DomainResult ChancellorEnact(Room room, string playerId, int enactIndex)
    {
        if (room.Phase != GamePhase.LegislativeChancellor)
            return DomainResult.Fail("error.invalid_phase");
        if (room.ChancellorId != playerId)
            return DomainResult.Fail("error.not_chancellor");
        if (enactIndex < 0 || enactIndex >= room.ChancellorCards.Count)
            return DomainResult.Fail("error.invalid_card_index");

        var enacted = room.ChancellorCards[enactIndex];
        room.ChancellorCards.RemoveAt(enactIndex);
        if (room.ChancellorCards.Count > 0)
        {
            room.DiscardPile.AddRange(room.ChancellorCards);
            room.ChancellorCards.Clear();
        }

        room.LastActiveMs = _rng.NowMs();
        EnactPolicy(room, enacted, byChaos: false);
        return DomainResult.Ok();
    }

    public DomainResult ProposeVeto(Room room, string playerId)
    {
        if (room.Phase != GamePhase.LegislativeChancellor)
            return DomainResult.Fail("error.invalid_phase");
        if (room.ChancellorId != playerId)
            return DomainResult.Fail("error.not_chancellor");
        if (!room.VetoUnlocked || room.VetoRejectedThisTurn)
            return DomainResult.Fail("error.veto_not_available");

        var chan = room.Players.First(p => p.Id == playerId);
        room.Phase = GamePhase.LegislativeVeto;
        room.LastActiveMs = _rng.NowMs();
        AddLog(room, LogType.Veto, "log.veto_proposed", new() { ["chancellor"] = chan.Name });
        UpdateDeadline(room);
        return DomainResult.Ok();
    }

    public DomainResult RespondVeto(Room room, string playerId, bool accept)
    {
        if (room.Phase != GamePhase.LegislativeVeto)
            return DomainResult.Fail("error.invalid_phase");
        if (room.PresidentId != playerId)
            return DomainResult.Fail("error.not_president");

        var pres = room.Players.First(p => p.Id == playerId);
        room.LastActiveMs = _rng.NowMs();

        if (accept)
        {
            room.DiscardPile.AddRange(room.ChancellorCards);
            room.ChancellorCards.Clear();
            EnsureDrawPile(room, 3);
            room.ElectionTracker++;
            AddLog(room, LogType.Veto, "log.veto_accepted", new() { ["president"] = pres.Name });

            if (room.ElectionTracker >= 3)
            {
                TriggerChaos(room);
            }
            else
            {
                AdvanceToNextPresident(room);
            }
        }
        else
        {
            room.VetoRejectedThisTurn = true;
            room.Phase = GamePhase.LegislativeChancellor;
            AddLog(room, LogType.Veto, "log.veto_rejected", new() { ["president"] = pres.Name });
            UpdateDeadline(room);
        }

        return DomainResult.Ok();
    }

    public DomainResult ExecuteExecutiveChoice(Room room, string playerId, string? targetId = null)
    {
        if (room.Phase != GamePhase.ExecutiveAction)
            return DomainResult.Fail("error.invalid_phase");
        if (room.PresidentId != playerId)
            return DomainResult.Fail("error.not_president");

        var pres = room.Players.First(p => p.Id == playerId);
        room.LastActiveMs = _rng.NowMs();

        if (room.ExecutiveStep == ExecutiveStep.Reveal)
        {
            if (room.PendingPower == ExecutivePower.PolicyPeek)
            {
                room.PeekCards.Clear();
                EnsureDrawPile(room, 3);
                AdvanceToNextPresident(room);
                return DomainResult.Ok();
            }
            if (room.PendingPower == ExecutivePower.Investigate)
            {
                room.InvestigateResult = null;
                EnsureDrawPile(room, 3);
                AdvanceToNextPresident(room);
                return DomainResult.Ok();
            }
        }

        if (string.IsNullOrEmpty(targetId))
            return DomainResult.Fail("error.invalid_target");

        var target = room.Players.FirstOrDefault(p => p.Id == targetId);
        if (target is null || !target.Alive || target.Id == pres.Id)
            return DomainResult.Fail("error.invalid_target");

        if (room.PendingPower == ExecutivePower.Investigate)
        {
            if (target.WasInvestigated)
                return DomainResult.Fail("error.already_investigated");

            target.WasInvestigated = true;
            room.InvestigateResult = new InvestigateResult
            {
                TargetId = target.Id,
                TargetName = target.Name,
                Party = target.Party!.Value
            };
            room.ExecutiveStep = ExecutiveStep.Reveal;
            AddLog(room, LogType.Power, "log.power_investigated", new()
            {
                ["president"] = pres.Name,
                ["target"] = target.Name
            });
            UpdateDeadline(room);
            return DomainResult.Ok();
        }

        if (room.PendingPower == ExecutivePower.SpecialElection)
        {
            room.SpecialElectionCallerId = pres.Id;
            int targetIdx = room.Players.FindIndex(p => p.Id == target.Id);
            room.PresidentIndex = targetIdx;
            room.PresidentId = target.Id;
            room.ChancellorId = null;
            room.NominatedChancellorId = null;
            room.VetoRejectedThisTurn = false;
            room.PendingPower = ExecutivePower.None;
            room.ExecutiveStep = null;
            room.Round++;
            room.Phase = GamePhase.Nomination;
            foreach (var p in room.Players)
            {
                p.HasVoted = false;
                p.CurrentVote = null;
            }
            AddLog(room, LogType.Power, "log.power_special_election", new()
            {
                ["president"] = pres.Name,
                ["target"] = target.Name
            });
            EnsureDrawPile(room, 3);
            UpdateDeadline(room);
            return DomainResult.Ok();
        }

        if (room.PendingPower == ExecutivePower.Execution)
        {
            target.Alive = false;
            AddLog(room, LogType.Power, "log.power_executed", new()
            {
                ["president"] = pres.Name,
                ["target"] = target.Name
            });

            if (target.Role == Role.Hitler)
            {
                FinishGame(room, Party.Liberal, WinReason.HitlerExecuted);
                return DomainResult.Ok();
            }

            EnsureDrawPile(room, 3);
            AdvanceToNextPresident(room);
            return DomainResult.Ok();
        }

        return DomainResult.Fail("error.invalid_power");
    }

    public bool HandleTurnTimeout(Room room)
    {
        if (room.TurnDeadlineMs is null || _rng.NowMs() < room.TurnDeadlineMs.Value)
            return false;

        if (room.Phase == GamePhase.Nomination && room.PresidentId is not null)
        {
            var eligible = GetEligibleChancellorIds(room);
            if (eligible.Count > 0)
            {
                var pick = eligible[_rng.NextInt(eligible.Count)];
                NominateChancellor(room, room.PresidentId, pick);
                return true;
            }
        }
        else if (room.Phase == GamePhase.Voting)
        {
            foreach (var p in GetAlivePlayers(room).Where(p => !p.HasVoted))
            {
                p.CurrentVote = VoteChoice.Nein;
                p.HasVoted = true;
            }
            TallyVotes(room);
            return true;
        }
        else if (room.Phase == GamePhase.LegislativePresident && room.PresidentId is not null)
        {
            PresidentDiscard(room, room.PresidentId, 0);
            return true;
        }
        else if (room.Phase == GamePhase.LegislativeChancellor && room.ChancellorId is not null)
        {
            ChancellorEnact(room, room.ChancellorId, 0);
            return true;
        }
        else if (room.Phase == GamePhase.LegislativeVeto && room.PresidentId is not null)
        {
            RespondVeto(room, room.PresidentId, false);
            return true;
        }
        else if (room.Phase == GamePhase.ExecutiveAction && room.PresidentId is not null)
        {
            if (room.ExecutiveStep == ExecutiveStep.Reveal)
            {
                ExecuteExecutiveChoice(room, room.PresidentId);
                return true;
            }
            var candidates = GetAlivePlayers(room).Where(p =>
                p.Id != room.PresidentId &&
                (room.PendingPower != ExecutivePower.Investigate || !p.WasInvestigated)).ToList();
            if (candidates.Count > 0)
            {
                var pick = candidates[_rng.NextInt(candidates.Count)];
                ExecuteExecutiveChoice(room, room.PresidentId, pick.Id);
                return true;
            }
        }

        return false;
    }

    private void EnactPolicy(Room room, PolicyType policy, bool byChaos)
    {
        if (policy == PolicyType.Liberal) room.LiberalPolicies++;
        else room.FascistPolicies++;

        room.ElectionTracker = 0;
        room.LastEnactedPolicy = new LastEnactedPolicy
        {
            Policy = policy,
            ByChaos = byChaos,
            Round = room.Round
        };

        AddLog(room, byChaos ? LogType.Chaos : LogType.Policy,
            byChaos ? "log.chaos_enacted" : "log.policy_enacted",
            new() { ["policy"] = policy.ToString().ToLowerInvariant() });

        if (room.LiberalPolicies >= 5)
        {
            FinishGame(room, Party.Liberal, WinReason.LiberalPolicies);
            return;
        }
        if (room.FascistPolicies >= 6)
        {
            FinishGame(room, Party.Fascist, WinReason.FascistPolicies);
            return;
        }

        if (policy == PolicyType.Fascist && room.FascistPolicies == 5)
        {
            room.VetoUnlocked = true;
            AddLog(room, LogType.Power, "log.veto_unlocked");
        }

        if (!byChaos && policy == PolicyType.Fascist)
        {
            var power = GetPowerForFascistSlot(room.StartingPlayerCount, room.FascistPolicies);
            if (power != ExecutivePower.None)
            {
                room.PendingPower = power;
                room.Phase = GamePhase.ExecutiveAction;
                if (power == ExecutivePower.PolicyPeek)
                {
                    EnsureDrawPile(room, 3);
                    room.PeekCards = room.DrawPile.Take(3).ToList();
                    room.ExecutiveStep = ExecutiveStep.Reveal;
                    var pres = room.Players.FirstOrDefault(p => p.Id == room.PresidentId);
                    AddLog(room, LogType.Power, "log.power_policy_peek", new()
                    {
                        ["president"] = pres?.Name ?? ""
                    });
                }
                else
                {
                    room.ExecutiveStep = ExecutiveStep.Choose;
                }
                UpdateDeadline(room);
                return;
            }
        }

        EnsureDrawPile(room, 3);
        AdvanceToNextPresident(room);
    }

    private void TriggerChaos(Room room)
    {
        EnsureDrawPile(room, 1);
        var topPolicy = room.DrawPile[0];
        room.DrawPile.RemoveAt(0);
        room.LastPresidentId = null;
        room.LastChancellorId = null;
        AddLog(room, LogType.Chaos, "log.chaos_triggered");
        EnactPolicy(room, topPolicy, byChaos: true);
        if (room.Phase != GamePhase.GameOver)
        {
            EnsureDrawPile(room, 3);
        }
    }

    private void AdvanceToNextPresident(Room room)
    {
        int total = room.Players.Count;
        int nextIdx = (room.RegularPresidentIndex + 1) % total;
        for (int i = 0; i < total; i++)
        {
            if (room.Players[nextIdx].Alive) break;
            nextIdx = (nextIdx + 1) % total;
        }

        room.RegularPresidentIndex = nextIdx;
        room.PresidentIndex = nextIdx;
        room.PresidentId = room.Players[nextIdx].Id;
        room.ChancellorId = null;
        room.NominatedChancellorId = null;
        room.SpecialElectionCallerId = null;
        room.VetoRejectedThisTurn = false;
        room.PendingPower = ExecutivePower.None;
        room.ExecutiveStep = null;
        room.PresidentCards.Clear();
        room.ChancellorCards.Clear();
        room.PeekCards.Clear();
        room.InvestigateResult = null;
        room.Round++;
        room.Phase = GamePhase.Nomination;

        foreach (var p in room.Players)
        {
            p.HasVoted = false;
            p.CurrentVote = null;
        }
        UpdateDeadline(room);
    }

    private void FinishGame(Room room, Party winner, WinReason reason)
    {
        room.Winner = winner;
        room.WinReason = reason;
        room.Phase = GamePhase.GameOver;
        room.TurnDeadlineMs = null;
        room.VoteResultDeadlineMs = null;
        room.PresidentCards.Clear();
        room.ChancellorCards.Clear();
        room.PeekCards.Clear();
        room.InvestigateResult = null;

        var key = reason switch
        {
            WinReason.LiberalPolicies => "log.win_liberal_policies",
            WinReason.HitlerExecuted => "log.win_hitler_executed",
            WinReason.FascistPolicies => "log.win_fascist_policies",
            WinReason.HitlerChancellor => "log.win_hitler_chancellor",
            _ => "log.gameover"
        };
        AddLog(room, LogType.GameOver, key);
    }

    private void UpdateDeadline(Room room)
    {
        if (room.TurnDurationSeconds > 0 &&
            room.Phase is GamePhase.Nomination
                or GamePhase.Voting
                or GamePhase.LegislativePresident
                or GamePhase.LegislativeChancellor
                or GamePhase.LegislativeVeto
                or GamePhase.ExecutiveAction)
        {
            room.TurnDeadlineMs = _rng.NowMs() + room.TurnDurationSeconds * 1000L;
        }
        else
        {
            room.TurnDeadlineMs = null;
        }
    }
}
