# Changelog

All notable changes to DebateLeague. The format follows [Keep a Changelog](https://keepachangelog.com/), and the
project aims to follow [Semantic Versioning](https://semver.org/) from the first release.

## [Unreleased]

Everything below is the work toward 1.0.0 (see `docs/ROADMAP.md`). When the first release is tagged, this section
becomes `## [1.0.0] - <date>`.

### Added

- **Frontend (Phase 6):** Vite 8, TypeScript, React Router (protected routes, `/join/:code`), TanStack Query with
  SignalR-driven cache updates, API types generated from the backend's OpenAPI document, a debate room split into
  small components, toasts, an error boundary, client-side sign-up validation, an accessibility pass, a single
  Tailwind v4 (gzipped CSS from about 320 kB to 6 kB), Vitest unit tests and Playwright end-to-end tests that play a
  full two-player debate.
- **Operations (Phase 8):** Docker images for the API, the migration job and the web server; a production compose
  template; a Caddy reverse proxy with automatic HTTPS; release, deploy and rollback workflows; database backup and
  restore scripts; Dependabot, CodeQL and CI gates for vulnerable packages; JSON logs; a deployment runbook.
- **Database (Phase 5):** PostgreSQL with optimistic-concurrency tokens, unique indexes for the invariants the code
  relies on, and one baseline migration. Integration tests run against a real PostgreSQL (Testcontainers).
- **Security (Phase 4):** server-side authorization on every group, debate and message operation, input validation,
  refresh tokens with rotation and reuse detection, rate limiting on authentication, security headers, health
  endpoints, and hardened AI prompts with retries and a timeout.
- **Game rules (Phase 3):** a turn engine (skips, forfeits, expiry), automatic activation of upcoming debates,
  owner-only team creation, invitation by username that the invited user accepts, one argument per player.
- **Evaluation pipeline (Phase 2):** a background worker that scores each debate exactly once, with stats written in
  the same transaction, plus a command to repair old counters (`recompute-stats`).

### Changed

- The API now returns RFC 7807 problem details (with a `message` field for the frontend) for errors.
- `POST /AI/evaluate/{id}` is owner-only and returns 202.
- Environment variables for the frontend are `VITE_API_URL` and `VITE_HUB_URL` (they were `REACT_APP_*`).

### Removed

- SQLite support, the `Question` entity, `POST /Group/{id}/join`, `PUT /Team/member/{id}/words` and the client-callable
  SignalR broadcast methods.

### Security

- An OpenAI key that had been committed was revoked and the git history rewritten (Phase 0).
- Fixed a rate-limit problem behind the reverse proxy: the real client address is now passed to the API, so each
  client has its own limit instead of the whole site sharing one.
- Frontend runtime dependencies updated for four advisories (axios, form-data, follow-redirects, ws).
