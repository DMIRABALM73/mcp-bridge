// LC engine adapter: exposes a local Ollama as MCP tools chat, generate, embed, list_models (spec 008).
// Subscribes to the LMCPC over LCP. Calls only the engine URL in its own config (SSRF guard).
const string DefaultOllamaUrl = "http://127.0.0.1:11434";

var ollama = Environment.GetEnvironmentVariable("MCPBRIDGE_OLLAMA_URL") ?? DefaultOllamaUrl;
if (!Uri.TryCreate(ollama, UriKind.Absolute, out var uri) || !uri.IsLoopback)
{
    Console.Error.WriteLine("Ollama must be on a loopback address (127.0.0.1:11434).");
    return 2;
}

Console.Error.WriteLine($"Ollama adapter for {uri}: not implemented yet (tasks T008-003..T008-006).");
return 1;
