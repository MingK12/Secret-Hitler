namespace SecretHitler.Domain.Enums;

public enum Party
{
    Liberal,
    Fascist
}

public enum Role
{
    Liberal,
    Fascist,
    Hitler
}

public enum PolicyType
{
    Liberal,
    Fascist
}

public enum VoteChoice
{
    Ja,
    Nein
}

public enum ExecutivePower
{
    None,
    Investigate,
    SpecialElection,
    PolicyPeek,
    Execution
}

public enum ExecutiveStep
{
    Choose,
    Reveal
}

public enum GamePhase
{
    Lobby,
    Nomination,
    Voting,
    VoteResult,
    LegislativePresident,
    LegislativeChancellor,
    LegislativeVeto,
    ExecutiveAction,
    GameOver
}

public enum WinReason
{
    LiberalPolicies,
    HitlerExecuted,
    FascistPolicies,
    HitlerChancellor
}

public enum LogType
{
    System,
    Election,
    Policy,
    Power,
    Veto,
    Chaos,
    GameOver
}
