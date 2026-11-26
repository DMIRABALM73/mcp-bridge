// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).
// Cryptography comes unmodified from the @noble/curves, @noble/ciphers and @noble/hashes packages (MIT, Paul Miller).

// Noise_XX_25519_ChaChaPoly_SHA256 primitives only (ADR 0002: XX is the only pattern this
// project uses). Thin wrappers over @noble/curves, @noble/ciphers and @noble/hashes so the
// state machine above never touches a primitive library's call shape directly.
import { x25519 } from "@noble/curves/ed25519.js";
import { chacha20poly1305 } from "@noble/ciphers/chacha.js";
import { hkdf } from "@noble/hashes/hkdf.js";
import { sha256 } from "@noble/hashes/sha2.js";

export const DH_LEN = 32;
export const HASH_LEN = 32;
export const TAG_LEN = chacha20poly1305.tagLength;
export const NONCE_LEN = chacha20poly1305.nonceLength;

export interface KeyPair {
  readonly privateKey: Uint8Array;
  readonly publicKey: Uint8Array;
}

export function generateKeyPair(): KeyPair {
  const privateKey = x25519.utils.randomSecretKey();
  const publicKey = x25519.getPublicKey(privateKey);
  return { privateKey, publicKey };
}

export function keyPairFromPrivate(privateKey: Uint8Array): KeyPair {
  if (privateKey.length !== DH_LEN) {
    throw new RangeError(`X25519 private key must be ${DH_LEN} bytes.`);
  }
  return { privateKey, publicKey: x25519.getPublicKey(privateKey) };
}

export function dh(privateKey: Uint8Array, publicKey: Uint8Array): Uint8Array {
  return x25519.getSharedSecret(privateKey, publicKey);
}

export function hash(data: Uint8Array): Uint8Array {
  return sha256(data);
}

/**
 * Noise spec section 4.3's HKDF, for the two-output case only: Extract then Expand with an
 * empty info, split into two HASH_LEN chunks. The spec's three-output form exists only for PSK
 * patterns, which ADR 0002 rules out (XX only) — so this project never needs it.
 */
export function hkdfNoise2(chainingKey: Uint8Array, inputKeyMaterial: Uint8Array): [Uint8Array, Uint8Array] {
  const out = hkdf(sha256, inputKeyMaterial, chainingKey, new Uint8Array(0), 2 * HASH_LEN);
  return [out.subarray(0, HASH_LEN), out.subarray(HASH_LEN, 2 * HASH_LEN)];
}

/** Nonce is a little-endian 8-byte counter padded into a 4-zero-byte-prefixed 12-byte IETF nonce. */
function nonceBytes(n: bigint): Uint8Array {
  const nonce = new Uint8Array(NONCE_LEN);
  const view = new DataView(nonce.buffer);
  view.setBigUint64(4, n, true);
  return nonce;
}

export function encrypt(key: Uint8Array, n: bigint, ad: Uint8Array, plaintext: Uint8Array): Uint8Array {
  return chacha20poly1305(key, nonceBytes(n), ad).encrypt(plaintext);
}

/** Throws on authentication failure (noble's AEAD decrypt throws on tag mismatch), before any caller-side state update. */
export function decrypt(key: Uint8Array, n: bigint, ad: Uint8Array, ciphertext: Uint8Array): Uint8Array {
  return chacha20poly1305(key, nonceBytes(n), ad).decrypt(ciphertext);
}
