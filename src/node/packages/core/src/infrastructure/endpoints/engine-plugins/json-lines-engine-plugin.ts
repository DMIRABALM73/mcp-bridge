import { JsonHttpEnginePlugin } from "./json-http-engine-plugin.js";

/** Driver for engines whose native API streams one JSON object per line (spec 008). */
export class JsonLinesEnginePlugin extends JsonHttpEnginePlugin {
  static readonly DRIVER_ID = "json-lines";
  readonly streamFraming = "json-lines" as const;
}
