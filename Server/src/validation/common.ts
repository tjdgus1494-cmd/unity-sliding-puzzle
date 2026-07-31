import { ApiError } from "../types/api.js";

export function assertObject(
  value: unknown,
  message = "Request body must be an object"
): asserts value is Record<string, unknown> {
  if (value === null || typeof value !== "object" || Array.isArray(value)) {
    throw new ApiError(400, "invalid_request", message);
  }
}

export function rejectUnexpectedFields(
  value: Record<string, unknown>,
  allowed: readonly string[]
): void {
  const allowedSet = new Set(allowed);
  const unexpected = Object.keys(value).filter((key) => !allowedSet.has(key));
  if (unexpected.length > 0) {
    throw new ApiError(
      400,
      "unexpected_field",
      `Unexpected field: ${unexpected[0]}`
    );
  }
}

export function requiredString(
  value: unknown,
  field: string,
  minLength: number,
  maxLength: number
): string {
  if (
    typeof value !== "string" ||
    value.length < minLength ||
    value.length > maxLength
  ) {
    throw new ApiError(400, "invalid_request", `${field} has an invalid length`);
  }
  return value;
}

export function optionalString(
  value: unknown,
  field: string,
  maxLength: number
): string | null {
  if (value === undefined || value === null || value === "") {
    return null;
  }
  return requiredString(value, field, 1, maxLength);
}

export function integer(
  value: unknown,
  field: string,
  min: number,
  max: number
): number {
  if (
    typeof value !== "number" ||
    !Number.isSafeInteger(value) ||
    value < min ||
    value > max
  ) {
    throw new ApiError(400, "invalid_request", `${field} is outside its valid range`);
  }
  return value;
}

export function boolean(value: unknown, field: string): boolean {
  if (typeof value !== "boolean") {
    throw new ApiError(400, "invalid_request", `${field} must be a boolean`);
  }
  return value;
}
