import { Router } from "express";
import {
  LeaderboardService,
  parseLeaderboardRequest
} from "../services/leaderboardService.js";

export function createLeaderboardRoutes(
  leaderboards: LeaderboardService
): Router {
  const router = Router();
  router.get("/leaderboards", async (req, res, next) => {
    try {
      const request = parseLeaderboardRequest(req.query);
      const rows = await leaderboards.getLeaderboard(request);
      res.json({
        stageNumber: request.stageNumber,
        gridSize: request.gridSize,
        difficulty: request.difficulty,
        sort: request.sort,
        source: "online",
        rows: rows.map((row) => ({
          rank: Number(row.rank),
          playerCode: row.playerCode,
          moveCount: row.moveCount,
          clearTimeMs: row.clearTimeMs,
          completedAtUtc:
            row.completedAtUtc instanceof Date
              ? row.completedAtUtc.toISOString()
              : row.completedAtUtc
        }))
      });
    } catch (error) {
      next(error);
    }
  });
  return router;
}
