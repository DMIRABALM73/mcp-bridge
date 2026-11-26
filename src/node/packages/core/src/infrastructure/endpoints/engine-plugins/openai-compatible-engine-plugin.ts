import { JsonHttpEnginePlugin } from "./json-http-engine-plugin.js";

/** Driver for engines with an OpenAI-compatible API, which stream server-sent events (spec 010). */
export class OpenAiCompatibleEnginePlugin extends JsonHttpEnginePlugin {
  static readonly DRIVER_ID = "openai-compatible";
  readonly streamFraming = "server-sent-events" as const;
}
