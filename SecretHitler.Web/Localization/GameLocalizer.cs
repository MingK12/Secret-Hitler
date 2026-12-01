using SecretHitler.Domain.Entities;
using SecretHitler.Domain.Enums;

namespace SecretHitler.Web.Localization;

public static class GameLocalizer
{
    public static string T(string lang, string key)
    {
        bool pt = lang != "en";
        return key switch
        {
            "appTitle" => "SECRET HITLER",
            "subtitle" => pt ? "Jogo de Dedução Social Online (.NET Clean Architecture + MVVM)" : "Online Social Deduction Game (.NET Clean Architecture + MVVM)",
            "createRoom" => pt ? "Criar Sala" : "Create Room",
            "joinRoom" => pt ? "Entrar numa Sala" : "Join Room",
            "yourName" => pt ? "O teu nome" : "Your Name",
            "namePlaceholder" => pt ? "Ex: Gonçalo" : "e.g. Alex",
            "roomCode" => pt ? "Código da Sala" : "Room Code",
            "roomCodePlaceholder" => pt ? "Ex: AB12" : "e.g. AB12",
            "createBtn" => pt ? "Criar Nova Sala" : "Create New Room",
            "joinBtn" => pt ? "Entrar na Sala" : "Join Room",
            "reconnecting" => pt ? "A reconectar à tua partida..." : "Reconnecting to your game...",
            "copyLink" => pt ? "Copiar Convite" : "Copy Invite",
            "copied" => pt ? "Copiado!" : "Copied!",
            "leaveRoom" => pt ? "Sair" : "Leave",
            "lobbyTitle" => pt ? "Sala de Espera" : "Waiting Lobby",
            "playersCount" => pt ? "Jogadores" : "Players",
            "needPlayers" => pt ? "São necessários entre 5 e 10 jogadores para começar." : "5 to 10 players are required to start.",
            "addBot" => pt ? "+ Bot (Teste)" : "+ Test Bot",
            "startGame" => pt ? "Iniciar Partida" : "Start Game",
            "waitingHost" => pt ? "À espera que o anfitrião inicie o jogo..." : "Waiting for the host to start the game...",
            "turnTimer" => pt ? "Temporizador por turno" : "Turn Timer",
            "timerOff" => pt ? "Desligado" : "Off",
            "seconds" => pt ? "segundos" : "seconds",
            "kick" => pt ? "Remover" : "Kick",
            "bot" => "Bot",
            "offline" => pt ? "Desligado" : "Offline",
            "dead" => pt ? "Executado" : "Executed",
            "round" => pt ? "Ronda" : "Round",
            "drawPile" => pt ? "Baralho" : "Draw Pile",
            "discardPile" => pt ? "Descarte" : "Discard",
            "liberalTrack" => pt ? "Leis Liberais" : "Liberal Policies",
            "fascistTrack" => pt ? "Leis Fascistas" : "Fascist Policies",
            "electionTracker" => pt ? "Contador de Eleições" : "Election Tracker",
            "chaosWarning" => pt ? "3 eleições falhadas seguidas promulgam a carta do topo!" : "3 failed elections in a row enact the top policy card!",
            "vetoUnlocked" => pt ? "Poder de Veto Desbloqueado" : "Veto Power Unlocked",
            "president" => pt ? "Presidente" : "President",
            "chancellor" => pt ? "Chanceler" : "Chancellor",
            "candidate" => pt ? "Candidato" : "Candidate",
            "termLimited" => pt ? "Inelegível (Mandato)" : "Term Limited",
            "investigated" => pt ? "Investigado" : "Investigated",
            "secretIdentity" => pt ? "Identidade Secreta" : "Secret Identity",
            "clickToReveal" => pt ? "Clica para revelar o teu papel" : "Click to reveal your role",
            "clickToHide" => pt ? "Clica para esconder" : "Click to hide",
            "hiddenHint" => pt ? "Mantém em segredo! Revela apenas quando ninguém estiver a ver o teu ecrã." : "Keep it secret! Reveal only when nobody can see your screen.",
            "partyMembership" => pt ? "Filiação Partidária" : "Party Membership",
            "knownAllies" => pt ? "Aliados Conhecidos" : "Known Allies",
            "noAlliesLiberal" => pt ? "És Liberal. Não conheces o papel de ninguém." : "You are Liberal. You do not know anyone else's role.",
            "noAlliesHitlerBig" => pt ? "És Hitler (7-10 jogadores). Não sabes quem são os Fascistas, mas eles sabem quem és tu." : "You are Hitler (7-10 players). You don't know the Fascists, but they know you.",
            "nominatePrompt" => pt ? "És o Presidente! Escolhe um jogador elegível para Chanceler." : "You are President! Choose an eligible player to nominate as Chancellor.",
            "voteJa" => pt ? "JA! (Sim)" : "JA! (Yes)",
            "voteNein" => pt ? "NEIN! (Não)" : "NEIN! (No)",
            "votedWaiting" => pt ? "Voto registado! A aguardar os restantes jogadores..." : "Vote cast! Waiting for remaining players...",
            "deadSpectating" => pt ? "Foste executado. Podes acompanhar o resto da partida em silêncio." : "You were executed. Watch the rest of the match in silence.",
            "votePassedBanner" => pt ? "Governo Aprovado!" : "Government Elected!",
            "voteFailedBanner" => pt ? "Governo Rejeitado!" : "Government Rejected!",
            "presLegislativePrompt" => pt ? "Escolhe 1 carta para DESCARTAR. As outras 2 vão para o Chanceler." : "Choose 1 policy to DISCARD. The other 2 pass to the Chancellor.",
            "chanLegislativePrompt" => pt ? "Escolhe 1 carta para PROMULGAR. A outra será descartada." : "Choose 1 policy to ENACT. The other will be discarded.",
            "proposeVeto" => pt ? "Propor Veto" : "Propose Veto",
            "acceptVeto" => pt ? "Aceitar Veto (Descartar tudo)" : "Accept Veto (Discard both)",
            "rejectVeto" => pt ? "Rejeitar Veto (Chanceler tem de escolher)" : "Reject Veto (Chancellor must enact)",
            "vetoRejectedNote" => pt ? "O teu pedido de Veto foi rejeitado. Tens de promulgar uma lei." : "Your Veto was rejected. You must enact one of the policies.",
            "execInvestigatePrompt" => pt ? "Escolhe um jogador para veres secretamente a sua Filiação Partidária." : "Choose a player to secretly inspect their Party Membership.",
            "execSpecialPrompt" => pt ? "Escolhe qualquer jogador vivo para ser o próximo Candidato a Presidente." : "Choose any living player to be the next Presidential Candidate.",
            "execExecutePrompt" => pt ? "Escolhe um jogador para EXECUTAR. Se for Hitler, os Liberais vencem!" : "Choose a player to EXECUTE. If you shoot Hitler, Liberals win!",
            "peekTitle" => pt ? "Espreitar 3 Cartas do Topo" : "Policy Peek (Top 3 Cards)",
            "peekSubtitle" => pt ? "Da esquerda (próxima a sair) para a direita." : "Ordered left (next to draw) to right.",
            "investigateTitle" => pt ? "Resultado da Investigação" : "Investigation Result",
            "confirmContinue" => pt ? "Confirmar e Avançar" : "Confirm & Continue",
            "nominateBtn" => pt ? "Nomear" : "Nominate",
            "selectTargetBtn" => pt ? "Selecionar" : "Select",
            "executeBtn" => pt ? "Executar" : "Execute",
            "winnerLiberal" => pt ? "Vitória dos Liberais!" : "Liberals Win!",
            "winnerFascist" => pt ? "Vitória dos Fascistas!" : "Fascists Win!",
            "playAgain" => pt ? "Voltar ao Lobby (Nova Partida)" : "Return to Lobby (Rematch)",
            "historyTab" => pt ? "Histórico" : "History",
            "chatTab" => "Chat",
            "chatPlaceholder" => pt ? "Escreve uma mensagem..." : "Type a message...",
            "rulesBtn" => pt ? "Regras" : "Rules",
            "rulesTitle" => pt ? "Resumo das Regras" : "Rules Summary",
            "close" => pt ? "Fechar" : "Close",
            "policy_liberal" => pt ? "Lei Liberal" : "Liberal Policy",
            "policy_fascist" => pt ? "Lei Fascista" : "Fascist Policy",
            "authLoginTitle" => pt ? "Entrar na Conta" : "Sign In",
            "authRegisterTitle" => pt ? "Criar Conta Rápida" : "Quick Register",
            "authSubtitle" => pt ? "Escolhe um nome e um PIN/password (mín. 4 caracteres) para proteger a tua identidade." : "Pick a username and PIN/password (min 4 chars) to protect your identity.",
            "authUsername" => pt ? "Nome de Utilizador" : "Username",
            "authPassword" => pt ? "PIN / Password" : "PIN / Password",
            "authLoginBtn" => pt ? "Entrar" : "Sign In",
            "authRegisterBtn" => pt ? "Criar Conta e Entrar" : "Create Account",
            "authSwitchToRegister" => pt ? "Ainda não tens conta? Cria uma em 5 segundos" : "No account yet? Create one in 5 seconds",
            "authSwitchToLogin" => pt ? "Já tens conta? Faz login aqui" : "Already have an account? Sign in here",
            "logout" => pt ? "Terminar Sessão" : "Sign Out",
            _ => key
        };
    }

