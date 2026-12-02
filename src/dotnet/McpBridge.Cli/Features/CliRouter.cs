namespace McpBridge.Cli.Features;

// TODO(C-19): use System.CommandLine and asynchronous console writes (CA1849).
// TODO(C-3): use FrozenDictionary for the command table.
/// <summary>
/// Routes "mcpbridge &lt;area&gt; &lt;verb&gt;". Each area lives in its own feature folder.
/// [ASSUMPTION] Plain routing for now; switch to System.CommandLine when the commands settle.
/// </summary>
public static class CliRouter
{
    private static readonly Dictionary<string, string[]> Commands = new()
    {
        ["approvals"] = ["list", "approve <id> [--prefix-len N]", "deny <id>"],
        ["trust"] = ["accept <id> --fingerprint <hex>", "reject <id>"],
        ["keys"] = ["list", "issue --node <id> --scopes connect,publish --days 90", "revoke <keyId>", "rotate"],
        ["sessions"] = ["list", "close <alias>"],
        ["logs"] = ["query --since <iso> [--event <name>]", "verify-chain <day>"],
    };

    public static Task<int> RunAsync(string[] args)
    {
        if (args.Length < 2 || !Commands.ContainsKey(args[0]))
        {
            Console.WriteLine("usage: mcpbridge <area> <verb> [options]");
            foreach (var (area, verbs) in Commands)
            {
                foreach (var verb in verbs)
                {
                    Console.WriteLine($"  mcpbridge {area} {verb}");
                }
            }
            return Task.FromResult(2);
        }

        Console.Error.WriteLine($"'{args[0]} {args[1]}' talks to the Admin service; not implemented yet (spec 006 tasks).");
        return Task.FromResult(1);
    }
}
