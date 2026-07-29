import mysql, { Pool } from "mysql2/promise";
import { AppConfig } from "../config.js";

export function createPool(config: AppConfig): Pool {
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
    enableKeepAlive: true
  });
}