    public static string RoleLabel(string lang, Role? role) => role switch
    {
        Role.Liberal => "Liberal",
        Role.Fascist => lang == "en" ? "Fascist" : "Fascista",
        Role.Hitler => "Hitler",
        _ => ""
    };

    public static string PartyLabel(string lang, Party? party) => party switch
    {
        Party.Liberal => "Liberal",
        Party.Fascist => lang == "en" ? "Fascist" : "Fascista",
        _ => ""
    };

    public static string PhaseLabel(string lang, GamePhase phase)
    {
        bool pt = lang != "en";
        return phase switch
        {
            GamePhase.Lobby => pt ? "Sala de Espera" : "Lobby",
            GamePhase.Nomination => pt ? "Nomeação de Chanceler" : "Chancellor Nomination",
            GamePhase.Voting => pt ? "Votação do Governo" : "Government Vote",
            GamePhase.VoteResult => pt ? "Resultado da Votação" : "Vote Result",
            GamePhase.LegislativePresident => pt ? "Sessão Legislativa (Presidente)" : "Legislative Session (President)",
            GamePhase.LegislativeChancellor => pt ? "Sessão Legislativa (Chanceler)" : "Legislative Session (Chancellor)",
            GamePhase.LegislativeVeto => pt ? "Proposta de Veto" : "Veto Proposed",
            GamePhase.ExecutiveAction => pt ? "Poder Executivo" : "Executive Action",
            GamePhase.GameOver => pt ? "Fim do Jogo" : "Game Over",
            _ => phase.ToString()
        };
    }

