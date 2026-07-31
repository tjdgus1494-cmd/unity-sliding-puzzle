import { randomUUID } from "node:crypto";
import { ApiError } from "../types/api.js";
import {
  assertObject,
  boolean,
  integer,
  optionalString,
  rejectUnexpectedFields,
  requiredString
} from "./common.js";

export const MaximumBatchSize = 50;
export const HardRuleAllMask = 15;

export interface RecordUpload {
  recordUuid: string;
  clientSchemaVersion: number;
  stageNumber: number;
  gridSize: number;
  gameMode: number;
  gameDifficulty: number;
  isCustomHardSetup: boolean;
  hardRuleSetVersion: number;
  selectedStartPerk: number;
  selectedHardRules: number;
  moveCount: number;
  clearTimeMs: number;
  initialTimeLimitMs: number;
  remainingTimeMs: number;
  numberExchangeUsed: boolean;
  jumpUsed: boolean;
  usedOptimalHint: boolean;
  assistActionCount: number;
  boardSeed: number;
  hardRuleSeed: number;
  eligibleForLeaderboard: boolean;
  completedAtUtc: Date;
  clientVersion: string | null;
}

export interface ValidatedRecord extends RecordUpload {
  serverEligibleForLeaderboard: boolean;
  verificationStatus: "client_validated" | "client_ineligible";
}

const fields = [
  "recordUuid",
  "clientSchemaVersion",
  "stageNumber",
  "gridSize",
  "gameMode",
  "gameDifficulty",
  "isCustomHardSetup",
  "hardRuleSetVersion",
  "selectedStartPerk",
  "selectedHardRules",
  "moveCount",
  "clearTimeMs",
  "initialTimeLimitMs",
  "remainingTimeMs",
  "numberExchangeUsed",
  "jumpUsed",
  "usedOptimalHint",
  "assistActionCount",
  "boardSeed",
  "hardRuleSeed",
  "eligibleForLeaderboard",
  "completedAtUtc",
  "clientVersion"
] as const;

export function parseRecordBatch(value: unknown): unknown[] {
  assertObject(value);
  rejectUnexpectedFields(value, ["records"]);
  if (
    !Array.isArray(value.records) ||
    value.records.length === 0 ||
    value.records.length > MaximumBatchSize
  ) {
    throw new ApiError(
      400,
      "invalid_batch_size",
      `records must contain between 1 and ${MaximumBatchSize} items`
    );
  }
  return value.records;
}

