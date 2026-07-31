import { NextFunction, Response } from "express";
import { PlayerService } from "../services/playerService.js";
import { ApiError, AuthenticatedRequest } from "../types/api.js";

export function requireAuthentication(playerService: PlayerService) {
  return async (
    req: AuthenticatedRequest,
    _res: Response,
    next: NextFunction
  ): Promise<void> => {
    try {
      const authorization = req.header("authorization");
      if (!authorization?.startsWith("Bearer ")) {
        throw new ApiError(401, "missing_token", "A bearer token is required");
      }
      const rawToken = authorization.slice("Bearer ".length).trim();
      if (!rawToken) {
        throw new ApiError(401, "missing_token", "A bearer token is required");
      }
      const player = await playerService.authenticate(rawToken);
      if (!player) {
        throw new ApiError(401, "invalid_token", "The session is invalid or expired");
      }
      req.authenticatedPlayer = player;
      next();
    } catch (error) {
      next(error);
    }
  };
}