    public static string PowerLabel(string lang, ExecutivePower power)
    {
        bool pt = lang != "en";
        return power switch
        {
            ExecutivePower.Investigate => pt ? "Investigar Lealdade" : "Investigate Loyalty",
            ExecutivePower.SpecialElection => pt ? "Eleição Especial" : "Special Election",
            ExecutivePower.PolicyPeek => pt ? "Espreitar Baralho" : "Policy Peek",
            ExecutivePower.Execution => pt ? "Execução" : "Execution",
            _ => pt ? "Sem poder" : "No power"
        };
    }

    public static string WinReasonLabel(string lang, WinReason? reason)
    {
        bool pt = lang != "en";
        return reason switch
        {
            WinReason.LiberalPolicies => pt ? "5 Leis Liberais foram promulgadas." : "5 Liberal Policies were enacted.",
            WinReason.HitlerExecuted => pt ? "Hitler foi executado!" : "Hitler was executed!",
            WinReason.FascistPolicies => pt ? "6 Leis Fascistas foram promulgadas." : "6 Fascist Policies were enacted.",
            WinReason.HitlerChancellor => pt ? "Hitler foi eleito Chanceler com 3+ Leis Fascistas em jogo!" : "Hitler was elected Chancellor with 3+ Fascist Policies enacted!",
            _ => ""
        };
    }

