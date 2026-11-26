// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).
// Test data: one case from cacophony (Unlicense); see test/vectors/README.md.

import { describe, expect, it } from "vitest";
import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { HandshakeState } from "../src/handshake-state.js";
import type { Transport } from "../src/transport.js";

const hex = (s: string) => Uint8Array.from(Buffer.from(s, "hex"));
const toHex = (b: Uint8Array) => Buffer.from(b).toString("hex");

const vectorsPath = fileURLToPath(new URL("./vectors/xx-25519-chachapoly-sha256.json", import.meta.url));
const { vectors } = JSON.parse(readFileSync(vectorsPath, "utf8")) as {
  vectors: Array<{
    init_prologue: string;
    init_static: string;
    init_ephemeral: string;
    resp_prologue: string;
    resp_static: string;
    resp_ephemeral: string;
    handshake_hash: string;
    messages: Array<{ payload: string; ciphertext: string }>;
  }>;
};

// The official Noise cacophony vectors (same file vendored for the C# fork, src/dotnet/vendor/Noise.Tests),
// filtered to the one suite this project runs: Noise_XX_25519_ChaChaPoly_SHA256. Message 1 is
// init->resp, message 2 resp->init, message 3 init->resp (completing the handshake on both sides);
// the vector's remaining messages exercise the resulting Transport, alternating the same way.
describe("cacophony vector: Noise_XX_25519_ChaChaPoly_SHA256", () => {
  it.each(vectors)("matches the reference transcript byte-for-byte", (vector) => {
    const initHs = new HandshakeState(true, hex(vector.init_static), hex(vector.init_prologue), hex(vector.init_ephemeral));
    const respHs = new HandshakeState(false, hex(vector.resp_static), hex(vector.resp_prologue), hex(vector.resp_ephemeral));

    let initTransport: Transport | undefined;
    let respTransport: Transport | undefined;
    let writerIsInit = true;

    for (const message of vector.messages) {
      const payload = hex(message.payload);
      let wire: Uint8Array;
      let plaintext: Uint8Array;

      if (!initTransport && !respTransport) {
        const writer = writerIsInit ? initHs : respHs;
        const reader = writerIsInit ? respHs : initHs;
        const written = writer.writeMessage(payload);
        wire = written.message;
        const read = reader.readMessage(wire);
        plaintext = read.payload;
        if (written.transport) {
          if (writerIsInit) initTransport = written.transport;
          else respTransport = written.transport;
        }
        if (read.transport) {
          if (writerIsInit) respTransport = read.transport;
          else initTransport = read.transport;
        }
      } else {
        const writer = (writerIsInit ? initTransport : respTransport)!;
        const reader = (writerIsInit ? respTransport : initTransport)!;
        wire = writer.writeMessage(payload);
        plaintext = reader.readMessage(wire);
      }

      expect(toHex(wire)).toBe(message.ciphertext);
      expect(toHex(plaintext)).toBe(message.payload);

      writerIsInit = !writerIsInit;
    }

    expect(toHex(initHs.handshakeHash)).toBe(vector.handshake_hash);
    expect(toHex(respHs.handshakeHash)).toBe(vector.handshake_hash);
  });
});
