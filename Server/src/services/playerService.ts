import { randomInt } from "node:crypto";
import {
  Pool,
  PoolConnection,
  ResultSetHeader,
  RowDataPacket
} from "mysql2/promise";
import { AppConfig } from "../config.js";
import { AuthenticatedPlayer, ApiError } from "../types/api.js";
import { RegisterRequest, MigrateLocalRequest } from "../validation/authSchemas.js";
import { TokenService } from "./tokenService.js";

interface PlayerRow extends RowDataPacket {
  id: number;
  public_code: string;
}

interface SessionRow extends RowDataPacket {
  session_id: number;
  player_id: number;
  public_code: string;
  status: string;
  expires_at_utc: Date;
}

export interface SessionIssueResult {
  playerCode: string;
  accessToken: string;
  expiresAtUtc: string;
}

export interface MigrationResult extends SessionIssueResult {
  previousLocalCode: string;
  wasRenamed: boolean;
}

export class PlayerService {
  constructor(
    private readonly pool: Pool,
    private readonly tokens: TokenService,
    private readonly config: AppConfig
  ) {}

  static generatePublicCode(): string {
    return randomInt(0, 100_000_000).toString().padStart(8, "0");
  }

  async register(request: RegisterRequest): Promise<SessionIssueResult> {
    const connection = await this.pool.getConnection();
    try {
      await connection.beginTransaction();
      const player = await this.createPlayerWithUniqueCode(connection, null);
      const session = await this.createSession(
        connection,
        player.id,
        request.deviceId,
        request.clientVersion
      );
      await connection.commit();
      return { playerCode: player.publicCode, ...session };
    } catch (error) {
      await connection.rollback();
      throw error;
    } finally {
      connection.release();
    }
  }

  async migrateLocal(request: MigrateLocalRequest): Promise<MigrationResult> {
    const connection = await this.pool.getConnection();
    try {
      await connection.beginTransaction();
      const [claims] = await connection.execute<RowDataPacket[]>(
        "SELECT player_id FROM legacy_migration_devices WHERE device_id = ? FOR UPDATE",
        [request.deviceId]
      );
      if (claims.length > 0) {
        throw new ApiError(
          409,
          "migration_already_used",
          "This device has already used local account migration"
        );
      }

      let player: { id: number; publicCode: string };
      const [existing] = await connection.execute<PlayerRow[]>(
        "SELECT id, public_code FROM players WHERE public_code = ? LIMIT 1 FOR UPDATE",
        [request.legacyPlayerCode]
      );
      if (existing.length === 0) {
        const [result] = await connection.execute<ResultSetHeader>(
          `INSERT INTO players (public_code, legacy_local_code)
           VALUES (?, ?)`,
          [request.legacyPlayerCode, request.legacyPlayerCode]
        );
        player = { id: result.insertId, publicCode: request.legacyPlayerCode };
      } else {
        player = await this.createPlayerWithUniqueCode(
          connection,
          request.legacyPlayerCode
        );
      }

      await connection.execute(
        `INSERT INTO legacy_migration_devices
           (device_id, player_id, legacy_local_code)
         VALUES (?, ?, ?)`,
        [request.deviceId, player.id, request.legacyPlayerCode]
      );
      const session = await this.createSession(
        connection,
        player.id,
        request.deviceId,
        request.clientVersion
      );
      await connection.commit();

      return {
        playerCode: player.publicCode,
        previousLocalCode: request.legacyPlayerCode,
        wasRenamed: player.publicCode !== request.legacyPlayerCode,
        ...session
      };
    } catch (error) {
      await connection.rollback();
      throw error;
    } finally {
      connection.release();
    }
  }

  async authenticate(rawToken: string): Promise<AuthenticatedPlayer | null> {
    if (rawToken.length < 32 || rawToken.length > 256) {
      return null;
    }
    const tokenHash = this.tokens.hash(rawToken);
    const [rows] = await this.pool.execute<SessionRow[]>(
      `SELECT
         s.id AS session_id,
         p.id AS player_id,
         p.public_code,
         p.status,
         s.expires_at_utc
       FROM player_sessions s
       JOIN players p ON p.id = s.player_id
       WHERE s.token_hash = ?
         AND s.revoked_at_utc IS NULL
         AND s.expires_at_utc > UTC_TIMESTAMP(6)
       LIMIT 1`,
      [tokenHash]
    );
    const row = rows[0];
    if (!row || row.status !== "active") {
      return null;
    }
    await this.pool.execute(
      `UPDATE player_sessions
       SET last_used_at_utc = UTC_TIMESTAMP(6)
       WHERE id = ?`,
      [row.session_id]
    );
    await this.pool.execute(
      `UPDATE players
       SET last_seen_at_utc = UTC_TIMESTAMP(6)
       WHERE id = ?`,
      [row.player_id]
    );
    return {
      id: row.player_id,
      playerCode: row.public_code,
      sessionId: row.session_id,
      expiresAtUtc: row.expires_at_utc
    };
  }

  private async createPlayerWithUniqueCode(
    connection: PoolConnection,
    legacyLocalCode: string | null
  ): Promise<{ id: number; publicCode: string }> {
    for (let attempt = 0; attempt < 20; attempt += 1) {
      const publicCode = PlayerService.generatePublicCode();
      try {
        const [result] = await connection.execute<ResultSetHeader>(
          `INSERT INTO players (public_code, legacy_local_code)
           VALUES (?, ?)`,
          [publicCode, legacyLocalCode]
        );
        return { id: result.insertId, publicCode };
      } catch (error) {
        if (isDuplicateKey(error)) {
          continue;
        }
        throw error;
      }
    }
    throw new ApiError(
      503,
      "code_generation_failed",
      "Could not allocate a player code"
    );
  }

  private async createSession(
    connection: PoolConnection,
    playerId: number,
    deviceId: string,
    clientVersion: string | null
  ): Promise<{ accessToken: string; expiresAtUtc: string }> {
    const rawToken = this.tokens.createRawToken();
    const expiresAt = new Date(
      Date.now() + this.config.accessTokenTtlDays * 86_400_000
    );
    await connection.execute(
      `INSERT INTO player_sessions
         (player_id, token_hash, device_id, client_version, expires_at_utc)
       VALUES (?, ?, ?, ?, ?)`,
      [playerId, this.tokens.hash(rawToken), deviceId, clientVersion, expiresAt]
    );
    return {
      accessToken: rawToken,
      expiresAtUtc: expiresAt.toISOString()
    };
  }
}

function isDuplicateKey(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    "errno" in error &&
    (error as { errno: unknown }).errno === 1062
  );
}
