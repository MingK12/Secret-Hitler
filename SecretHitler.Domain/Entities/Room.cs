using SecretHitler.Domain.Enums;

namespace SecretHitler.Domain.Entities;

public sealed class LogEntry
{
    public string Id { get; init; } = string.Empty;
    public long TimestampMs { get; init; }
    public LogType Type { get; init; }
    public string Key { get; init; } = string.Empty;
    public Dictionary<string, string> Params { get; init; } = new();
}

public sealed class ChatMessage
{
    public string Id { get; init; } = string.Empty;
    public string SenderId { get; init; } = string.Empty;
    public string SenderName { get; init; } = string.Empty;
    public string Text { get; init; } = string.Empty;
    public long TimestampMs { get; init; }
}

public sealed class VoteSummary
{
    public string PresidentId { get; init; } = string.Empty;
    public string PresidentName { get; init; } = string.Empty;
    public string ChancellorId { get; init; } = string.Empty;
    public string ChancellorName { get; init; } = string.Empty;
    public int JaCount { get; init; }
    public int NeinCount { get; init; }
    public bool Passed { get; init; }
    public Dictionary<string, VoteChoice> Votes { get; init; } = new();
}

public sealed class InvestigateResult
{
    public string TargetId { get; init; } = string.Empty;
    public string TargetName { get; init; } = string.Empty;
    public Party Party { get; init; }
}

public sealed class LastEnactedPolicy
{
    public PolicyType Policy { get; init; }
    public bool ByChaos { get; init; }
    public int Round { get; init; }
}

public sealed class Room
{
    public object SyncRoot { get; } = new();

    public string RoomCode { get; init; } = string.Empty;
    public GamePhase Phase { get; set; } = GamePhase.Lobby;
    public int Round { get; set; }
    public int StartingPlayerCount { get; set; }
    public List<Player> Players { get; set; } = new();

    public int RegularPresidentIndex { get; set; }
    public int PresidentIndex { get; set; }
    public string? PresidentId { get; set; }
    public string? ChancellorId { get; set; }
    public string? NominatedChancellorId { get; set; }
    public string? LastPresidentId { get; set; }
    public string? LastChancellorId { get; set; }

    public int LiberalPolicies { get; set; }
    public int FascistPolicies { get; set; }
    public int ElectionTracker { get; set; }

    public List<PolicyType> DrawPile { get; set; } = new();
    public List<PolicyType> DiscardPile { get; set; } = new();
    public List<PolicyType> PresidentCards { get; set; } = new();
    public List<PolicyType> ChancellorCards { get; set; } = new();
    public List<PolicyType> PeekCards { get; set; } = new();
    public InvestigateResult? InvestigateResult { get; set; }

    public bool VetoUnlocked { get; set; }
    public bool VetoRejectedThisTurn { get; set; }
    public ExecutivePower PendingPower { get; set; } = ExecutivePower.None;
    public ExecutiveStep? ExecutiveStep { get; set; }
    public string? SpecialElectionCallerId { get; set; }

    public Party? Winner { get; set; }
    public WinReason? WinReason { get; set; }

    public int TurnDurationSeconds { get; set; }
    public long? TurnDeadlineMs { get; set; }
    public long? VoteResultDeadlineMs { get; set; }
    public long LastActiveMs { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public LastEnactedPolicy? LastEnactedPolicy { get; set; }
    public VoteSummary? LastVoteSummary { get; set; }
    public List<LogEntry> Logs { get; } = new();
    public List<ChatMessage> Chat { get; } = new();
}
