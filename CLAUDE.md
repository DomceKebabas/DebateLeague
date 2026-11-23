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
| ORM / DB | EF Core + SQLite (`debate.db`); PostgreSQL planned for Phase 5 | EF Core 9.0.10, `dotnet-ef` 9.0.10 (local tool) |
| Auth | JWT bearer (HS512), BCrypt password hashing | JwtBearer 9.0.10, BCrypt.Net-Next 4.0.3 |
| AI | `OpenAI` .NET SDK, model from `OpenAI:Model` (default `gpt-5-nano`) | OpenAI 2.7.0 |
| API docs | Swashbuckle (Development only, `/swagger`) | 6.5.0 |
| Tests | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, Moq | xunit 2.9.2 |
| Frontend | React (Create React App), axios, `@microsoft/signalr`, Tailwind | React 19.2, react-scripts 5.0.1, Node 24 / npm 11 tested |

## Architecture

Dependency rule: `Domain ← Application ← Infrastructure ← API`. Application never references Infrastructure or API.

```
DebateLeague.Domain          Entities with rules (state machine, word budgets, stats), enums, domain exceptions.
                             No dependencies.
DebateLeague.Application     Use-case services, DTOs, and ports (interfaces): IAppDbContext, IDebateScorer,
                             IDebateNotifier, IEvaluationQueue, ICurrentUser, IPasswordHasher, ITokenService.
                             Depends only on EF Core (for LINQ) and DI/logging abstractions.
DebateLeague.Infrastructure  DebateDbContext + migrations (Persistence/), OpenAI and mock scorers (AI/),
                             JWT + BCrypt (Auth/), the evaluation worker (BackgroundJobs/), options (Options/).
DebateLeague.API             Program.cs (composition only), controllers, SignalR hub + SignalRDebateNotifier,
                             HttpContextCurrentUser.
DebateLeague.Tests           Domain, Application, AI-parsing, migration and API integration tests.
debate-league-frontend/      CRA SPA. Screen switching through state in App.js (no router yet).
```

- **Data access (D1):** services take `IAppDbContext` (Application) and use EF LINQ on its `DbSet`s. `DebateDbContext` (Infrastructure) implements it. There are no repositories.
- **Domain rules (D2):** rules live in entities, and their state is changed only through methods:
  - `DebateRound.Status` changes only via `Create`, `MarkAwaitingEvaluation`, `CompleteEvaluation`, `Close`, or the legacy `OverrideStatusByOwner`.
  - Word usage changes via `TeamMember.SpendWords`/`ReplaceWords`/`RefundWords`.
  - Player counters change via `User.RecordDebate`/`ResetStats`.
- **DI:** `AddApplication()` (`Application/DependencyInjection.cs`) and `AddInfrastructure(config)` (`Infrastructure/DependencyInjection.cs`). `Program.cs` adds only the API concerns: auth, SignalR, CORS, Swagger, the notifier and `ICurrentUser`.
- **Evaluation pipeline (D3–D5).** This is the only place debates get scored:
  1. When everyone has argued, `ArgumentService` sets the debate to `AwaitingEvaluation` and signals `IEvaluationQueue`. Expired `Active` debates are queued by the worker.
  2. `DebateEvaluationWorker` wakes on that signal, or every `Evaluation:PollIntervalSeconds` (default 30), and calls `DebateEvaluationService.TryEvaluateAsync` once per debate, each in its own scope.
  3. `TryEvaluateAsync` claims the debate with one conditional `UPDATE` (`AwaitingEvaluation` → `Evaluating`, exactly one winner). It then scores via `IDebateScorer` and saves the `AIResult`, the `IndividualEvaluation` rows and the player stats in **one `SaveChanges`**, sets `Evaluated`, and pushes `DebateEvaluated`. If it fails, the debate goes back to `AwaitingEvaluation`.
  4. Unique indexes on `AIResults(DebateRoundId)` and `IndividualEvaluations(DebateRoundId, UserId)` backstop this.
  5. `PlayerStats` (`Application/Services/Scoring`) is the single owner of the stat math.
