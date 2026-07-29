# Unity Sliding Puzzle API

This service is the only component allowed to connect to MySQL. The Unity
client talks to it through REST and never contains a database host, user, or
password.

## Architecture

```text
Unity client
  ├─ local JSON record (first)
  ├─ local sync-state JSON
  └─ HTTPS REST
        └─ Express API
              └─ mysql2 parameter binding / transactions
                    └─ MySQL 8
```

The API uses public eight-digit player codes for display and opaque 256-bit
bearer tokens for authentication. A public code is not a password. Only an
HMAC-SHA-256 token digest is stored in MySQL; the raw token is returned once
to the client.

## Prerequisites

- Node.js 22 or newer
- npm
- MySQL 8.0+ (8.4 LTS is used by the development Compose file)
- Optional: Docker Desktop with Compose

## Environment

Copy `.env.example` to `.env` and replace every example secret.

```powershell
Copy-Item .env.example .env
```

`TOKEN_PEPPER` and `DB_PASSWORD` are required. Production startup rejects the
example database password and any default/short token pepper. Never commit
`.env`. Do not print the pepper, database password, request bodies, or bearer
tokens in logs.

## Docker development database

```powershell
docker compose --env-file .env -f docker-compose.dev.yml up -d
npm ci
npm run db:migrate
npm run db:status
npm run build
npm test
npm run dev
```

The Compose port is bound to `127.0.0.1` only. Its named volume persists data
between container restarts. This is a development configuration, not a
production deployment template.

## MySQL without Docker

Run these statements as a MySQL administrator, replacing the password before
execution:

```sql
CREATE DATABASE tile_puzzle
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

CREATE USER 'tile_puzzle_app'@'127.0.0.1'
  IDENTIFIED BY 'replace_with_a_long_random_password';

GRANT SELECT, INSERT, UPDATE, DELETE
  ON tile_puzzle.*
  TO 'tile_puzzle_app'@'127.0.0.1';
```

The migration command also needs `CREATE`, `ALTER`, and `INDEX` while schema
changes are applied. A safer production setup uses a separate migration
account with those privileges and leaves the runtime account with only
`SELECT`, `INSERT`, `UPDATE`, and `DELETE`.

```sql
GRANT CREATE, ALTER, INDEX
  ON tile_puzzle.*
  TO 'tile_puzzle_migrator'@'127.0.0.1';
```

Run migrations explicitly:

```powershell
npm ci
npm run db:status
npm run db:migrate
```

The API never changes the schema at startup. MySQL DDL can implicitly commit,
so a migration file is recorded in `schema_migrations` only after all of its
statements succeed; inspect and repair a partially applied DDL migration
before retrying.

## Run and inspect

```powershell
npm run build
npm start
curl.exe http://127.0.0.1:8080/api/v1/health
```

Development watch mode:

```powershell
npm run dev
```

## Tests

```powershell
npm test
```

MySQL integration tests are opt-in and must use a disposable test database:

```powershell
$env:RUN_MYSQL_INTEGRATION = "1"
$env:DB_NAME = "tile_puzzle_test"
npm run test:integration
```

Never point integration tests at production. The test suite migrates and
clears its configured database tables.

## API summary

All routes use the `/api/v1` prefix.

| Method | Route | Authentication |
|---|---|---|
| GET | `/health` | None |
| POST | `/auth/register` | None |
| POST | `/auth/migrate-local` | None, stricter rate limit |
| GET | `/auth/session` | Bearer token |
| POST | `/records/batch` | Bearer token |
| GET | `/leaderboards` | None |
| GET | `/me/records` | Bearer token |

See `openapi.yaml` for payloads and error codes.

## Unity / API / database numeric mappings

Unity `GameDifficulty` is zero-based. The API and database are one-based.

| Player difficulty | Unity enum | API/DB `game_difficulty` | Mode | Official rules |
|---|---:|---:|---:|---:|
| Difficulty 1 | 0 | 1 | Normal (0) | None (0) |
| Difficulty 2 | 1 | 2 | Hard (1) | Blind (1) |
| Difficulty 3 | 2 | 3 | Hard (1) | Blind + Fog + Undo lock (7) |
| Difficulty 4 | 3 | 4 | Hard (1) | All (15) |

| Hard start perk | Value |
|---|---:|
| None | 0 |
| Full board preview | 1 |
| Extra time | 2 |
| Jump charge | 3 |

Hard rule bits are Blind `1`, Fog `2`, Immediate Undo Lock `4`, and Rotation
`8`. Stages map exactly as Stage 1→3×3, Stage 2→4×4, Stage 3→5×5.

## Record policy

- Upload batches contain at most 50 records.
- `record_uuid` is unique and makes retry idempotent.
- A duplicate UUID is a successful sync result.
- Unexpected record fields are rejected instead of silently ignored.
- Individual invalid records are rejected while valid records in the same
  request are inserted in one transaction.
- Client seconds are converted to integer milliseconds in Unity.
- Custom Hard and optimal-hint records remain stored but are excluded from
  official leaderboards.
- The server derives leaderboard eligibility again from the official stage,
  mode, difficulty, and rule mapping rather than trusting the client flag.
- Hard leaderboards require `ruleSetVersion` and never mix rule versions.

This version performs format and policy validation of client-submitted
records. It is not complete anti-cheat. Authoritative sessions, starting-board
storage, and move-log replay verification are future work.

## Local ID migration limitation

Legacy eight-digit IDs had no password or server proof of ownership. Migration
is therefore a one-time convenience claim, not strong account recovery.
Whenever possible, an unused legacy code is retained. A collision produces a
new public code and the response reports the rename. The same device ID cannot
claim local migration twice. Device ID is a random installation GUID, not a
hardware identifier.

An existing online account cannot be recovered from its public code after the
only bearer token is deleted. Presenting an already-used public code to the
legacy migration endpoint creates a different identity, and a device may use
that migration only once. The Unity client therefore preserves the token on
normal logout and requires explicit confirmation before a new-ID reset.

## Unity settings

`Assets/_project/Resources/ApiSettings.asset` defaults to
`http://127.0.0.1:8080`. Plain HTTP is accepted only for loopback in the Unity
Editor or a Development Build. Before a real build, replace it with the
deployed HTTPS origin. No token or database secret belongs in this asset.

PlayerPrefs holds the public code, device GUID, and bearer token. PlayerPrefs
is not secure storage; production mobile builds should replace token storage
behind a platform keystore/keychain adapter.

## Production checklist

- Provision a private MySQL network endpoint; never expose port 3306 publicly.
- Use separate runtime and migration database users with least privilege.
- Store secrets in the hosting platform's secret manager.
- Terminate TLS and set the Unity asset to an HTTPS URL.
- Put the API behind a trusted reverse proxy and configure proxy trust
  deliberately before relying on forwarded client IPs.
- Add centralized structured logs without request bodies or authorization
  headers.
- Add metrics, alerting, backups, restore drills, key rotation, and session
  revocation administration.
- Replace the in-memory single-process rate limiter with a shared store when
  running multiple API replicas.
- Run database integration and Unity device/network-loss tests in CI.
