import { readFile, readdir } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import path from "node:path";
import { Pool, RowDataPacket } from "mysql2/promise";
import { loadConfig } from "../config.js";
import { createPool } from "./pool.js";

const migrationsDirectory = path.resolve(
  process.cwd(),
  "src",
  "db",
  "migrations"
);

export async function ensureMigrationTable(pool: Pool): Promise<void> {
  await pool.execute(`
    CREATE TABLE IF NOT EXISTS schema_migrations (
      version VARCHAR(64) NOT NULL,
      applied_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
      PRIMARY KEY (version)
    ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci
  `);
}

export async function migrationStatus(pool: Pool): Promise<{
  applied: string[];
  pending: string[];
}> {
  await ensureMigrationTable(pool);
  const files = (await readdir(migrationsDirectory))
    .filter((file) => /^\d+_.+\.sql$/.test(file))
    .sort();
  const [rows] = await pool.query<Array<RowDataPacket & { version: string }>>(
    "SELECT version FROM schema_migrations ORDER BY version"
  );
  const applied = rows.map((row) => row.version);
  return { applied, pending: files.filter((file) => !applied.includes(file)) };
}

export async function migrate(pool: Pool): Promise<string[]> {
  const status = await migrationStatus(pool);
  const appliedNow: string[] = [];

  for (const file of status.pending) {
    const sql = await readFile(path.join(migrationsDirectory, file), "utf8");
    const connection = await pool.getConnection();
    try {
      await connection.beginTransaction();
      for (const statement of sql
        .split(/;\s*(?:\r?\n|$)/)
        .map((value) => value.trim())
        .filter(Boolean)) {
        await connection.query(statement);
      }
      await connection.execute(
        "INSERT INTO schema_migrations (version) VALUES (?)",
        [file]
      );
      await connection.commit();
      appliedNow.push(file);
    } catch (error) {
      await connection.rollback();
      throw error;
    } finally {
      connection.release();
    }
  }

  return appliedNow;
}

async function main(): Promise<void> {
  const command = process.argv[2] ?? "status";
  const pool = createPool(loadConfig());
  try {
    if (command === "up") {
      const applied = await migrate(pool);
      console.log(
        applied.length === 0
          ? "Database schema is already current."
          : `Applied migrations: ${applied.join(", ")}`
      );
      return;
    }
    if (command === "status") {
      const status = await migrationStatus(pool);
      console.log(JSON.stringify(status, null, 2));
      return;
    }
    throw new Error("Usage: db:migrate | db:status");
  } finally {
    await pool.end();
  }
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  main().catch((error: unknown) => {
    console.error(error instanceof Error ? error.message : "Migration failed");
    process.exitCode = 1;
  });
}
