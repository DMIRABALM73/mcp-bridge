// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).

import { describe, expect, it } from "vitest";
import { HandshakeState } from "../src/handshake-state.js";
import { generateKeyPair } from "../src/primitives.js";
import type { Transport } from "../src/transport.js";

function completeHandshake(): { init: Transport; resp: Transport; handshakeHash: Uint8Array } {
  const initHs = new HandshakeState(true, generateKeyPair().privateKey);
  const respHs = new HandshakeState(false, generateKeyPair().privateKey);

  const m1 = initHs.writeMessage();
  respHs.readMessage(m1.message);
  const m2 = respHs.writeMessage();
  initHs.readMessage(m2.message);
  const m3 = initHs.writeMessage();
  const r3 = respHs.readMessage(m3.message);

  return { init: m3.transport!, resp: r3.transport!, handshakeHash: initHs.handshakeHash };
}

describe("round trip", () => {
  it("both sides agree on the handshake hash", () => {
    const initHs = new HandshakeState(true, generateKeyPair().privateKey);
    const respHs = new HandshakeState(false, generateKeyPair().privateKey);

    const m1 = initHs.writeMessage();
    respHs.readMessage(m1.message);
    const m2 = respHs.writeMessage();
    initHs.readMessage(m2.message);
    const m3 = initHs.writeMessage();
    respHs.readMessage(m3.message);

    expect(initHs.handshakeHash).toEqual(respHs.handshakeHash);
    expect(initHs.isComplete).toBe(true);
    expect(respHs.isComplete).toBe(true);
  });

  it.each([0, 1, 16, 255, 4096, 65519])("carries a %i-byte payload each way after the handshake", (size) => {
    const { init, resp } = completeHandshake();
    const payload = new Uint8Array(size).map((_, i) => i % 256);

    const fromInit = init.writeMessage(payload);
    expect(resp.readMessage(fromInit)).toEqual(payload);

    const fromResp = resp.writeMessage(payload);
    expect(init.readMessage(fromResp)).toEqual(payload);
  });

  it("keeps working, with a different ciphertext, after a rekey", () => {
    const { init, resp } = completeHandshake();
    const payload = new TextEncoder().encode("before rekey");

    const before = init.writeMessage(payload);
    expect(resp.readMessage(before)).toEqual(payload);

    init.rekeyInitiatorToResponder();
    resp.rekeyInitiatorToResponder();

    const after = init.writeMessage(payload);
    expect(resp.readMessage(after)).toEqual(payload);
    // Same plaintext, same (first) nonce on each side of the rekey: a real key change produces
    // different ciphertext, not a coincidence of the nonce counter resetting.
    expect(after).not.toEqual(before);
  });
});
