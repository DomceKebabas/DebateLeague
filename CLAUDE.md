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
| ORM / DB | EF Core + PostgreSQL (Npgsql); local database in docker compose | EF Core 9.0.10, Npgsql 9.0.4, `dotnet-ef` 9.0.10 (local tool) |
| Auth | JWT bearer (HS512), BCrypt password hashing | JwtBearer 9.0.10, BCrypt.Net-Next 4.0.3 |
| AI | `OpenAI` .NET SDK, model from `OpenAI:Model` (default `gpt-5-nano`) | OpenAI 2.7.0 |
| API docs | Swashbuckle (Development only, `/swagger`) | 6.5.0 |
| Tests | xUnit, `Microsoft.AspNetCore.Mvc.Testing`, Moq | xunit 2.9.2 |
| Frontend | React (Vite + TypeScript, gradual), axios, `@microsoft/signalr`, Tailwind v4, Vitest | React 19.2, Vite 8, Tailwind 4, Node 24 / npm 11 tested |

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
debate-league-frontend/      Vite SPA. React Router (`App.jsx`): `/login`, `/groups`, `/groups/:groupId` (debate room), `/groups/:groupId/leaderboard`, `/leaderboard`, `/join/:code`. Guards are in `components/AuthChecker.jsx`; a 401 that cannot be refreshed fires `auth:signed-out` (no page reload).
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
- **OpenAPI contract:** every controller action declares its response with `[ProducesResponseType<T>]`, and endpoints that return a message or a small object use the named records in `API/Contracts/ApiResponses.cs` (never an anonymous object, so the type reaches OpenAPI). The frontend types are generated from it: run the API in Development, save `/swagger/v1/swagger.json` to `debate-league-frontend/openapi.json`, then `npm run gen:api` (writes `src/api/schema.d.ts`). Regenerate and commit both whenever a DTO or endpoint changes.
- **REST routes** are `api/[controller]`, e.g. `/api/Debate`, `/api/Team`, `/api/Turn`, `/api/Argument`, `/api/AI`, `/api/Group`, `/api/Invitation`, `/api/Message`, `/api/Leaderboard`, `/api/Auth`.
- **SignalR:** the hub is at `/chathub`, with the JWT passed as `?access_token=`. Server → client events: `ReceiveMessage`, `DebateEvaluated`, `UserJoinedGroup`, and others.
- **JSON** uses camelCase, and enums are serialized as **strings** (`JsonStringEnumConverter`).
- **CORS** allows only `http://localhost:3000`.
- **The game flow the frontend uses:** `POST /Debate` → `POST /Debate/{id}/vote` → `POST /Team/debate/{id}/create-teams` → `POST /Turn/debate/{id}/initialize` → `POST /Argument` (completes the turn; the last one queues evaluation). The frontend then waits for `DebateEvaluated`, or polls until the status is `Evaluated`.
- **Rules since Phase 3:** one argument per player per debate (D8). The server sets the author and the side (`isPro`) of an argument; the request body's `isPro`, `isAI` and `userId` are ignored. Only the group owner creates teams (403 for anyone else), and only while the debate is `Active`. Joining a group needs an invitation: `POST /Invitation/invite-user` creates a pending invitation (D7) that the invited user finds with `GET /Invitation/mine` and accepts with `POST /Invitation/{code}/accept`. `POST /Group/{id}/join` and `PUT /Team/member/{id}/words` no longer exist. Group chat (`/Message/*`) is members-only, and page 0 is the newest messages.

## Configuration (required before running)

`DebateLeague.API/appsettings.json` is committed and holds **non-secret settings only**: logging, `JWT:Issuer`/`Audience`, `Cors:AllowedOrigins`, `RateLimiting:AuthPermitPerMinute`, `FeatureFlags`, and `OpenAI:Model`. **Never put secrets in it**, because `.gitignore` explicitly un-ignores it.

The two secrets are bound to typed options (`Infrastructure/Options/JwtOptions.cs`, `OpenAIOptions.cs`) and validated at startup with `ValidateOnStart`:

| Secret | Required | Local dev | Production |
|---|---|---|---|
| `JWT:SigningKey` | always, at least 64 chars (HS512) | `dotnet user-secrets set "JWT:SigningKey" "<value>"` | env var `JWT__SigningKey` |
| `OpenAI:ApiKey` | only if `FeatureFlags:EnableAIEvaluation=true` | `dotnet user-secrets set "OpenAI:ApiKey" "<value>"` | env var `OpenAI__ApiKey` |
| `ConnectionStrings:Default` | always (PostgreSQL; the app throws at startup without it) | `docker compose up -d db`, then user-secrets with the string in `docker-compose.yml` | env var `ConnectionStrings__Default` |

