using SecretHitler.Application.DTOs;
using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Enums;

namespace SecretHitler.Application.Mappers;

public static class GameStateMapper
{
    public static ClientGameStateDto ToClientState(Room room, string viewerId)
    {
        var viewer = room.Players.FirstOrDefault(p => p.Id == viewerId);

        var publicPlayers = room.Players.Select(p => new PublicPlayerDto(
            p.Id,
            p.Name,
            p.IsHost,
            p.IsBot,
            p.Connected,
            p.Alive,
            p.HasVoted,
            room.Phase == GamePhase.Voting ? null : p.LastVote,
            p.WasInvestigated
        )).ToList();

        var knownAllies = new List<KnownAllyDto>();
        if (viewer?.Role is not null && room.Phase != GamePhase.Lobby)
        {
            if (viewer.Role == Role.Fascist)
            {
                foreach (var p in room.Players)
                {
                    if (p.Id != viewer.Id && (p.Role == Role.Fascist || p.Role == Role.Hitler))
                    {
                        knownAllies.Add(new KnownAllyDto(p.Id, p.Name, p.Role.Value));
                    }
                }
            }
            else if (viewer.Role == Role.Hitler && room.StartingPlayerCount <= 6)
            {
                foreach (var p in room.Players)
                {
                    if (p.Id != viewer.Id && p.Role == Role.Fascist)
                    {
                        knownAllies.Add(new KnownAllyDto(p.Id, p.Name, p.Role.Value));
                    }
                }
            }
        }

        Dictionary<string, RevealedRoleDto>? revealedRoles = null;
        if (room.Phase == GamePhase.GameOver)
        {
            revealedRoles = new Dictionary<string, RevealedRoleDto>();
            foreach (var p in room.Players)
            {
                if (p.Role is not null && p.Party is not null)
                {
                    revealedRoles[p.Id] = new RevealedRoleDto(p.Role.Value, p.Party.Value);
                }
            }
        }

        var self = new PrivatePlayerStateDto(
            viewerId,
            viewer?.Role,
            viewer?.Party,
            knownAllies,
            room.Phase == GamePhase.LegislativePresident && room.PresidentId == viewerId
                ? room.PresidentCards.ToList()
                : null,
            room.Phase == GamePhase.LegislativeChancellor && room.ChancellorId == viewerId
                ? room.ChancellorCards.ToList()
                : null,
            room.Phase == GamePhase.ExecutiveAction &&
            room.PendingPower == ExecutivePower.PolicyPeek &&
            room.ExecutiveStep == ExecutiveStep.Reveal &&
            room.PresidentId == viewerId
                ? room.PeekCards.ToList()
                : null,
            room.Phase == GamePhase.ExecutiveAction &&
            room.PendingPower == ExecutivePower.Investigate &&
            room.ExecutiveStep == ExecutiveStep.Reveal &&
            room.PresidentId == viewerId
                ? room.InvestigateResult
                : null
        );

        return new ClientGameStateDto(
            room.RoomCode,
            room.Phase,
            room.Round,
            publicPlayers,
            room.PresidentId,
            room.ChancellorId,
            room.NominatedChancellorId,
            room.LastPresidentId,
            room.LastChancellorId,
            room.LiberalPolicies,
            room.FascistPolicies,
            room.ElectionTracker,
            room.DrawPile.Count,
            room.DiscardPile.Count,
            room.VetoUnlocked,
            room.VetoRejectedThisTurn,
            room.PendingPower,
            room.ExecutiveStep,
            room.SpecialElectionCallerId,
            room.Winner,
            room.WinReason,
            room.TurnDurationSeconds,
            room.TurnDeadlineMs,
            room.LastEnactedPolicy,
            room.LastVoteSummary,
            revealedRoles,
            room.Logs.ToList(),
            room.Chat.ToList(),
            self
        );
    }
}
