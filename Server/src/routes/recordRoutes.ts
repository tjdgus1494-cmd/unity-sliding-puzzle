import { Router } from "express";
import { requireAuthentication } from "../middleware/auth.js";
import { PlayerService } from "../services/playerService.js";
import { RecordService } from "../services/recordService.js";
import { ApiError, AuthenticatedRequest } from "../types/api.js";
import { parseRecordBatch } from "../validation/recordSchemas.js";

export function createRecordRoutes(
  records: RecordService,
  players: PlayerService
): Router {
  const router = Router();
  const auth = requireAuthentication(players);

  router.post(
    "/records/batch",
    auth,
    async (req: AuthenticatedRequest, res, next) => {
      try {
        const batch = parseRecordBatch(req.body);
        const results = await records.uploadBatch(
          req.authenticatedPlayer!,
          batch
        );
        res.json({ results });
      } catch (error) {
        next(error);
      }
    }
  );

  router.get(
    "/me/records",
    auth,
    async (req: AuthenticatedRequest, res, next) => {
      try {
        const limit = parsePageNumber(req.query.limit, 50, 1, 100);
        const offset = parsePageNumber(req.query.offset, 0, 0, 1_000_000);
        const rows = await records.getPlayerRecords(
          req.authenticatedPlayer!.id,
          limit,
          offset
        );
        res.json({ limit, offset, rows });
      } catch (error) {
        next(error);
      }
    }
  );
  return router;
}

function parsePageNumber(
  value: unknown,
  fallback: number,
  minimum: number,
  maximum: number
): number {
  if (value === undefined) {
    return fallback;
  }
  const raw = Array.isArray(value) ? value[0] : value;
  if (typeof raw !== "string" || !/^\d+$/.test(raw)) {
    throw new ApiError(400, "invalid_pagination", "Invalid pagination value");
  }
  const parsed = Number(raw);
  if (!Number.isSafeInteger(parsed) || parsed < minimum || parsed > maximum) {
    throw new ApiError(400, "invalid_pagination", "Invalid pagination value");
  }
  return parsed;
}
