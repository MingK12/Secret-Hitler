using SecretHitler.Application.Mappers;
using SecretHitler.Domain.Enums;
using SecretHitler.Domain.Interfaces;
using SecretHitler.Domain.Services;
using Xunit;

namespace SecretHitler.Tests;

internal sealed class FakeRandomProvider : IRandomProvider
{
    private int _counter;
    public long CurrentTimeMs { get; set; } = 1_000_000;

    public int NextInt(int maxExclusive)
    {
        _counter++;
        return _counter % maxExclusive;
    }

    public string NewId(string prefix = "") => $"{prefix}{++_counter}";
    public long NowMs() => CurrentTimeMs;
}

public sealed class SecretHitlerEngineTests
{
    private static (SecretHitlerEngine Engine, Domain.Entities.Room Room, FakeRandomProvider Rng) SetupStartedRoom(int count = 5)
    {
        var rng = new FakeRandomProvider();
        var engine = new SecretHitlerEngine(rng);
        var (room, host) = engine.CreateRoom("ABCD", "Player1");
        for (int i = 2; i <= count; i++)
        {
            engine.AddPlayer(room, $"Player{i}");
        }
        var res = engine.StartGame(room, host.Id);
        Assert.True(res.Success);
        return (engine, room, rng);
    }

    [Fact]
    public void AssignsExactRoleCountsAndKnowledgeRules()
    {
        Assert.Equal((3, 1, 1), SecretHitlerEngine.GetRoleDistribution(5));
        Assert.Equal((4, 2, 1), SecretHitlerEngine.GetRoleDistribution(7));
        Assert.Equal((6, 3, 1), SecretHitlerEngine.GetRoleDistribution(10));

        var (_, room5, _) = SetupStartedRoom(5);
        var hitler5 = room5.Players.First(p => p.Role == Role.Hitler);
        var view5 = GameStateMapper.ToClientState(room5, hitler5.Id);
        Assert.Single(view5.Self.KnownAllies);
        Assert.Equal(Role.Fascist, view5.Self.KnownAllies[0].Role);

        var (_, room7, _) = SetupStartedRoom(7);
        var hitler7 = room7.Players.First(p => p.Role == Role.Hitler);
        var view7 = GameStateMapper.ToClientState(room7, hitler7.Id);
        Assert.Empty(view7.Self.KnownAllies);

        var fascist7 = room7.Players.First(p => p.Role == Role.Fascist);
        var fView7 = GameStateMapper.ToClientState(room7, fascist7.Id);
        Assert.Equal(2, fView7.Self.KnownAllies.Count);
    }

    [Fact]
    public void NeverLeaksHiddenCardsOrRolesDuringPlay()
    {
        var (engine, room, _) = SetupStartedRoom(5);
        var pres = room.Players.First(p => p.Id == room.PresidentId);
        var other = room.Players.First(p => p.Id != pres.Id);

        engine.NominateChancellor(room, pres.Id, other.Id);
        foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Ja);
        engine.ResolveVoteResult(room);

        Assert.Equal(GamePhase.LegislativePresident, room.Phase);
        var presView = GameStateMapper.ToClientState(room, pres.Id);
        var otherView = GameStateMapper.ToClientState(room, other.Id);

