using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Enums;

namespace SecretHitler.Application.DTOs;

public sealed record ActionResult(bool Ok, string? ErrorCode = null)
{
    public static ActionResult Success() => new(true);
    public static ActionResult Failure(string errorCode) => new(false, errorCode);
}

public sealed record RoomSessionResult(
    bool Ok,
    string? ErrorCode = null,
    string? RoomCode = null,
    string? PlayerId = null,
    string? Token = null)
{
    public static RoomSessionResult Success(string roomCode, string playerId, string token) =>
        new(true, null, roomCode, playerId, token);

    public static RoomSessionResult Failure(string errorCode) =>
        new(false, errorCode);
}

public sealed record PublicPlayerDto(
    string Id,
    string Name,
    bool IsHost,
    bool IsBot,
    bool Connected,
    bool Alive,
    bool HasVoted,
    VoteChoice? LastVote,
    bool WasInvestigated);

public sealed record KnownAllyDto(string Id, string Name, Role Role);

public sealed record RevealedRoleDto(Role Role, Party Party);

public sealed record PrivatePlayerStateDto(
    string PlayerId,
    Role? Role,
    Party? Party,
    IReadOnlyList<KnownAllyDto> KnownAllies,
    IReadOnlyList<PolicyType>? PresidentCards,
    IReadOnlyList<PolicyType>? ChancellorCards,
    IReadOnlyList<PolicyType>? PeekCards,
    InvestigateResult? InvestigateResult);

public sealed record ClientGameStateDto(
    string RoomCode,
    GamePhase Phase,
    int Round,
    IReadOnlyList<PublicPlayerDto> Players,
    string? PresidentId,
    string? ChancellorId,
    string? NominatedChancellorId,
    string? LastPresidentId,
    string? LastChancellorId,
    int LiberalPolicies,
    int FascistPolicies,
    int ElectionTracker,
    int DrawPileCount,
    int DiscardPileCount,
    bool VetoUnlocked,
    bool VetoRejectedThisTurn,
    ExecutivePower PendingPower,
    ExecutiveStep? ExecutiveStep,
    string? SpecialElectionCallerId,
    Party? Winner,
    WinReason? WinReason,
    int TurnDurationSeconds,
    long? TurnDeadlineMs,
    LastEnactedPolicy? LastEnactedPolicy,
    VoteSummary? LastVoteSummary,
    IReadOnlyDictionary<string, RevealedRoleDto>? RevealedRoles,
    IReadOnlyList<LogEntry> Logs,
    IReadOnlyList<ChatMessage> Chat,
    PrivatePlayerStateDto Self);
