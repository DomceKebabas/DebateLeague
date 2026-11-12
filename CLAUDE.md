# CLAUDE.md

Guidance for Claude Code (and humans) working in this repo.

> **Ongoing work: read [`docs/ROADMAP.md`](docs/ROADMAP.md) first.** It holds the approved production-readiness plan (Phases 0–9), current status, the decision log, open owner actions, and the ⚖️ architectural decisions that need the owner's input. Keep it updated as work lands.

## What this is

DebateLeague is a debate game for groups. Users join groups and vote PRO or CON on a debate topic. Teams are built from the votes, members take turns submitting word-limited arguments, and then an AI (OpenAI, or a mock) scores the teams and each person. Scores feed a leaderboard.

## Stack

There is **no Java** in this repo. It is .NET + React.

| Layer | Tech | Version |
|---|---|---|
| Backend | ASP.NET Core Web API + SignalR | **.NET 9** (`net9.0`, built with SDK 9.0.321) |
| ORM / DB | EF Core + SQLite (`debate.db`) | EF Core 9.0.10, `dotnet-ef` 9.0.10 (local tool) |
| Auth | JWT bearer (HS512), BCrypt password hashing | JwtBearer 9.0.10, BCrypt.Net-Next 4.0.3 |
| AI | `OpenAI` .NET SDK, model `gpt-5-nano` | OpenAI 2.7.0 |
| API docs | Swashbuckle (Development only, `/swagger`) | 6.5.0 |
| Tests | xUnit, Moq, EF InMemory | xunit 2.9.2 |
| Frontend | React (Create React App), axios, `@microsoft/signalr`, Tailwind | React 19.2, react-scripts 5.0.1, Node 24 / npm 11 tested |

Hangfire 1.8.21 is referenced in Infrastructure but **never used**.

## Architecture

```
DebateLeague.Domain          Entities + enums only. No dependencies.
DebateLeague.Application     DbContext, migrations, DTOs, service interfaces AND implementations,
                             background evaluation service. This holds nearly all the logic.
DebateLeague.Infrastructure  Empty stub classes (repositories, email, OpenAI, scheduler). Not used.
DebateLeague.API             Program.cs (composition root), controllers, SignalR hub.
DebateLeague.Tests           One placeholder test. References every project.
debate-league-frontend/      CRA SPA. Screen switching through state in App.js (no router).
```

- It is "Clean Architecture" in name only. `DebateDbContext` lives in **Application**, and services use it directly (no repositories).
- Everything is wired in `DebateLeague.API/Program.cs`. All services are scoped. `DebateEvaluationBackgroundService` is a hosted service that runs every 5 minutes and evaluates `Active` debates whose `EndDate` has passed.
- REST routes are `api/[controller]`, e.g. `/api/Debate`, `/api/Team`, `/api/Turn`, `/api/Argument`, `/api/AI`, `/api/Group`, `/api/Invitation`, `/api/Message`, `/api/Leaderboard`, `/api/Auth`.
- The SignalR hub is at `/chathub`. The JWT is passed as the `?access_token=` query string. Server → client events: `ReceiveMessage`, `DebateEvaluated`, `UserJoinedGroup`, and others.
- JSON uses camelCase, and enums are serialized as **strings** (`JsonStringEnumConverter`).
- CORS allows only `http://localhost:3000`.
- The game flow the frontend actually uses: `POST /Debate` → `POST /Debate/{id}/vote` → `POST /Team/debate/{id}/create-teams` → `POST /Turn/debate/{id}/initialize` → `POST /Argument` (completes the turn and advances to the next one). Once everyone has submitted, a fire-and-forget `Task.Run` in `ArgumentService` calls `AIService.EvaluateDebateAsync` and the hub broadcasts `DebateEvaluated`.

## Configuration (required before running)

`DebateLeague.API/appsettings.json` is committed and holds **non-secret settings only**: logging, `JWT:Issuer`/`Audience`, `FeatureFlags`, and `OpenAI:Model`. **Never put secrets in it**, because `.gitignore` explicitly un-ignores it.

The two secrets are bound to typed options (`Application/Options/JwtOptions.cs`, `OpenAIOptions.cs`) and validated at startup with `ValidateOnStart`:

| Secret | Required | Local dev | Production |
|---|---|---|---|
| `JWT:SigningKey` | always, at least 64 chars (HS512) | `dotnet user-secrets set "JWT:SigningKey" "<value>"` | env var `JWT__SigningKey` |
| `OpenAI:ApiKey` | only if `FeatureFlags:EnableAIEvaluation=true` | `dotnet user-secrets set "OpenAI:ApiKey" "<value>"` | env var `OpenAI__ApiKey` |

