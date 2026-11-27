// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).

import { CipherState } from "./cipher-state.js";
import { HASH_LEN, hash as hashFn, hkdfNoise2 } from "./primitives.js";

function concat(...parts: Uint8Array[]): Uint8Array {
  const total = parts.reduce((sum, p) => sum + p.length, 0);
  const out = new Uint8Array(total);
  let offset = 0;
  for (const p of parts) {
    out.set(p, offset);
    offset += p.length;
  }
  return out;
}

/** ck (chaining key) and h (hash), per Noise spec section 5.2. No PSK support: ADR 0002 is XX only, never a psk variant. */
export class SymmetricState {
  private readonly cs = new CipherState();
  private ck: Uint8Array;
  h: Uint8Array;

  constructor(protocolName: Uint8Array) {
    this.h = protocolName.length <= HASH_LEN ? padTo(protocolName, HASH_LEN) : hashFn(protocolName);
    this.ck = this.h.slice();
  }

  mixKey(inputKeyMaterial: Uint8Array): void {
    const [ck, tempK] = hkdfNoise2(this.ck, inputKeyMaterial);
    this.ck = ck;
    this.cs.initializeKey(tempK);
  }

  mixHash(data: Uint8Array): void {
    this.h = hashFn(concat(this.h, data));
  }

  encryptAndHash(plaintext: Uint8Array): Uint8Array {
    const ciphertext = this.cs.encryptWithAd(this.h, plaintext);
    this.mixHash(ciphertext);
    return ciphertext;
  }

  decryptAndHash(ciphertext: Uint8Array): Uint8Array {
    const plaintext = this.cs.decryptWithAd(this.h, ciphertext);
    this.mixHash(ciphertext);
    return plaintext;
  }

  /** Returns the two transport CipherStates per spec section 5.2's Split(); c1 for initiator->responder, c2 for responder->initiator. */
  split(): [CipherState, CipherState] {
    const [k1, k2] = hkdfNoise2(this.ck, new Uint8Array(0));
    const c1 = new CipherState();
    const c2 = new CipherState();
    c1.initializeKey(k1);
    c2.initializeKey(k2);
    return [c1, c2];
  }
}

function padTo(data: Uint8Array, length: number): Uint8Array {
  const out = new Uint8Array(length);
  out.set(data);
  return out;
}
