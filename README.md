# Secret Hitler Online (.NET 10 — Clean Architecture + MVVM)

Jogo completo de **Secret Hitler** (5 a 10 jogadores) implementado em **.NET 10** com **Clean Architecture** e **MVVM** (Blazor Server), com autenticação rápida a **custo 0 no Railway** (sem base de dados externa).

## Arquitetura (Clean Architecture + MVVM)
- **`SecretHitler.Domain`**: Entidades (`Room`, `Player`, `UserAccount`, `LogEntry`), `Enums` e motor puro de regras oficiais (`SecretHitlerEngine`), sem dependências externas.
- **`SecretHitler.Application`**: Casos de uso (`GameApplicationService`, `AuthApplicationService`), DTOs, Mappers (`GameStateMapper`) com isolamento de informação secreta e `IGameEventBus`.
- **`SecretHitler.Infrastructure`**: Repositórios em memória / JSON (`InMemoryRoomRepository`, `JsonFileUserRepository`), segurança (`Pbkdf2PasswordHasher`, `HmacAuthTokenService`), `InMemoryGameEventBus` e `GameTickerHostedService`.
- **`SecretHitler.Web`**: Minimal API de autenticação (`/api/auth/*` com cookies `HttpOnly` assinados por HMAC + rate-limit) e apresentação **MVVM** em Blazor Server (`GameViewModel` + Views `.razor`).
- **`SecretHitler.Tests`**: Testes unitários e de integração xUnit.

---

## Como alojar no Railway a custo 0 (sem base de dados paga)
O projeto já inclui [`railway.toml`](./railway.toml) (`sleepApplication = true` para dormir quando ninguém está a jogar) e [`Dockerfile`](./Dockerfile) otimizado para poupar RAM (`DOTNET_GCConserveMemory=9`):

1. Faz push do repositório para o **GitHub**.
2. No **Railway**, cria **New Project → Deploy from GitHub Repo** (sem adicionar Postgres/Redis!).
3. *(Opcional recomendado)* Nas **Variables** do serviço, define `AUTH_SECRET` com uma frase aleatória longa para manter sessões válidas mesmo após reinícios do contentor.
4. *(Opcional)* Se quiseres persistir contas registadas entre deploys, monta um Volume em `/app/data` e define `DATA_DIR=/app/data`.

---

## Ou jogar imediatamente a partir do teu PC
```powershell
.\start-online.ps1
```

## Testes e Execução Local
```bash
dotnet test
dotnet run --project SecretHitler.Web/SecretHitler.Web.csproj
```

---

## Créditos & Licença Oficial
- **Secret Hitler** criado por **Mike Boxleiter, Tommy Maranges & Max Temkin**
- Arte original por **Mackenzie Schubert** · Publicado por **Goat, Wolf, & Cabbage**
- Regras oficiais: [Secret_Hitler_Rules.pdf](https://www.secrethitler.com/assets/Secret_Hitler_Rules.pdf) ([secrethitler.com](https://www.secrethitler.com))
- Licenciado sob **CC BY-NC-SA 4.0** (uso não comercial).
