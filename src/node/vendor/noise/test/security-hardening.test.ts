// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).
// The checks follow this project's .NET SecurityHardeningTest.cs.

import { describe, expect, it } from "vitest";
import { HandshakeState } from "../src/handshake-state.js";
import { MAX_MESSAGE_LENGTH } from "../src/transport.js";
import type { Transport } from "../src/transport.js";
import { TAG_LEN, generateKeyPair } from "../src/primitives.js";
import { CipherState } from "../src/cipher-state.js";

// Ports src/dotnet/vendor/Noise.Tests/SecurityHardeningTest.cs's checks against the same two CVE
// patterns (flynn/noise CVE-2021-4239, noise-java CVE-2020-25021/22/23) to this vendored fork too
// (ADR 0016; see ADR 0015's Security audit for the C# findings this mirrors).

function completeHandshake(): { init: Transport; resp: Transport } {
  const initStatic = generateKeyPair().privateKey;
  const respStatic = generateKeyPair().privateKey;

  const initHs = new HandshakeState(true, initStatic);
  const respHs = new HandshakeState(false, respStatic);

  const m1 = initHs.writeMessage();
  respHs.readMessage(m1.message);

  const m2 = respHs.writeMessage();
  initHs.readMessage(m2.message);

  const m3 = initHs.writeMessage();
  const r3 = respHs.readMessage(m3.message);

  return { init: m3.transport!, resp: r3.transport! };
}

describe("security hardening", () => {
  it("a failed decryption does not advance the receive nonce", () => {
    const { init, resp } = completeHandshake();

    const plaintext = new TextEncoder().encode("hello");
    const ciphertext = init.writeMessage(plaintext);

    const tampered = ciphertext.slice();
    const lastIndex = tampered.length - 1;
    tampered[lastIndex] = (tampered[lastIndex] ?? 0) ^ 0xff;

    expect(() => resp.readMessage(tampered)).toThrow();

    // If the failed attempt above had advanced the nonce (CVE-2021-4239), the untampered
    // message below would now decrypt against the wrong nonce and fail too.
    const decrypted = resp.readMessage(ciphertext);
    expect(decrypted).toEqual(plaintext);
  });

  // Every bounds check below is proven from both sides of its boundary: the invalid side MUST
  // throw, and the valid side immediately next to it MUST still succeed. A test that only shows
  // the throw could pass even if the check were off-by-one and rejected valid input too
  // (Constitution VII).

  it("readMessage rejects input shorter than the AEAD tag", () => {
    const { resp } = completeHandshake();
    expect(() => resp.readMessage(new Uint8Array(TAG_LEN - 1))).toThrow(RangeError);
  });

  it("readMessage accepts input exactly the AEAD tag size", () => {
    const { init, resp } = completeHandshake();
    // An empty payload still seals to exactly one AEAD tag's worth of ciphertext.
    const ciphertext = init.writeMessage(new Uint8Array(0));
    expect(ciphertext.length).toBe(TAG_LEN);
    expect(resp.readMessage(ciphertext)).toEqual(new Uint8Array(0));
  });

  it("readMessage rejects input larger than MAX_MESSAGE_LENGTH", () => {
    const { resp } = completeHandshake();
    expect(() => resp.readMessage(new Uint8Array(MAX_MESSAGE_LENGTH + 1))).toThrow(RangeError);
  });

  it("writeMessage and readMessage accept input exactly MAX_MESSAGE_LENGTH", () => {
    const { init, resp } = completeHandshake();
    const plaintext = new Uint8Array(MAX_MESSAGE_LENGTH - TAG_LEN).map((_, i) => i % 256);
    const ciphertext = init.writeMessage(plaintext);
    expect(ciphertext.length).toBe(MAX_MESSAGE_LENGTH);
    expect(resp.readMessage(ciphertext)).toEqual(plaintext);
  });

  it("writeMessage rejects a payload that would exceed MAX_MESSAGE_LENGTH once sealed", () => {
    const { init } = completeHandshake();
    expect(() => init.writeMessage(new Uint8Array(MAX_MESSAGE_LENGTH))).toThrow(RangeError);
  });

  it("rekey throws before a key is set", () => {
    const cipher = new CipherState();
    expect(() => cipher.rekey()).toThrow();
  });

  // The 2^64 nonce halt (CipherState's `n === MAX_NONCE` check) is not covered by a test here,
  // the same as the C# fork: reaching it would mean sending 2^64 messages. Verified by reading,
  // same as ADR 0015's audit of the C# side.
});