- **Debate status** (stored as an int; only append values): `Upcoming=0, Active=1, Closed=2, Evaluated=3, AwaitingEvaluation=4, Evaluating=5`.
- **REST routes** are `api/[controller]`, e.g. `/api/Debate`, `/api/Team`, `/api/Turn`, `/api/Argument`, `/api/AI`, `/api/Group`, `/api/Invitation`, `/api/Message`, `/api/Leaderboard`, `/api/Auth`.
- **SignalR:** the hub is at `/chathub`, with the JWT passed as `?access_token=`. Server → client events: `ReceiveMessage`, `DebateEvaluated`, `UserJoinedGroup`, and others.
- **JSON** uses camelCase, and enums are serialized as **strings** (`JsonStringEnumConverter`).
- **CORS** allows only `http://localhost:3000`.
- **The game flow the frontend uses:** `POST /Debate` → `POST /Debate/{id}/vote` → `POST /Team/debate/{id}/create-teams` → `POST /Turn/debate/{id}/initialize` → `POST /Argument` (completes the turn; the last one queues evaluation). The frontend then waits for `DebateEvaluated`, or polls until the status is `Evaluated`.
- **Rules since Phase 3:** one argument per player per debate (D8). The server sets the author and the side (`isPro`) of an argument; the request body's `isPro`, `isAI` and `userId` are ignored. Only the group owner creates teams (403 for anyone else), and only while the debate is `Active`. Joining a group needs an invitation: `POST /Invitation/invite-user` creates a pending invitation (D7) that the invited user finds with `GET /Invitation/mine` and accepts with `POST /Invitation/{code}/accept`. `POST /Group/{id}/join` and `PUT /Team/member/{id}/words` no longer exist. Group chat (`/Message/*`) is members-only, and page 0 is the newest messages.

## Configuration (required before running)

`DebateLeague.API/appsettings.json` is committed and holds **non-secret settings only**: logging, `JWT:Issuer`/`Audience`, `FeatureFlags`, and `OpenAI:Model`. **Never put secrets in it**, because `.gitignore` explicitly un-ignores it.

The two secrets are bound to typed options (`Infrastructure/Options/JwtOptions.cs`, `OpenAIOptions.cs`) and validated at startup with `ValidateOnStart`:

| Secret | Required | Local dev | Production |
|---|---|---|---|
| `JWT:SigningKey` | always, at least 64 chars (HS512) | `dotnet user-secrets set "JWT:SigningKey" "<value>"` | env var `JWT__SigningKey` |
| `OpenAI:ApiKey` | only if `FeatureFlags:EnableAIEvaluation=true` | `dotnet user-secrets set "OpenAI:ApiKey" "<value>"` | env var `OpenAI__ApiKey` |

- Run `user-secrets` from `DebateLeague.API/`. The project has a `UserSecretsId`, and secrets are stored in your user profile, outside the repo. They are only loaded when `ASPNETCORE_ENVIRONMENT=Development`.
- Generate a key with: `python -c "import secrets; print(secrets.token_urlsafe(64))"`
- If a secret is missing or invalid, the app **fails at startup** with an `OptionsValidationException` that says what to set. This also happens when the content root has no `appsettings.json`, because `JWT:Issuer` is then missing: run the API from `DebateLeague.API/`, or set `ASPNETCORE_CONTENTROOT`.
- `Evaluation:PollIntervalSeconds` (default 30) sets how often the worker polls.
- With `EnableAIEvaluation=false`, evaluation uses `MockDebateScorer`: PRO 650, CON 550, and per-user scores from a stable hash. It's fully deterministic; use it for local development and tests.
- Secret scanning: `.github/workflows/secret-scan.yml` runs gitleaks on full history. To run it locally as well: `pip install pre-commit && pre-commit install`.
- Frontend: `REACT_APP_API_URL` (default `http://localhost:5024/api`) and `REACT_APP_HUB_URL` (default `http://localhost:5024/chathub`).

## Build, run, test

The .NET SDK may not be on PATH on this machine. A user-local SDK is installed at `%USERPROFILE%\.dotnet`. In Git Bash:
`export DOTNET_ROOT="$USERPROFILE/.dotnet" PATH="$USERPROFILE/.dotnet:$PATH"`

