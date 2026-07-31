import {
  assertObject,
  optionalString,
  rejectUnexpectedFields,
  requiredString
} from "./common.js";
import { ApiError } from "../types/api.js";

export interface RegisterRequest {
  deviceId: string;
  clientVersion: string | null;
}

export interface MigrateLocalRequest extends RegisterRequest {
  legacyPlayerCode: string;
}

const deviceIdPattern = /^[A-Za-z0-9._:-]{8,64}$/;

function validateDeviceId(value: unknown): string {
  const deviceId = requiredString(value, "deviceId", 8, 64);
  if (!deviceIdPattern.test(deviceId)) {
    throw new ApiError(400, "invalid_device_id", "deviceId has an invalid format");
  }
  return deviceId;
}

export function parseRegisterRequest(value: unknown): RegisterRequest {
  assertObject(value);
  rejectUnexpectedFields(value, ["deviceId", "clientVersion"]);
  return {
    deviceId: validateDeviceId(value.deviceId),
    clientVersion: optionalString(value.clientVersion, "clientVersion", 32)
  };
}

export function parseMigrateLocalRequest(value: unknown): MigrateLocalRequest {
  assertObject(value);
  rejectUnexpectedFields(value, [
    "legacyPlayerCode",
    "deviceId",
    "clientVersion"
  ]);
  const legacyPlayerCode = requiredString(
    value.legacyPlayerCode,
    "legacyPlayerCode",
    8,
    8
  );
  if (!/^\d{8}$/.test(legacyPlayerCode)) {
    throw new ApiError(
      400,
      "invalid_player_code",
      "legacyPlayerCode must contain exactly eight digits"
    );
  }
  return {
    legacyPlayerCode,
    deviceId: validateDeviceId(value.deviceId),
    clientVersion: optionalString(value.clientVersion, "clientVersion", 32)
  };
}
