// Reference: docs/reference/host-llm-engine-client.md, "How one prompt travels".
import { Client } from "@modelcontextprotocol/sdk/client/index.js";
import { BridgeClientTransport } from "@mcpbridge/emcpc";

export async function ask(prompt: string, signal: AbortSignal): Promise<unknown> {
  const transport = new BridgeClientTransport({ config: "/home/<user>/mcpbridge/site.json", endpoint: "llm-main" });
  const client = new Client({ name: "site", version: "1.0.0" });
  await client.connect(transport);
  return client.callTool(
    { name: "chat", arguments: { model: "<listed-model>", messages: [{ role: "user", content: prompt }] } },
    undefined,
    { timeout: 300_000, signal },
  );
}
