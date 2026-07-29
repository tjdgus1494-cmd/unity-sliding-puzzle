# Backend migration handoff

## Runtime flow

1. A completion creates a schema-6 `GameRecord`.
2. `GameRecordRepository` writes `tile_puzzle_records.json` first by temporary
   file and replacement.
3. The result popup opens immediately.
4. `GameRecordSyncStateRepository` adds the UUID to
   `tile_puzzle_sync_state.json` as `pending`.
5. If a valid bearer session and API connection exist, a background batch is
   sent. `accepted` and `duplicate` become `synced`; transient failures return
   to `pending`; permanent record rejection becomes `rejected`.
6. Ranking opens in a loading state, shows the online response when available,
   and otherwise rebuilds the existing local best-per-player ranking.

Neither local JSON file is deleted after synchronization.

## Account flow

- New ID calls `/api/v1/auth/register`, stores the returned code and token,
  then remains on the login panel. The user still presses Login separately.
- A saved legacy ID without a token calls `/api/v1/auth/migrate-local`.
- An existing token is verified through `/api/v1/auth/session`.
- A transient network failure permits the existing offline login flow.
- Normal logout and return-to-login clear only runtime authentication. The
  saved public code and token remain available for the next login.
- Replacing an existing account requires the separate **New ID reset** action
  and a second confirmation. A confirmed reset deletes the public code and
  token but keeps the random installation device GUID.
- A rejected/expired token is not silently re-registered.
- There is no email/password recovery. If the only bearer token is deleted,
  presenting the public eight-digit code cannot recover the same server
  account; the code is display data rather than an authentication secret.

`PlayerPrefs` token storage is only a prototype fallback. A production mobile
build should replace it with Keychain/Keystore-backed secure storage.

## Unity configuration

Open:

```text
Assets/_project/Resources/ApiSettings.asset
```

The checked-in development value is `http://127.0.0.1:8080`. HTTP is accepted
only for loopback in Editor/Development builds. Change it to the deployed
HTTPS API origin before a release build. Do not add a database credential or
bearer token to the asset.

No Scene or Prefab reference needs to be assigned. A persistent
`TilePuzzleNetworkRuntime` is created before the first Scene and loads this
resource.

## Local verification

Backend:

```powershell
Set-Location Server
npm ci
npm run build
npm test
```

Database integration requires a disposable database whose name ends in
`_test`; see `Server/README.md`.

Unity:

```text
Tools > Tile Puzzle > Validate Backend Migration
```

The command-line validator is:

```text
TilePuzzle.Editor.BackendMigrationValidator.ValidateFromCommandLine
```

## Files intentionally preserved

- MainMenuScene and GameScene
- Every existing Prefab instance and Inspector reference
- Existing `.meta` GUIDs
- Puzzle generation, movement, solvability, Hard rules, exchange, jump,
  tutorial, result-popup, and navigation logic
- Historical `tile_puzzle_records.json`
