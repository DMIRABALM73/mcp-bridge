// Contract [ASSUMPTION]: Node sealed channel for one end-to-end session (FR-004-05).
// Signatures only. It lives in core/src/infrastructure/crypto/noise/sealed-channel.ts and wraps
// the Transport of @mcpbridge/vendor-noise. It seals and opens bytes and does not read them.
// Left out on purpose, because they are blocked: the sealed header check (FR-004-06), opening and
// accepting a session, rekeying and resume (see ../plan.md, "Node parity").
//
// Result and ProtocolErrorCode are those of @mcpbridge/core.

export interface SealedChannel {
  /**
   * Seals one LEM chunk, already encoded, as one Noise transport message. Fails, and seals
   * nothing, when the result would be longer than 65535 bytes.
   */
  seal(plaintext: Uint8Array): Result<Uint8Array>;

  /**
   * Opens one transport message. An authentication failure, which a repeated or skipped message
   * causes, returns ProtocolErrorCode.E2eFailed and closes the channel for good.
   */
  open(message: Uint8Array): Result<Uint8Array>;

  /** After close, or after a failure, seal and open always fail. */
  close(): void;

  readonly isClosed: boolean;
}