- Run `user-secrets` from `DebateLeague.API/`. The project has a `UserSecretsId`, and secrets are stored in your user profile, outside the repo. They are only loaded when `ASPNETCORE_ENVIRONMENT=Development`.
- Generate a key with: `python -c "import secrets; print(secrets.token_urlsafe(64))"`
- If a secret is missing or invalid, the app **fails at startup** with an `OptionsValidationException` that says what to set.
- With `EnableAIEvaluation=false`, evaluation uses deterministic **mock** scores. Use this for local development and tests.
- Secret scanning: `.github/workflows/secret-scan.yml` runs gitleaks on full history. To run it locally as well: `pip install pre-commit && pre-commit install`.
- Frontend: `REACT_APP_API_URL` (default `http://localhost:5024/api`) and `REACT_APP_HUB_URL` (default `http://localhost:5024/chathub`).

## Build, run, test

The .NET SDK may not be on PATH on this machine. A user-local SDK is installed at `%USERPROFILE%\.dotnet`. In Git Bash:
`export DOTNET_ROOT="$USERPROFILE/.dotnet" PATH="$USERPROFILE/.dotnet:$PATH"`

```bash
# Backend: from the repo root
dotnet restore DebateLeague.sln
dotnet build DebateLeague.sln            # expect 0 errors, ~9 nullable/async warnings
dotnet test DebateLeague.sln             # integration tests, about 10 s; see "Tests" below
RUN_KNOWN_BUGS=1 dotnet test DebateLeague.sln --filter "FullyQualifiedName~KnownBugTests"   # should FAIL until fixed

# Database: migrations are NOT applied on startup. Run from DebateLeague.API/ so both commands use the same debate.db
cd DebateLeague.API
dotnet tool restore
dotnet ef database update --project ../DebateLeague.Application --startup-project .
dotnet run                               # http://localhost:5024 ("http" profile), Swagger at /swagger

# New migration (always in Application)
dotnet ef migrations add <Name> --project ../DebateLeague.Application --startup-project .

# Frontend
cd debate-league-frontend
npm ci
npm start                                # http://localhost:3000
npm run build
CI=true npm test -- --watchAll=false     # currently FAILS, see below
```

## Tests

The tests are in `DebateLeague.Tests/IntegrationTests/`.

- `Infrastructure/DebateLeagueApiFactory.cs` boots the real API with `WebApplicationFactory<Program>`.
  - It uses a temp-file SQLite DB, with the schema created by the real migrations.
  - AI is mocked, test JWT settings are supplied, and the 5-minute background evaluator is removed.
  - Use `QueryDbAsync` to assert on database state.
- `Infrastructure/ApiDriver.cs` holds typed helpers that drive the API the way the frontend does: `RegisterAsync`, `CreateGroupAsync`, `SetUpTwoPlayerDebateAsync`, `PlayTwoPlayerDebateAsync`, `WaitForStatusAsync`, and others. Reuse them in new tests.
- `AuthTests` and `GameFlowTests` are characterization tests that pin current working behavior. They must stay green.
- `KnownBugTests` assert the *correct* behavior for confirmed bugs, and are marked `[KnownBugFact("…", "Phase N")]`. They are skipped by default, and `RUN_KNOWN_BUGS=1` runs them (they fail today). **When you fix one of these bugs, change its attribute to `[Fact]`** so it guards against regressions.
- Evaluation runs in a fire-and-forget `Task.Run`, so wait for it with `WaitForStatusAsync`, never with a fixed sleep.
- CI (`.github/workflows/ci.yml`) runs the backend build and tests and the frontend build on every PR. `secret-scan.yml` runs gitleaks.

## Known fragile areas (verified 2026-11-12 by running the app)

Read these before touching the related code. Don't "fix" them as a side effect of an unrelated change. Raise them instead.

1. **Secrets in git history** (being fixed in Phase 0). Earlier commits of `DebateLeague.API/appsettings.json` contain a real-looking OpenAI key (`sk-…`) and the old JWT signing key. Both must be rotated, and history is being rewritten. Until that's done, the gitleaks CI job fails on purpose.
2. **Double evaluation / double scoring.**
   - `AIService.EvaluateDebateAsync` already calls `EvaluateIndividualsAsync`, and `AIController.EvaluateDebate` and `DebateEvaluationBackgroundService` call it *again*.
   - Each per-argument `Task.Run` in `ArgumentService` can race with the others. In testing, a 2-player debate produced 2 `AIResults` and 4 `IndividualEvaluations`, and `User.TotalScore` was doubled.
   - There is no idempotency or unique constraint on evaluations.
3. **Inconsistent stats.** Only the background-service path calls `LeaderboardService.UpdateUserStatsAfterDebateAsync`, which handles wins, losses and `TotalDebates` and adds `TotalScore` *again*. The normal "all submitted" path never updates W/L/TotalDebates.
4. **`TurnService.AdvanceToNextTurnAsync` reads `lastTurn.TeamMember.Team` without `.Include`.** It only works through `POST /Argument` because the EF change tracker already holds the Team. `POST /api/Turn/{id}/complete` and `/skip` return **500 NullReferenceException**.
5. **Service exceptions become 500s.** `ArgumentService` throws `InvalidOperationException` (for example "not your turn"), and `TeamController.DeclineLeadership` doesn't catch its exception. There is no exception middleware, and in Development the stack trace is returned to the client.
6. **Authorization gaps.**
   - Any user can create a debate in any group.
   - Any user can complete or skip anyone's turn, or set any member's word usage.
   - `POST /Group/{id}/join` lets anyone join any group, which bypasses invitations.
   - `GET /Group/{id}`, `/members`, `/Debate/*` and `/Argument/{id}` are anonymous.
   - Invitation codes are listable by any authenticated user.
   - Hub methods (`SendMessageToGroup`, `JoinGroup`, `BroadcastDebateResults`) don't check membership.
