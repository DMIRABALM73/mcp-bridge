export interface ChunkSlice { index: number; offset: number; length: number }

export const PAD_BUCKET = 256;

/** Split a payload into chunks of at most maxChunkBytes (FR-003-06). */
export function splitChunks(payloadLength: number, maxChunkBytes: number): ChunkSlice[] {
  if (payloadLength < 0 || maxChunkBytes < 1) throw new RangeError("bad sizes");
  if (payloadLength === 0) return [{ index: 0, offset: 0, length: 0 }];
  const count = Math.ceil(payloadLength / maxChunkBytes);
  return Array.from({ length: count }, (_, i) => ({ index: i, offset: i * maxChunkBytes, length: Math.min(maxChunkBytes, payloadLength - i * maxChunkBytes) }));
}

/** Compressed chunks are padded to 256-byte buckets (FR-003-08). */
export const paddedLength = (length: number): number => Math.ceil(length / PAD_BUCKET) * PAD_BUCKET;