- Run `user-secrets` from `DebateLeague.API/`. The project has a `UserSecretsId`, and secrets are stored in your user profile, outside the repo. They are only loaded when `ASPNETCORE_ENVIRONMENT=Development`.
- Generate a key with: `python -c "import secrets; print(secrets.token_urlsafe(64))"`
- If a secret is missing or invalid, the app **fails at startup** with an `OptionsValidationException` that says what to set. This also happens when the content root has no `appsettings.json`, because `JWT:Issuer` is then missing: run the API from `DebateLeague.API/`, or set `ASPNETCORE_CONTENTROOT`.
- `Evaluation:PollIntervalSeconds` (default 30) sets how often the worker polls.
- With `EnableAIEvaluation=false`, evaluation uses `MockDebateScorer`: PRO 650, CON 550, and per-user scores from a stable hash. It's fully deterministic; use it for local development and tests.
- Secret scanning: `.github/workflows/secret-scan.yml` runs gitleaks on full history. To run it locally as well: `pip install pre-commit && pre-commit install`.
- Production: set `Cors__AllowedOrigins__0` (and `__1`, ...) to the frontend's origin, and `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` behind a reverse proxy (the rate limiter and HTTPS redirect need the real client IP and scheme). `JWT:AccessTokenMinutes` (default 60) sets the access-token lifetime; refresh tokens last 14 days.
- Frontend: `VITE_API_URL` (default `http://localhost:5024/api`) and `VITE_HUB_URL` (default `http://localhost:5024/chathub`).

## Build, run, test

The .NET SDK may not be on PATH on this machine. A user-local SDK is installed at `%USERPROFILE%\.dotnet`. In Git Bash:
`export DOTNET_ROOT="$USERPROFILE/.dotnet" PATH="$USERPROFILE/.dotnet:$PATH"`

```bash
# Backend: from the repo root
dotnet restore DebateLeague.sln
dotnet build DebateLeague.sln            # expect 0 errors, 0 warnings (warnings are errors)
dotnet test DebateLeague.sln             # 165 tests, about 40 s; needs Docker (PostgreSQL via Testcontainers); see "Tests" below

# Database: PostgreSQL in docker compose (host port 5433, so it does not clash with a local PostgreSQL)
docker compose up -d db
# Migrations are NOT applied on startup. Run from DebateLeague.API/
cd DebateLeague.API
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev"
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
npm run dev                              # http://localhost:3000 (strict port: CORS allows only this)
npm run build                            # typecheck + bundle to build/
npm run lint && npm run typecheck && npm test   # Vitest; lint has warnings, no errors
npm run test:e2e                         # Playwright; see "End-to-end tests" below
```

## Containers and deployment (Phase 8)

Build from the repository root:

```bash
docker build -f docker/api.Dockerfile -t debateleague-api .                    # the API
docker build -f docker/api.Dockerfile --target migrate -t debateleague-migrate .  # one-shot EF migration bundle
docker build -f docker/web.Dockerfile -t debateleague-web .                    # SPA on nginx

cp .env.example .env   # fill in POSTGRES_PASSWORD, JWT_SIGNING_KEY, PUBLIC_ORIGIN
docker compose -f docker-compose.prod.yml --env-file .env up -d --build
```

- Order: db healthy, then `migrate` runs and exits, then `api`, then `web`. The API never applies migrations itself.
- The browser talks only to nginx (`web`), which proxies `/api` and the WebSocket `/chathub` to the API, so the SPA is built with relative URLs (`VITE_API_URL=/api`, `VITE_HUB_URL=/chathub`) and one image fits every host name. TLS is terminated in front of nginx, which must send `X-Forwarded-Proto`; the API runs with `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`.
- All images run as non-root users. The dev compose file (`docker-compose.yml`, only a database on port 5433) and the production template use different project names so they do not collide.
- **Release flow:** `git tag vX.Y.Z && git push origin vX.Y.Z` runs `.github/workflows/release.yml`: build and push the images to GHCR, deploy to staging over SSH (`deploy/deploy.sh`), wait for the `production` environment's approval, deploy to production, create the GitHub release. `rollback.yml` redeploys an earlier tag. Hosting is one VPS with two compose stacks behind one Caddy (`deploy/caddy`); the whole runbook (setup, secrets, backups, restore, rollback, key rotation) is `docs/DEPLOYMENT.md`. Rolling back never undoes migrations.
- **Behind the proxy chain** (Caddy, then nginx, then the API) nginx resolves the real client address (`set_real_ip_from` the private ranges) and sends exactly one `X-Forwarded-For` value, because the API's forwarded-headers middleware only trusts what the container gets as one address. Keep that if you change `docker/nginx.conf`, or the auth rate limit becomes one bucket for everybody.
- CI builds all three images on every PR, fails on vulnerable NuGet packages and on high advisories in the frontend's runtime dependencies, and CodeQL and Dependabot run weekly.