    public static string FormatLog(string lang, LogEntry entry)
    {
        bool pt = lang != "en";
        var p = entry.Params;
        string Get(string k) => p.TryGetValue(k, out var v) ? v : "";
        string Pol(string v) => v == "liberal"
            ? (pt ? "Lei Liberal" : "Liberal Policy")
            : (pt ? "Lei Fascista" : "Fascist Policy");

        return (pt, entry.Key) switch
        {
            (true, "log.room_created") => $"Sala {Get("code")} criada por {Get("host")}.",
            (true, "log.player_joined") => $"{Get("name")} entrou na sala.",
            (true, "log.player_left") => $"{Get("name")} saiu da sala.",
            (true, "log.game_started") => $"Partida iniciada com {Get("count")} jogadores. Primeiro Presidente: {Get("president")}.",
            (true, "log.returned_to_lobby") => "Anfitrião regressou ao lobby.",
            (true, "log.deck_reshuffled") => $"Baralho reembaralhado ({Get("count")} cartas).",
            (true, "log.nominated") => $"{Get("president")} nomeou {Get("chancellor")} para Chanceler.",
            (true, "log.vote_passed") => $"Eleição APROVADA ({Get("ja")} Ja / {Get("nein")} Nein): {Get("president")} & {Get("chancellor")}.",
            (true, "log.vote_failed") => $"Eleição REJEITADA ({Get("ja")} Ja / {Get("nein")} Nein): {Get("president")} & {Get("chancellor")}.",
            (true, "log.chancellor_not_hitler") => $"3+ Leis Fascistas: {Get("chancellor")} foi eleito e NÃO é Hitler!",
            (true, "log.policy_enacted") => $"Promulgada uma {Pol(Get("policy"))}.",
            (true, "log.chaos_triggered") => "CAOS! 3 eleições falhadas — carta do topo promulgada automaticamente.",
            (true, "log.chaos_enacted") => $"Caos promulgou uma {Pol(Get("policy"))} (sem poder executivo).",
            (true, "log.veto_unlocked") => "5.ª Lei Fascista: Poder de Veto desbloqueado!",
            (true, "log.veto_proposed") => $"Chanceler {Get("chancellor")} propôs VETO.",
            (true, "log.veto_accepted") => $"Presidente {Get("president")} ACEITOU o veto. Contador +1.",
            (true, "log.veto_rejected") => $"Presidente {Get("president")} REJEITOU o veto.",
            (true, "log.power_policy_peek") => $"{Get("president")} espreitou as 3 cartas do topo.",
            (true, "log.power_investigated") => $"{Get("president")} investigou a lealdade de {Get("target")}.",
            (true, "log.power_special_election") => $"{Get("president")} convocou Eleição Especial: {Get("target")} é o próximo Presidente!",
            (true, "log.power_executed") => $"{Get("president")} EXECUTOU {Get("target")}!",
            (true, "log.win_liberal_policies") => "FIM: Liberais venceram com 5 Leis Liberais!",
            (true, "log.win_hitler_executed") => "FIM: Liberais venceram — Hitler foi executado!",
            (true, "log.win_fascist_policies") => "FIM: Fascistas venceram com 6 Leis Fascistas!",
            (true, "log.win_hitler_chancellor") => "FIM: Fascistas venceram — Hitler eleito Chanceler!",

            (false, "log.room_created") => $"Room {Get("code")} created by {Get("host")}.",
            (false, "log.player_joined") => $"{Get("name")} joined the room.",
            (false, "log.player_left") => $"{Get("name")} left the room.",
            (false, "log.game_started") => $"Game started with {Get("count")} players. First President: {Get("president")}.",
            (false, "log.returned_to_lobby") => "Host returned everyone to the lobby.",
            (false, "log.deck_reshuffled") => $"Policy deck reshuffled ({Get("count")} cards).",
            (false, "log.nominated") => $"{Get("president")} nominated {Get("chancellor")} for Chancellor.",
            (false, "log.vote_passed") => $"Vote PASSED ({Get("ja")} Ja / {Get("nein")} Nein): {Get("president")} & {Get("chancellor")}.",
            (false, "log.vote_failed") => $"Vote FAILED ({Get("ja")} Ja / {Get("nein")} Nein): {Get("president")} & {Get("chancellor")}.",
            (false, "log.chancellor_not_hitler") => $"3+ Fascist Policies: {Get("chancellor")} was elected and is NOT Hitler!",
            (false, "log.policy_enacted") => $"Enacted a {Pol(Get("policy"))}.",
            (false, "log.chaos_triggered") => "CHAOS! 3 failed elections — top policy enacted automatically.",
            (false, "log.chaos_enacted") => $"Chaos enacted a {Pol(Get("policy"))} (no executive power).",
            (false, "log.veto_unlocked") => "5th Fascist Policy: Veto Power is now unlocked!",
            (false, "log.veto_proposed") => $"Chancellor {Get("chancellor")} proposed a VETO.",
            (false, "log.veto_accepted") => $"President {Get("president")} ACCEPTED the veto. Tracker +1.",
            (false, "log.veto_rejected") => $"President {Get("president")} REJECTED the veto.",
            (false, "log.power_policy_peek") => $"{Get("president")} peeked at the top 3 policy cards.",
            (false, "log.power_investigated") => $"{Get("president")} investigated {Get("target")}'s loyalty.",
            (false, "log.power_special_election") => $"{Get("president")} called a Special Election: {Get("target")} is next President!",
            (false, "log.power_executed") => $"{Get("president")} EXECUTED {Get("target")}!",
            (false, "log.win_liberal_policies") => "GAME OVER: Liberals won with 5 Liberal Policies!",
            (false, "log.win_hitler_executed") => "GAME OVER: Liberals won — Hitler was executed!",
            (false, "log.win_fascist_policies") => "GAME OVER: Fascists won with 6 Fascist Policies!",
            (false, "log.win_hitler_chancellor") => "GAME OVER: Fascists won — Hitler was elected Chancellor!",
            _ => entry.Key
        };
    }

