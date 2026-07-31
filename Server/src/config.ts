import "dotenv/config";

export type NodeEnvironment = "development" | "test" | "production";

export interface AppConfig {
  nodeEnv: NodeEnvironment;
  host: string;
  port: number;
  db: {
    host: string;
    port: number;
    database: string;
    user: string;
    password: string;
    connectionLimit: number;
    sslCaPath: string | null;
  };
  tokenPepper: string;
  accessTokenTtlDays: number;
  requestBodyLimitKb: number;
  rateLimitWindowSeconds: number;
  rateLimitMaxRequests: number;
}

function required(name: string): string {
  const value = process.env[name]?.trim();
  if (!value) {
    throw new Error(`Missing required environment variable: ${name}`);
  }
  return value;
}

function positiveInteger(name: string, fallback?: number): number {
  const raw = process.env[name]?.trim();
  if (!raw && fallback !== undefined) {
    return fallback;
  }
  const parsed = Number(raw);
  if (!Number.isSafeInteger(parsed) || parsed <= 0) {
    throw new Error(`${name} must be a positive integer`);
  }
  return parsed;
}

export function loadConfig(): AppConfig {
  const nodeEnv = (process.env.NODE_ENV ?? "development") as NodeEnvironment;
  if (!["development", "test", "production"].includes(nodeEnv)) {
    throw new Error("NODE_ENV must be development, test, or production");
  }

  const tokenPepper = required("TOKEN_PEPPER");
  if (tokenPepper.length < 32 || tokenPepper.includes("replace_with")) {
    throw new Error("TOKEN_PEPPER must be a non-default secret of at least 32 characters");
  }

  const dbPassword = required("DB_PASSWORD");
  if (nodeEnv === "production" && dbPassword === "change_me") {
    throw new Error("Production DB_PASSWORD must not use the example value");
  }

  return {
    nodeEnv,
    host: process.env.HOST?.trim() || "127.0.0.1",
    port: positiveInteger("PORT", 8080),
    db: {
      host: required("DB_HOST"),
      port: positiveInteger("DB_PORT", 3306),
      database: required("DB_NAME"),
      user: required("DB_USER"),
      password: dbPassword,
      connectionLimit: 10,
      sslCaPath: process.env.DB_SSL_CA_PATH?.trim() || null
    },
    tokenPepper,
    accessTokenTtlDays: positiveInteger("ACCESS_TOKEN_TTL_DAYS", 180),
    requestBodyLimitKb: positiveInteger("REQUEST_BODY_LIMIT_KB", 128),
    rateLimitWindowSeconds: positiveInteger("RATE_LIMIT_WINDOW_SECONDS", 60),
    rateLimitMaxRequests: positiveInteger("RATE_LIMIT_MAX_REQUESTS", 120)
  };
}
