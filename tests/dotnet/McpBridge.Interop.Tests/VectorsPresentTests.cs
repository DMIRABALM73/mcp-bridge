namespace McpBridge.Interop.Tests;

/// <summary>Placeholder for the C# <-> Node interop matrix (M2). Fails fast if the shared vectors move.</summary>
public class VectorsPresentTests
{
    [Fact]
    public void Shared_vectors_folder_exists()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "testvectors")))
        {
            dir = dir.Parent;
        }
        Assert.NotNull(dir);
        Assert.True(File.Exists(Path.Combine(dir!.FullName, "testvectors", "crc32c", "basic.json")));
    }
}
