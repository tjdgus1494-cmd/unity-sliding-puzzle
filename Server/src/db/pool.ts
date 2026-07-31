import { readFileSync } from "node:fs";
import mysql, { Pool } from "mysql2/promise";
import { AppConfig } from "../config.js";

export function createPool(config: AppConfig): Pool {
  const ssl = config.db.sslCaPath
    ? {
        ca: readFileSync(config.db.sslCaPath, "utf8"),
        rejectUnauthorized: true,
        // OCI service-defined endpoint certificates use a generic CN and do
        // not expose a DNS SAN. Keep CA-chain verification enabled while
        // disabling only hostname identity matching (VERIFY_CA semantics).
        verifyIdentity: false,
        minVersion: "TLSv1.2"
      }
    : undefined;

  return mysql.createPool({
    host: config.db.host,
    port: config.db.port,
    database: config.db.database,
    user: config.db.user,
    password: config.db.password,
    connectionLimit: config.db.connectionLimit,
    charset: "utf8mb4",
    timezone: "Z",
    decimalNumbers: true,
    enableKeepAlive: true,
    ssl
  });
}