        Assert.NotNull(presView.Self.PresidentCards);
        Assert.Equal(3, presView.Self.PresidentCards!.Count);
        Assert.Null(otherView.Self.PresidentCards);
        Assert.Null(otherView.RevealedRoles);
    }

    [Fact]
    public void EnforcesTermLimitsAndClearsOnChaos()
    {
        var (engine, room, _) = SetupStartedRoom(6);
        var p0 = room.Players[0];
        var p1 = room.Players[1];

        engine.NominateChancellor(room, p0.Id, p1.Id);
        foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Ja);
        engine.ResolveVoteResult(room);
        engine.PresidentDiscard(room, p0.Id, 0);
        engine.ChancellorEnact(room, p1.Id, 0);

        Assert.Equal(p0.Id, room.LastPresidentId);
        Assert.Equal(p1.Id, room.LastChancellorId);

        var eligible = SecretHitlerEngine.GetEligibleChancellorIds(room);
        Assert.DoesNotContain(p0.Id, eligible);
        Assert.DoesNotContain(p1.Id, eligible);

        for (int i = 0; i < 3; i++)
        {
            var currPres = room.Players.First(p => p.Id == room.PresidentId);
            var cand = SecretHitlerEngine.GetEligibleChancellorIds(room)[0];
            engine.NominateChancellor(room, currPres.Id, cand);
            foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Nein);
            engine.ResolveVoteResult(room);
        }

        Assert.Equal(0, room.ElectionTracker);
        Assert.Null(room.LastPresidentId);
        Assert.Null(room.LastChancellorId);
        Assert.Equal(2, room.LiberalPolicies + room.FascistPolicies);
    }

    [Fact]
    public void AllowsHitlerChancellorWinAfterThreeFascistPolicies()
    {
        var (engine, room, _) = SetupStartedRoom(5);
        room.FascistPolicies = 3;
        var pres = room.Players.First(p => p.Id == room.PresidentId);
        var hitler = room.Players.First(p => p.Role == Role.Hitler);
        if (hitler.Id == pres.Id)
        {
            pres.Role = Role.Liberal;
            pres.Party = Party.Liberal;
            hitler = room.Players.First(p => p.Id != pres.Id);
            hitler.Role = Role.Hitler;
            hitler.Party = Party.Fascist;
        }

        engine.NominateChancellor(room, pres.Id, hitler.Id);
        foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Ja);
        engine.ResolveVoteResult(room);

        Assert.Equal(GamePhase.GameOver, room.Phase);
        Assert.Equal(Party.Fascist, room.Winner);
        Assert.Equal(WinReason.HitlerChancellor, room.WinReason);
    }

    [Fact]
    public void HandlesVetoRejectAndAccept()
    {
        var (engine, room, _) = SetupStartedRoom(5);
        room.FascistPolicies = 5;
        room.VetoUnlocked = true;

        var pres = room.Players.First(p => p.Id == room.PresidentId);
        var chan = room.Players.First(p => p.Id != pres.Id && p.Role != Role.Hitler);

        engine.NominateChancellor(room, pres.Id, chan.Id);
        foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Ja);
        engine.ResolveVoteResult(room);
        engine.PresidentDiscard(room, pres.Id, 0);

        Assert.True(engine.ProposeVeto(room, chan.Id).Success);
        Assert.Equal(GamePhase.LegislativeVeto, room.Phase);

        engine.RespondVeto(room, pres.Id, accept: false);
        Assert.Equal(GamePhase.LegislativeChancellor, room.Phase);
        Assert.Equal("error.veto_not_available", engine.ProposeVeto(room, chan.Id).ErrorCode);

        // Next round accept veto
        engine.ChancellorEnact(room, chan.Id, 0);
        if (room.Phase == GamePhase.ExecutiveAction)
        {
            var t = room.Players.First(p => p.Alive && p.Id != room.PresidentId && p.Role != Role.Hitler);
            engine.ExecuteExecutiveChoice(room, room.PresidentId!, t.Id);
        }
        if (room.Phase == GamePhase.Nomination)
        {
            var pres2 = room.Players.First(p => p.Id == room.PresidentId);
            var chan2 = room.Players.First(p => SecretHitlerEngine.GetEligibleChancellorIds(room).Contains(p.Id) && p.Role != Role.Hitler);
            engine.NominateChancellor(room, pres2.Id, chan2.Id);
            foreach (var p in room.Players.Where(x => x.Alive)) engine.CastVote(room, p.Id, VoteChoice.Ja);
            engine.ResolveVoteResult(room);
            engine.PresidentDiscard(room, pres2.Id, 0);
            engine.ProposeVeto(room, chan2.Id);
            int before = room.ElectionTracker;
            engine.RespondVeto(room, pres2.Id, accept: true);
            Assert.Equal(before + 1, room.ElectionTracker);
        }
    }

    [Fact]
    public void ResumesRegularRotationAfterSpecialElection()
    {
        var (engine, room, _) = SetupStartedRoom(7);
        var p0 = room.Players[0];
        var p4 = room.Players[4];

        room.Phase = GamePhase.ExecutiveAction;
        room.PendingPower = ExecutivePower.SpecialElection;
        room.ExecutiveStep = ExecutiveStep.Choose;

        engine.ExecuteExecutiveChoice(room, p0.Id, p4.Id);
        Assert.Equal(p4.Id, room.PresidentId);
        Assert.Equal(GamePhase.Nomination, room.Phase);

        var cand = SecretHitlerEngine.GetEligibleChancellorIds(room)[0];
        engine.NominateChancellor(room, p4.Id, cand);
        foreach (var p in room.Players) engine.CastVote(room, p.Id, VoteChoice.Nein);
        engine.ResolveVoteResult(room);

        Assert.Equal(room.Players[1].Id, room.PresidentId);
    }
}
