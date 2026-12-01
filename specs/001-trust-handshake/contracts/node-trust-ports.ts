// Contract [ASSUMPTION]: Node trust ports and commands that do not depend on how identity is proven.
// Covers FR-001-03..11 and FR-001-19..22. Signatures only.
// Left out: the handshake, identity signatures, identity payload mapping and peer evaluation. Their
// design is ADR 0030, and this contract does not cover it yet (see ../plan.md, "Node parity").
//
// Domain types named here without a definition (CertificatePin, TrustLevel, TrustReason, ApiKey,
// PeerNode, Result, Clock) are those of ../data-model.md and of @mcpbridge/core.

export type TrustProfile = "production" | "development";

// --- Certificate facts: application/trust/ports.ts, filled by infrastructure/crypto/certificates/ ---

export type CertificateKey =
  | { readonly type: "ed25519" }
  | { readonly type: "ecdsa"; readonly curve: string }
  | { readonly type: "rsa"; readonly bits: number; readonly publicExponent: bigint }
  | { readonly type: "other"; readonly name: string };

export interface CertificateFacts {
  readonly pin: CertificatePin;
  /** From the SAN URI. Undefined when the certificate has none; the verifier then rejects it. */
  readonly identity?: { readonly deploymentId: string; readonly nodeId: string };
  readonly chainValid: boolean;
  readonly rootKind: "public" | "private" | "self-signed" | "unknown";
  readonly notBefore: Date;
  readonly notAfter: Date;
  readonly key: CertificateKey;
  /** The keys of the other certificates in the chain, for the RSA key limits (FR-001-29). */
  readonly chainKeys: readonly CertificateKey[];
}

export interface CertificateInspector {
  /** Leaf first, DER encoded. Fails on input that does not parse; it never guesses a fact. */
  inspect(chainDer: readonly Uint8Array[]): Promise<Result<CertificateFacts>>;
}

export type RevocationStatus =
  | { readonly kind: "good" }
  | { readonly kind: "revoked" }
  | { readonly kind: "unreachable"; readonly crlPastNextUpdate: boolean };

/** Checked by the verifying node itself, never delegated to the bridge (FR-001-08). */
export interface RevocationChecker {
  check(chainDer: readonly Uint8Array[]): Promise<RevocationStatus>;
}

// --- Held trust checks: domain/trust/certificates/trust-holds.ts ---

export interface TrustHoldLimits {
  /** max_trust_holds_per_peer: default 4, range 1 to 1024. */
  readonly perPeerKey: number;
  /** max_trust_holds_total: default 32, range 1 to 1024. */
  readonly total: number;
}

export type TrustHoldTarget =
  | { readonly kind: "node-connection" }
  | { readonly kind: "session"; readonly sessionAlias: string; readonly endpointAlias: string };

export interface HeldTrustCheck {
  readonly checkId: string;
  readonly nodeId: string;
  readonly pin: CertificatePin;
  readonly leg: "hop" | "e2e";
  readonly target: TrustHoldTarget;
  readonly reasons: readonly TrustReason[];
  readonly key: CertificateKey;
  /** At most 60 s after the check is held. */
  readonly expiresAt: Date;
}

export type HoldOutcome = "held" | "refused-peer-limit" | "refused-total-limit";

export interface TrustHolds {
  /** Counts and inserts in one synchronous step. The caller has already seen proof of the certificate key. */
  tryHold(check: HeldTrustCheck, now: Date): HoldOutcome;
  /** Removes and returns one live check. Undefined when it ended, expired or never existed. */
  take(checkId: string, now: Date): HeldTrustCheck | undefined;
  /** The connection closed: its check ends and a later decision accepts nothing. */
  end(checkId: string): void;
  readonly refusedForLimits: number;
}

// --- Ports: application/trust/ports.ts ---

export interface PeerNodeRepository {
  find(nodeId: string): Promise<PeerNode | undefined>;
  save(node: PeerNode): Promise<void>;
}

export interface ApiKeyRepository {
  find(keyId: string): Promise<ApiKey | undefined>;
  listByOwner(nodeId: string): Promise<ApiKey[]>;
  /** Stores public keys only. */
  save(key: ApiKey): Promise<void>;
}

export interface ApiKeyPairGenerator {
  generate(): { readonly publicKey: Uint8Array; readonly privateKey: Uint8Array };
}

// The existing AuditLog port carries no operator signature. The handlers below must not ship until
// it does (change guide SEC-08, B-3). This contract does not design that signature.

// --- Commands: application/trust/<feature>/ ---

export interface HoldPendingCheckCommand {
  readonly check: HeldTrustCheck;
}

export interface AcceptTrustWarningCommand {
  readonly checkId: string;
  readonly operator: string;
  readonly from: string;
  readonly profile: TrustProfile;
  /** Required under the production profile, and in every profile for a key below the minimum policy. */
  readonly typedFingerprint?: string;
}

export interface RejectTrustWarningCommand {
  readonly checkId: string;
  readonly operator: string;
  readonly from: string;
}

export interface IssueApiKeyCommand {
  readonly nodeId: string;
  readonly scopes: readonly ("connect" | "publish" | "subscribe" | "admin")[];
  readonly validFrom: Date;
  readonly validUntil: Date;
  readonly operator: string;
  readonly from: string;
}

export interface IssuedApiKey {
  readonly keyId: string;
  /** Returned once. Never stored or logged. */
  readonly privateKey: Uint8Array;
}

export interface RevokeApiKeyCommand {
  readonly keyId: string;
  readonly operator: string;
  readonly from: string;
}
