import { parentPort, workerData } from "node:worker_threads";

// Bridge worker entry (spec 009, task T009-004). Loads keys and the bridge DB here only.
// The WebSocket listener lives in ../infrastructure/transport/websocket (task T003-016).
const options = workerData as { config: string } | undefined;
parentPort?.postMessage({ type: "status", state: "not-implemented", config: options?.config });