```bash
# Backend: from the repo root
dotnet restore DebateLeague.sln
dotnet build DebateLeague.sln            # expect 0 errors, 2 warnings (CS1998, CS8625)
dotnet test DebateLeague.sln             # 111 tests, about 15 s; see "Tests" below
RUN_KNOWN_BUGS=1 dotnet test DebateLeague.sln --filter "FullyQualifiedName~KnownBugTests"   # should FAIL until fixed

# Database: migrations are NOT applied on startup. Run from DebateLeague.API/ so both commands use the same debate.db
cd DebateLeague.API
dotnet tool restore
dotnet ef database update --project ../DebateLeague.Infrastructure --startup-project .
dotnet run                               # http://localhost:5024 ("http" profile), Swagger at /swagger

# New migration (always in Infrastructure/Persistence/Migrations)
dotnet ef migrations add <Name> --project ../DebateLeague.Infrastructure --startup-project . --output-dir Persistence/Migrations

# Repair leaderboard counters from the stored evaluations (run once after upgrading a pre-Phase-2 database)
dotnet run -- recompute-stats

# Frontend
cd debate-league-frontend
npm ci
npm start                                # http://localhost:3000
npm run build
CI=true npm test -- --watchAll=false     # currently FAILS (CRA boilerplate test; Phase 6)
```

## Tests

| Folder | What | Notes |
|---|---|---|
| `DomainTests/` | Entity rules: the debate state machine, word budgets | Plain unit tests |
| `ApplicationTests/` | `PlayerStats` math | Plain unit tests |
| `AIEvaluationTests/` | Response parser (fences, clamping, malformed output) and mock scorer determinism | Never calls OpenAI |
| `IntegrationTests/` | The real API in-process | Details below |

- `Infrastructure/DebateLeagueApiFactory.cs` runs the API with `WebApplicationFactory<Program>`:
  - It uses a temp-file SQLite DB. The schema comes from the real migrations, run by a hosted service registered *first*, so the worker never sees a missing schema.
  - AI is mocked and test JWT settings are supplied.
  - The real `DebateEvaluationWorker` runs, polling every second.
  - Use `QueryDbAsync` to assert on database state.
- `Infrastructure/ApiDriver.cs` holds typed helpers that drive the API the way the frontend does: `RegisterAsync`, `CreateGroupAsync`, `SetUpTwoPlayerDebateAsync`, `PlayTwoPlayerDebateAsync`, `WaitForStatusAsync`, and others. Reuse them.
- What each integration class covers:
  - `AuthTests` and `GameFlowTests` pin working behavior and must stay green.
  - `EvaluationPipelineTests` covers exactly-once evaluation, concurrent claims, owner-only requests, expiry, crash recovery and the stats recompute.
  - `MigrationTests` upgrades a database that already contains data.
- `KnownBugTests` assert the *correct* behavior for confirmed bugs, and are marked `[KnownBugFact("…", "Phase N")]`. They are skipped by default; `RUN_KNOWN_BUGS=1` runs them, and they fail today. **When you fix one, change it to `[Fact]` and move it to the matching test class.**
- Evaluation happens in the background worker, so wait with `WaitForStatusAsync`, never a fixed sleep.
- CI (`.github/workflows/ci.yml`) runs the backend build and tests and the frontend build on every PR. `secret-scan.yml` runs gitleaks.

## Known fragile areas (verified by running the app; updated after Phase 2)

Read these before touching the related code. Don't "fix" them as a side effect of an unrelated change. Raise them instead.

