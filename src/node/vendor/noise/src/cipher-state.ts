// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).
// Safety behaviour follows the copied .NET library (Metalnem/noise, MIT) in src/dotnet/vendor/Noise/.

import { decrypt, encrypt } from "./primitives.js";

const MAX_NONCE = 2n ** 64n - 1n;

/**
 * k (32-byte key) and n (8-byte nonce counter), per Noise spec section 5.1.
 * Mirrors src/dotnet/vendor/Noise/CipherState.cs's two safety properties, carried over on
 * purpose (ADR 0016): halt at the nonce limit, and never advance n on a failed decrypt.
 */
export class CipherState {
  private k: Uint8Array | null = null;
  private n = 0n;

  initializeKey(key: Uint8Array): void {
    this.k = key;
    this.n = 0n;
  }

  hasKey(): boolean {
    return this.k !== null;
  }

  encryptWithAd(ad: Uint8Array, plaintext: Uint8Array): Uint8Array {
    if (this.n === MAX_NONCE) {
      throw new RangeError("Nonce has reached its maximum value.");
    }
    if (this.k === null) {
      return plaintext;
    }
    const ciphertext = encrypt(this.k, this.n, ad, plaintext);
    this.n += 1n;
    return ciphertext;
  }

  /** If decryption throws (auth failure), n is not incremented: the throw happens before this line runs. */
  decryptWithAd(ad: Uint8Array, ciphertext: Uint8Array): Uint8Array {
    if (this.n === MAX_NONCE) {
      throw new RangeError("Nonce has reached its maximum value.");
    }
    if (this.k === null) {
      return ciphertext;
    }
    const plaintext = decrypt(this.k, this.n, ad, ciphertext);
    this.n += 1n;
    return plaintext;
  }

  rekey(): void {
    if (this.k === null) {
      throw new Error("Cannot rekey before a key is set.");
    }
    const zeros = new Uint8Array(32);
    const rekeyed = encrypt(this.k, MAX_NONCE, new Uint8Array(0), zeros);
    this.k = rekeyed.subarray(0, 32);
  }
}
