namespace McpBridge.Infrastructure.Tests;

/// <summary>Finds shared test vectors and plugin specs from the test output folder.</summary>
internal static class Repository
{
    public static string PathTo(string relative)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "McpBridge.DotNet.slnx")))
            {
                return Path.Combine(directory.FullName, relative);
            }
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
