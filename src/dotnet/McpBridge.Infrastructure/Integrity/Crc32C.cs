namespace McpBridge.Infrastructure.Integrity;

// TODO(C-1): use System.Numerics.BitOperations.Crc32C instead of the lookup table.
/// <summary>
/// CRC-32C (Castagnoli, reflected polynomial 0x82F63B78). Not System.IO.Hashing.Crc32, which is IEEE CRC-32.
/// Vectors: testvectors/crc32c/basic.json.
/// </summary>
public static class Crc32C
{
    private static readonly uint[] Table = BuildTable();

    public static uint Compute(ReadOnlySpan<byte> data) => Append(0, data);

    /// <summary>Continue a CRC over more data (for chunked payloads).</summary>
    public static uint Append(uint crc, ReadOnlySpan<byte> data)
    {
        crc = ~crc;
        foreach (var b in data)
        {
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }
        return ~crc;
    }

    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0x82F63B78u ^ (c >> 1) : c >> 1;
            }
            table[i] = c;
        }
        return table;
    }
}
