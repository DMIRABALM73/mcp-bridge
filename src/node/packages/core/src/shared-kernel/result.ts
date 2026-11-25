export interface DomainError {
  readonly code: string;
  readonly message: string;
  readonly protocol?: ProtocolErrorCode;
}

export type Result<T> = { ok: true; value: T } | { ok: false; error: DomainError };

export const ok = <T>(value: T): Result<T> => ({ ok: true, value });
export const fail = <T = never>(code: string, message: string, protocol?: ProtocolErrorCode): Result<T> =>
  ({ ok: false, error: protocol === undefined ? { code, message } : { code, message, protocol } });

/** Numeric values match mcpbridge.v1.ErrorCode. */
export enum ProtocolErrorCode {
  Unspecified = 0,
  Unauthenticated = 1,
  CertInvalid = 2,
  TrustPending = 3,
  IpPendingApproval = 4,
  IpDenied = 5,
  UnsupportedVersion = 6,
  PeerOffline = 7,
  E2eFailed = 8,
  ResumeRejected = 9,
  EndpointUnknown = 10,
  RateLimited = 11,
  MessageTooLarge = 12,
  DecompressLimit = 13,
  ReassemblyTimeout = 14,
  CrcMismatch = 15,
  Internal = 16,
}
