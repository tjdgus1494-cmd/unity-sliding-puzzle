import assert from "node:assert/strict";
import { once } from "node:events";
import { AddressInfo } from "node:net";
import test from "node:test";
import { createApp } from "../../src/app.js";
import { AppConfig } from "../../src/config.js";
import { migrate } from "../../src/db/migrate.js";
import { createPool } from "../../src/db/pool.js";
import { exampleUuid } from "../../src/validation/recordSchemas.js";

const enabled = process.env.RUN_MYSQL_INTEGRATION === "1";

test(
  "register, migration, idempotent records, leaderboards, and session expiry",
  { skip: !enabled },
  async () => {
    const database = process.env.DB_NAME ?? "";
    if (!database.endsWith("_test")) {
      throw new Error("Integration DB_NAME must end with _test");
    }
    const config: AppConfig = {
      nodeEnv: "test",
      host: "127.0.0.1",
      port: 0,
      db: {
        host: process.env.DB_HOST ?? "127.0.0.1",
        port: Number(process.env.DB_PORT ?? "3306"),
        database,
        user: process.env.DB_USER ?? "tile_puzzle_app",
        password: process.env.DB_PASSWORD ?? "",
        connectionLimit: 4,
        sslCaPath: null
      },
      tokenPepper:
        process.env.TOKEN_PEPPER ??
        "integration-test-pepper-with-more-than-32-characters",
      accessTokenTtlDays: 1,
      requestBodyLimitKb: 128,
      rateLimitWindowSeconds: 60,
      rateLimitMaxRequests: 1000
    };
    const pool = createPool(config);
    await migrate(pool);
    await pool.query("SET FOREIGN_KEY_CHECKS = 0");
    for (const table of [
      "game_records",
      "legacy_migration_devices",
      "player_sessions",
      "players"
    ]) {
      await pool.query(`DELETE FROM \`${table}\``);
    }
    await pool.query("SET FOREIGN_KEY_CHECKS = 1");

    const server = createApp(config, pool).listen(0, "127.0.0.1");
    await once(server, "listening");
    const address = server.address() as AddressInfo;
    const baseUrl = `http://127.0.0.1:${address.port}/api/v1`;

    try {
      const health = await api(baseUrl, "GET", "/health");
      assert.equal(health.status, 200);

      const first = await api(baseUrl, "POST", "/auth/register", {
        deviceId: "integration-device-a",
        clientVersion: "test"
      });
      assert.equal(first.status, 201);
      assert.match(first.body.playerCode, /^\d{8}$/);
      assert.ok(first.body.accessToken.length >= 32);

      const session = await api(
        baseUrl,
        "GET",
        "/auth/session",
        undefined,
        first.body.accessToken
      );
      assert.equal(session.status, 200);
      assert.equal(session.body.playerCode, first.body.playerCode);

      // Losing the only bearer token cannot recover the registered account by
      // presenting its public code. The migration route creates a different
      // identity because an eight-digit code is display data, not a secret.
      const lostTokenAttempt = await api(
        baseUrl,
        "POST",
        "/auth/migrate-local",
        {
          legacyPlayerCode: first.body.playerCode,
          deviceId: "integration-device-a",
          clientVersion: "test"
        }
      );
      assert.equal(lostTokenAttempt.status, 200);
      assert.equal(lostTokenAttempt.body.wasRenamed, true);
      assert.notEqual(
        lostTokenAttempt.body.playerCode,
        first.body.playerCode
      );
      const repeatedLostTokenAttempt = await api(
        baseUrl,
        "POST",
        "/auth/migrate-local",
        {
          legacyPlayerCode: first.body.playerCode,
          deviceId: "integration-device-a",
          clientVersion: "test"
        }
      );
      assert.equal(repeatedLostTokenAttempt.status, 409);

      const migrated = await api(baseUrl, "POST", "/auth/migrate-local", {
        legacyPlayerCode: "99112233",
        deviceId: "integration-legacy-device",
        clientVersion: "test"
      });
      assert.equal(migrated.status, 200);
      assert.equal(migrated.body.playerCode, "99112233");
      assert.equal(migrated.body.wasRenamed, false);
      const repeatedMigration = await api(
        baseUrl,
        "POST",
        "/auth/migrate-local",
        {
          legacyPlayerCode: "99112233",
          deviceId: "integration-legacy-device",
          clientVersion: "test"
        }
      );
      assert.equal(repeatedMigration.status, 409);

      const recordUuid = exampleUuid();
      const accepted = await upload(
        baseUrl,
        first.body.accessToken,
        [record(recordUuid, { moveCount: 40, clearTimeMs: 80_000 })]
      );
      assert.equal(accepted.body.results[0].status, "accepted");
      const duplicate = await upload(
        baseUrl,
        first.body.accessToken,
        [record(recordUuid, { moveCount: 40, clearTimeMs: 80_000 })]
      );
      assert.equal(duplicate.body.results[0].status, "duplicate");
      const mixed = await upload(
        baseUrl,
        first.body.accessToken,
        [
          record(exampleUuid(), { moveCount: 30, clearTimeMs: 100_000 }),
          record(exampleUuid(), { moveCount: 0 })
        ]
      );
      assert.deepEqual(
        mixed.body.results.map((entry: { status: string }) => entry.status),
        ["accepted", "rejected"]
      );

      const second = await api(baseUrl, "POST", "/auth/register", {
        deviceId: "integration-device-b",
        clientVersion: "test"
      });
      await upload(baseUrl, second.body.accessToken, [
        record(exampleUuid(), { moveCount: 35, clearTimeMs: 70_000 }),
        record(exampleUuid(), {
          moveCount: 1,
          clearTimeMs: 1,
          gameMode: 1,
          gameDifficulty: 2,
          selectedHardRules: 1,
          hardRuleSetVersion: 1,
          isCustomHardSetup: true
        }),
        record(exampleUuid(), {
          moveCount: 2,
          clearTimeMs: 2,
          usedOptimalHint: true
        })
      ]);

      const moveBoard = await api(
        baseUrl,
        "GET",
        "/leaderboards?stageNumber=1&gridSize=3&difficulty=1&sort=move"
      );
      assert.equal(moveBoard.status, 200);
      assert.equal(moveBoard.body.rows.length, 2);
      assert.equal(moveBoard.body.rows[0].moveCount, 30);
      const timeBoard = await api(
        baseUrl,
        "GET",
        "/leaderboards?stageNumber=1&gridSize=3&difficulty=1&sort=time"
      );
      assert.equal(timeBoard.body.rows[0].clearTimeMs, 70_000);

      await upload(baseUrl, first.body.accessToken, [
        record(exampleUuid(), {
          gameMode: 1,
          gameDifficulty: 2,
          selectedHardRules: 1,
          hardRuleSetVersion: 1
        }),
        record(exampleUuid(), {
          gameMode: 1,
          gameDifficulty: 2,
          selectedHardRules: 1,
          hardRuleSetVersion: 2
        })
      ]);
      const hardVersionOne = await api(
        baseUrl,
        "GET",
        "/leaderboards?stageNumber=1&gridSize=3&difficulty=2"
          + "&sort=move&ruleSetVersion=1"
      );
      const hardVersionTwo = await api(
        baseUrl,
        "GET",
        "/leaderboards?stageNumber=1&gridSize=3&difficulty=2"
          + "&sort=move&ruleSetVersion=2"
      );
      assert.equal(hardVersionOne.body.rows.length, 1);
      assert.equal(hardVersionTwo.body.rows.length, 1);

      await pool.execute(
        `UPDATE player_sessions s
         JOIN players p ON p.id = s.player_id
         SET s.revoked_at_utc = UTC_TIMESTAMP(6)
         WHERE p.public_code = ?`,
        [first.body.playerCode]
      );
      const revoked = await api(
        baseUrl,
        "GET",
        "/auth/session",
        undefined,
        first.body.accessToken
      );
      assert.equal(revoked.status, 401);

      await pool.execute(
        `UPDATE player_sessions s
         JOIN players p ON p.id = s.player_id
         SET s.expires_at_utc = DATE_SUB(UTC_TIMESTAMP(6), INTERVAL 1 SECOND)
         WHERE p.public_code = ?`,
        [second.body.playerCode]
      );
      const expired = await api(
        baseUrl,
        "GET",
        "/auth/session",
        undefined,
        second.body.accessToken
      );
      assert.equal(expired.status, 401);
    } finally {
      await new Promise<void>((resolve, reject) => {
        server.close((error) => (error ? reject(error) : resolve()));
      });
      await pool.end();
    }
  }
);