## Tests

| Folder | What | Notes |
|---|---|---|
| `DomainTests/` | Entity rules: the debate state machine, word budgets | Plain unit tests |
| `ApplicationTests/` | `PlayerStats` math | Plain unit tests |
| `AIEvaluationTests/` | Response parser (fences, clamping, malformed output) and mock scorer determinism | Never calls OpenAI |
| `IntegrationTests/` | The real API in-process | Details below |

- `Infrastructure/DebateLeagueApiFactory.cs` runs the API with `WebApplicationFactory<Program>`:
  - It uses PostgreSQL: one container (Testcontainers, `postgres:17-alpine`) for the whole run and a fresh database per test class. Set `TEST_POSTGRES_CONNECTION` to use an existing server instead (for example a CI service container). The schema comes from the real migration, run by a hosted service registered *first*, so the worker never sees a missing schema.
  - AI is mocked and test JWT settings are supplied.
  - The real `DebateEvaluationWorker` runs, polling every second.
  - Use `QueryDbAsync` to assert on database state.
- `Infrastructure/ApiDriver.cs` holds typed helpers that drive the API the way the frontend does: `RegisterAsync`, `CreateGroupAsync`, `SetUpTwoPlayerDebateAsync`, `PlayTwoPlayerDebateAsync`, `WaitForStatusAsync`, and others. Reuse them.
- What each integration class covers:
  - `AuthTests` and `GameFlowTests` pin working behavior and must stay green.
  - `EvaluationPipelineTests` covers exactly-once evaluation, concurrent claims, owner-only requests, expiry, crash recovery and the stats recompute.
  - `ConcurrencyTests` covers the `xmin` optimistic-concurrency tokens and their 409.
- There are no open known-bug tests. When you confirm a bug, write a test that asserts the *correct* behavior and mark it `[KnownBugFact("…", "Phase N")]` (skipped by default; `RUN_KNOWN_BUGS=1` runs it and it fails). **When you fix it, change it to `[Fact]` and move it to the matching test class.**
- Evaluation happens in the background worker, so wait with `WaitForStatusAsync`, never a fixed sleep.
- **End-to-end tests** (`debate-league-frontend/e2e/`, Playwright, Chromium): two browser contexts play one full debate (sign-up, invitation link, votes, teams, arguments, AI result through the mock scorer, leaderboard), plus the invalid-invite and login-redirect flows. `playwright.config.ts` starts Vite and the API itself (throwaway JWT key, mock AI, 1 s worker poll); you only need PostgreSQL with the migrations applied (`docker compose up -d db`, then the `dotnet ef database update` command above). `E2E_DB_CONNECTION` overrides the connection string; the first run needs `npx playwright install chromium`. Every test registers uniquely named users, so it does not depend on existing data. Use role/label selectors (the accessibility labels are part of the contract).
- CI (`.github/workflows/ci.yml`) runs the backend build and tests, the frontend lint, tests and build, and the Playwright suite (service container PostgreSQL) on every PR. `secret-scan.yml` runs gitleaks.

## Known fragile areas (verified by running the app; updated after Phase 2)

Read these before touching the related code. Don't "fix" them as a side effect of an unrelated change. Raise them instead.

