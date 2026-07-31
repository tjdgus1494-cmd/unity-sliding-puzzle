import express, { Express } from "express";
import { Pool } from "mysql2/promise";
import { AppConfig } from "./config.js";
import { errorHandler, notFound } from "./middleware/errorHandler.js";
import { rateLimit } from "./middleware/rateLimit.js";
import { requestId } from "./middleware/requestId.js";
import { createAuthRoutes } from "./routes/authRoutes.js";
import { createHealthRoutes } from "./routes/healthRoutes.js";
import { createLeaderboardRoutes } from "./routes/leaderboardRoutes.js";
import { createRecordRoutes } from "./routes/recordRoutes.js";
import { LeaderboardService } from "./services/leaderboardService.js";
import { PlayerService } from "./services/playerService.js";
import { RecordService } from "./services/recordService.js";
import { TokenService } from "./services/tokenService.js";

export function createApp(config: AppConfig, pool: Pool): Express {
  const app = express();
  app.disable("x-powered-by");
  // Caddy runs on the same VM and is the only public entry point.
  // Trust only loopback proxy headers so req.ip remains the real client IP.
  app.set("trust proxy", "loopback");
  app.use(requestId);
  app.use(
    express.json({
      limit: `${config.requestBodyLimitKb}kb`,
      strict: true,
      type: "application/json"
    })
  );
  app.use(
    rateLimit(config.rateLimitWindowSeconds, config.rateLimitMaxRequests)
  );

  const tokenService = new TokenService(config.tokenPepper);
  const playerService = new PlayerService(pool, tokenService, config);
  const recordService = new RecordService(pool);
  const leaderboardService = new LeaderboardService(pool);
  const api = express.Router();
  api.use(createHealthRoutes(pool));
  api.use(
    createAuthRoutes(playerService, config.rateLimitWindowSeconds)
  );
  api.use(createRecordRoutes(recordService, playerService));
  api.use(createLeaderboardRoutes(leaderboardService));
  app.use("/api/v1", api);
  app.use(notFound);
  app.use(errorHandler(config));
  return app;
}
