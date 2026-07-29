import { createHmac, randomBytes, timingSafeEqual } from "node:crypto";

export class TokenService {
  constructor(private readonly pepper: string) {
    if (pepper.length < 32) {
      throw new Error("Token pepper must contain at least 32 characters");
    }
  }

  createRawToken(): string {
    return randomBytes(32).toString("base64url");
  }

  hash(rawToken: string): Buffer {
    return createHmac("sha256", this.pepper).update(rawToken, "utf8").digest();
  }

  matches(rawToken: string, expectedHash: Buffer): boolean {
    const actual = this.hash(rawToken);
    return (
      actual.length === expectedHash.length &&
      timingSafeEqual(actual, expectedHash)
    );
  }
}