export function validateRecord(value: unknown, now = new Date()): ValidatedRecord {
  assertObject(value, "Each record must be an object");
  rejectUnexpectedFields(value, fields);

  const recordUuid = requiredString(value.recordUuid, "recordUuid", 36, 36);
  if (!isUuid(recordUuid)) {
    throw new ApiError(400, "invalid_record_uuid", "recordUuid is not a UUID");
  }
  const stageNumber = integer(value.stageNumber, "stageNumber", 1, 3);
  const gridSize = integer(value.gridSize, "gridSize", 3, 5);
  if (gridSize !== stageNumber + 2) {
    throw new ApiError(400, "invalid_stage", "stageNumber and gridSize do not match");
  }

  const gameMode = integer(value.gameMode, "gameMode", 0, 1);
  const gameDifficulty = integer(
    value.gameDifficulty,
    "gameDifficulty",
    1,
    4
  );
  const selectedHardRules = integer(
    value.selectedHardRules,
    "selectedHardRules",
    0,
    HardRuleAllMask
  );
  const isCustomHardSetup = boolean(
    value.isCustomHardSetup,
    "isCustomHardSetup"
  );
  const hardRuleSetVersion = integer(
    value.hardRuleSetVersion,
    "hardRuleSetVersion",
    0,
    1_000_000
  );
  const selectedStartPerk = integer(
    value.selectedStartPerk,
    "selectedStartPerk",
    0,
    3
  );
  const officialRules = officialRulesForDifficulty(gameDifficulty);
  if (gameDifficulty === 1 && gameMode !== 0) {
    throw new ApiError(400, "invalid_difficulty_mode", "Difficulty 1 must be Normal");
  }
  if (gameDifficulty > 1 && gameMode !== 1) {
    throw new ApiError(400, "invalid_difficulty_mode", "Difficulty 2-4 must be Hard");
  }
  if (gameMode === 0 && selectedHardRules !== 0) {
    throw new ApiError(400, "normal_has_hard_rules", "Normal records cannot use Hard rules");
  }
  if (gameMode === 0
      && (hardRuleSetVersion !== 0
          || selectedStartPerk !== 0
          || isCustomHardSetup)) {
    throw new ApiError(
      400,
      "invalid_normal_settings",
      "Normal records cannot use Hard configuration fields"
    );
  }
  if (gameMode === 1 && hardRuleSetVersion < 1) {
    throw new ApiError(
      400,
      "invalid_rule_set_version",
      "Hard records require a positive rule set version"
    );
  }

  const completedAtRaw = requiredString(
    value.completedAtUtc,
    "completedAtUtc",
    20,
    40
  );
  const completedAtUtc = new Date(completedAtRaw);
  const earliest = Date.UTC(2020, 0, 1);
  if (
    Number.isNaN(completedAtUtc.getTime()) ||
    completedAtUtc.getTime() < earliest ||
    completedAtUtc.getTime() > now.getTime() + 5 * 60_000
  ) {
    throw new ApiError(
      400,
      "invalid_completed_time",
      "completedAtUtc is outside the accepted range"
    );
  }

  const usedOptimalHint = boolean(value.usedOptimalHint, "usedOptimalHint");
  const clientEligible = boolean(
    value.eligibleForLeaderboard,
    "eligibleForLeaderboard"
  );
  const serverEligible =
    clientEligible &&
    !isCustomHardSetup &&
    !usedOptimalHint &&
    selectedHardRules === officialRules;

  return {
    recordUuid,
    clientSchemaVersion: integer(
      value.clientSchemaVersion,
      "clientSchemaVersion",
      1,
      1000
    ),
    stageNumber,
    gridSize,
    gameMode,
    gameDifficulty,
    isCustomHardSetup,
    hardRuleSetVersion,
    selectedStartPerk,
    selectedHardRules,
    moveCount: integer(value.moveCount, "moveCount", 1, 10_000_000),
    clearTimeMs: integer(value.clearTimeMs, "clearTimeMs", 1, 2_147_483_647),
    initialTimeLimitMs: integer(
      value.initialTimeLimitMs,
      "initialTimeLimitMs",
      0,
      2_147_483_647
    ),
    remainingTimeMs: integer(
      value.remainingTimeMs,
      "remainingTimeMs",
      0,
      2_147_483_647
    ),
    numberExchangeUsed: boolean(
      value.numberExchangeUsed,
      "numberExchangeUsed"
    ),
    jumpUsed: boolean(value.jumpUsed, "jumpUsed"),
    usedOptimalHint,
    assistActionCount: integer(
      value.assistActionCount,
      "assistActionCount",
      0,
      10_000_000
    ),
    boardSeed: integer(
      value.boardSeed,
      "boardSeed",
      -2_147_483_648,
      2_147_483_647
    ),
    hardRuleSeed: integer(
      value.hardRuleSeed,
      "hardRuleSeed",
      -2_147_483_648,
      2_147_483_647
    ),
    eligibleForLeaderboard: clientEligible,
    completedAtUtc,
    clientVersion: optionalString(value.clientVersion, "clientVersion", 32),
    serverEligibleForLeaderboard: serverEligible,
    verificationStatus: serverEligible
      ? "client_validated"
      : "client_ineligible"
  };
}

export function officialRulesForDifficulty(difficulty: number): number {
  switch (difficulty) {
    case 1:
      return 0;
    case 2:
      return 1;
    case 3:
      return 1 | 2 | 4;
    case 4:
      return HardRuleAllMask;
    default:
      throw new ApiError(400, "invalid_difficulty", "Unknown difficulty");
  }
}

export function isUuid(value: string): boolean {
  return /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i.test(
    value
  );
}

// Exported only so unit tests can validate the runtime's UUID assumptions.
export function exampleUuid(): string {
  return randomUUID();
}
