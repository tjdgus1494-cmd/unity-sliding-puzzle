# Tile Puzzle API deployment bundle

This bundle contains no production credentials and no local `.env`.

## Contents

- `dist/`: precompiled JavaScript
- `src/db/migrations/`: SQL migrations required by the migration runner
- `package.json` and `package-lock.json`: production dependency installation
- `.env.production.example`: environment variable template
- `deployment/tile-puzzle-api.service`: systemd template
- `deployment/Caddyfile.example`: HTTPS reverse-proxy template

## Runtime commands

Install production dependencies from this directory:

```bash
npm ci --omit=dev
```

Run migrations after configuring the environment:

```bash
node dist/src/db/migrate.js up
node dist/src/db/migrate.js status
```

Start the API manually for a local VM check:

```bash
node dist/src/server.js
```

Do not expose port 8080 publicly. Bind the API to `127.0.0.1` and publish it
through Caddy on HTTPS port 443.

The bundled Express app trusts proxy headers only from loopback. This preserves
the original client IP for per-client rate limiting while rejecting forwarded
IP headers from direct non-loopback connections.
