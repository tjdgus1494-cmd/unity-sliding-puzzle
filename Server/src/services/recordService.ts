import { Pool, ResultSetHeader } from "mysql2/promise";
import {
  ApiError,
  AuthenticatedPlayer,
  RecordUploadResult
} from "../types/api.js";
import { validateRecord, ValidatedRecord } from "../validation/recordSchemas.js";

interface Candidate {
  record: ValidatedRecord;
  resultIndex: number;
}

export class RecordService {
  constructor(private readonly pool: Pool) {}

  async uploadBatch(
    player: AuthenticatedPlayer,
    rawRecords: unknown[]
  ): Promise<RecordUploadResult[]> {
    const results: RecordUploadResult[] = [];
    const candidates: Candidate[] = [];

    for (const rawRecord of rawRecords) {
      const fallbackUuid =
        rawRecord &&
        typeof rawRecord === "object" &&
        "recordUuid" in rawRecord &&
        typeof (rawRecord as { recordUuid?: unknown }).recordUuid === "string"
          ? (rawRecord as { recordUuid: string }).recordUuid
          : "";
      try {
        const record = validateRecord(rawRecord);
        const resultIndex = results.length;
        results.push({ recordUuid: record.recordUuid, status: "accepted" });
        candidates.push({ record, resultIndex });
      } catch (error) {
        results.push({
          recordUuid: fallbackUuid,
          status: "rejected",
          reason: error instanceof ApiError ? error.code : "invalid_record"
        });
      }
    }

    if (candidates.length === 0) {
      return results;
    }

    const connection = await this.pool.getConnection();
    try {
      await connection.beginTransaction();
      for (const candidate of candidates) {
        try {
          await connection.execute<ResultSetHeader>(
            `INSERT INTO game_records (
              record_uuid, player_id, client_schema_version,
              stage_number, grid_size, game_mode, game_difficulty,
              is_custom_hard_setup, hard_rule_set_version,
              selected_start_perk, selected_hard_rules,
              move_count, clear_time_ms, initial_time_limit_ms,
              remaining_time_ms, number_exchange_used, jump_used,
              used_optimal_hint, assist_action_count, board_seed,
              hard_rule_seed, eligible_for_leaderboard,
              verification_status, completed_at_utc, client_version
            ) VALUES (
              ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?,
              ?, ?, ?, ?
            )`,
            recordParameters(candidate.record, player.id)
          );
        } catch (error) {
          if (isDuplicateKey(error)) {
            results[candidate.resultIndex] = {
              recordUuid: candidate.record.recordUuid,
              status: "duplicate"
            };
            continue;
          }
          throw error;
        }
      }
      await connection.commit();
      return results;
    } catch (error) {
      await connection.rollback();
      throw error;
    } finally {
      connection.release();
    }
  }

  async getPlayerRecords(
    playerId: number,
    limit: number,
    offset: number
  ): Promise<object[]> {
    const [rows] = await this.pool.execute(
      `SELECT
         record_uuid AS recordUuid,
         stage_number AS stageNumber,
         grid_size AS gridSize,
         game_mode AS gameMode,
         game_difficulty AS gameDifficulty,
         move_count AS moveCount,
         clear_time_ms AS clearTimeMs,
         eligible_for_leaderboard AS eligibleForLeaderboard,
         verification_status AS verificationStatus,
         completed_at_utc AS completedAtUtc
       FROM game_records
       WHERE player_id = ?
       ORDER BY completed_at_utc DESC, id DESC
       LIMIT ? OFFSET ?`,
      [playerId, limit, offset]
    );
    return rows as object[];
  }
}

function recordParameters(record: ValidatedRecord, playerId: number): unknown[] {
  return [
    record.recordUuid,
    playerId,
    record.clientSchemaVersion,
    record.stageNumber,
    record.gridSize,
    record.gameMode,
    record.gameDifficulty,
    record.isCustomHardSetup,
    record.hardRuleSetVersion,
    record.selectedStartPerk,
    record.selectedHardRules,
    record.moveCount,
    record.clearTimeMs,
    record.initialTimeLimitMs,
    record.remainingTimeMs,
    record.numberExchangeUsed,
    record.jumpUsed,
    record.usedOptimalHint,
    record.assistActionCount,
    record.boardSeed,
    record.hardRuleSeed,
    record.serverEligibleForLeaderboard,
    record.verificationStatus,
    record.completedAtUtc,
    record.clientVersion
  ];
}

function isDuplicateKey(error: unknown): boolean {
  return (
    typeof error === "object" &&
    error !== null &&
    "errno" in error &&
    (error as { errno: unknown }).errno === 1062
  );
}
