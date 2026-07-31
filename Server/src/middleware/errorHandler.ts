import { NextFunction, Request, Response } from "express";
import { AppConfig } from "../config.js";
import { ApiError, AuthenticatedRequest } from "../types/api.js";

export function notFound(
  req: Request,
  _res: Response,
  next: NextFunction
): void {
  next(new ApiError(404, "not_found", `No route for ${req.method} ${req.path}`));
}

export function errorHandler(config: AppConfig) {
  return (
    error: unknown,
    req: Request,
    res: Response,
    _next: NextFunction
  ): void => {
    const requestId = (req as AuthenticatedRequest).requestId ?? "unknown";
    const transportError = error as {
      status?: number;
      type?: string;
    } | null;
    const apiError =
      error instanceof ApiError
        ? error
        : transportError?.status === 413
          ? new ApiError(413, "body_too_large", "Request body is too large")
          : transportError?.status === 400
              || transportError?.type === "entity.parse.failed"
            ? new ApiError(400, "invalid_json", "Request body is not valid JSON")
            : new ApiError(500, "internal_error", "Unexpected server error");

    if (apiError.statusCode >= 500) {
      const safeLog = {
        requestId,
        code: apiError.code,
        message:
          config.nodeEnv === "production"
            ? "Internal error"
            : error instanceof Error
              ? error.message
              : "Unknown error"
      };
      console.error(safeLog);
    }

    res.status(apiError.statusCode).json({
      error: {
        code: apiError.code,
        message: apiError.message,
        requestId
      }
    });
  };
}