7. **No input validation.** `UserCreateDto` has no attributes, so registering with an empty username, email and password succeeds.
8. **Status lifecycle.** Nothing moves a debate from `Upcoming` to `Active`. Status is set only at creation time or by `PUT /Debate/{id}`.
9. **Hard-coded values.** SQLite connection `Data Source=debate.db`, relative to the working directory, appears in both `Program.cs` and `DebateDbContextFactory`. The CORS origin and the AI model name are also hard-coded.
10. **Migrations.** `20251117000000_AddDebateRoundIdToMessages.cs` has no `.Designer.cs`/`[Migration]` attribute, so EF ignores it. `SyncDatabaseSchema` covers it because SQLite rebuilds the table. A fresh `database update` works, but don't hand-write migrations like this again.
11. **Legacy vulnerable packages.**
    - `Microsoft.AspNetCore.SignalR` 1.2.0 and `SignalR.Core` 1.1.0 are ASP.NET Core 2.x packages; SignalR is already in the shared framework. They pull in vulnerable `Microsoft.AspNetCore.Http.Connections` 1.2.0 and `Newtonsoft.Json` 11.0.2.
    - `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 is also flagged.
    - Check with `dotnet list DebateLeague.sln package --vulnerable --include-transitive`.
12. **Frontend.**
    - `App.test.js` is the CRA boilerplate ("learn react") and fails on the axios ESM import.
    - Three Tailwind versions are installed at once: the v2 compat alias as `tailwindcss`, v3 via react-scripts, and v4 `@tailwindcss/postcss`. Because the config uses v3 `content` instead of v2 `purge`, about 320 kB of gzipped CSS ships.
    - The JWT is kept in `sessionStorage`, so the session is per-tab.
13. **Leftovers.**
    - Empty classes and interfaces: `INotificationService`, `IScoreService`, `CreateGroupDto`, `DebateDto`, `UserDto`, and all of Infrastructure.
    - `ITokenService` is in namespace `DebateApp.Interfaces`, and `IMessageService`/`MessageService` are in the wrong or global namespace.
    - `DebateEvaluationBackgroundService` sits in the Application project but declares namespace `DebateLeague.API.Services`.
    - `DebateLeague.API.http` still targets `/weatherforecast`.
    - Logging is `Console.WriteLine` with emojis rather than `ILogger`.
    - Some comments are in Lithuanian ("PATAISYTA" = "fixed").

## Rules

- **Consult the owner before every big architectural decision.** That includes:
  - new layers, projects, patterns or frameworks
  - data-access or schema strategy
  - auth and security model changes
  - breaking contract changes
  - new dependencies
  - the ⚖️ items in `docs/ROADMAP.md`

  Present the options with a recommendation and wait for an answer. Then record the decision in the roadmap's decision log. Small fixes in an already-decided direction don't need this.
- **Never change public APIs without asking first.** That includes:
  - controller routes, HTTP verbs, request and response DTO shapes, and JSON property names/casing
  - enum string values
  - SignalR hub method names and event names/payloads
  - public service interfaces in `Application/Interfaces`

  The React frontend depends on all of these.
- **Never change the database schema without asking.** This covers entities and `OnModelCreating`. If a change is approved, add a proper EF migration in `DebateLeague.Application` with `dotnet ef migrations add`, and never edit an applied migration.
- **Run tests after every change.** Run `dotnet build DebateLeague.sln && dotnet test DebateLeague.sln` for backend changes, plus `npm run build` (and `npm test` once it is fixed) for frontend changes. Report failures honestly, with their output.
- Add a test with every fix. For API behavior, add an integration test using `ApiDriver`. The `DebateLeague.Tests` folders `ApplicationTests/`, `ControllerTests/` and `AIEvaluationTests/` are declared but empty, ready for unit tests with Moq.
- **Never commit secrets** (`appsettings*.json` with keys, `.env`, `debate.db`). Never call the real OpenAI API in tests. Keep `EnableAIEvaluation=false`.
- Keep changes small and scoped. Fix the item from the fragile list you were asked to fix, not everything nearby.
- Don't add new NuGet or npm dependencies, or bump framework versions, without asking.
- Work on a branch, never directly on `main`. Each roadmap phase gets its own branch, `phaseN/<name>`, stacked on the previous phase until that phase is merged. Commit and push each phase's work to its branch.
