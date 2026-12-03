# Test vectors: origin

Data files cannot carry comments, so their origin is recorded here. None was modified by this project: all four are
identical, ignoring line endings, to the files in [Metalnem/noise](https://github.com/Metalnem/noise) at commit
`ec4a88d`, which is where they were copied from. Compared with the original projects on 2026-11-26:

Exactly what `blake2-kat.json` holds, and why secret scanners flag it: [test data notice](../../../../../docs/security/blake2-kat-test-data.md).

| File | Original project | License | Result |
|---|---|---|---|
| `blake2-kat.json` | [BLAKE2/BLAKE2](https://github.com/BLAKE2/BLAKE2) | CC0-1.0 | Same as `testvectors/blake2-kat.json`, ignoring line endings |
| `noise-c-fallback.txt` | [rweather/noise-c](https://github.com/rweather/noise-c) | MIT | Same as `tests/vector/noise-c-fallback.txt`, ignoring line endings |
| `cacophony.txt` | [haskell-cryptography/cacophony](https://github.com/haskell-cryptography/cacophony) | Unlicense | All 576 cases appear unchanged among the 944 in `vectors/cacophony.txt` |
| `snow-multipsk.txt` | [mcginty/snow](https://github.com/mcginty/snow) | MIT or Apache-2.0 | All 104 cases match `tests/vectors/snow-multipsk.txt` at commit `74a779d`, except that some static key fields are absent here. No field present in both differs |

The originals were read at each repository's latest version on that date, except snow, whose file was later removed.
Why the snow fields are absent was not established. Licenses were read from the latest versions, and each text is kept
unchanged in [licenses/](licenses/): [BLAKE2 (CC0-1.0)](licenses/BLAKE2-CC0.txt), [noise-c (MIT)](licenses/noise-c-MIT.txt),
[cacophony (Unlicense)](licenses/cacophony-Unlicense.txt) and [snow (MIT, one of its two choices)](licenses/snow-MIT.txt).
