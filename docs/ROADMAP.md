# DebateLeague: production-readiness roadmap

This is the plan for taking DebateLeague to a production release. **Read it at the start of every session.** Update the status, the decision log and the "Next up" section whenever a step lands.

- Last updated: 2026-11-12
- Approved by the repo owner: 2026-11-12

## How to work this plan

- **Consult the owner on every big architectural decision before implementing it.** These are the items marked ⚖️ below, plus anything similar that comes up: new projects, layers, patterns, frameworks or infrastructure; database or schema strategy; changes to auth or security models; breaking API contracts; adding a new dependency. Present the options with a recommendation, wait for an answer, and then record the answer in the decision log.
- Small, local fixes that follow an already-decided direction don't need a consultation. Examples are a missing `.Include`, a validation attribute, or a namespace fix.
- Each phase gets its own branch (`phaseN/<name>`) and its own PR. Branches are stacked on the previous phase until that phase is merged.
- After every change, run `dotnet build DebateLeague.sln && dotnet test DebateLeague.sln`, plus the frontend build and tests when the frontend changes.
- When fixing a bug that has a `[KnownBugFact]` test, change that test to `[Fact]` in the same PR (see CLAUDE.md, "Tests").
- Steps marked **[API change]** change the HTTP or SignalR contract. Ship each one together with the matching frontend change.
- Steps marked **[Schema]** need an EF migration.

## Status

| Phase | What | Status | Branch / PR |
|---|---|---|---|
| 0 | Secret leak remediation | ✅ Code merged. ⏳ Owner actions pending (see below) | PR #23 (merged) |
| 1 | Safety net: integration tests and CI | ✅ Merged | PR #24 (merged) |
| 2 | Architecture | 🚧 In progress. D1–D6 decided | `phase2/architecture` |
| 3 | Domain debt | Not started | — |
| 4 | Technical debt and security | Not started | — |
| 5 | PostgreSQL | Not started | — |
| 6 | Frontend (Vite, TS, Router, TanStack Query) | Not started | — |
| 7 | Testing (continuous) | Started (Phase 1 suite) | — |
| 8 | DevOps | Started (CI and secret scan) | — |
| 9 | Release checklist | Not started | — |

### Open actions for the owner

