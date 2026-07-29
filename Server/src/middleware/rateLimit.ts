import { NextFunction, Request, Response } from "express";
import { ApiError } from "../types/api.js";

interface Bucket {
  count: number;
  resetAt: number;
}

export function rateLimit(windowSeconds: number, maxRequests: number) {
  const buckets = new Map<string, Bucket>();
  const windowMs = windowSeconds * 1000;
  const cleanup = setInterval(() => {
    const now = Date.now();
    for (const [key, bucket] of buckets) {
      if (bucket.resetAt <= now) {
        buckets.delete(key);
      }
    }
  }, Math.max(windowMs, 10_000));
  cleanup.unref();

  return (req: Request, res: Response, next: NextFunction): void => {
    const now = Date.now();
    const key = req.ip || req.socket.remoteAddress || "unknown";
    let bucket = buckets.get(key);
    if (!bucket || bucket.resetAt <= now) {
      bucket = { count: 0, resetAt: now + windowMs };
      buckets.set(key, bucket);
    }
    bucket.count += 1;
    res.setHeader(
      "RateLimit-Remaining",
      String(Math.max(0, maxRequests - bucket.count))
    );
    if (bucket.count > maxRequests) {
      res.setHeader("Retry-After", String(Math.ceil((bucket.resetAt - now) / 1000)));
      next(new ApiError(429, "rate_limited", "Too many requests"));
      return;
    }
    next();
  };
}
