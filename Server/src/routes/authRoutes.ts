import { Router } from "express";
import { rateLimit } from "../middleware/rateLimit.js";
import { PlayerService } from "../services/playerService.js";
import {
  parseMigrateLocalRequest,
  parseRegisterRequest
} from "../validation/authSchemas.js";
import { requireAuthentication } from "../middleware/auth.js";
import { AuthenticatedRequest } from "../types/api.js";

export function createAuthRoutes(
  players: PlayerService,
  rateLimitWindowSeconds: number
): Router {
  const router = Router();
  router.post("/auth/register", async (req, res, next) => {
    try {
      res.status(201).json(await players.register(parseRegisterRequest(req.body)));
    } catch (error) {
      next(error);
    }
  });
  router.post(
    "/auth/migrate-local",
    rateLimit(rateLimitWindowSeconds, 10),
    async (req, res, next) => {
      try {
        res.json(await players.migrateLocal(parseMigrateLocalRequest(req.body)));
      } catch (error) {
        next(error);
      }
    }
  );
  router.get(
    "/auth/session",
    requireAuthentication(players),
    (req: AuthenticatedRequest, res) => {
      const player = req.authenticatedPlayer!;
      res.json({
        playerCode: player.playerCode,
        status: "active",
        expiresAtUtc: player.expiresAtUtc.toISOString()
      });
    }
  );
  return router;
}
