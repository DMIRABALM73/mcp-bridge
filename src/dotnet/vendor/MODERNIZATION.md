# Modernization record: copied Noise library

Constitution 2.7.0 (Principles XII and XIII), [ADR 0019](../../../docs/adr/0019-modernization-is-allowed-when-traceable.md), spec [011](../../../specs/011-csharp-standards/spec.md). Date: 2026-11-30.

## The original code

- **Upstream:** [Metalnem/noise](https://github.com/Metalnem/noise), commit `ec4a88d`, MIT (`LICENSE`).
- **Before this modernization:** this repository at commit `19c1d1d`, folder `src/dotnet/vendor/`. It is upstream plus the earlier marked changes: the `Rekey()` fix, the `libsodium` return checks and two test casts.
- **Line numbers** in "Where" refer to the files at `19c1d1d`. See any original with `git show 19c1d1d:src/dotnet/vendor/<path>`.
- **Whole difference:** `git diff -M -w 19c1d1d -- src/dotnet/vendor` (`-w` hides the one-level re-indentation of NM-01).

A mechanical change is recorded once here, with its example and every place **[ASSUMPTION]** (Constitution XII).

## Mechanical changes

Applied with the .NET code-style fixers (`dotnet format style`), limited to the rules below. Tabs are kept, as upstream (`.editorconfig` in this folder).

| Id | Why |
|---|---|
| NM-01 | C# 10 file-scoped namespaces are the current form; the repository's `.editorconfig` asks for them. |
| NM-02 | Unused `using` lines are noise that the analyzers report (IDE0005). |
| NM-03 | Current C# idioms (Constitution XII: .NET 10 and C# 14). |
| NM-12 | `.editorconfig` sets `charset = utf-8`, so byte order marks were removed. |

| Rule | How | Original form | New form | Places |
|---|---|---|---|---|
| IDE0161 | File-scoped namespace (C# 10) | `namespace Noise { ... }` | `namespace Noise;` | 36 |
| IDE0005 | Unused `using` removed; implicit usings cover the rest | `using System;` | (removed) | 32 |
| IDE0090 | Target-typed `new` (C# 9) | `private readonly Queue<byte[]> psks = new Queue<byte[]>();` | `private readonly Queue<byte[]> psks = new();` | 37 |
| IDE0057 | Range operator (C# 8) | `data.Slice(0, left)` | `data[..left]` | 31 |
| IDE0054 | Compound assignment | `v8 = v8 + v12;` | `v8 += v12;` | 162 |
| IDE0074 | Coalescing assignment (C# 8) | `k = k ?? new byte[Aead.KeySize];` | `k ??= new byte[Aead.KeySize];` | 1 |
| IDE0040 | Explicit accessibility, as the repository's `.editorconfig` requires | `int DhLen { get; }` | `public int DhLen { get; }` | 19 |
| IDE0300 | Collection expression (C# 12) | `new byte[] { 1 }` | `[1]` | 8 |
| IDE0301 | Empty collection expression (C# 12) | `new byte[0]` | `[]` | 3 |
| IDE0305 | Collection expression in place of a `ToArray` call (C# 12) | `psk.AsSpan().ToArray()` | `[.. psk.AsSpan()]` | 1 |
| IDE0063 | `using` declaration (C# 8); nothing follows that depends on the earlier disposal | `using (var enumerator = psks.GetEnumerator()) { ... }` | `using var enumerator = psks.GetEnumerator();` | 4 |
| IDE0066 | `switch` expression (C# 8) | `switch (s) { case var _ when ...: return Sha256; }` | `return s switch { var _ when ... => Sha256, };` | 4 |
| IDE0004 | Unneeded cast removed | `(T)value` | `value` | 2 |
| IDE0340 | `nameof` of an unbound generic type (C# 14); the string is unchanged | `nameof(Transport<CipherType>)` | `nameof(Transport<>)` | 6 |
| IDE0056 | Index from end (C# 8) | `tampered[tampered.Length - 1]` | `tampered[^1]` | 1 |
| IDE0180 | Swap through a tuple (C# 7) | `var temp = x; x = y; y = temp;` | `(y, x) = (x, y);` | 1 |
| IDE0200 | Method group in place of a lambda | `(...) => Method(...)` | `Method` | 1 |
| IDE0044 | `readonly` field | `private char separator;` | `private readonly char separator;` | 1 |

**NM-12** applied to: `Noise.Tests/UtilitiesTest.cs`, `Noise/Aes256Gcm.cs`, `Noise/Libsodium.cs`.

### Where, by rule

NM-01 is IDE0161, NM-02 is IDE0005, and NM-03 is every other rule.

- **IDE0161:** `Noise.Tests/BlakeTest.cs` 11; `Noise.Tests/FixedKeyDh.cs` 7; `Noise.Tests/Hex.cs` 7; `Noise.Tests/NoiseTest.cs` 14; `Noise.Tests/SecurityHardeningTest.cs` 10; `Noise.Tests/UtilitiesTest.cs` 9; `Noise/Aead.cs` 5; `Noise/Aes256Gcm.cs` 11; `Noise/Blake2b.cs` 9; `Noise/Blake2s.cs` 15; `Noise/ChaCha20Poly1305.cs` 11; `Noise/Cipher.cs` 7; `Noise/CipherFunction.cs` 7; `Noise/CipherState.cs` 8; `Noise/Curve25519.cs` 9; `Noise/Dh.cs` 7; `Noise/DhFunction.cs` 7; `Noise/Exceptions.cs` 8; `Noise/HandshakePattern.cs` 10; `Noise/HandshakeState.cs` 10; `Noise/Hash.cs` 7; `Noise/HashFunction.cs` 7; `Noise/Hkdf.cs` 8; `Noise/KeyPair.cs` 7; `Noise/Libsodium.cs` 9; `Noise/MessagePattern.cs` 9; `Noise/PatternModifiers.cs` 7; `Noise/PreMessagePattern.cs` 7; `Noise/Protocol.cs` 12; `Noise/ProtocolConfig.cs` 7; `Noise/Sha256.cs` 9; `Noise/Sha512.cs` 9; `Noise/SymmetricState.cs` 8; `Noise/Token.cs` 5; `Noise/Transport.cs` 8; `Noise/Utilities.cs` 10
- **IDE0005:** `Noise/Aes256Gcm.cs` 5; `Noise/Blake2b.cs` 5; `Noise/Blake2s.cs` 10; `Noise/ChaCha20Poly1305.cs` 5; `Noise/Cipher.cs` 5; `Noise/CipherFunction.cs` 5; `Noise/CipherState.cs` 5; `Noise/Curve25519.cs` 5; `Noise/Dh.cs` 5; `Noise/DhFunction.cs` 5; `Noise/Exceptions.cs` 5; `Noise/HandshakePattern.cs` 5, 8; `Noise/HandshakeState.cs` 5, 8; `Noise/Hash.cs` 5; `Noise/HashFunction.cs` 5; `Noise/Hkdf.cs` 5; `Noise/KeyPair.cs` 5; `Noise/Libsodium.cs` 5; `Noise/MessagePattern.cs` 5, 7; `Noise/PatternModifiers.cs` 5; `Noise/PreMessagePattern.cs` 5; `Noise/Protocol.cs` 5, 8; `Noise/ProtocolConfig.cs` 5; `Noise/Sha256.cs` 5; `Noise/Sha512.cs` 5; `Noise/SymmetricState.cs` 5; `Noise/Transport.cs` 5; `Noise/Utilities.cs` 5
- **IDE0090:** `Noise.Tests/FixedKeyDh.cs` 11; `Noise.Tests/UtilitiesTest.cs` 15; `Noise/CipherFunction.cs` 18, 23; `Noise/CipherState.cs` 21; `Noise/DhFunction.cs` 18; `Noise/HandshakePattern.cs` 25, 39, 52, 64, 79, 92, 106, 123, 138, 154, 170, 185, 198, 213, 226; `Noise/HandshakeState.cs` 137-138; `Noise/HashFunction.cs` 17, 22, 27, 32; `Noise/Hkdf.cs` 20-21; `Noise/KeyPair.cs` 14; `Noise/PreMessagePattern.cs` 18, 23, 28, 33; `Noise/SymmetricState.cs` 20, 22-23
- **IDE0057:** `Noise.Tests/BlakeTest.cs` 80, 87-89; `Noise/Aes256Gcm.cs` 36, 66; `Noise/Blake2s.cs` 69, 75, 85-86, 91, 143; `Noise/ChaCha20Poly1305.cs` 26, 56; `Noise/CipherState.cs` 118; `Noise/HandshakeState.cs` 433, 441, 512, 520, 528, 533; `Noise/Hkdf.cs` 43, 69; `Noise/Protocol.cs` 245, 248, 375-376; `Noise/SymmetricState.cs` 65, 95, 120, 145
- **IDE0054:** `Noise/Blake2s.cs` 169, 175, 183, 189, 197, 203, 211, 217, 225, 231, 239, 245, 253, 259, 267, 273, 281, 287, 295, 301, 309, 315, 323, 329, 337, 343, 351, 357, 365, 371, 379, 385, 393, 399, 407, 413, 421, 427, 435, 441, 449, 455, 463, 469, 477, 483, 491, 497, 505, 511, 519, 525, 533, 539, 547, 553, 561, 567, 575, 581, 589, 595, 603, 609, 617, 623, 631, 637, 645, 651, 659, 665, 673, 679, 687, 693, 701, 707, 715, 721, 729, 735, 743, 749, 757, 763, 771, 777, 785, 791, 799, 805, 813, 819, 827, 833, 841, 847, 855, 861, 869, 875, 883, 889, 897, 903, 911, 917, 925, 931, 939, 945, 953, 959, 967, 973, 981, 987, 995, 1001, 1009, 1015, 1023, 1029, 1037, 1043, 1051, 1057, 1065, 1071, 1079, 1085, 1093, 1099, 1107, 1113, 1121, 1127, 1135, 1141, 1149, 1155, 1163, 1169, 1177, 1183, 1191, 1197, 1205, 1211, 1219, 1225, 1233, 1239, 1247, 1253, 1261, 1267, 1275, 1281; `Noise/CipherState.cs` 33, 115
- **IDE0074:** `Noise/Protocol.cs` 146
- **IDE0040:** `Noise/Cipher.cs` 23, 32; `Noise/Dh.cs` 18, 23, 28, 35; `Noise/HandshakeState.cs` 27, 50, 79, 114; `Noise/Hash.cs` 17, 23, 28, 34; `Noise/Transport.cs` 23, 41, 62, 72, 85
- **IDE0300:** `Noise.Tests/NoiseTest.cs` 58-59, 155-156; `Noise/CipherState.cs` 18; `Noise/Hkdf.cs` 16-18
- **IDE0301:** `Noise.Tests/SecurityHardeningTest.cs` 101; `Noise/Protocol.cs` 148, 383
- **IDE0305:** `Noise/HandshakeState.cs` 273
- **IDE0063:** `Noise.Tests/BlakeTest.cs` 21, 49, 73; `Noise/HandshakeState.cs` 230
- **IDE0066:** `Noise/CipherFunction.cs` 37; `Noise/DhFunction.cs` 32; `Noise/HashFunction.cs` 46; `Noise/Protocol.cs` 311
- **IDE0004:** `Noise.Tests/UtilitiesTest.cs` 18-19
- **IDE0340:** `Noise/HandshakeState.cs` 611; `Noise/Transport.cs` 108, 115, 140, 170, 177
- **IDE0056:** `Noise.Tests/SecurityHardeningTest.cs` 58
- **IDE0180:** `Noise.Tests/NoiseTest.cs` 251
- **IDE0200:** `Noise.Tests/SecurityHardeningTest.cs` 179
- **IDE0044:** `Noise/Protocol.cs` 361

## Changes made by hand

### NM-04: interface names start with `I`

- **Why:** the .NET naming guidelines (IDE1006, CA1715). All 5 interfaces broke them.
- **Where:** declarations below, and every type position that used them. The `Cipher`, `Dh` and `Hash` properties of `Protocol` and the `Dh` method keep their names.
- **How and original:**

| Original (at `19c1d1d`) | Now |
|---|---|
| `internal interface Cipher` (`Noise/Cipher.cs`) | `internal interface ICipher` (`Noise/ICipher.cs`) |
| `internal interface Dh` (`Noise/Dh.cs`) | `internal interface IDh` (`Noise/IDh.cs`) |
| `internal interface Hash : IDisposable` (`Noise/Hash.cs`) | `internal interface IHash : IDisposable` (`Noise/IHash.cs`) |
| `public interface HandshakeState : IDisposable` (`Noise/HandshakeState.cs`) | `public interface IHandshakeState : IDisposable` (`Noise/IHandshakeState.cs`) |
| `public interface Transport : IDisposable` (`Noise/Transport.cs`) | `public interface ITransport : IDisposable` (`Noise/ITransport.cs`) |

### NM-05: type parameters start with `T`

- **Why:** the .NET naming guidelines. **Where:** `CipherState`, `HandshakeState`, `Hkdf`, `SymmetricState`, `Transport`.
- **How and original:** `CipherType` to `TCipher`, `DhType` to `TDh`, `HashType` to `THash`.

### NM-06: one file for each interface, named after it

- **Why:** a file's name should match its type; two public interfaces shared a file with their implementation.
- **How:** `Cipher.cs`, `Dh.cs` and `Hash.cs` were renamed. `IHandshakeState` and `ITransport` moved, with their documentation, out of `HandshakeState.cs` and `Transport.cs`. The private nested types `Role` and `StringSplitter` stay.

### NM-07: handshake results are named types

- **Why:** the public `ReadMessage` and `WriteMessage` returned three-part tuples, and the implementation dropped the element names. **[ASSUMPTION]** that named types are wanted (spec 011, FR-011-06).
- **Where:** `IHandshakeState`, `HandshakeState`, new files `HandshakeWriteResult.cs` and `HandshakeReadResult.cs`.
- **Original:** `(int BytesWritten, byte[] HandshakeHash, Transport Transport) WriteMessage(...)` and `(int BytesRead, byte[] HandshakeHash, Transport Transport) ReadMessage(...)`.
- **How:** positional `readonly record struct`, so `var (written, hash, transport) = ...` still compiles. Code that named the tuple type would not.

### NM-08: `ProtocolConfig` is set only while it is built

- **Why:** a settings object that can change after use invites mistakes. **Where:** `ProtocolConfig.cs`.
- **Original:** five properties with `{ get; set; }`. **How:** `{ get; init; }`.
- **Behaviour change (compile time):** assigning a property after construction no longer compiles. Object initializers and the constructor are unchanged. No code here did that.

### NM-09: wipe memory with the framework method

- **Why:** `CryptographicOperations.ZeroMemory` is the framework's guaranteed wipe. **Where:** `Utilities.cs`.
- **Original:** `[MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)] public static void ZeroMemory(Span<byte> buffer) { buffer.Clear(); }`
- **How:** the method keeps its name and callers, and calls the framework method.

### NM-10: random bytes from `RandomNumberGenerator.Fill`

- **Why:** the static method needs no instance. **Where:** `Utilities.cs`.
- **Original:** `private static readonly RandomNumberGenerator random = RandomNumberGenerator.Create();` and `random.GetBytes(bytes);`
- **How:** `RandomNumberGenerator.Fill(bytes);`, the same operating system generator.

### NM-11: framework guard and enum helpers

- **Where and original:** `Exceptions.cs`, `if (value == null) throw new ArgumentNullException(name);` now `ArgumentNullException.ThrowIfNull(value, name);`. `Protocol.cs`, `Enum.GetValues(typeof(PatternModifiers))` now `Enum.GetValues<PatternModifiers>()` (CA2263).
- **Why:** current framework forms with the same behaviour.

## Considered and not applied

| Change | Why not |
|---|---|
| `DllImport` to `LibraryImport` (SYSLIB1054) | **It silently disables the guard on the `libsodium` return checks.** Tried on a copy: with `LibraryImport`, removing a check built with 0 errors, because CA1806 no longer applied. It also needs unsafe code, which the project does not allow. `DllImport` is fully supported on .NET 10. The rewrite in `a297dab` had made this change. |
| `ObjectDisposedException.ThrowIf(disposed, name)` (CA1513) | With a string it selects the `object` overload and reports `ObjectName=System.String` instead of the type name (checked on .NET). The rewrite in `a297dab` had made this change. |
| Primary constructors (IDE0290) | Captured parameters can be reassigned, unlike the current `readonly` fields. |
| Nullable reference types | Wanted, but it touches most signatures. It needs its own change and review. |
| .NET `HKDF` in place of `Hkdf.cs` | A security and protocol decision (change guide D-7). `Hkdf.cs` also serves BLAKE2, which .NET's class does not. |
| `DefaultDllImportSearchPaths` (CA5392), removing the `NoiseSocket.Tests` grant | Security findings VSEC-08 and VSEC-07, with their own tests. |
| Expression bodies, discards and other style preferences | Not modernization. |

## Verification

| Check | Before | After |
|---|---|---|
| Tests, including the published vectors | 30 pass, 2 skipped | 30 pass, 2 skipped |
| The same with the 2 long BLAKE2 tests enabled on a copy | 32 pass | 32 pass |
| `libsodium` guard: remove each of the 13 checks | build stops | build stops, 13 of 13 |
| Public API | | Only NM-04, NM-07 and NM-08 differ. The wire format is unchanged, as the byte-for-byte vectors show. |

The vectors cover every X25519 suite, the pre-shared key patterns and the fallback pattern. They skip curve 448, which the library does not implement.

## Hardening after the modernization

### HD-01: `SetNonce` is kept and must not be used (2026-11-30, FR-001-14)

- **Why:** it is outdated in the current version of this project. Nothing calls it, the protocol requires messages in strict order, and setting `n` back repeats a nonce under the same key, which breaks the protection of the cipher. It is **not** withdrawn by the Noise specification: section 5.1 of revision 34 still lists it, for messages that arrive out of order.
- **Where:** `Noise/CipherState.cs`, method `SetNonce`.
- **Original (at commit `cc78430`, the same code as upstream apart from layout):** `/// <summary> Sets n = nonce. This function is used for handling out-of-order transport messages. </summary> public void SetNonce(ulong nonce) { n = nonce; }`
- **How:** added `[Obsolete(..., error: true)]` and a documentation remark. The signature and body are unchanged.
- **Behaviour:** the same when run. A direct call no longer compiles (error CS0619). Code using reflection is not stopped.
- **Evidence:** `SecurityHardeningTest.SettingTheNonceDirectlyIsABuildError` failed before the change and passes after it. On a copy, one added call stopped the build with CS0619.
- **When to revisit:** session resume as the protocol describes it cannot decrypt its `Resume` message after messages are lost, because each side counts nonces itself. A resume design may need this method. Lift the mark only after a spec requires it.

## Changed files

| File now | Original (at `19c1d1d`) | Changes |
|---|---|---|
| `Noise.Tests/BlakeTest.cs` | `Noise.Tests/BlakeTest.cs` | NM-01, NM-03 |
| `Noise.Tests/FixedKeyDh.cs` | `Noise.Tests/FixedKeyDh.cs` | NM-01, NM-03, NM-04 |
| `Noise.Tests/Hex.cs` | `Noise.Tests/Hex.cs` | NM-01 |
| `Noise.Tests/NoiseTest.cs` | `Noise.Tests/NoiseTest.cs` | NM-01, NM-03, NM-04 |
| `Noise.Tests/SecurityHardeningTest.cs` | `Noise.Tests/SecurityHardeningTest.cs` | NM-01, NM-03, NM-04 |
| `Noise.Tests/UtilitiesTest.cs` | `Noise.Tests/UtilitiesTest.cs` | NM-01, NM-03, NM-12 |
| `Noise/Aead.cs` | `Noise/Aead.cs` | NM-01 |
| `Noise/Aes256Gcm.cs` | `Noise/Aes256Gcm.cs` | NM-01, NM-02, NM-03, NM-04, NM-12 |
| `Noise/Blake2b.cs` | `Noise/Blake2b.cs` | NM-01, NM-02, NM-04 |
| `Noise/Blake2s.cs` | `Noise/Blake2s.cs` | NM-01, NM-02, NM-03, NM-04 |
| `Noise/ChaCha20Poly1305.cs` | `Noise/ChaCha20Poly1305.cs` | NM-01, NM-02, NM-03, NM-04 |
| `Noise/CipherFunction.cs` | `Noise/CipherFunction.cs` | NM-01, NM-02, NM-03 |
| `Noise/CipherState.cs` | `Noise/CipherState.cs` | NM-01, NM-02, NM-03, NM-04, NM-05 |
| `Noise/Curve25519.cs` | `Noise/Curve25519.cs` | NM-01, NM-02, NM-04 |
| `Noise/DhFunction.cs` | `Noise/DhFunction.cs` | NM-01, NM-02, NM-03 |
| `Noise/Exceptions.cs` | `Noise/Exceptions.cs` | NM-01, NM-02, NM-11 |
| `Noise/HandshakePattern.cs` | `Noise/HandshakePattern.cs` | NM-01, NM-02, NM-03 |
| `Noise/HandshakeReadResult.cs` | new file | NM-07 |
| `Noise/HandshakeState.cs` | `Noise/HandshakeState.cs` | NM-01, NM-02, NM-03, NM-04, NM-05, NM-06, NM-07 |
| `Noise/HandshakeWriteResult.cs` | new file | NM-07 |
| `Noise/HashFunction.cs` | `Noise/HashFunction.cs` | NM-01, NM-02, NM-03 |
| `Noise/Hkdf.cs` | `Noise/Hkdf.cs` | NM-01, NM-02, NM-03, NM-04, NM-05 |
| `Noise/ICipher.cs` | `Noise/Cipher.cs` | NM-01, NM-02, NM-03, NM-04, NM-06 |
| `Noise/IDh.cs` | `Noise/Dh.cs` | NM-01, NM-02, NM-03, NM-04, NM-06 |
| `Noise/IHandshakeState.cs` | `Noise/HandshakeState.cs` | NM-01, NM-04, NM-06, NM-07 |
| `Noise/IHash.cs` | `Noise/Hash.cs` | NM-01, NM-02, NM-03, NM-04, NM-06 |
| `Noise/ITransport.cs` | `Noise/Transport.cs` | NM-01, NM-04, NM-06 |
| `Noise/KeyPair.cs` | `Noise/KeyPair.cs` | NM-01, NM-02, NM-03 |
| `Noise/Libsodium.cs` | `Noise/Libsodium.cs` | NM-01, NM-02, NM-12 |
| `Noise/MessagePattern.cs` | `Noise/MessagePattern.cs` | NM-01, NM-02 |
| `Noise/PatternModifiers.cs` | `Noise/PatternModifiers.cs` | NM-01, NM-02 |
| `Noise/PreMessagePattern.cs` | `Noise/PreMessagePattern.cs` | NM-01, NM-02, NM-03 |
| `Noise/Protocol.cs` | `Noise/Protocol.cs` | NM-01, NM-02, NM-03, NM-04, NM-11 |
| `Noise/ProtocolConfig.cs` | `Noise/ProtocolConfig.cs` | NM-01, NM-02, NM-08 |
| `Noise/Sha256.cs` | `Noise/Sha256.cs` | NM-01, NM-02, NM-04 |
| `Noise/Sha512.cs` | `Noise/Sha512.cs` | NM-01, NM-02, NM-04 |
| `Noise/SymmetricState.cs` | `Noise/SymmetricState.cs` | NM-01, NM-02, NM-03, NM-04, NM-05 |
| `Noise/Token.cs` | `Noise/Token.cs` | NM-01 |
| `Noise/Transport.cs` | `Noise/Transport.cs` | NM-01, NM-02, NM-03, NM-04, NM-05, NM-06 |
| `Noise/Utilities.cs` | `Noise/Utilities.cs` | NM-01, NM-02, NM-09, NM-10 |
