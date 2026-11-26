// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).
// The message length limit and rekey behaviour match the copied .NET library (Metalnem/noise, MIT).

import { CipherState } from "./cipher-state.js";
import { TAG_LEN } from "./primitives.js";

/** Matches src/dotnet/vendor/Noise/Protocol.cs's MaxMessageLength (Noise spec section 3). */
export const MAX_MESSAGE_LENGTH = 65535;

/**
 * Post-handshake transport, per Noise spec section 5.1. c1 is initiator->responder, c2 is
 * responder->initiator. The bounds checks below are the actual untrusted-input boundary — they
 * MUST stay real `throw`s, never asserts, mirroring HandshakeState.ReadMessage/Transport.ReadMessage
 * in the C# fork (ADR 0015's security audit; see SecurityHardeningTest.cs for the equivalent proof).
 */
export class Transport {
  constructor(
    private readonly isInitiator: boolean,
    private readonly c1: CipherState,
    private readonly c2: CipherState,
  ) {}

  writeMessage(payload: Uint8Array): Uint8Array {
    if (payload.length + TAG_LEN > MAX_MESSAGE_LENGTH) {
      throw new RangeError(`Noise message must be less than or equal to ${MAX_MESSAGE_LENGTH} bytes in length.`);
    }
    const cipher = this.isInitiator ? this.c1 : this.c2;
    return cipher.encryptWithAd(new Uint8Array(0), payload);
  }

  readMessage(message: Uint8Array): Uint8Array {
    if (message.length > MAX_MESSAGE_LENGTH) {
      throw new RangeError(`Noise message must be less than or equal to ${MAX_MESSAGE_LENGTH} bytes in length.`);
    }
    if (message.length < TAG_LEN) {
      throw new RangeError(`Noise message must be greater than or equal to ${TAG_LEN} bytes in length.`);
    }
    const cipher = this.isInitiator ? this.c2 : this.c1;
    return cipher.decryptWithAd(new Uint8Array(0), message);
  }

  rekeyInitiatorToResponder(): void {
    this.c1.rekey();
  }

  rekeyResponderToInitiator(): void {
    this.c2.rekey();
  }
}
