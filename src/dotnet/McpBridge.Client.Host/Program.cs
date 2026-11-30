// EMCPC host: exposes a bridged endpoint to an EC as a local MCP server over stdio (spec 005, US1).
// Usage in an MCP client config: { "command": "McpBridge.Client.Host", "args": ["--endpoint", "llm-main"] }
// TODO(L-10): move argument handling to Features/StdioBinding/.
// TODO(C-18): log through ILogger with LoggerMessage source generation.
// TODO(C-26): replace the task id in the console message.
var endpoint = args.SkipWhile(a => a != "--endpoint").Skip(1).FirstOrDefault();
if (endpoint is null)
{
    Console.Error.WriteLine("usage: McpBridge.Client.Host --endpoint <alias> [--config <path>]");
    return 2;
}

Console.Error.WriteLine($"EMCPC stdio binding for endpoint '{endpoint}': not implemented yet (tasks T005-005).");
return 1;
