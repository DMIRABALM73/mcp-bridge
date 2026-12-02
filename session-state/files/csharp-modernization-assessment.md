# C# Modernization Assessment

**Project:** Noise vendor library and direct tests
**Target:** C# 15 / net10.0 + net11.0
**Scope:** src/dotnet/vendor/Noise and src/dotnet/vendor/Noise.Tests

## Applied
- Added explicit C# 15 language level to the library and test projects.
- Dual-targeted net10.0 and net11.0 to preserve existing net10 consumers.
- Replaced the invalid public HandshakeState return type with IHandshakeState.
- Added ITransport interface naming and updated tuple return types.
- Added native libsodium result checks to cryptographic operations.
- Replaced zero-length arrays, explicit disposed exceptions, Span.Clear, generic enum values, and test-only modern equivalents.

## Validation
- net10.0 build: passed with 0 warnings and 0 errors.
- net11.0 build: passed.
- net10.0 tests: 14 passed, 2 skipped, 0 failed.
- net11.0 tests: 14 passed, 2 skipped, 0 failed.
