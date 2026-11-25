/** Transport limits with protocol defaults (spec 003). Effective value = min of both sides. */
export interface TransportLimits {
  maxFrameBytes: number;
  maxChunkBytes: number;
  maxMessageBytes: number;
  maxStreams: number;
  initialWindowBytes: number;
  reassemblyTimeoutMs: number;
  heartbeatIntervalMs: number;
  compressMinBytes: number;
  maxMessagesPerSecond: number;
  whitelistTtlSeconds: number;
  approvalTtlDays: number;
  maxDecompressRatio: number;
  rekeyAfterMessages: number;
  resumeWindowSeconds: number;
  maxPendingPerPrefix: number;
  maxPendingTotal: number;
}

export const DEFAULT_LIMITS: Readonly<TransportLimits> = Object.freeze({
  maxFrameBytes: 1 << 20,
  maxChunkBytes: 256 * 1024,
  maxMessageBytes: 64 * 1024 * 1024,
  maxStreams: 256,
  initialWindowBytes: 4 * 1024 * 1024,
  reassemblyTimeoutMs: 30_000,
  heartbeatIntervalMs: 15_000,
  compressMinBytes: 1024,
  maxMessagesPerSecond: 500,
  whitelistTtlSeconds: 300,
  approvalTtlDays: 30,
  maxDecompressRatio: 100,
  rekeyAfterMessages: 1 << 20,
  resumeWindowSeconds: 300,
  maxPendingPerPrefix: 4,
  maxPendingTotal: 256,
});

export function negotiate(a: TransportLimits, b: TransportLimits): TransportLimits {
  const out = { ...a };
  for (const k of Object.keys(a) as (keyof TransportLimits)[]) out[k] = Math.min(a[k], b[k]);
  return out;
}

const RANGES: { [K in keyof TransportLimits]: [number, number | ((l: TransportLimits) => number)] } = {
  maxFrameBytes: [16 * 1024, 16 * 1024 * 1024],
  maxChunkBytes: [4 * 1024, (l) => l.maxFrameBytes],
  maxMessageBytes: [1, 4 * 1024 * 1024 * 1024],
  maxStreams: [1, 65_535],
  initialWindowBytes: [64 * 1024, 64 * 1024 * 1024],
  reassemblyTimeoutMs: [1_000, 600_000],
  heartbeatIntervalMs: [1_000, 120_000],
  compressMinBytes: [0, (l) => l.maxChunkBytes],
  maxMessagesPerSecond: [1, 100_000],
  whitelistTtlSeconds: [30, 86_400],
  approvalTtlDays: [1, 365],
  maxDecompressRatio: [2, 1_000],
  rekeyAfterMessages: [1_024, 2 ** 32],
  resumeWindowSeconds: [0, 3_600],
  maxPendingPerPrefix: [1, 1_024],
  maxPendingTotal: [1, 1_024],
};

/** Names of out-of-range fields. */
export function validate(l: TransportLimits): (keyof TransportLimits)[] {
  return (Object.keys(RANGES) as (keyof TransportLimits)[]).filter((k) => {
    const [min, maxOrFn] = RANGES[k];
    const max = typeof maxOrFn === "function" ? maxOrFn(l) : maxOrFn;
    return l[k] < min || l[k] > max;
  });
}
