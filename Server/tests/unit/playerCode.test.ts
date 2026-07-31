import assert from "node:assert/strict";
import test from "node:test";
import { PlayerService } from "../../src/services/playerService.js";

test("public player codes always contain exactly eight digits", () => {
  for (let index = 0; index < 1000; index += 1) {
    assert.match(PlayerService.generatePublicCode(), /^\d{8}$/);
  }
});
