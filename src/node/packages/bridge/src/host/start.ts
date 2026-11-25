import { Worker } from "node:worker_threads";

export interface BridgeWorkerOptions {
  /** Node config JSON for role "emcpc+bridge" (mode B) or "emcpb". */
  config: string;
}

/**
 * Starts the bridge role in a worker thread (spec 009, FR-009-02): keys and session state load only inside it,
 * so a slow page cannot stall heartbeats and site code cannot read the keys.
 */
export function startBridgeWorker(options: BridgeWorkerOptions): Worker {
  return new Worker(new URL("./worker.js", import.meta.url), { workerData: options });
}