- [ ] Confirm **both** leaked OpenAI keys are revoked: the keys ending `...k8UA` and `...FX4A`.
- [ ] Ask GitHub Support to purge the 22 old PR refs (`refs/pull/1`–`22`), which still point at pre-rewrite history with the keys. Old commit SHAs: `f1cb25df`, `b906d22f`, `3ab594b6`, `ba7643ef`, `9ed70c27`.
- [ ] Turn on secret scanning and push protection: GitHub → Settings → Code security.
- [ ] Re-clone any other copies of the repo, because their history was rewritten.
- [ ] Delete `C:\Users\Domce\DebateLeague-backup-2026-11-12\` once GitHub confirms the purge. It contains the old keys.
- [ ] Open and merge the PRs, `phase0/secrets-config` first, then `phase1/safety-net`. Check that the CI and secret-scan workflows are green (the repo is private, so they couldn't be checked from the session).
- [ ] For local runs, set a dev JWT key from `DebateLeague.API/`: `dotnet user-secrets set "JWT:SigningKey" "<64+ chars>"`.

### Next up

Phase 2 is in progress on `phase2/architecture`. D1–D6 are decided (see the decision log). The work happens in this order:

1. Persistence moves to Infrastructure, plus `IAppDbContext`, namespace fixes, stub removal and DI extensions.
2. Domain: exceptions, the status state machine, and D6 removals, with a migration.
3. The evaluation pipeline: scorer split, worker, stats, `IDebateNotifier`.
4. `ICurrentUser` and the urgent votes-DTO fix.
5. Documentation.

## Decision log

| # | Decision | Choice | When |
|---|---|---|---|
| A1 | Secret leak cleanup | Rotate keys, rewrite history with `git filter-repo --replace-text`, force-push, delete the 10 `claude/*` branches | 2026-11-12 (done) |
| A2 | Production hosting | Not decided yet. Stay host-agnostic and container-based | 2026-11-12 |
| A3 | Production database | PostgreSQL. SQLite only for local and test, if at all | 2026-11-12 |
| A4 | Frontend modernization | Vite + TypeScript + React Router + TanStack Query, single Tailwind v4 | 2026-11-12 |
| A5 | Local secrets | `dotnet user-secrets` in dev, environment variables in prod, validated with `ValidateOnStart` | 2026-11-12 (done) |
| A6 | Integration test database | Temp-file SQLite per test class, built by the real migrations. Testcontainers Postgres after Phase 5 | 2026-11-12 (done) |
| A7 | Known bugs in tests | `[KnownBugFact]` asserts the correct behavior, skipped unless `RUN_KNOWN_BUGS=1`, and becomes `[Fact]` once fixed | 2026-11-12 (done) |
| D1 | Data access | `IAppDbContext` in Application, implemented by `DebateDbContext` in Infrastructure. Services keep their EF LINQ queries. No repositories | 2026-11-12 |
| D2 | Domain model | A gradual rich model: entity methods enforce invariants, and setters become private as each area is touched. Not a full DDD rewrite | 2026-11-12 |
| D3 | Evaluation runner | One in-process `DebateEvaluationWorker`, woken by a `Channel` plus polling. It claims a debate atomically (`AwaitingEvaluation` → `Evaluating`) and writes everything in one `SaveChanges`. No Hangfire, no broker | 2026-11-12 |
| D4 | Debate statuses | Append `AwaitingEvaluation = 4` and `Evaluating = 5`; the existing values 0–3 are unchanged. A failed evaluation returns the debate to `AwaitingEvaluation` | 2026-11-12 |
| D5 | Player stats | Keep the counters on `User`, updated exactly once inside the evaluation transaction. Add a recompute command to repair old double-counted data | 2026-11-12 |
| D6 | Unused domain pieces | Remove the `Question` entity and table, `DebateRound.Result`/`WinnerId`, the `Stance` enum and the Question DTOs | 2026-11-12 |

## ⚖️ Pending architectural decisions (consult the owner before implementing)

These are listed in the order they come up. The recommendation is a starting point, not a decision.

| # | Phase | Question | Recommendation |
|---|---|---|---|
| D7 | 3 | Invite-by-username: add the user directly (current) or create a pending invitation? | A pending invitation the user accepts. |
| D8 | 3 | One argument per user per debate (current) or one per turn? | Keep one per debate and document it. |
| D9 | 4 | Auth tokens | A 1-hour access token plus a rotating refresh token in an httpOnly cookie. **[API change] [Schema]** |
| D10 | 4 | Error response format | RFC 7807 ProblemDetails, keeping a `message` field for the transition. **[API change]** |
| D11 | 4 | Validation | DataAnnotations (no new dependency), or FluentValidation. |
| D12 | 5 | Migrations on the switch to Postgres | Reset to one Postgres baseline `InitialCreate`, assuming no production data to keep. |
| D13 | 6 | API types in the frontend | Generate them from OpenAPI with `openapi-typescript`. |
| D14 | 8 | Hosting platform, when ready | Open (see A2). |
| D15 | 8 | SignalR scale-out | A single instance first. A Redis backplane or Azure SignalR only when going multi-instance. |

---

## The plan

### Phase 0: secret leak (✅ code done)

What was done:
- Typed `JwtOptions` and `OpenAIOptions` (`DebateLeague.Application/Options/`) with `ValidateOnStart`. The app fails at startup without a 64-character or longer JWT key, or without an OpenAI key when AI is enabled.
- `appsettings.json` was recommitted with non-secret settings only, and `UserSecretsId` was added.
- `secret-scan.yml` (gitleaks over full history) and `.pre-commit-config.yaml` were added.
- History was rewritten (86 commits), and `main` was force-pushed (`9ed70c2` → `3464a45`). A fresh clone was verified clean.
- The 10 `claude/*` branches were deleted.

What remains is the owner actions listed above.

### Phase 1: safety net (✅ done)

- `DebateLeague.Tests/IntegrationTests/` contains `DebateLeagueApiFactory`, `ApiDriver` and `KnownBugFactAttribute`.
- 17 characterization tests (`AuthTests`, `GameFlowTests`) pass.
- 10 `KnownBugTests` are verified to fail when enabled.
- `.github/workflows/ci.yml` builds and tests the backend with coverage, and builds the frontend (with `CI=false` until Phase 6).

### Phase 2: architecture (size L), after decisions D1–D6

Target dependency rule: `Domain ← Application ← Infrastructure ← API`.

1. **Domain:** entity methods for invariants (`DebateRound` state machine, `Team.ConsumeWords`, turn and leadership rules, `Invitation.Accept`), plus domain exceptions (`DomainException`, `NotFoundException`, `ForbiddenException`, `ConflictException`).
2. **Application:** use cases only.
   - Add `IAppDbContext` and inject `TimeProvider`.
   - Split `AIService` into `IDebateEvaluationService` (orchestration) and `IDebateScorer` (with `OpenAIDebateScorer` and `MockDebateScorer`), plus a prompt and parser class.
   - Rename `IDebateHubContext` to `IDebateNotifier`, with all notifications going through it.
   - Delete the empty stubs: `INotificationService`, `IScoreService`, their implementations, and `CreateGroupDto`/`DebateDto`/`UserDto`.
   - Fix namespaces: `ITokenService` (`DebateApp.Interfaces`), `IMessageService`/`MessageService` (global), and `DebateEvaluationBackgroundService` (`DebateLeague.API.Services`).
   - Add an `AddApplication()` DI extension.
3. **Infrastructure:**
   - Move `DebateDbContext`, the factory, the migrations, and new `IEntityTypeConfiguration<T>` classes here.
   - Move the OpenAI scorer, `TokenService`, `IPasswordHasher` and the workers here.
   - Delete the stub classes and the Hangfire package.
   - Add an `AddInfrastructure(IConfiguration)` DI extension.
4. **API:** thin controllers with an `ICurrentUser` service. `Program.cs` does composition only. `DebateHubContextAdapter` becomes the `IDebateNotifier` implementation.
5. **Evaluation pipeline** (D3/D4):
   - The final argument moves the debate to `AwaitingEvaluation`.
   - A single worker claims it atomically, then scores and writes the `AIResult`, the `IndividualEvaluation` rows and the user stats in one transaction, and notifies.
   - Add unique indexes on `AIResults(DebateRoundId)` and `IndividualEvaluations(DebateRoundId, UserId)` **[Schema]**.
   - Expired debates go through the same path. `POST /AI/evaluate/{id}` becomes owner-only and only enqueues work **[API change]**.
   - Add a concurrency test: two simultaneous final submissions produce exactly one evaluation.
6. **Scoring** (D5): a single owner of the stat math, updated exactly once, plus a recompute command.
   - Fixes `KnownBugTests`: `Evaluation_TriggeredAgain_*` and `Evaluation_UpdatesWinsLossesAndDebateCount`.

### Phase 3: domain debt (size M)

- **Turns:**
  - Include `TeamMember.Team` in `AdvanceToNextTurnAsync`.
  - Only the turn holder or the group owner may complete or skip.
  - Enforce `TurnExpiresAt` (auto-skip).
  - Define an explicit end of the turn sequence.
  - Fixes: `CompleteTurn_*` and `SkipTurn_*`.
- **Lifecycle:**
  - A scheduler moves debates from `Upcoming` to `Active`.
  - `PUT /Debate` can't set an arbitrary `Status` **[API change]**.
  - Validate the date order on update, and use UTC everywhere.
- **Arguments:** the server derives `IsPro` from the user's team. Drop `IsAI`/`UserId` from the create DTO **[API change]**. D8.
- **Teams:**
  - Remove `PUT /Team/member/{id}/words` **[API change]**.
  - `DeclineLeadership` returns 400, not a throw.
  - Only the group owner may create teams, and only during voting.
- **Groups and invitations:**
  - Remove or owner-gate `POST /Group/{id}/join` **[API change]** (fixes `JoinGroup_*`).
  - Listing invitations is owner-only.
  - Generate codes with `RandomNumberGenerator`.
  - D7.
- **Messages:** members only. Pagination returns the newest page.
- **Leaderboard:** remove the N+1 queries and clamp `top`.

### Phase 4: technical debt and security (size M)

- **Errors:** ProblemDetails plus an `IExceptionHandler` that maps domain exceptions to 400/403/404/409. No stack traces outside Development (D10). Fixes `OutOfTurnArgument_*`.
- **Authorization:** `GroupMember`, `GroupOwner` and `TurnHolder` policies.
  - Endpoints that are anonymous today require authentication.
  - Hub methods check membership.
  - Remove the client-callable broadcast hub methods **[API change]**.
  - Fixes `CreateDebate_*` and `GroupMembers_*`.
- **Data exposure:** `GET /Debate/{id}/votes` leaks `User.PasswordHash` and email, so return a `VoteReadDto` instead. **Urgent; do it early in Phase 2 if convenient.** Fixes `VotesEndpoint_*`.
- **Validation:** attributes on every input DTO (D11), and `GroupId` becomes an `int` **[API change]**. Fixes `Register_WithEmptyCredentials_*`.
- **Auth hardening:** rate-limit `/Auth/*`, refresh tokens (D9), case-insensitive email.
- **Transport:** CORS origins from configuration, forwarded headers, HSTS, security headers.
- **AI:** a system prompt with user content delimited as data, JSON-schema structured output, clamped scores, timeouts and retries.
- **Observability:** replace `Console.WriteLine` with `ILogger`, add `/health/live` and `/health/ready`, and optionally OpenTelemetry.
- **Packages and build:**
  - Remove the legacy `Microsoft.AspNetCore.SignalR` 1.2.0 and `SignalR.Core` 1.1.0, along with their vulnerable dependencies.
  - Remove the duplicate package references and bump the SQLite native library.
  - Add `Directory.Build.props` (`TreatWarningsAsErrors`), Central Package Management and `.editorconfig`.
  - Fix the 8 warnings, and fix or delete `DebateLeague.API.http`.

### Phase 5: PostgreSQL (size M)

- Use Npgsql, with the connection string from `ConnectionStrings:Default`; it's hard-coded today in `Program.cs` and `DebateDbContextFactory`.
- Reset to a single Postgres baseline migration (D12).
- Use `xmin` concurrency tokens, indexes for the hot queries, and a review of the cascade rules.
- Local Postgres runs in docker compose. Integration tests use Testcontainers.
- Migrations are applied by an `efbundle` step in CD, never at app start.

### Phase 6: frontend (size L), in parallel with Phases 3–4

- **Tooling:** CRA → Vite + TypeScript (strict, migrated gradually), `VITE_*` env vars, ESLint and Prettier, and the CRA boilerplate removed.
- **Tailwind:** a single v4 setup via `@tailwindcss/vite`, with the theme in `@theme`. Gzipped CSS goes from about 320 kB to a few kB.
- **Routing:** React Router (`/login`, `/groups`, `/groups/:groupId`, `/groups/:groupId/debates/:debateId`, `/leaderboard`, `/join/:code`) with protected routes.
- **Data:** TanStack Query, with SignalR events invalidating queries, and typed API calls (D13).
- **Auth:** no `window.location` reload on 401, silent refresh, and the token kept in memory.
- **SignalR:** rejoin groups on reconnect, clean up listeners, and show the connection status.
- **UI:** split `DebateRoomScreen.js` (574 lines), and add an error boundary, toasts, form validation, loading and empty states, an accessibility pass, and fixes for the `exhaustive-deps` warnings.
- **CI:** remove `CI=false` and turn on the frontend tests.

### Phase 7: testing (continuous)

- **Backend:**
  - Domain unit tests.
  - Application tests with fakes: turn engine, team creation, evaluation idempotency, scoring math, invitations.
  - API integration tests: full flow, authorization matrix, validation, ProblemDetails, SignalR hub membership.
  - AI parser tests with malformed output. Never call OpenAI.
  - The concurrency test for evaluation.
  - Move to xunit v3, with a coverage gate (≥70% on Application).
- **Frontend:** Vitest, Testing Library and MSW, plus Playwright end-to-end tests on the compose stack (two players, one full debate).
- **Optional:** a k6 load test before release.

### Phase 8: DevOps

- **CI:**
  - warnings as errors
  - fail the build on vulnerable packages
  - frontend lint, typecheck, test and build
  - gitleaks and CodeQL
  - Playwright end-to-end tests
  - Dependabot
  - branch protection on `main`
- **Containers:**
  - API Dockerfile: multi-stage, non-root user, `HEALTHCHECK`.
  - Frontend nginx image, with SPA fallback and proxying of `/api` and `/chathub` over WebSocket.
  - `docker-compose.yml` for dev and a prod template.
- **CD:** on a `v*` tag, push images to GHCR, produce the migration bundle artifact, and deploy to staging, then production with manual approval. The target is pluggable (D14).
- **Operations:** env-based config, health checks, JSON logs, Postgres backups with a tested restore, and SignalR scale-out documented (D15).
- **Docs:** README, CLAUDE.md, `CHANGELOG.md`, `SECURITY.md`, and a runbook covering deployment, rollback, key rotation and the stats recompute.

### Phase 9: release checklist

- Keys rotated, history clean (gitleaks over all refs), and the PR refs purged.
- CI green: no High vulnerabilities, coverage gate met, Playwright green on staging.
- Migrations applied to staging from the bundle, and a backup restore rehearsed.
- Stats recompute run if any pre-release data is kept.
- Tag `v1.0.0`, promote to production, smoke-test production, and play one full debate round.

## Verification per phase

- **Every PR:** `dotnet build DebateLeague.sln` and `dotnet test DebateLeague.sln`. For the frontend, `npm run lint && npm run typecheck && npm test && npm run build` once Phase 6 lands.
- **Phases 2–4:** each `[KnownBugFact]` linked to the phase becomes a passing `[Fact]`. `RUN_KNOWN_BUGS=1 dotnet test` shows only the bugs still open.
- **Phase 5:** `docker compose up`, the migration bundle on an empty Postgres, and the full suite on Testcontainers.
- **Phase 6:** Playwright with two browser contexts playing one debate. Check the CSS bundle size.
- **Phase 8:** a test tag produces images and a bundle, and staging passes its health checks.