function record(
  recordUuid: string,
  overrides: Record<string, unknown> = {}
): Record<string, unknown> {
  return {
    recordUuid,
    clientSchemaVersion: 6,
    stageNumber: 1,
    gridSize: 3,
    gameMode: 0,
    gameDifficulty: 1,
    isCustomHardSetup: false,
    hardRuleSetVersion: 0,
    selectedStartPerk: 0,
    selectedHardRules: 0,
    moveCount: 42,
    clearTimeMs: 90_421,
    initialTimeLimitMs: 0,
    remainingTimeMs: 0,
    numberExchangeUsed: false,
    jumpUsed: false,
    usedOptimalHint: false,
    assistActionCount: 0,
    boardSeed: 123,
    hardRuleSeed: 0,
    eligibleForLeaderboard: true,
    completedAtUtc: new Date().toISOString(),
    clientVersion: "test",
    ...overrides
  };
}

async function upload(
  baseUrl: string,
  token: string,
  records: Array<Record<string, unknown>>
) {
  return api(baseUrl, "POST", "/records/batch", { records }, token);
}

async function api(
  baseUrl: string,
  method: string,
  path: string,
  body?: unknown,
  token?: string
): Promise<{ status: number; body: any }> {
  const headers: Record<string, string> = { accept: "application/json" };
  if (body !== undefined) {
    headers["content-type"] = "application/json";
  }
  if (token) {
    headers.authorization = `Bearer ${token}`;
  }
  const response = await fetch(baseUrl + path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body)
  });
  return { status: response.status, body: await response.json() };
}
