using System.Text.Json;
using McpBridge.Infrastructure.Integrity;

namespace McpBridge.Infrastructure.Tests.Integrity;

public class Crc32CTests
{
    public static IEnumerable<object[]> Vectors()
    {
        var path = Path.Combine(FindRepoRoot(), "testvectors", "crc32c", "basic.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        foreach (var v in doc.RootElement.EnumerateArray())
        {
            yield return [v.GetProperty("name").GetString()!, v.GetProperty("input_hex").GetString()!, v.GetProperty("expected").GetString()!];
        }
    }

    [Theory]
    [MemberData(nameof(Vectors))]
    public void Matches_shared_vectors(string name, string inputHex, string expected)
    {
        var crc = Crc32C.Compute(Convert.FromHexString(inputHex));
        Assert.True(expected == crc.ToString("x8"), $"{name}: got {crc:x8}");
    }

    [Fact]
    public void Append_equals_one_shot()
    {
        var data = "123456789"u8.ToArray();
        Assert.Equal(Crc32C.Compute(data), Crc32C.Append(Crc32C.Compute(data.AsSpan(0, 4)), data.AsSpan(4)));
    }

    internal static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !Directory.Exists(Path.Combine(dir.FullName, "testvectors")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new DirectoryNotFoundException("testvectors/ not found above the test output folder.");
    }
}
