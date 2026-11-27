// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).

import { SymmetricState } from "./symmetric-state.js";
import { DH_LEN, TAG_LEN, dh, generateKeyPair, keyPairFromPrivate, type KeyPair } from "./primitives.js";
import { Transport } from "./transport.js";

const PROTOCOL_NAME = new TextEncoder().encode("Noise_XX_25519_ChaChaPoly_SHA256");

export interface WriteResult {
  readonly message: Uint8Array;
  readonly transport?: Transport;
}

export interface ReadResult {
  readonly payload: Uint8Array;
  readonly transport?: Transport;
}

/**
 * The `XX` pattern only (ADR 0002: this project never uses IK/NK/NN or a psk variant), hardcoded
 * as three fixed steps rather than a generic token interpreter — Constitution XI, no speculative
 * generality for patterns this project will never run.
 *
 * Message 1 (-> e), message 2 (<- e, ee, s, es), message 3 (-> s, se).
 */
export class HandshakeState {
  private readonly ss: SymmetricState;
  private readonly s: KeyPair;
  private e: KeyPair | null = null;
  private re: Uint8Array | null = null;
  private rs: Uint8Array | null = null;
  private step = 0;
  private readonly isInitiator: boolean;
  private readonly fixedEphemeral: Uint8Array | null;

  /**
   * @param fixedEphemeralPrivateKey Deterministic ephemeral key, for known-answer test vectors
   * only (the official cacophony vectors fix both sides' ephemerals so every implementation
   * produces byte-identical output). Production handshakes MUST NOT pass this.
   */
  constructor(
    initiator: boolean,
    staticPrivateKey: Uint8Array,
    prologue: Uint8Array = new Uint8Array(0),
    fixedEphemeralPrivateKey?: Uint8Array,
  ) {
    this.isInitiator = initiator;
    this.s = keyPairFromPrivate(staticPrivateKey);
    this.fixedEphemeral = fixedEphemeralPrivateKey ?? null;
    this.ss = new SymmetricState(PROTOCOL_NAME);
    this.ss.mixHash(prologue);
  }

  private newEphemeral(): KeyPair {
    return this.fixedEphemeral ? keyPairFromPrivate(this.fixedEphemeral) : generateKeyPair();
  }

  /** Valid once the third message has been written or read; undefined before that. */
  get handshakeHash(): Uint8Array {
    return this.ss.h;
  }

  get isComplete(): boolean {
    return this.step >= 3;
  }

  writeMessage(payload: Uint8Array = new Uint8Array(0)): WriteResult {
    const parts: Uint8Array[] = [];

    if (this.step >= 3) {
      throw new Error("XX handshake already complete.");
    }
    this.assertIAmWriter();

    switch (this.step) {
      case 0:
        this.e = this.newEphemeral();
        this.ss.mixHash(this.e.publicKey);
        parts.push(this.e.publicKey);
        break;

      case 1:
        this.e = this.newEphemeral();
        this.ss.mixHash(this.e.publicKey);
        parts.push(this.e.publicKey);
        this.ss.mixKey(dh(this.e.privateKey, this.re!));
        parts.push(this.ss.encryptAndHash(this.s.publicKey));
        this.ss.mixKey(dh(this.s.privateKey, this.re!));
        break;

      case 2:
        parts.push(this.ss.encryptAndHash(this.s.publicKey));
        this.ss.mixKey(dh(this.s.privateKey, this.re!));
        break;
    }

    parts.push(this.ss.encryptAndHash(payload));
    this.step += 1;

    const message = concat(parts);
    return this.step < 3 ? { message } : { message, transport: this.finish() };
  }

  readMessage(message: Uint8Array): ReadResult {
    let offset = 0;

    if (this.step >= 3) {
      throw new Error("XX handshake already complete.");
    }
    this.assertIAmReader();

    switch (this.step) {
      case 0:
        this.re = message.subarray(0, DH_LEN);
        offset = DH_LEN;
        this.ss.mixHash(this.re);
        break;

      case 1: {
        this.re = message.subarray(0, DH_LEN);
        offset = DH_LEN;
        this.ss.mixHash(this.re);
        this.ss.mixKey(dh(this.e!.privateKey, this.re));

        const sLen = DH_LEN + TAG_LEN;
        this.rs = this.ss.decryptAndHash(message.subarray(offset, offset + sLen));
        offset += sLen;
        this.ss.mixKey(dh(this.e!.privateKey, this.rs));
        break;
      }

      case 2: {
        const sLen = DH_LEN + TAG_LEN;
        this.rs = this.ss.decryptAndHash(message.subarray(offset, offset + sLen));
        offset += sLen;
        this.ss.mixKey(dh(this.e!.privateKey, this.rs));
        break;
      }
    }

    const payload = this.ss.decryptAndHash(message.subarray(offset));
    this.step += 1;

    return this.step < 3 ? { payload } : { payload, transport: this.finish() };
  }

  private finish(): Transport {
    const [c1, c2] = this.ss.split();
    return new Transport(this.isInitiator, c1, c2);
  }

  /** The writer of the message at the current step is the initiator exactly when step is even (0, 2). */
  private writerIsInitiatorAtCurrentStep(): boolean {
    return this.step % 2 === 0;
  }

  private assertIAmWriter(): void {
    if (this.writerIsInitiatorAtCurrentStep() !== this.isInitiator) {
      throw new Error("Internal XX step/role mismatch: not this side's turn to write.");
    }
  }

  private assertIAmReader(): void {
    if (this.writerIsInitiatorAtCurrentStep() === this.isInitiator) {
      throw new Error("Internal XX step/role mismatch: this side wrote the message it's trying to read.");
    }
  }
}

function concat(parts: Uint8Array[]): Uint8Array {
  const total = parts.reduce((sum, p) => sum + p.length, 0);
  const out = new Uint8Array(total);
  let offset = 0;
  for (const p of parts) {
    out.set(p, offset);
    offset += p.length;
  }
  return out;
}
