// Origin: https://github.com/Metalnem/noise, commit ec4a88d. MIT, Copyright (c) 2018 Nemanja Mijailovic (see ../LICENSE).
// Changes: none apart from this header.
// Copied into this repository because the upstream library is outdated (docs/adr/0015-vendor-and-retarget-noise-net-to-net10.md).

namespace Noise;

internal ref struct StringSplitter
{
    private ReadOnlySpan<char> s;
    private readonly char separator;

    public StringSplitter(ReadOnlySpan<char> s, char separator)
    {
        this.s = s;
        this.separator = separator;
    }

    public ReadOnlySpan<char> Next()
    {
        int index = s.IndexOf(separator);

        if (index > 0)
        {
            ReadOnlySpan<char> next = s[..index];
            s = s[(index + 1)..];
            return next;
        }

        ReadOnlySpan<char> remaining = s;
        s = ReadOnlySpan<char>.Empty;
        return remaining;
    }
}
