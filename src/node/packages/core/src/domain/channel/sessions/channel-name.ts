import { base32 } from "../../../shared-kernel/base32.js";

/** "EMCH-" + first 8 base32 characters of the E2E handshake hash (FR-004-04). */
export function channelNameFromHandshakeHash(hash: Uint8Array): string {
  if (hash.length < 5) throw new RangeError("Need at least 5 bytes for 8 base32 characters.");
  return `EMCH-${base32(hash.subarray(0, 5))}`;
}