1. **Secrets in git history.** History was rewritten in Phase 0. The 22 old GitHub PR refs still point at the old commits until GitHub Support purges them (see the roadmap's owner actions).
2. **Turn engine (fixed in Phase 3, read before changing it).** `TurnService` owns the turn rules: only the holder or the group owner may complete or skip; a first skip sends a player to the back of their team's line, a second skip forfeits; an expired turn counts as a skip (the worker does it via `SkipExpiredTurnsAsync`, and `IsUsersTurnAsync` is false once a turn has expired); when nobody is eligible any more the debate is queued for evaluation, or closed if nobody argued. `ArgumentService` still completes the turn after an argument.
3. **Errors (Phase 4, D10).** Services throw `DomainException` (or `NotFoundException`, `ForbiddenException`, `ConflictException`) and `API/Errors/ApiExceptionHandler` turns them into 400/404/403/409 `application/problem+json`, with the text also in a `message` field for the frontend. Anything else is a 500 with no internals outside Development. Controllers should not catch domain exceptions. Responses written by hand as `{ message }` still exist for simple "not found" cases.
4. **Authorization (Phase 4).** `Application/Services/GroupAccess` holds the membership and ownership rules, and services call it with `ICurrentUser`. Everything under a group (group, members, debates, votes, arguments, results, teams, turns, messages) needs a token and membership; creating a debate and creating teams need ownership. The hub checks membership before joining or speaking, and its client-callable broadcast methods are gone. There are no ASP.NET authorization policy classes: the checks live in the services on purpose, so they are testable without HTTP.
5. **Validation (Phase 4, D11).** Input DTOs carry DataAnnotations and invalid input is a 400 `ValidationProblemDetails`. Passwords need 8+ characters, usernames 3–30. `groupId` is an int but the JSON still accepts `"5"`. Emails are compared case-insensitively and stored lower-cased.
6. **Status lifecycle (fixed in Phase 3).** The worker moves `Upcoming` debates to `Active` when their start date arrives. `PUT /Debate/{id}` ignores the `status` field (it stays in the DTO for compatibility), changes only topic and dates, and returns 409 once the debate is over. Status changes only through the `DebateRound` methods.
7. **Evaluation edge cases.**
   - `OpenAIDebateScorer` retries 3 times with a timeout and JSON mode, then throws; it never substitutes mock scores. Player text goes into escaped, tagged blocks (`EvaluationPrompts`).
   - The worker gives up on a debate after 5 failed evaluations (until the app restarts). A debate left in that state needs a look at the logs.
   - Crash recovery (`RecoverInterruptedAsync`) assumes a single instance (D15).
8. **Database (Phase 5).** PostgreSQL only; the connection string comes from `ConnectionStrings:Default`. There is one baseline migration (`InitialCreate`); older SQLite databases (`debate.db`) are not upgraded, recreate them. `User`, `DebateRound`, `Team` and `TeamMember` carry an `xmin` concurrency token, so a conflicting save throws `DbUpdateConcurrencyException`, which the exception handler returns as 409. Message rows survive the deletion of their debate (`SET NULL`). `DateTime` values written to the database must be UTC. In production apply migrations from a bundle (`dotnet ef migrations bundle`) as a deployment step, never at app start.
9. **Packages and build (Phase 4).** NuGet versions live in `Directory.Packages.props` (central package management), and `Directory.Build.props` turns warnings into errors. The legacy `Microsoft.AspNetCore.SignalR` 1.2.0 package is gone. SQLite is gone, so the `SQLitePCLRaw` advisory and its suppression are gone too. Check with `dotnet list DebateLeague.sln package --vulnerable --include-transitive`.
10. **Frontend** (Phase 6):
    - Server data goes through TanStack Query hooks in `src/api/queries.ts` (one `keys` object; the cache is cleared on login and logout; the `DebateEvaluated` event invalidates results and leaderboards). Types come from `src/api/types.ts`. The debate room is `screens/DebateRoomScreen.tsx` plus `components/room/*`; the room hooks poll every 3 s only while a debate is being evaluated, and `SignalRProvider` exposes the connection `status`, rejoins groups and reloads queries after a reconnect. New code is TypeScript (`.tsx`); `AuthContext` and `SignalRContext` are typed.
    - Notifications use `components/Toast.tsx` (`useToast()`, no `alert()`), render errors are caught by `components/ErrorBoundary.tsx`, and the sign-up rules in `utils/validation.ts` mirror the server DTO attributes (change both together). Tailwind v4 removed `bg-opacity-*`; write `bg-black/50`.
    - Phase 6 is mostly done (see the roadmap). Vite, TypeScript (`allowJs`, files still `.jsx`) and a single Tailwind v4 are done (CSS is about 6 kB gzipped). Do not add an unlayered `* { margin: 0 }` style, because it beats Tailwind v4 utilities.
    - ESLint reports 2 warnings (`setState` inside the SignalR effect); Create Teams and Create Debate are shown only to the group owner.
    - The access token is kept in `sessionStorage` (one account per tab); the refresh token is an httpOnly cookie named `dl_rt_<userId>`, so several accounts can be signed in at once. `services/api.js` refreshes on a 401 and retries once.
11. **Line endings.** The repo mixes CRLF and LF files, and `core.autocrlf=true`. Git Bash `sed -i` silently converts CRLF to LF, which turns a 3-line change into a whole-file diff.
    - Edit existing files with the Edit tool, or with Python reading and writing **bytes**.
    - Check `git diff --cached --numstat` before committing.
12. **Leftovers.**
    - Logging uses `ILogger` everywhere except the `recompute-stats` command's console output. Do not log message contents.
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
