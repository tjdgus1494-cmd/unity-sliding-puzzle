export function secondsToMilliseconds(seconds: number): number {
  if (!Number.isFinite(seconds) || seconds <= 0) {
    return 0;
  }
  return Math.min(2_147_483_647, Math.round(seconds * 1000));
}
