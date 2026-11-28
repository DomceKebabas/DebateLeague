# Deployment runbook

DebateLeague runs on **one VPS with Docker Compose** (decision D14): a staging stack and a production stack side by
side, behind one Caddy that handles HTTPS. Releases are tags; GitHub Actions builds the images, deploys to staging,
waits for your approval, then deploys to production.

```
Internet ──443──> Caddy (HTTPS, Let's Encrypt)
                    ├── production.example.com ──> production-web (nginx) ──> api ──> db   (stack "production")
                    └── staging.example.com    ──> staging-web    (nginx) ──> api ──> db   (stack "staging")
nginx also serves the built SPA and proxies /api and the WebSocket /chathub to its own api.
```

Everything on the VPS lives under `/opt/debateleague/`:

```
/opt/debateleague/
  caddy/        docker-compose.yml, Caddyfile, .env          (from deploy/caddy/, copied once by hand)
  production/   docker-compose.prod.yml, docker-compose.vps.yml, deploy.sh, backup.sh, restore.sh, .env
  staging/      the same, with its own .env
  backups/      database dumps
```

`production/` and `staging/` get their compose files and scripts from every release (the workflow copies them); the
`.env` files are yours and never leave the server.

## 1. One-time setup

### The server

1. A Linux VPS (2 GB RAM is plenty) with a public IP. Install Docker Engine and the Compose plugin
   ([official instructions](https://docs.docker.com/engine/install/)).
2. A non-root user for deployments, in the `docker` group, with an SSH key login: `sudo adduser deploy && sudo usermod -aG docker deploy`.
3. A firewall that allows only SSH (22), HTTP (80) and HTTPS (443). The databases and APIs are not published, and the
   web containers publish nothing: only Caddy listens.
4. Create the layout and the shared network:

   ```bash
   sudo mkdir -p /opt/debateleague/{caddy,production,staging,backups}
   sudo chown -R deploy:deploy /opt/debateleague
   docker network create edge
   ```

### DNS and Caddy

1. Point two A records (production and staging host names) at the VPS **before** starting Caddy; Let's Encrypt needs them.
2. Copy `deploy/caddy/docker-compose.yml`, `Caddyfile` and `.env.example` to `/opt/debateleague/caddy/`, rename
   `.env.example` to `.env` and fill in the two host names and your email. Then `docker compose up -d`.

### The two stacks

In `/opt/debateleague/production/` and `/opt/debateleague/staging/` create a `.env` from the repository's
`.env.example`. Use **different** values per stack:

| Variable | Production | Staging |
|---|---|---|
| `POSTGRES_PASSWORD` | long random, no `;` `=` or quotes | a different one |
| `JWT_SIGNING_KEY` | `python -c "import secrets; print(secrets.token_urlsafe(64))"` | a different one |
| `PUBLIC_ORIGIN` | `https://debate.example.com` | `https://staging.debate.example.com` |
| `ENABLE_AI_EVALUATION` / `OPENAI_API_KEY` | `true` and the real key when you want real scoring | keep `false` (mock scorer) |

`chmod 600 .env`. Do not set `TAG`, `IMAGE_PREFIX` or `WEB_PORT`; the deploy script sets what it needs.

### GitHub

1. **Environments** (Settings > Environments): create `staging` and `production`.
   - On `production`, add **Required reviewers** (yourself). That is the manual approval before a release goes live.
   - On each environment add the secrets `SSH_HOST`, `SSH_USER` (`deploy`), `SSH_PRIVATE_KEY` (a key made only for
     this, with its public half in `~deploy/.ssh/authorized_keys`) and `SSH_KNOWN_HOSTS` (the output of
     `ssh-keyscan -t ed25519 <host>`, checked against the host's real key), and the variable `PUBLIC_HOST` (that
     stack's public host name, used by the smoke test).
2. **Branch protection** on `main` (Settings > Branches): require a pull request and the checks `Backend`,
   `Frontend`, `End-to-end`, `Docker images` and `gitleaks`.
3. **Packages**: images are pushed to `ghcr.io/<your-user>/` and stay private. The deploy workflow logs the VPS in to
   GHCR for the length of the deploy only, using the workflow's own token.

## 2. Releasing

1. Make sure `main` is green and `CHANGELOG.md` describes the release.
2. Tag and push: `git tag v1.0.0 && git push origin v1.0.0`.
3. The `Release` workflow then:
   1. builds and pushes `debateleague-api`, `debateleague-migrate` and `debateleague-web` for that tag to GHCR and
      keeps the migration bundle as a build artifact;
   2. deploys to **staging**: copies the compose files and scripts, backs up the database (if one exists), pulls the
      images, runs the migration job, starts the API and web containers, waits for them to be healthy, then smoke
      tests `https://<staging host>` (`/healthz` must answer 200 and `/api/Group` 401);
   3. waits for your approval of the **production** environment, then does the same there;
   4. creates the GitHub release with generated notes and the migration bundle attached.
4. Look at staging while the approval waits: play a debate with two accounts (the checklist is in section 7).

A failed health check or smoke test stops the pipeline with the container logs in the job output.

## 3. Rollback

Run **Actions > Rollback**, choose the stack and an earlier tag (for example `v1.0.0`). It redeploys those images; they
are still in GHCR. From the server: `cd /opt/debateleague/production && ./deploy.sh production v1.0.0 ghcr.io/<user>/`
(after `docker login ghcr.io`). The previous tag of a stack is in `.previous-tag`.

**A rollback does not undo database migrations.** Migrations only move forward. Rolling back across a release that
changed the schema can leave the old code running on the new schema, which may or may not work. Decide before you
roll back:

- If the release had **no migration**, roll back freely.
- If it had a **backward-compatible migration** (a new nullable column, a new table), the old code usually runs fine.
- Otherwise **restore the pre-deploy backup** that the deploy took (section 5) and then roll back the code.
  You lose the data written since that backup.

Prefer a fix-forward release when the problem is small.

## 4. Day to day

| Task | Command (on the VPS, in `/opt/debateleague/<stack>/`) |
|---|---|
| Container state | `docker compose -p debateleague-<stack> ps` (add `-f docker-compose.prod.yml -f docker-compose.vps.yml --env-file .env` and `EDGE_ALIAS=<stack>-web`) |
| API logs (JSON, one object per line) | `docker logs -f debateleague-<stack>-api-1` (pipe to `jq` if installed) |
| Caddy logs | `docker logs debateleague-caddy-caddy-1` |
| Current release | `cat .deployed-tag` |
| Health | `docker inspect -f '{{.State.Health.Status}}' debateleague-<stack>-api-1` |

Never log message contents or tokens. The API's logs contain request paths and errors, not request bodies.

**Evaluation worker.** The API process also runs the debate evaluation worker. It assumes a **single API instance**
(decision D15). Do not scale `api` beyond one container. Going multi-instance later needs the worker's crash recovery
and claims reviewed and a SignalR backplane (Redis or Azure SignalR) first.

**Stuck evaluations.** The worker gives up on a debate after 5 failed evaluations until the API restarts. Check the
API logs for the cause (usually a missing or invalid OpenAI key), fix it, then `docker restart debateleague-<stack>-api-1`.

## 5. Backups and restore

`backup.sh` writes a compressed custom-format dump to `/opt/debateleague/backups/` and keeps the newest 14 per stack
(`KEEP=30 ./backup.sh production` changes that). Every deploy runs it first.

Schedule the daily one (`crontab -e` as `deploy`):

```
30 3 * * * /opt/debateleague/production/backup.sh production >> /var/log/debateleague-backup.log 2>&1
```

**Copy the dumps off the server** (another machine, object storage, your laptop); a backup on the same disk does not
survive losing the VPS. For example, a nightly `rsync -a deploy@host:/opt/debateleague/backups/ ~/debateleague-backups/`.

**Rehearse the restore regularly** (monthly is a good rhythm). This is safe: it restores into a scratch database,
prints row counts and drops it:

```bash
cd /opt/debateleague/production
./restore.sh production /opt/debateleague/backups/production-<timestamp>.dump
```

**Restoring for real** replaces the live database. Take a fresh `./backup.sh production` first if the current data
matters, then:

```bash
./restore.sh production /opt/debateleague/backups/production-<timestamp>.dump --live
```

It stops the API, recreates the database from the dump and starts the API again. Sessions stay valid (users and
refresh tokens are in the database). This was tested end to end: a group created after the backup disappeared after
the restore and the API came back healthy.

## 6. Secrets and key rotation

| Secret | Where | How to rotate |
|---|---|---|
| `JWT_SIGNING_KEY` | server `.env` | Edit `.env`, then redeploy or `docker compose ... up -d api`. Access tokens signed with the old key stop working; the browser then refreshes through the refresh-token cookie and signs in again by itself, so users are not logged out unless the refresh token is also gone. Rotate if the key may have leaked. |
| `OPENAI_API_KEY` | server `.env` | Create the new key at OpenAI, edit `.env`, restart the API, revoke the old key. |
| `POSTGRES_PASSWORD` | server `.env` and inside the database | `docker exec -it debateleague-<stack>-db-1 psql -U debateleague -c "ALTER USER debateleague PASSWORD '<new>'"`, edit `.env`, redeploy. |
| SSH deploy key | GitHub environment secret and `authorized_keys` | Generate a new key, add its public half to `authorized_keys`, update the secret, remove the old line. |
| GHCR access | none stored | The workflow's own token is used per deploy. |

If a secret was committed to git, treat it as leaked: rotate it first, then clean the history (the gitleaks workflow
exists to catch this early).

## 7. Release checklist for a deploy

- [ ] CI green on the tagged commit; `CHANGELOG.md` updated.
- [ ] Staging deployed; smoke test passed.
- [ ] On staging: register two accounts, invite one to a group, play one debate to the result, check the leaderboard.
- [ ] A migration in this release? Read it, and confirm the deploy took a backup (look for `backup written:` in the log).
- [ ] Approve production; check its smoke test.
- [ ] After a data repair or a scoring change: run the stats recompute (below).

### Recomputing player stats

After upgrading a database from before the stats fix, or after changing the scoring rules, rebuild the leaderboard
counters from the stored evaluations:

```bash
docker exec debateleague-production-api-1 dotnet DebateLeague.API.dll recompute-stats
```

It is safe to repeat.

## 8. Rehearsing locally

Everything above except Caddy's real certificates can be tried on a laptop: build the three images
(`docker build -f docker/api.Dockerfile ...`, see CLAUDE.md), start `docker-compose.prod.yml` with a `.env`, and for
the VPS layout add `-f deploy/docker-compose.vps.yml` plus the Caddy stack using `localhost` host names (Caddy uses
its own certificate authority for those). `SKIP_PULL=1 ./deploy.sh <stack> local` then uses the locally built images.
