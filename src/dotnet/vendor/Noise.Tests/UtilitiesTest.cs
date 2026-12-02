// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: two test values are wrapped in unchecked(...), because the original casts do not compile for net10.0.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).
// Modernized (NM-01, NM-03, NM-12): why, where, how and the original code are in ../MODERNIZATION.md.

using Xunit;

namespace Noise.Tests;

public class UtilitiesTest
{
	private const int Alignment = 64;

	private static readonly Dictionary<IntPtr, IntPtr> tests = new()
	{
		{IntPtr.Zero, IntPtr.Zero},
		{1, 64},
		{1023, 1024},
		{unchecked((IntPtr)18446744073709551551), unchecked((IntPtr)18446744073709551552)},
		{unchecked((IntPtr)18446744073709551552), unchecked((IntPtr)18446744073709551552)}
	};

	[Fact]
	public void TestAlign()
	{
		foreach (var test in tests)
		{
			var raw = test.Key;
			var aligned = Utilities.Align(raw, Alignment);

			Assert.Equal(aligned, Utilities.Align(raw, Alignment));
			Assert.InRange((ulong)aligned, (ulong)raw, (ulong)raw + Alignment - 1);
			Assert.Equal(0UL, (ulong)aligned % Alignment);
		}
	}
}