1. **Secrets in git history.** History was rewritten in Phase 0. The 22 old GitHub PR refs still point at the old commits until GitHub Support purges them (see the roadmap's owner actions).
2. **Turn engine (fixed in Phase 3, read before changing it).** `TurnService` owns the turn rules: only the holder or the group owner may complete or skip; a first skip sends a player to the back of their team's line, a second skip forfeits; an expired turn counts as a skip (the worker does it via `SkipExpiredTurnsAsync`, and `IsUsersTurnAsync` is false once a turn has expired); when nobody is eligible any more the debate is queued for evaluation, or closed if nobody argued. `ArgumentService` still completes the turn after an argument.
3. **Service exceptions become 500s.** Services throw `InvalidOperationException` or `DomainException` (for example "not your turn" or a word limit), and there is no exception handler yet. In Development the stack trace is returned to the client. The controllers' `try/catch` blocks are kept until the Phase 4 handler replaces them.
4. **Authorization gaps** (Phase 4; Phase 3 closed turns, team creation, `/Group/{id}/join`, invitation listing and group chat):
   - Any user can create a debate in any group.
   - `GET /Group/{id}`, `/members`, `/Debate/*` and `/Argument/{id}` are anonymous.
   - Hub methods (`SendMessageToGroup`, `JoinGroup`, `BroadcastDebateResults`) don't check membership.
5. **No input validation.** Registering with an empty username, email and password succeeds (Phase 4).
6. **Status lifecycle (fixed in Phase 3).** The worker moves `Upcoming` debates to `Active` when their start date arrives. `PUT /Debate/{id}` ignores the `status` field (it stays in the DTO for compatibility), changes only topic and dates, and returns 409 once the debate is over. Status changes only through the `DebateRound` methods.
7. **Evaluation edge cases** (Phase 4):
   - If OpenAI fails, `OpenAIDebateScorer` silently falls back to mock scores.
   - A debate whose evaluation keeps throwing is retried every poll forever; there's no attempt limit yet.
   - Crash recovery (`RecoverInterruptedAsync`) assumes a single instance (D15).
8. **Hard-coded values.** The SQLite connection `Data Source=debate.db` (relative to the working directory) is in `Infrastructure/DependencyInjection.cs` and `DebateDbContextFactory`. The CORS origin is also hard-coded.
9. **Legacy vulnerable packages** (Phase 4):
   - `Microsoft.AspNetCore.SignalR` 1.2.0 in the API project (SignalR is already in the shared framework) pulls in a vulnerable `Http.Connections` 1.2.0 and `Newtonsoft.Json` 11.0.2.
   - `SQLitePCLRaw.lib.e_sqlite3` 2.1.10 is also flagged.
   - Check with `dotnet list DebateLeague.sln package --vulnerable --include-transitive`.
10. **Frontend** (Phase 6):
    - `App.test.js` is CRA boilerplate and fails.
    - Three Tailwind versions are installed at once, so about 320 kB of gzipped CSS ships.
    - The JWT is kept in `sessionStorage`.
11. **Line endings.** The repo mixes CRLF and LF files, and `core.autocrlf=true`. Git Bash `sed -i` silently converts CRLF to LF, which turns a 3-line change into a whole-file diff.
    - Edit existing files with the Edit tool, or with Python reading and writing **bytes**.
    - Check `git diff --cached --numstat` before committing.
12. **Leftovers.**
    - Logging is still `Console.WriteLine` with emojis in most services. `MessageController` logs message contents (Phase 4).
    - `DebateLeague.API.http` targets `/weatherforecast`.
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
- **Never change the database schema without asking.** This covers entities and `DebateDbContext.OnModelCreating`.
  - If a change is approved, add a proper EF migration in `DebateLeague.Infrastructure/Persistence/Migrations` with `dotnet ef migrations add`.
  - Never edit an applied migration.
  - If new constraints could conflict with existing data, clean that data in the migration first (see `UniqueEvaluationPerDebate`).
- **Respect the layering.** Application must not reference Infrastructure, API, ASP.NET Core, SignalR, OpenAI or a database provider. Add a port (interface) in `Application/Interfaces` instead.
- **Only the worker evaluates.** Never call `TryEvaluateAsync` from request code, and never mutate `User` stat counters outside `PlayerStats` and `UserStatsService`.
- **Run tests after every change.** Run `dotnet build DebateLeague.sln && dotnet test DebateLeague.sln` for backend changes, plus `npm run build` (and `npm test` once it is fixed) for frontend changes. Report failures honestly, with their output.
- **Add a test with every fix.** For API behavior, add an integration test using `ApiDriver`. For rules inside entities or `PlayerStats`, add a unit test.
- **Never commit secrets** (`appsettings*.json` with keys, `.env`, `debate.db`). Never call the real OpenAI API in tests. Keep `EnableAIEvaluation=false`.
- Keep changes small and scoped. Fix the item from the fragile list you were asked to fix, not everything nearby.
- Don't add new NuGet or npm dependencies, or bump framework versions, without asking.
- Work on a branch, never directly on `main`. Each roadmap phase gets its own branch, `phaseN/<name>`, stacked on the previous phase until that phase is merged. Commit and push each phase's work to its branch.
