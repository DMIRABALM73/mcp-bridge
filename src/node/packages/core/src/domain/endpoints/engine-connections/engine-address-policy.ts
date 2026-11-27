import { isV4Mapped, parseAddress } from "../../../shared-kernel/ip-address.js";
import { fail, ok, type Result } from "../../../shared-kernel/result.js";

// Single metadata addresses. fd00:ec2::/32 is matched as a range below.
const METADATA = ["169.254.169.254", "169.254.170.2", "169.254.170.23", "169.254.0.23", "100.100.100.200", "168.63.129.16", "192.0.0.192", "fd20:ce::254"].map((a) => parseAddress(a)!);
const NAT64_PREFIX = [0x00, 0x64, 0xff, 0x9b, 0, 0, 0, 0, 0, 0, 0, 0];

const sameBytes = (a: Uint8Array, b: Uint8Array) => a.length === b.length && a.every((x, i) => x === b[i]);

function toBytes(address: string): Uint8Array | undefined {
  const bytes = parseAddress(address);
  return bytes && bytes.length === 16 && isV4Mapped(bytes) ? bytes.slice(12) : bytes;
}

// Cloud metadata hands out credentials; the rest cannot be a single engine host. No opt-in covers these.
function isNeverAllowed(bytes: Uint8Array): boolean {
  if (METADATA.some((m) => sameBytes(m, bytes))) return true;
  if (bytes.length === 4) return bytes[0] === 0 || bytes[0]! >= 224;
  const isCloudMetadataRange = bytes[0] === 0xfd && bytes[1] === 0x00 && bytes[2] === 0x0e && bytes[3] === 0xc2;
  // A NAT64 address reaches the IPv4 address in its last four bytes.
  const viaNat64 = NAT64_PREFIX.every((x, i) => bytes[i] === x) && isNeverAllowed(bytes.slice(12));
  return isCloudMetadataRange || viaNat64 || bytes[0] === 0xff || bytes.every((x) => x === 0);
}

function isPrivateOrLoopback(bytes: Uint8Array): boolean {
  const [a, b] = [bytes[0]!, bytes[1]!];
  if (bytes.length === 4) return a === 127 || a === 10 || (a === 172 && b >= 16 && b <= 31) || (a === 192 && b === 168);
  const isLoopback = bytes[15] === 1 && bytes.slice(0, 15).every((x) => x === 0);
  return isLoopback || (a & 0xfe) === 0xfc;
}

// Local network: this machine, private ranges, or the local link. Shared address space does not count.
function isLocalNetwork(bytes: Uint8Array): boolean {
  const [a, b] = [bytes[0]!, bytes[1]!];
  return isPrivateOrLoopback(bytes) || (bytes.length === 4 ? a === 169 && b === 254 : a === 0xfe && (b & 0xc0) === 0x80);
}

/**
 * Which addresses an engine connection may use (ADR 0017). Loopback and private network by default.
 * A connection's opt-in adds other unicast addresses, but never cloud instance metadata.
 */
export function isAllowedEngineAddress(address: string, allowNonPrivate = false, requireLocalNetwork = false): boolean {
  const bytes = toBytes(address);
  return (
    bytes !== undefined &&
    !isNeverAllowed(bytes) &&
    (allowNonPrivate === true || isPrivateOrLoopback(bytes)) &&
    (!requireLocalNetwork || isLocalNetwork(bytes))
  );
}

/** Plain http may leave the local network only in a development environment (ADR 0017). */
export const requiresLocalNetwork = (protocol: string, development: boolean): boolean => protocol === "http:" && development !== true;

/** True when a URL host is an IP address rather than a name to resolve. */
export function isIpLiteral(host: string): boolean {
  return parseAddress(host) !== undefined;
}

/** URL.hostname keeps the brackets around an IPv6 address. */
export const bareHost = (url: URL): string => url.hostname.replace(/^\[|\]$/g, "");

/** Checks a configured engine URL. A host name passes here and is checked again when the connection opens. */
export function parseEngineUrl(text: string, allowNonPrivate = false, development = false): Result<URL> {
  let url: URL;
  try {
    url = new URL(text);
  } catch {
    return fail("engine.url", "The engine URL must be an absolute http or https URL.");
  }
  if ((url.protocol !== "http:" && url.protocol !== "https:") || !url.hostname) {
    return fail("engine.url", "The engine URL must be an absolute http or https URL.");
  }
  if (url.username || url.password || url.search || url.hash || text.includes("?") || text.includes("#")) {
    return fail("engine.url", "The engine URL must not carry user info, a query or a fragment.");
  }
  const host = bareHost(url);
  if (isIpLiteral(host)) {
    if (!isAllowedEngineAddress(host, allowNonPrivate)) return fail("engine.address", `${host} is not an address this connection may use.`);
    if (!isAllowedEngineAddress(host, allowNonPrivate, requiresLocalNetwork(url.protocol, development))) {
      return fail("engine.transport", `Plain http reaches only the local network outside development. Use https for ${host}.`);
    }
  }
  return ok(url);
}
