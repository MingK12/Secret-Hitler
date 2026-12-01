using SecretHitler.Domain.Enums;

namespace SecretHitler.Domain.Entities;

public sealed class Player
{
    public string Id { get; init; } = string.Empty;
    public string? UserId { get; init; }
    public string Token { get; init; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsHost { get; set; }
    public bool IsBot { get; init; }
    public bool Connected { get; set; } = true;
    public bool Alive { get; set; } = true;
    public Role? Role { get; set; }
    public Party? Party { get; set; }
    public bool HasVoted { get; set; }
    public VoteChoice? CurrentVote { get; set; }
    public VoteChoice? LastVote { get; set; }
    public bool WasInvestigated { get; set; }
}
