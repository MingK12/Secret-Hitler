# Secret Hitler Online (.NET 10 — Clean Architecture + MVVM)

Jogo completo de **Secret Hitler** (5 a 10 jogadores) implementado em **.NET 10** com **Clean Architecture** e **MVVM** (Blazor Server), pronto para jogar à distância com amigos.

## Arquitetura (Clean Architecture + MVVM)
- **`SecretHitler.Domain`**: Entidades (`Room`, `Player`, `LogEntry`), `Enums` e motor puro de regras oficiais (`SecretHitlerEngine`), sem dependências externas.
- **`SecretHitler.Application`**: Casos de uso (`GameApplicationService`), DTOs (`ClientGameStateDto`), Mappers (`GameStateMapper`) com isolamento de informação secreta e `IGameEventBus`.
- **`SecretHitler.Infrastructure`**: Repositório thread-safe (`InMemoryRoomRepository`), pub/sub (`InMemoryGameEventBus`), `SystemRandomProvider` e `GameTickerHostedService` (`BackgroundService` para temporizadores, resultados de votação e bots).
- **`SecretHitler.Web`**: Apresentação **MVVM** em Blazor Server (`ViewModels/GameViewModel.cs` com `INotifyPropertyChanged` + Views `.razor` em `Components/Pages/` e `Components/Game/`).
- **`SecretHitler.Tests`**: Testes unitários e de integração xUnit cobrindo Domínio, Aplicação e ViewModels.

---

## Como pôr online para os teus amigos jogarem

### Opção 1: Link imediato a partir do teu PC (sem criar contas)
Executa na pasta do projeto:
```powershell
.\start-online.ps1
```
*(Usa `cloudflared` se estiver instalado, ou `ssh` com `localhost.run` para gerar um URL `https://...` público apontando para a porta `5000`.)*

Ou manualmente em dois terminais:
```bash
dotnet run --project SecretHitler.Web/SecretHitler.Web.csproj --urls http://0.0.0.0:5000
cloudflared tunnel --url http://localhost:5000
```

### Opção 2: Alojamento gratuito 24/7 (Render / Railway / Fly.io)
O projeto inclui [`Dockerfile`](./Dockerfile) e [`render.yaml`](./render.yaml) configurados para `.NET 10`:
1. Faz push para o GitHub.
2. Cria um **Web Service / Blueprint** no Render.com (runtime Docker) ou Railway/Fly.io.
3. Partilha o URL gerado com os teus amigos.

---

## Testes e Execução Local
```bash
dotnet test
dotnet run --project SecretHitler.Web/SecretHitler.Web.csproj
```
