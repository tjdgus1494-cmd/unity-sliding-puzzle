import assert from "node:assert/strict";
import test from "node:test";
import { parseLeaderboardRequest } from "../../src/services/leaderboardService.js";

test("leaderboard sort is restricted to a whitelist", () => {
  const request = parseLeaderboardRequest({
    stageNumber: "1",
    gridSize: "3",
    difficulty: "1",
    sort: "move",
    limit: "20"
  });
  assert.equal(request.sort, "move");
  assert.equal(request.ruleSetVersion, 0);

  assert.throws(
    () =>
      parseLeaderboardRequest({
        stageNumber: "1",
        gridSize: "3",
        difficulty: "1",
        sort: "move_count; DROP TABLE players"
      }),
    /sort must be/
  );
});

test("Hard leaderboards require an explicit rule set version", () => {
  assert.throws(
    () =>
      parseLeaderboardRequest({
        stageNumber: "2",
        gridSize: "4",
        difficulty: "3",
        sort: "time"
      }),
    /ruleSetVersion/
  );
  const request = parseLeaderboardRequest({
    stageNumber: "2",
    gridSize: "4",
    difficulty: "3",
    sort: "time",
    ruleSetVersion: "1"
  });
  assert.equal(request.ruleSetVersion, 1);
});
