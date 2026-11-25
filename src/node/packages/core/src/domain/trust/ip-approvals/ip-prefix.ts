import { fail, ok, type Result } from "../../../shared-kernel/result.js";

export type IpFamily = "v4" | "v6";

/** Address prefix for whitelisting (spec 002): /32 and /64 by default, IPv4-mapped IPv6 normalised, host bits zeroed. */
export class IpPrefix {
  private constructor(
    readonly family: IpFamily,
    private readonly network: Uint8Array,
    readonly length: number,
  ) {}

  static parse(text: string): Result<IpPrefix> {
    const [addr, len] = text.split("/", 2);
    const bytes = parseAddress(addr ?? "");
    if (!bytes) return fail("ip.parse", `Not an IP address: ${addr}`);
    return IpPrefix.fromBytes(bytes, len === undefined ? undefined : Number(len));
  }

  static fromBytes(input: Uint8Array, length?: number): Result<IpPrefix> {
    let bytes = input;
    if (bytes.length === 16 && isV4Mapped(bytes)) bytes = bytes.slice(12);
    const family: IpFamily = bytes.length === 4 ? "v4" : "v6";
    const max = family === "v4" ? 32 : 128;
    const len = length ?? (family === "v4" ? 32 : 64);
    if (!Number.isInteger(len) || len < 0 || len > max) return fail("ip.length", `Prefix length must be 0-${max}.`);
    const net = Uint8Array.from(bytes);
    for (let i = 0; i < net.length; i++) {
      const keep = Math.min(Math.max(len - i * 8, 0), 8);
      net[i] = net[i]! & ((0xff << (8 - keep)) & 0xff);
    }
    return ok(new IpPrefix(family, net, len));
  }

  contains(address: string): boolean {
    const other = IpPrefix.parse(`${address}/${this.length}`);
    return other.ok && other.value.equals(this);
  }

  equals(other: IpPrefix): boolean {
    return this.family === other.family && this.length === other.length && this.network.every((b, i) => b === other.network[i]);
  }

  toString(): string {
    return `${formatAddress(this.network)}/${this.length}`;
  }
}

function isV4Mapped(b: Uint8Array): boolean {
  for (let i = 0; i < 10; i++) if (b[i] !== 0) return false;
  return b[10] === 0xff && b[11] === 0xff;
}

function parseAddress(text: string): Uint8Array | undefined {
  if (/^\d{1,3}(\.\d{1,3}){3}$/.test(text)) {
    const parts = text.split(".").map(Number);
    return parts.every((p) => p <= 255) ? Uint8Array.from(parts) : undefined;
  }
  if (!text.includes(":")) return undefined;
  let head = text;
  let v4tail: number[] = [];
  const lastColon = text.lastIndexOf(":");
  const tail = text.slice(lastColon + 1);
  if (tail.includes(".")) {
    const v4 = parseAddress(tail);
    if (!v4) return undefined;
    v4tail = [...v4];
    head = text.slice(0, lastColon) + ":0:0";
  }
  const [left, right, extra] = head.split("::");
  if (extra !== undefined) return undefined;
  const l = left ? left.split(":") : [];
  const r = right !== undefined ? (right ? right.split(":") : []) : [];
  const groups = right !== undefined ? [...l, ...Array(8 - l.length - r.length).fill("0"), ...r] : l;
  if (groups.length !== 8 || groups.some((g) => !/^[0-9a-fA-F]{1,4}$/.test(g))) return undefined;
  const out = new Uint8Array(16);
  groups.forEach((g, i) => {
    const v = parseInt(g, 16);
    out[i * 2] = v >> 8;
    out[i * 2 + 1] = v & 0xff;
  });
  if (v4tail.length) out.set(v4tail, 12);
  return out;
}

function formatAddress(b: Uint8Array): string {
  if (b.length === 4) return [...b].join(".");
  const groups: number[] = [];
  for (let i = 0; i < 16; i += 2) groups.push((b[i]! << 8) | b[i + 1]!);
  // longest run of zeros (length >= 2) becomes "::" (RFC 5952)
  let bestStart = -1, bestLen = 0;
  for (let i = 0; i < 8; ) {
    if (groups[i] !== 0) { i++; continue; }
    let j = i;
    while (j < 8 && groups[j] === 0) j++;
    if (j - i > bestLen && j - i >= 2) { bestStart = i; bestLen = j - i; }
    i = j;
  }
  const hex = groups.map((g) => g.toString(16));
  if (bestStart < 0) return hex.join(":");
  return `${hex.slice(0, bestStart).join(":")}::${hex.slice(bestStart + bestLen).join(":")}`;
}
