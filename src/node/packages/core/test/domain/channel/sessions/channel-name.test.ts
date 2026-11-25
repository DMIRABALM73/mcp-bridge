import { expect, it } from "vitest";
import { channelNameFromHandshakeHash } from "../../../../src/domain/channel/sessions/channel-name.js";

it("uses the first 8 base32 characters of the handshake hash (FR-004-04)", () => {
  const hash = new Uint8Array(32);
  hash.set([0x00, 0x44, 0x32, 0x14, 0xc7]);
  expect(channelNameFromHandshakeHash(hash)).toBe("EMCH-ABCDEFGH");
});
