import { Pool, RowDataPacket } from "mysql2/promise";
import { ApiError } from "../types/api.js";

export type LeaderboardSort = "move" | "time";

export interface LeaderboardRequest {
  stageNumber: number;
  gridSize: number;
  difficulty: number;
  sort: LeaderboardSort;
  limit: number;
  ruleSetVersion: number;
}

interface LeaderboardRow extends RowDataPacket {
  rank: number;
  playerCode: string;
  moveCount: number;
  clearTimeMs: number;
  completedAtUtc: Date;
}

export function parseLeaderboardRequest(
  query: Record<string, unknown>
): LeaderboardRequest {
  const stageNumber = queryInteger(query.stageNumber, "stageNumber", 1, 3);
  const gridSize = queryInteger(query.gridSize, "gridSize", 3, 5);
  if (gridSize !== stageNumber + 2) {
    throw new ApiError(400, "invalid_stage", "stageNumber and gridSize do not match");
  }
  const difficulty = queryInteger(query.difficulty, "difficulty", 1, 4);
  const sort = query.sort;
  if (sort !== "move" && sort !== "time") {
    throw new ApiError(400, "invalid_sort", "sort must be move or time");
  }
  const limit =
    query.limit === undefined
      ? 100
      : queryInteger(query.limit, "limit", 1, 100);
  const ruleSetVersion =
    difficulty === 1
      ? 0
      : queryInteger(query.ruleSetVersion, "ruleSetVersion", 1, 1_000_000);
  return {
    stageNumber,
    gridSize,
    difficulty,
    sort,
    limit,
    ruleSetVersion
  };
}

export class LeaderboardService {
  constructor(private readonly pool: Pool) {}

  async getLeaderboard(request: LeaderboardRequest): Promise<LeaderboardRow[]> {
    const order =
      request.sort === "move"
        ? "gr.move_count ASC, gr.clear_time_ms ASC, gr.id ASC"
        : "gr.clear_time_ms ASC, gr.move_count ASC, gr.id ASC";
    const [rows] = await this.pool.execute<LeaderboardRow[]>(
      `WITH ranked AS (
         SELECT
           gr.player_id,
           p.public_code,
           gr.move_count,
           gr.clear_time_ms,
           gr.completed_at_utc,
           ROW_NUMBER() OVER (
             PARTITION BY gr.player_id
             ORDER BY ${order}
           ) AS player_row
         FROM game_records gr
         JOIN players p ON p.id = gr.player_id
         WHERE gr.stage_number = ?
           AND gr.grid_size = ?
           AND gr.game_difficulty = ?
           AND gr.is_custom_hard_setup = FALSE
           AND gr.eligible_for_leaderboard = TRUE
           AND gr.used_optimal_hint = FALSE
           AND gr.hard_rule_set_version = ?
       )
       SELECT
         ROW_NUMBER() OVER (ORDER BY ${
           request.sort === "move"
             ? "move_count ASC, clear_time_ms ASC, player_id ASC"
             : "clear_time_ms ASC, move_count ASC, player_id ASC"
         }) AS \`rank\`,
         public_code AS playerCode,
         move_count AS moveCount,
         clear_time_ms AS clearTimeMs,
         completed_at_utc AS completedAtUtc
       FROM ranked
       WHERE player_row = 1
       ORDER BY \`rank\`
       LIMIT ${request.limit}`,
      [
        request.stageNumber,
        request.gridSize,
        request.difficulty,
        request.ruleSetVersion
      ]
    );
    return rows;
  }
}

function queryInteger(
  value: unknown,
  field: string,
  minimum: number,
  maximum: number
): number {
  const raw = Array.isArray(value) ? value[0] : value;
  if (typeof raw !== "string" || !/^\d+$/.test(raw)) {
    throw new ApiError(400, "invalid_request", `${field} must be an integer`);
  }
  const parsed = Number(raw);
  if (!Number.isSafeInteger(parsed) || parsed < minimum || parsed > maximum) {
    throw new ApiError(400, "invalid_request", `${field} is outside its valid range`);
  }
  return parsed;
}
