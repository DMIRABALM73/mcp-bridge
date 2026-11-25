// CRC-32C (Castagnoli, reflected 0x82F63B78), pure JS so it runs on shared hosts that block native modules.
// [ASSUMPTION] Swap in @node-rs/crc32 when it loads (plan 003); both must pass testvectors/crc32c.
const TABLE = (() => {
  const t = new Uint32Array(256);
  for (let i = 0; i < 256; i++) {
    let c = i;
    for (let k = 0; k < 8; k++) c = c & 1 ? 0x82f63b78 ^ (c >>> 1) : c >>> 1;
    t[i] = c >>> 0;
  }
  return t;
})();

export function crc32c(data: Uint8Array, previous = 0): number {
  let crc = ~previous >>> 0;
  for (const b of data) crc = TABLE[(crc ^ b) & 0xff]! ^ (crc >>> 8);
  return ~crc >>> 0;
}
