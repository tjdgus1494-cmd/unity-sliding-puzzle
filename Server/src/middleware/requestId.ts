import { randomUUID } from "node:crypto";
import { NextFunction, Response } from "express";
import { AuthenticatedRequest } from "../types/api.js";

export function requestId(
  req: AuthenticatedRequest,
  res: Response,
  next: NextFunction
): void {
  const supplied = req.header("x-request-id");
  req.requestId =
    supplied && /^[A-Za-z0-9._-]{1,64}$/.test(supplied)
      ? supplied
      : randomUUID();
  res.setHeader("x-request-id", req.requestId!);
  next();
}
