# DebateLeague: production-readiness roadmap

This is the plan for taking DebateLeague to a production release. **Read it at the start of every session.** Update the status, the decision log and the "Next up" section whenever a step lands.

- Last updated: 2026-11-25 (end of the Phase 5 session, #27 merged; see "Session handoff" below)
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
| 2 | Architecture | ✅ Merged (its commits came in with #25) | `phase2/architecture` |
| 3 | Domain debt | ✅ Merged | PR #25 |
| 4 | Technical debt and security | ✅ Merged (squashed) | PR #26 |
| 5 | PostgreSQL | ✅ Merged (squashed) | PR #27 |
| 6 | Frontend (Vite, TS, Router, TanStack Query) | In progress: steps 1 (Vite, TS, Tailwind v4, Vitest, ESLint), 2 (React Router), 3 (OpenAPI types, TanStack Query) and 4 (debate room split) done | `phase6/frontend` |
| 7 | Testing (continuous) | In progress: 165 tests (domain, application, hub, AI parsing and prompts, migration, integration) | — |
| 8 | DevOps | Started (CI and secret scan) | — |
| 9 | Release checklist | Not started | — |

### Open actions for the owner

- [ ] Confirm **both** leaked OpenAI keys are revoked: the keys ending `...k8UA` and `...FX4A`.
- [ ] Ask GitHub Support to purge the 22 old PR refs (`refs/pull/1`–`22`), which still point at pre-rewrite history with the keys. Old commit SHAs: `f1cb25df`, `b906d22f`, `3ab594b6`, `ba7643ef`, `9ed70c27`.
- [ ] Turn on secret scanning and push protection: GitHub → Settings → Code security.
- [ ] Re-clone any other copies of the repo, because their history was rewritten.
- [ ] Delete `C:\Users\Domce\DebateLeague-backup-2026-11-12\` once GitHub confirms the purge. It contains the old keys.
- [x] Merge the Phase 0 and Phase 1 PRs (#23, #24).
- [x] Merge Phases 2, 3 and 4 (#25, #26).
- [x] Merge PR #27 (Phase 5).
- [ ] Local setup after Phase 5 (SQLite is gone; old `debate.db` files are not upgraded and hold no data worth keeping). From the repo root: `docker compose up -d db` (PostgreSQL on host port 5433). From `DebateLeague.API/`: `dotnet user-secrets set "JWT:SigningKey" "<64+ chars>"`, then `dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=debateleague;Username=debateleague;Password=debateleague_dev"`, then `dotnet ef database update --project ../DebateLeague.Infrastructure --startup-project .`, then `dotnet run`.
- [ ] Optional: delete `debate.db` files left from the SQLite days. A PostgreSQL server is already running on this machine's port 5432 (not ours); compose uses 5433 to stay clear of it.
- [ ] Try the app in a browser once: log in, wait for a token refresh (set `JWT:AccessTokenMinutes` to 1 to see it fast), play a debate with two accounts in two tabs, check pending invitations. Nobody has clicked through the frontend since Phase 3.

### Next up

Phase 6 (frontend: Vite, TypeScript, React Router, TanStack Query). Branch `phase6/frontend` off `main`.

Progress on `phase6/frontend`: **step 1 done** (Vite 8, TypeScript with `allowJs`, a single Tailwind v4 via `@tailwindcss/vite` with the theme in `@theme`, Vitest, ESLint flat config, Prettier; CRA removed; env vars are now `VITE_API_URL` and `VITE_HUB_URL`; CI runs lint, test and build without `CI=false`). Gzipped CSS went from about 320 kB to 6 kB. Checked: build, lint (0 errors, 16 warnings), 5 unit tests, and the login screen renders in a browser. **Not checked**: a full click-through against the API. **Step 2 done**: React Router v7 with protected routes, deep links that survive the login redirect, `/join/:code` (accepts the invitation code), and no `window.location` reload on sign-out (an `auth:signed-out` event instead). 9 unit tests; checked in a browser that an anonymous deep link lands on `/login`; not checked against the API. **Step 3 done**: `[ProducesResponseType<T>]` on every controller action plus named response records (the OpenAPI document had no response types before; JSON bodies are unchanged and all 165 backend tests pass); `openapi.json` is committed and `npm run gen:api` writes `src/api/schema.d.ts`; TanStack Query hooks for groups, invitations, leaderboard, stats and debate results; the cache clears on login/logout; `DebateEvaluated` invalidates results and leaderboards. Dependencies added: `@tanstack/react-query`, `openapi-typescript` (dev); TypeScript pinned to 5.9 because `openapi-typescript` does not support 6. Checked in a browser against the real API on PostgreSQL: register, redirect, create group (refetch), leaderboard, debate room load, page reload keeps the session. Not checked: a full two-player debate. **Step 4 done**: `DebateRoomScreen` (577 lines of manual fetching and a hand-rolled polling interval) is now a short composition of `components/room/*` (header with connection status, voting, summary, evaluation banner, results, no-debate) on top of query hooks; polling happens only while the debate is `AwaitingEvaluation`/`Evaluating`; `ChatPanel` uses `useMessages` with SignalR pushes written into the cache; `AuthContext` and `SignalRContext` are TypeScript; SignalR shows its status and rejoins groups and reloads data after a reconnect; Create Teams and Create Debate show only to the group owner. Checked in a browser against the real API on PostgreSQL with two players (owner in the UI, second player through the API): create debate, vote, create teams, start, argue, live chat push, automatic move to results after the last argument (mock scorer), details view. That run found one bug, fixed with a test: an evaluated debate still showed the "AI is evaluating" banner in the details view. Not checked: a forced SignalR reconnect, or two real browser sessions. Remaining: then the leftovers below and Playwright.

Phase 6 also has to cover what the earlier phases left for the frontend:
- Show "Create Teams" only to the group owner (non-owners now get a 403 alert).
- Client-side password rule (8+ characters) and username rule (3 to 30), shown before submitting; the server's messages are in the `message` field of errors.
- The new auth flow in `services/api.js`: access token in `sessionStorage`, refresh on a 401 through the `dl_rt_<userId>` cookie (the body of `/Auth/refresh` and `/Auth/logout` is `{ userId }`), `auth:token-refreshed` event so SignalR reconnects with the new token. The plan says to keep the token in memory instead; one account per tab must keep working (that is why the cookie is per user).
- Pending invitations (`GET /Invitation/mine`, accept with `POST /Invitation/{code}/accept`) exist in `GroupsScreen.js` only; the router plan needs a `/join/:code` route.
- The two `exhaustive-deps` warnings, the failing CRA boilerplate test, and the three Tailwind versions (see CLAUDE.md, fragile areas).
- The SignalR hub only lets members join a group or debate room (`JoinGroup`, `JoinDebate` throw a `HubException` otherwise).

After Phase 6 the order is: Phase 8 (DevOps: Dockerfiles, CD with the `efbundle` migration step, Dependabot, branch protection), then Phase 9 (release checklist). Phase 7 (testing) continues throughout; its frontend part (Vitest, MSW, Playwright) belongs with Phase 6.

## Session handoff (read this when starting a new session)

State at the end of the Phase 5 session (2026-11-25):
- `main` has Phases 0 to 5 (#27 was squash-merged). Nothing else is in flight. The repository is `DomceKebabas/DebateLeague` on GitHub (private). The owner's git identity is `DNemanis`.
- 165 tests pass (`dotnet test DebateLeague.sln`, needs Docker running, about 40 s). `dotnet build` has 0 warnings and warnings are errors. The frontend builds with `npm run build` (use `CI=false` until Phase 6); its tests do not run.
- Open decisions: only **D13** (Phase 6), D14 (hosting, Phase 8) and D15 (SignalR scale-out, Phase 8). A2 (production hosting) is also undecided.
- Nothing has been run end to end in a browser since Phase 3; the frontend changes of Phases 3 and 4 (`GroupsScreen.js` invitations, `api.js` refresh, `AuthContext.js`) are only build-checked.

How the previous sessions worked (keep doing this):
- One branch per phase, `phaseN/<name>`; commit in steps; push the branch; open a PR with `gh`. The owner merges, and has been using squash merges, which is why a stacked branch needs `git rebase --onto origin/main <last-commit-already-in-main> <branch>` afterwards (then a `--force-with-lease` push, which needs the owner's OK).
- Consult the owner before architectural decisions and log the answer in the decision log above. Commits end with the `Co-Authored-By` line the app asks for; PR bodies end with the "Generated with Claude Code" line.
- `gh` is not on the Git Bash PATH. From PowerShell use `& "C:\Program Files\GitHub CLI\gh.exe"`. It is logged in as `DomceKebabas`. Its `pr view` prints a harmless "hint" to stderr that PowerShell reports as an error.
- The .NET SDK is user-local: in Git Bash run `export DOTNET_ROOT="$USERPROFILE/.dotnet" PATH="$USERPROFILE/.dotnet:$PATH"`.
- Git Bash heredocs that contain an apostrophe (for example "doesn't") can make the whole command fail to parse. Write such files with the Write tool, and put multi-line Python edit scripts in a file instead of a heredoc. Python edits must read and write bytes, or normalise CRLF and restore it, because the repo mixes CRLF and LF (see CLAUDE.md, fragile areas).
- Never delete or overwrite `debate.db` or anything else you did not create; the environment blocks that. Port 5432 on this machine is used by another PostgreSQL, so everything uses 5433.
- Do not call the real OpenAI API; `FeatureFlags:EnableAIEvaluation` stays false in tests.

Where things are (details in CLAUDE.md):
- Rules for turns: `TurnService`. Group and debate access rules: `Application/Services/GroupAccess.cs`. Errors: `API/Errors/ApiExceptionHandler.cs`. Sessions: `AuthController` and `RefreshTokenService`. Evaluation: `DebateEvaluationService` and `DebateEvaluationWorker` (the worker also activates upcoming debates and skips expired turns). Hub: `API/Hubs/DebateHub.cs`.
- Test helpers: `Tests/IntegrationTests/Infrastructure/ApiDriver.cs` (drive the API like the frontend) and `DebateLeagueApiFactory.cs` (PostgreSQL via Testcontainers; `TEST_POSTGRES_CONNECTION` to use an existing server).

## Decision log

| # | Decision | Choice | When |
|---|---|---|---|
| A1 | Secret leak cleanup | Rotate keys, rewrite history with `git filter-repo --replace-text`, force-push, delete the 10 `claude/*` branches | 2026-11-12 (done) |
| A2 | Production hosting | Not decided yet. Stay host-agnostic and container-based | 2026-11-12 |
| A3 | Production database | PostgreSQL. SQLite only for local and test, if at all | 2026-11-12 |
| A4 | Frontend modernization | Vite + TypeScript + React Router + TanStack Query, single Tailwind v4 | 2026-11-12 |
| A5 | Local secrets | `dotnet user-secrets` in dev, environment variables in prod, validated with `ValidateOnStart` | 2026-11-12 (done) |
| A6 | Integration test database | Temp-file SQLite per test class, built by the real migrations. Testcontainers Postgres after Phase 5 | 2026-11-12. Done in Phase 5: Testcontainers PostgreSQL, one database per test class |
| A7 | Known bugs in tests | `[KnownBugFact]` asserts the correct behavior, skipped unless `RUN_KNOWN_BUGS=1`, and becomes `[Fact]` once fixed | 2026-11-12 (done) |
| D1 | Data access | `IAppDbContext` in Application, implemented by `DebateDbContext` in Infrastructure. Services keep their EF LINQ queries. No repositories | 2026-11-12 |
| D2 | Domain model | A gradual rich model: entity methods enforce invariants, and setters become private as each area is touched. Not a full DDD rewrite | 2026-11-12 |
| D3 | Evaluation runner | One in-process `DebateEvaluationWorker`, woken by a `Channel` plus polling. It claims a debate atomically (`AwaitingEvaluation` → `Evaluating`) and writes everything in one `SaveChanges`. No Hangfire, no broker | 2026-11-12 |
| D4 | Debate statuses | Append `AwaitingEvaluation = 4` and `Evaluating = 5`; the existing values 0–3 are unchanged. A failed evaluation returns the debate to `AwaitingEvaluation` | 2026-11-12 |
| D5 | Player stats | Keep the counters on `User`, updated exactly once inside the evaluation transaction. Add a recompute command to repair old double-counted data | 2026-11-12 |
| D7 | Invite-by-username | A pending invitation the invited user accepts (`Invitation.InvitedUserId`, `GET /Invitation/mine`). The user is no longer added directly | 2026-11-23 |
| D8 | Arguments per debate | One per player per debate, kept. Chosen for short, quick games; multi-round debates are a possible later feature | 2026-11-23 (owner: "whatever makes the game more fun") |
| D9 | Auth tokens | A 1-hour access token (`JWT:AccessTokenMinutes`) plus a rotating refresh token in an httpOnly cookie, one cookie per user (`dl_rt_<userId>`) so several accounts can share a browser. Hashed in the new `RefreshTokens` table. Reuse of an old token after 30 s ends all of that user's sessions | 2026-11-24 |
| D12 | Migrations on the switch to Postgres | Reset to one Postgres baseline `InitialCreate`; the SQLite migrations (including the broken `SyncDatabaseSchema`) are deleted. No production data is kept, and existing local `debate.db` files are recreated | 2026-11-24 |
| D10 | Error format | RFC 7807 ProblemDetails from one `IExceptionHandler`, with a `message` field kept for the frontend | 2026-11-24 |
| D11 | Validation | DataAnnotations on the input DTOs, no new dependency | 2026-11-24 |
| D13 | API types in the frontend | Generate from the backend OpenAPI with `openapi-typescript` (new dev dependency, approved). Migration order: Vite and TS, Tailwind v4, Router, TanStack Query, split DebateRoomScreen | 2026-11-28 |
| D6 | Unused domain pieces | Remove the `Question` entity and table, `DebateRound.Result`/`WinnerId`, the `Stance` enum and the Question DTOs | 2026-11-12 |

## ⚖️ Pending architectural decisions (consult the owner before implementing)

These are listed in the order they come up. The recommendation is a starting point, not a decision.

| # | Phase | Question | Recommendation |
|---|---|---|---|
| D13 | 6 | API types in the frontend | **Decided 2026-11-28: `openapi-typescript`** (see the decision log). |
| D14 | 8 | Hosting platform, when ready | Open (see A2). |
| D15 | 8 | SignalR scale-out | A single instance first. A Redis backplane or Azure SignalR only when going multi-instance. |

---

## The plan

### Phase 0: secret leak (✅ code done)

What was done:
- Typed `JwtOptions` and `OpenAIOptions` (now in `DebateLeague.Infrastructure/Options/`) with `ValidateOnStart`. The app fails at startup without a 64-character or longer JWT key, or without an OpenAI key when AI is enabled.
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

### Phase 2: architecture (✅ done)

Branch `phase2/architecture`, in 5 commits (one per step).

What was done:
1. **Layering (D1):**
   - `DebateDbContext`, its factory and all migrations moved to `Infrastructure/Persistence`. Migration IDs are unchanged.
   - Application talks to the database through `IAppDbContext`.
   - `TokenService`, BCrypt (`IPasswordHasher`), OpenAI and the worker live in Infrastructure.
   - The `AddApplication()`/`AddInfrastructure()` DI extensions were added, and `Program.cs` does composition only.
   - Application now depends only on EF Core and the DI/logging abstractions.
   - The empty stubs, the orphan migration and Hangfire were deleted, and the stray namespaces fixed.
2. **Domain (D2, D4, D6):**
   - Domain exceptions were added.
   - `DebateStatus` gained `AwaitingEvaluation = 4` and `Evaluating = 5`.
   - `DebateRound` is now a state machine with a private `Status` setter.
   - Word budgets moved into `TeamMember`, and the user counters into `User.RecordDebate`.
   - `Question`, `Stance` and `Result`/`WinnerId` were removed (migration `RemoveUnusedDebateFields`).
3. **Evaluation pipeline (D3, D5):**
   - `DebateEvaluationService` is the single, atomic, idempotent evaluation path, and `DebateEvaluationWorker` replaces the Task.Run and the 5-minute timer.
   - `IDebateScorer` has two implementations, `OpenAIDebateScorer` and a deterministic `MockDebateScorer`, with a clamping parser.
   - `PlayerStats` is the single place the stat math lives. `dotnet run -- recompute-stats` repairs old data.
   - Unique indexes were added, with duplicate cleanup in the migration (`UniqueEvaluationPerDebate`).
   - `IDebateNotifier` carries all realtime pushes.
   - **[API change]** `POST /AI/evaluate/{id}` is owner-only and returns 202, 403, 404 or 409.
4. **API:** `ICurrentUser` replaces 25 copies of the claim parsing.
   - **[API change], done early from Phase 4:** `GET /Debate/{id}/votes` returns `VoteReadDto`, so password hashes and emails no longer leak.
   - Frontend: the two new statuses show as "Evaluating…", and the stale `status === 2` check is gone.
5. **Tests:** 71 total (64 pass, 7 skipped known bugs, all verified to fail).
   - 3 known bugs are now fixed and are regular tests.
   - New: `EvaluationPipelineTests` (concurrent claims, owner-only requests, expiry, crash recovery, recompute), `MigrationTests` (an upgrade with duplicate data), and unit tests for the state machine, the word budgets, `PlayerStats`, the parser and the mock scorer.
   - Verified against the real server: one debate produced 1 result and 2 evaluations, each score counted once, and W/L updated. Before, the same flow produced 2 results, 4 evaluations, doubled scores and no W/L.

Deviations from the plan (on purpose):
- No `IEntityTypeConfiguration<T>` classes. The model configuration is still 6 small blocks in `OnModelCreating`; it can be split when Phase 5 touches the mapping.
- The controllers' `try/catch` blocks stay until Phase 4's exception handler. Removing them now would change status codes.
- Turn, leadership and `Invitation.Accept` rules move into entities in Phase 3, when those areas are touched (D2: "as each area is touched").
- The concurrency test fires 8 simultaneous claims at one queued debate. Turn order makes two truly simultaneous final submissions impossible.

Carried over:
- **Phase 3:** the legacy `DebateRound.OverrideStatusByOwner` (for `PUT /Debate`) and `TeamMember.OverrideWordsUsed` (for `PUT /Team/member/{id}/words`) are to be removed together with those endpoints.
- **Phase 4:** `OpenAIDebateScorer` silently falls back to mock scores on failure, and there's no limit on evaluation retries.

### Phase 3: domain debt (✅ done)

Branch `phase3/domain-debt`, in 5 commits plus the docs/frontend commit. 111 tests (107 pass, 4 known bugs skipped, all verified to fail).

What was done:
1. **Turn engine:** `TurnService` includes the team, and only the turn holder or the group owner can complete or skip (403 otherwise). A first skip puts the player at the back of their team's line; a second skip forfeits. The worker skips expired turns (`SkipExpiredTurnsAsync`), and an expired turn no longer accepts an argument. When nobody is eligible, the debate is queued for evaluation, or closed if nobody argued. Fixes `CompleteTurn_*` and `SkipTurn_*`.
2. **Lifecycle:** the worker activates `Upcoming` debates (`ActivateStartedDebatesAsync`). `OverrideStatusByOwner` is gone, and `PUT /Debate/{id}` ignores `status`, validates the date order (400), refuses edits once the debate is over (409), and treats dates without a kind as UTC. **[API change]**
3. **Arguments (D8):** the server sets the author and `IsPro`; `isPro`, `isAI` and `userId` in the request body are ignored. **[API change]**
4. **Teams:** only the group owner can create teams (403, 404 for an unknown debate), and only while the debate is `Active`. `DeclineLeadership` returns 400. `PUT /Team/member/{id}/words` and `OverrideWordsUsed` were removed. **[API change]**
5. **Groups and invitations (D7):** invite-by-username creates a pending invitation (new column `Invitations.InvitedUserId`, migration `InvitationInvitedUser`) that only that user can accept. New endpoint `GET /Invitation/mine`. Listing a group's invitations is owner-only (403, 404). Codes come from `RandomNumberGenerator`. `POST /Group/{id}/join` was removed (fixes `JoinGroup_*`). **[API change] [Schema]**
6. **Messages:** members only (403, 404), page 0 is the newest messages (returned oldest to newest), and `take` is clamped to 1–100.
7. **Leaderboard:** the group leaderboard runs a fixed number of queries, and `top` is clamped to 1–100.
8. **Frontend:** `GroupsScreen` shows pending invitations with an Accept button.

Behavior changes the frontend should know about:
- The "Create Teams" button now fails with an alert for non-owners ("Only the group owner can create teams."). A follow-up is to show it only to the owner (Phase 6).
- Invitees must accept an invitation instead of being added at once.

Carried over to Phase 4: service errors still reach the client through each controller's `try/catch` (an out-of-turn argument is still a 500 until the exception handler lands), and the hub methods still don't check membership.

#### Original Phase 3 plan (for reference)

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

### Phase 4: technical debt and security (✅ done)

Branch `phase4/security`, 164 tests, 0 warnings (warnings are now errors).

What was done:
1. **Errors (D10):** `ApiExceptionHandler` maps domain exceptions to 400/403/404/409 ProblemDetails (with `message`), unexpected errors to a 500 without internals, and validation failures to `ValidationProblemDetails`. The controllers' `try/catch` blocks are gone, and services throw `DomainException` instead of `InvalidOperationException`. Fixes `OutOfTurnArgument_*`. **[API change]**
2. **Authorization:** `GroupAccess` (membership and ownership) is used by the group, debate, argument, team, turn and message services. All the formerly anonymous group endpoints need a token. `GET /Debate/active` without a group lists only the caller's groups. Only the group owner creates debates. The hub checks membership, and `NotifyNewArgument`, `NotifyNewVote` and `BroadcastDebateResults` were removed. Fixes `CreateDebate_*` and `GroupMembers_*`. **[API change]**
3. **Validation (D11):** DataAnnotations on every input DTO. `groupId` is an int (a JSON string is still accepted). Fixes `Register_WithEmptyCredentials_*`. **[API change]**
4. **Auth hardening (D9):** access tokens last 1 hour, `POST /Auth/refresh` and `POST /Auth/logout` use a rotating, hashed refresh token in an httpOnly cookie, `/Auth/*` is rate limited (20 per minute per IP, configurable), and emails are case-insensitive. New table `RefreshTokens` (migration `RefreshTokens`). Frontend: `api.js` refreshes on a 401 and retries once. **[API change] [Schema]**
5. **AI:** a system prompt, player text escaped inside tagged blocks, JSON mode, a timeout, 3 attempts, and no mock fallback. The worker stops retrying a debate after 5 failures.
6. **Transport and observability:** CORS origins from configuration, forwarded headers, HSTS, security headers, `/health/live` and `/health/ready`, and `ILogger` instead of `Console.WriteLine`.
7. **Packages and build:** the legacy SignalR 1.2.0 package (and its vulnerable dependencies) was removed, central package management and `Directory.Build.props` (warnings as errors) were added, and so were `.editorconfig` and a working `DebateLeague.API.http`.

Not done, on purpose:
- **No ASP.NET policy classes** (`GroupMember`, `GroupOwner`, `TurnHolder`): the rules live in the services (`GroupAccess`, `TurnService`) so they run the same from HTTP, the hub and the worker.
- **OpenTelemetry** (optional in the plan) was skipped.
- **(Resolved in Phase 5, SQLite is gone.) The SQLite native-library advisory** (`SQLitePCLRaw.lib.e_sqlite3` 2.1.10, High) is suppressed, not fixed. Upgrading the library makes SQLite reject a raw column name in the applied migration `SyncDatabaseSchema`, so a fresh database cannot be built. Phase 5 replaces the migrations with one Postgres baseline, which removes the problem; remove the suppression then.
- Frontend: registration shows the server's validation message, but there is no client-side check of the new password rule yet (Phase 6).

#### Original Phase 4 plan (for reference)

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

### Phase 5: PostgreSQL (✅ done)

Branch `phase5/postgres`, 165 tests, all running on a real PostgreSQL.

What was done:
1. **Provider (A3):** Npgsql replaces SQLite. The connection string comes from `ConnectionStrings:Default` (a secret: user-secrets in dev, an environment variable in production) and the app fails at startup without it.
2. **D12:** the SQLite migrations (and the broken `SyncDatabaseSchema`) were deleted and replaced by one baseline, `InitialCreate`. The `SQLitePCLRaw` advisory and its `NuGetAuditSuppress` are gone. Old `debate.db` files are not upgraded.
3. **Model:** `xmin` concurrency tokens on `User`, `DebateRound`, `Team` and `TeamMember` (a conflict returns 409); new unique indexes on `Users.Username`, `Invitations.Code`, `Turns(DebateRoundId, TurnNumber)` and `Arguments(DebateRoundId, UserId)`; an index on `Messages(GroupId, SentAt)`; and `Messages.DebateRoundId` is `SET NULL` on delete, so deleting a debate no longer fails when it has chat messages.
4. **Local:** `docker-compose.yml` runs PostgreSQL 17 on host port 5433 (5432 was already in use on this machine). The baseline migration was applied to it and checked (14 tables plus the history table).
5. **Tests:** Testcontainers starts one PostgreSQL for the run and gives every test class its own database; `TEST_POSTGRES_CONNECTION` points at an existing server instead. `MigrationTests` (it tested the old SQLite upgrade) was removed, and `ConcurrencyTests` was added.
6. **Packages:** Npgsql.EntityFrameworkCore.PostgreSQL 9.0.4 and Testcontainers.PostgreSql 4.17.0 (both approved).

Not done:
- The `efbundle` deployment step belongs to Phase 8 (CD); the command is documented in CLAUDE.md.
- CI was not changed. GitHub's Ubuntu runners have Docker, so Testcontainers should work there, but the first CI run on this branch has not been seen.

#### Original Phase 5 plan (for reference)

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
