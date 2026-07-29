import { Request } from "express";

export interface AuthenticatedPlayer {
  id: number;
  playerCode: string;
  sessionId: number;
  expiresAtUtc: Date;
}

export interface AuthenticatedRequest extends Request {
  requestId?: string;
  authenticatedPlayer?: AuthenticatedPlayer;
}

export type RecordResultStatus = "accepted" | "duplicate" | "rejected";

export interface RecordUploadResult {
  recordUuid: string;
  status: RecordResultStatus;
  reason?: string;
}

export class ApiError extends Error {
  constructor(
    public readonly statusCode: number,
    public readonly code: string,
    message: string
  ) {
    super(message);
    this.name = "ApiError";
  }
}
