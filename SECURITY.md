# Security policy

## Reporting a vulnerability

Please **do not open a public issue** for a security problem. Use GitHub's private vulnerability reporting:
this repository's **Security** tab, then **Report a vulnerability**. Include what you found, how to reproduce it and
what you think the impact is. You will get a reply as soon as the maintainer can read it; this is a small project, so
there is no guaranteed response time.

If you find a leaked secret (an API key or password in the repository, its history or a log), report it the same way
and do not use it.

## Supported versions

Only the latest release and `main` receive security fixes.

## What is in place

- Secrets are never committed: they come from user-secrets in development and from environment variables in
  production, and the app refuses to start without them. gitleaks scans every push and pull request, including full
  history.
- Passwords are hashed with BCrypt. Access tokens are short-lived JWTs (HS512, 1 hour); refresh tokens are random,
  stored hashed, rotated on use and sent as httpOnly cookies. Reuse of an old refresh token ends all of that user's
  sessions.
- Authentication endpoints are rate limited per client address. Every group, debate and message operation checks
  membership or ownership on the server.
- Input is validated on the server, AI prompts keep player text in escaped data blocks, and API errors do not leak
  internals.
- Containers run as non-root users, the database and API are not published to the internet, and TLS is terminated by
  Caddy with automatically renewed certificates. HSTS and the usual security headers are sent.
- Dependencies are watched by Dependabot, CodeQL analyses the code weekly and on pull requests, and CI fails on
  vulnerable NuGet packages and on high advisories in the frontend's runtime dependencies.

## Known limits

- The access token is kept in `sessionStorage` (one account per browser tab), so a cross-site scripting bug in the
  frontend could read it. The app renders user text as plain text and sets no inline scripts, but this is the main
  residual risk of that design.
- The evaluation worker assumes a single API instance (see `docs/DEPLOYMENT.md`).
- Backups are only as safe as the place you copy them to.
