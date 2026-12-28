# Linux deployment

How to run Synex.Server on a Linux host: either with Docker Compose
(server + PostgreSQL + nginx), or the server as a systemd unit with nginx
only. Both end up behind HTTPS on a single domain. All files are under
`deploy/`.

## 0. Before the first deploy

- A domain pointing at the server, and port 80/443 open (firewall allows
  only 80/443/22 — Postgres is never exposed, see below).
- Generate the PostgreSQL migration once, locally (`Database:Provider` in
  `appsettings.json` defaults to Sqlite, which only needs this for
  production): `dotnet tool restore && dotnet ef migrations add Initial
  --project src/Synex.Server -o Data/Migrations`, then commit it. Without a
  migration, `Synex.Server` refuses to start against Postgres (see
  `Data/DatabaseSetup.cs`).
- Generate the update-signing keys and the definitions-signing key if you
  have not (see `docs/UPDATING.fa.md` and `docs/ASSETS.md`); the server only
  serves whatever is already in the mounted `definitions`/`updates`
  folders, it does not sign anything itself.
- Create the host folders the release/definition pipeline writes to, with
  permissions the server container's UID (10001) can read (and, for
  `updates`, write):
  ```
  sudo mkdir -p /var/lib/synex/{definitions,updates}
  sudo chown -R 10001:10001 /var/lib/synex
  ```
  These are the same paths `scripts/publish-updates.ps1` uploads to
  (`deploy@server:/var/lib/synex/updates`, see `docs/UPDATING.fa.md`).

## 1. Docker Compose (recommended)

```
cp deploy/env.example deploy/.env   # fill in real secrets; never commit .env
docker compose -f deploy/docker-compose.yml --env-file deploy/.env up -d --build
```

- `deploy/Dockerfile` publishes `Synex.Server` (build context is the repo
  root, because it also needs `Synex.Core`/`Synex.Shared`) into an
  `aspnet:8.0` image running as a non-root user.
- The `db` service (PostgreSQL) and `server` service are **not** published
  to the host; only `nginx` binds 80/443. `server` talks to `db` over the
  compose network only.
- `server` mounts `/var/lib/synex/definitions` read-only and
  `/var/lib/synex/updates` read-write, matching §0.
- Update: `git pull`, then `docker compose -f deploy/docker-compose.yml
  --env-file deploy/.env up -d --build` again (migrations run automatically
  on startup, see `Data/DatabaseSetup.cs`).

## 2. systemd (no Docker)

For a host where Docker is not wanted, run the published binary directly:

```
dotnet publish src/Synex.Server/Synex.Server.csproj -c Release -o /opt/synex
sudo useradd --system --no-create-home synex
cp deploy/synex.env.example /opt/synex/synex.env   # fill in, chmod 600, chown synex
sudo chown -R 10001:10001 /var/lib/synex  # or synex's real uid/gid
sudo cp deploy/synex-server.service /etc/systemd/system/
sudo systemctl daemon-reload
sudo systemctl enable --now synex-server
```

PostgreSQL runs on the same host in this setup (`ConnectionStrings__Synex`
in `synex.env` uses `Host=localhost`); install and configure it separately,
and still do not expose its port publicly.

## 3. HTTPS with nginx (either setup)

`deploy/nginx.conf` terminates TLS and reverse-proxies everything else:

- To Compose's `server` service (`proxy_pass http://server:8080;`) when
  using §1 — this is what the file has by default.
- To `127.0.0.1:5080` when using systemd (§2) — switch the one
  `proxy_pass` line, per the comment in the file.

First certificate (webroot method, before nginx has a working cert):

```
sudo mkdir -p /var/www/certbot
# serve deploy/nginx.conf's plain-HTTP (port 80) block first, then:
sudo certbot certonly --webroot -w /var/www/certbot -d synex.example.ir
```

Reload nginx (`docker compose restart nginx`, or `systemctl reload nginx`)
once the certificate exists under
`/etc/letsencrypt/live/synex.example.ir/`. Renewal is certbot's own timer;
nginx only needs a reload after a renewal (a certbot deploy-hook or a
weekly cron `nginx -s reload` is enough — not wired up here).

Replace `synex.example.ir` everywhere in `deploy/nginx.conf`, and set
`Jwt:Issuer`, `Site:DownloadUrl`/`Site:ContactEmail` and the client's
`SYNEX_SERVER_URL` (H2) to the same domain.

## VERIFY

- None of this (Compose build, the systemd unit, the certbot/nginx flow)
  has been run against a real domain or a real PostgreSQL instance yet.
- The container's non-root UID (10001) is assumed free on the host; adjust
  the `chown` calls above if it collides with an existing account.
