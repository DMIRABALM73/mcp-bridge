// Origin: written for this project from the Noise Protocol Framework specification, revision 34. Not copied from a
// third-party library. Apache-2.0, this repository's license.
// Why: no suitable maintained Node library existed. Temporary until one does (docs/adr/0016-vendor-noise-xx-for-node-over-noble.md).

// Vendored Noise_XX_25519_ChaChaPoly_SHA256 state machine. Not a general Noise Protocol
// Framework implementation: this project only ever runs the XX pattern (ADR 0002), so that is
// the only pattern this package implements. See src/node/vendor/README.md and ADR 0016 for why
// this is vendored rather than taken from an npm package.
export { HandshakeState, type ReadResult, type WriteResult } from "./handshake-state.js";
export { Transport, MAX_MESSAGE_LENGTH } from "./transport.js";
export { generateKeyPair, keyPairFromPrivate, type KeyPair, DH_LEN, HASH_LEN, TAG_LEN } from "./primitives.js";
