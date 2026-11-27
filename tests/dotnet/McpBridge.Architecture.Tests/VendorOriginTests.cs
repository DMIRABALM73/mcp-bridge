namespace McpBridge.Architecture.Tests;

/// <summary>Constitution XIII: every vendored source file states its origin at the top.</summary>
public class VendorOriginTests
{
    [Theory]
    [InlineData("src/dotnet/vendor", "*.cs")]
    [InlineData("src/node/vendor", "*.ts")]
    public void EveryVendoredSourceFileStatesItsOrigin(string folder, string pattern)
    {
        var root = RepositoryRoot();
        string[] generated = ["bin", "obj", "dist", "node_modules"];

        var sources = Directory.EnumerateFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar).Any(generated.Contains))
            .ToList();
        var missing = sources
            .Where(file =>
            {
                var first = File.ReadLines(file).FirstOrDefault() ?? "";
                return !first.TrimStart('\uFEFF').StartsWith("// Origin:", StringComparison.Ordinal);
            })
            .Select(file => Path.GetRelativePath(root, file))
            .ToList();

        Assert.NotEmpty(sources);
        Assert.True(missing.Count == 0, "No origin comment: " + string.Join(", ", missing));
    }

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "McpBridge.DotNet.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Repository root not found.");
    }
}
