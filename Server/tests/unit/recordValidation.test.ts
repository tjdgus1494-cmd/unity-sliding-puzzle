import assert from "node:assert/strict";
import test from "node:test";
import {
  exampleUuid,
  officialRulesForDifficulty,
  validateRecord
} from "../../src/validation/recordSchemas.js";
import { secondsToMilliseconds } from "../../src/services/recordPolicy.js";

function normalRecord(): Record<string, unknown> {
  return {
    recordUuid: exampleUuid(),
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
    clientVersion: "0.1.0"
  };
}

test("official stage, difficulty, and hard rule mappings are accepted", () => {
  assert.deepEqual(
    [1, 2, 3, 4].map(officialRulesForDifficulty),
    [0, 1, 7, 15]
  );
  const validated = validateRecord(normalRecord());
  assert.equal(validated.serverEligibleForLeaderboard, true);
});

test("custom and hint records remain stored but are leaderboard ineligible", () => {
  const custom = normalRecord();
  custom.gameMode = 1;
  custom.gameDifficulty = 2;
  custom.hardRuleSetVersion = 1;
  custom.selectedHardRules = 1;
  custom.isCustomHardSetup = true;
  assert.equal(validateRecord(custom).serverEligibleForLeaderboard, false);

  const hinted = normalRecord();
  hinted.usedOptimalHint = true;
  assert.equal(validateRecord(hinted).serverEligibleForLeaderboard, false);
});

test("invalid stage mapping and unexpected fields are rejected", () => {
  const badStage = normalRecord();
  badStage.gridSize = 4;
  assert.throws(() => validateRecord(badStage), /do not match/);

  const extra = normalRecord();
  extra.accessToken = "must-never-be-accepted-in-a-record";
  assert.throws(() => validateRecord(extra), /Unexpected field/);
});

test("seconds-to-milliseconds conversion is finite, rounded, and clamped", () => {
  assert.equal(secondsToMilliseconds(90.4214), 90_421);
  assert.equal(secondsToMilliseconds(Number.NaN), 0);
  assert.equal(secondsToMilliseconds(-1), 0);
  assert.equal(secondsToMilliseconds(Number.MAX_VALUE), 2_147_483_647);
});