    public static string TranslateError(string lang, string code)
    {
        bool pt = lang != "en";
        return code switch
        {
            "error.invalid_name" => pt ? "Insere um nome válido." : "Please enter a valid name.",
            "error.room_not_found" => pt ? "Sala não encontrada. Verifica o código." : "Room not found. Check the code.",
            "error.game_already_started" => pt ? "O jogo já começou nesta sala." : "Game has already started in this room.",
            "error.room_full" => pt ? "A sala está cheia (máximo 10 jogadores)." : "Room is full (max 10 players).",
            "error.name_taken" => pt ? "Já existe um jogador com esse nome na sala." : "That name is already taken in this room.",
            "error.session_expired" => pt ? "Sessão expirada." : "Session expired.",
            "error.not_host" => pt ? "Apenas o anfitrião pode fazer isto." : "Only the host can do that.",
            "error.invalid_player_count" => pt ? "São necessários entre 5 e 10 jogadores." : "Between 5 and 10 players are required.",
            "error.ineligible_chancellor" => pt ? "Este jogador não é elegível para Chanceler." : "That player is not eligible for Chancellor.",
            "error.not_president" => pt ? "Não és o Presidente atual." : "You are not the current President.",
            "error.not_chancellor" => pt ? "Não és o Chanceler atual." : "You are not the current Chancellor.",
            "error.already_investigated" => pt ? "Este jogador já foi investigado." : "This player has already been investigated.",
            "error.veto_not_available" => pt ? "O Veto não está disponível agora." : "Veto is not available right now.",
            "error.auth_username_length" => pt ? "O nome deve ter entre 2 e 20 caracteres." : "Username must be 2 to 20 characters.",
            "error.auth_password_length" => pt ? "O PIN/password deve ter pelo menos 4 caracteres." : "PIN/password must be at least 4 characters.",
            "error.auth_username_taken" => pt ? "Esse nome de utilizador já está registado." : "That username is already registered.",
            "error.auth_invalid_credentials" => pt ? "Nome ou PIN/password incorretos." : "Invalid username or PIN/password.",
            "error.auth_rate_limited" => pt ? "Muitas tentativas. Aguarda 1 minuto." : "Too many attempts. Wait 1 minute.",
            "error.auth_user_limit" => pt ? "Limite máximo de contas atingido." : "Maximum user limit reached.",
            _ => code
        };
    }
}
