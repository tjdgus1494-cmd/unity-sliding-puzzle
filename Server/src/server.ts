import { Server } from "node:http";
import { createApp } from "./app.js";
import { loadConfig } from "./config.js";
import { createPool } from "./db/pool.js";

async function main(): Promise<void> {
  const config = loadConfig();
  const pool = createPool(config);
  const app = createApp(config, pool);
  let server: Server;

  await new Promise<void>((resolve) => {
    server = app.listen(config.port, config.host, () => {
      console.log(
        `Tile puzzle API listening on http://${config.host}:${config.port}`
      );
      resolve();
    });
  });

  let shuttingDown = false;
  const shutdown = async (signal: string): Promise<void> => {
    if (shuttingDown) {
      return;
    }
    shuttingDown = true;
    console.log(`Received ${signal}; shutting down.`);
    const forceExit = setTimeout(() => process.exit(1), 10_000);
    forceExit.unref();
    await new Promise<void>((resolve, reject) => {
      server.close((error) => (error ? reject(error) : resolve()));
    });
    await pool.end();
    clearTimeout(forceExit);
  };

  process.once("SIGINT", () => {
    void shutdown("SIGINT");
  });
  process.once("SIGTERM", () => {
    void shutdown("SIGTERM");
  });
}

main().catch((error: unknown) => {
  console.error(error instanceof Error ? error.message : "Server startup failed");
  process.exitCode = 1;
});
