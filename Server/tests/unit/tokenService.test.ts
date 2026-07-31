import assert from "node:assert/strict";
import test from "node:test";
import { TokenService } from "../../src/services/tokenService.js";

const pepper = "unit-test-pepper-must-be-at-least-32-characters";

test("raw tokens are random and only their HMAC digest is stored", () => {
  const tokens = new TokenService(pepper);
  const first = tokens.createRawToken();
  const second = tokens.createRawToken();
  assert.notEqual(first, second);
  assert.ok(Buffer.byteLength(first) >= 32);
  const digest = tokens.hash(first);
  assert.equal(digest.length, 32);
  assert.equal(digest.includes(Buffer.from(first)), false);
  assert.equal(tokens.matches(first, digest), true);
  assert.equal(tokens.matches(second, digest), false);
});
