import { Router } from "express";
import { Pool, RowDataPacket } from "mysql2/promise";

interface MigrationRow extends RowDataPacket {
  version: string | null;
}

export function createHealthRoutes(pool: Pool): Router {
  const router = Router();
  router.get("/health", async (_req, res, next) => {
    try {
      await pool.query("SELECT 1");
      let schemaVersion: string | null = null;
      try {
        const [rows] = await pool.query<MigrationRow[]>(
          "SELECT MAX(version) AS version FROM schema_migrations"
        );
        schemaVersion = rows[0]?.version ?? null;
      } catch {
        schemaVersion = null;
      }
      res.json({
        status: "ok",
        database: "connected",
        schemaVersion,
        timestampUtc: new Date().toISOString()
      });
    } catch {
      res.status(503).json({
        status: "degraded",
        database: "disconnected",
        schemaVersion: null,
        timestampUtc: new Date().toISOString()
      });
    }
  });
  return router;
}
