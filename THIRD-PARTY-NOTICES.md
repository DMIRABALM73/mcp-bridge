# Third-party notices

This project is licensed under Apache-2.0. How third-party licenses relate to it, and what each way of distributing requires, is in [docs/licensing/license-scope.md](docs/licensing/license-scope.md). The packages below are downloaded from NuGet and npm at build or install time. Their source is not copied into this repository, and each keeps its own license. Source and test data that **are** copied into the repository are listed first.

Checked 2026-11-26 against the resolved dependency set on Windows x64, from each package's declared license metadata. Platform-specific npm binaries differ by operating system, and the tables list the Windows ones. The main Node lockfile has 35 platform-restricted packages; the npm registry reports 17 as MIT, 11 as MPL-2.0 (all `lightningcss` binaries) and 7 as Apache-2.0, so other platforms add no new licence type. The `tests/e2e` lockfile was not checked this way. Regenerate this file whenever dependencies change, and before shipping any binary or bundle, which must also carry the license texts of what it includes.

## Copied source and test data

| What | Where | Origin | License |
|---|---|---|---|
| Noise library and its tests, modified (see ADR 0015) | `src/dotnet/vendor/` | [Metalnem/noise](https://github.com/Metalnem/noise) at commit `ec4a88d`, Copyright (c) 2018 Nemanja Mijailovic | MIT, text in `src/dotnet/vendor/LICENSE`. It does not take this repository's Apache-2.0 |
| `cacophony.txt` test vectors, and one vector extracted from it | `src/dotnet/vendor/Noise.Tests/Vectors/`, `src/node/vendor/noise/test/vectors/` | [cacophony](https://github.com/haskell-cryptography/cacophony), received through Metalnem/noise | Unlicense |
| `noise-c-fallback.txt` test vectors | `src/dotnet/vendor/Noise.Tests/Vectors/` | [noise-c](https://github.com/rweather/noise-c), received through Metalnem/noise | MIT |
| `snow-multipsk.txt` test vectors | `src/dotnet/vendor/Noise.Tests/Vectors/` | [snow](https://github.com/mcginty/snow), received through Metalnem/noise | MIT or Apache-2.0 |
| `blake2-kat.json` test vectors | `src/dotnet/vendor/Noise.Tests/Vectors/` | [BLAKE2](https://github.com/BLAKE2/BLAKE2), received through Metalnem/noise | CC0-1.0 |

The upstream licenses were read from each repository on GitHub on 2026-11-26. The vector files were also compared with those repositories that day: the BLAKE2 and noise-c files match ignoring line endings, every cacophony case appears unchanged in the original, and every snow case matches an older snow version except for some absent key fields. Details are in [the vector README](src/dotnet/vendor/Noise.Tests/Vectors/README.md). The license texts of the four data sources are in `src/dotnet/vendor/Noise.Tests/Vectors/licenses/`; for snow, this project keeps the MIT text.

## Items to note
- **MPL-2.0:** `lightningcss` and its platform binary are development-only (build and test tooling). They are not runtime dependencies.
- **[1]** The package metadata gives no SPDX identifier. The license was checked in the upstream GitHub repository.

## NuGet: direct dependencies

| Package | Version | License |
|---|---|---|
| coverlet.collector | 10.1.1 | MIT |
| Google.Protobuf | 3.36.2 | BSD-3-Clause |
| Grpc.AspNetCore | 2.85.0 | Apache-2.0 |
| Grpc.Core.Api | 2.85.0 | Apache-2.0 |
| Grpc.Net.Client | 2.85.0 | Apache-2.0 |
| Grpc.Tools | 2.85.0 | Apache-2.0 |
| K4os.Compression.LZ4 | 1.3.8 | MIT [1] |
| libsodium | 1.0.22 | ISC |
| Microsoft.Data.Sqlite | 10.0.15 | MIT |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.Hosting | 10.0.15 | MIT |
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT |
| NetArchTest.Rules | 1.3.2 | MIT [1] |
| Newtonsoft.Json | 13.0.3 | MIT |
| NSec.Cryptography | 26.4.0 | MIT |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | Apache-2.0 |
| Serilog.AspNetCore | 10.0.0 | Apache-2.0 |
| Serilog.Formatting.Compact | 3.0.0 | Apache-2.0 |
| Serilog.Sinks.File | 7.0.0 | Apache-2.0 |
| xunit | 2.9.3 | Apache-2.0 |
| xunit.runner.visualstudio | 3.1.5 | Apache-2.0 |
| ZstdSharp.Port | 0.9.1 | MIT |

## NuGet: indirect dependencies

| Package | Version | License |
|---|---|---|
| Grpc.AspNetCore.Server | 2.85.0 | Apache-2.0 |
| Grpc.AspNetCore.Server.ClientFactory | 2.85.0 | Apache-2.0 |
| Grpc.Net.ClientFactory | 2.85.0 | Apache-2.0 |
| Grpc.Net.Common | 2.85.0 | Apache-2.0 |
| Microsoft.CodeCoverage | 18.12.0 | MIT |
| Microsoft.Data.Sqlite.Core | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.Binder | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.CommandLine | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.FileExtensions | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.Json | 10.0.15 | MIT |
| Microsoft.Extensions.Configuration.UserSecrets | 10.0.15 | MIT |
| Microsoft.Extensions.DependencyInjection | 10.0.15 | MIT |
| Microsoft.Extensions.DependencyModel | 10.0.0 | MIT |
| Microsoft.Extensions.Diagnostics | 10.0.15 | MIT |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.FileProviders.Physical | 10.0.15 | MIT |
| Microsoft.Extensions.FileSystemGlobbing | 10.0.15 | MIT |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.Logging | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.Abstractions | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.Configuration | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.Console | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.Debug | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.EventLog | 10.0.15 | MIT |
| Microsoft.Extensions.Logging.EventSource | 10.0.15 | MIT |
| Microsoft.Extensions.Options | 10.0.15 | MIT |
| Microsoft.Extensions.Options.ConfigurationExtensions | 10.0.15 | MIT |
| Microsoft.Extensions.Primitives | 10.0.15 | MIT |
| Microsoft.TestPlatform.ObjectModel | 18.12.0 | MIT |
| Microsoft.TestPlatform.TestHost | 18.12.0 | MIT |
| Mono.Cecil | 0.11.3 | MIT [1] |
| OpenTelemetry | 1.21.0 | Apache-2.0 |
| OpenTelemetry.Api | 1.21.0 | Apache-2.0 |
| OpenTelemetry.Api.ProviderBuilderExtensions | 1.21.0 | Apache-2.0 |
| Serilog | 4.3.0 | Apache-2.0 |
| Serilog | 4.2.0 | Apache-2.0 |
| Serilog.Extensions.Hosting | 10.0.0 | Apache-2.0 |
| Serilog.Extensions.Logging | 10.0.0 | Apache-2.0 |
| Serilog.Settings.Configuration | 10.0.0 | Apache-2.0 |
| Serilog.Sinks.Console | 6.1.1 | Apache-2.0 |
| Serilog.Sinks.Debug | 3.0.0 | Apache-2.0 |
| SQLitePCLRaw.bundle_e_sqlite3 | 2.1.13 | Apache-2.0 |
| SQLitePCLRaw.core | 2.1.13 | Apache-2.0 |
| SQLitePCLRaw.lib.e_sqlite3 | 2.1.13 | Apache-2.0 |
| SQLitePCLRaw.provider.e_sqlite3 | 2.1.13 | Apache-2.0 |
| System.Diagnostics.DiagnosticSource | 11.0.0 | MIT |
| System.Diagnostics.EventLog | 10.0.15 | MIT |
| xunit.abstractions | 2.0.3 | Apache-2.0 [1] |
| xunit.analyzers | 1.18.0 | Apache-2.0 |
| xunit.assert | 2.9.3 | Apache-2.0 |
| xunit.core | 2.9.3 | Apache-2.0 |
| xunit.extensibility.core | 2.9.3 | Apache-2.0 |
| xunit.extensibility.execution | 2.9.3 | Apache-2.0 |

## npm: runtime dependencies (`src/node`)

| Package | Version | License |
|---|---|---|
| @bufbuild/protobuf | 2.17.0 | (Apache-2.0 AND BSD-3-Clause) |
| @hono/node-server | 2.1.11 | MIT |
| @modelcontextprotocol/sdk | 1.32.2 | MIT |
| @noble/ciphers | 2.4.0 | MIT |
| @noble/curves | 2.4.0 | MIT |
| @noble/hashes | 2.4.0 | MIT |
| accepts | 2.0.0 | MIT |
| ajv | 8.20.0 | MIT |
| ajv-formats | 3.0.1 | MIT |
| body-parser | 2.4.0 | MIT |
| bytes | 3.1.2 | MIT |
| call-bind-apply-helpers | 1.0.2 | MIT |
| call-bound | 1.0.4 | MIT |
| content-disposition | 2.0.1 | MIT |
| content-type | 1.0.5, 2.1.0 | MIT |
| cookie | 0.7.2 | MIT |
| cookie-signature | 1.2.2 | MIT |
| cors | 2.8.6 | MIT |
| cross-spawn | 7.0.6 | MIT |
| debug | 4.4.3 | MIT |
| depd | 2.0.0 | MIT |
| dunder-proto | 1.0.1 | MIT |
| ee-first | 1.1.1 | MIT |
| encodeurl | 2.0.3 | MIT |
| es-define-property | 1.0.1 | MIT |
| es-errors | 1.3.0 | MIT |
| es-object-atoms | 1.1.2 | MIT |
| escape-html | 1.0.3 | MIT |
| etag | 1.8.1 | MIT |
| eventsource | 3.0.7 | MIT |
| eventsource-parser | 3.1.1 | MIT |
| express | 5.3.0 | MIT |
| express-rate-limit | 8.7.5 | MIT |
| fast-deep-equal | 3.1.3 | MIT |
| fast-uri | 3.1.9 | BSD-3-Clause |
| finalhandler | 2.1.1 | MIT |
| forwarded | 0.2.0 | MIT |
| fresh | 2.0.0 | MIT |
| function-bind | 1.1.2 | MIT |
| get-intrinsic | 1.3.0 | MIT |
| get-proto | 1.0.1 | MIT |
| gopd | 1.2.0 | MIT |
| has-symbols | 1.1.0 | MIT |
| hasown | 2.0.4 | MIT |
| hono | 4.13.22 | MIT |
| http-errors | 2.0.1 | MIT |
| iconv-lite | 0.7.3 | MIT |
| inherits | 2.0.4 | ISC |
| ip-address | 10.7.6 | MIT |
| ipaddr.js | 1.9.1 | MIT |
| is-promise | 4.0.0 | MIT |
| isexe | 2.0.0 | ISC |
| jose | 6.2.18 | MIT |
| json-schema-traverse | 1.0.0 | MIT |
| json-schema-typed | 8.0.2 | BSD-2-Clause |
| math-intrinsics | 1.1.0 | MIT |
| media-typer | 1.1.1 | MIT |
| merge-descriptors | 2.0.0 | MIT |
| mime-db | 1.54.0 | MIT |
| mime-types | 3.0.2 | MIT |
| ms | 2.1.3 | MIT |
| negotiator | 1.1.0 | MIT |
| object-assign | 4.1.1 | MIT |
| object-inspect | 1.14.0 | MIT |
| on-finished | 2.4.2 | MIT |
| once | 1.4.0 | ISC |
| parseurl | 1.3.3 | MIT |
| path-key | 3.1.1 | MIT |
| path-to-regexp | 8.4.2 | MIT |
| pkce-challenge | 5.0.2 | MIT |
| proxy-addr | 2.0.8 | MIT |
| qs | 6.17.1 | BSD-3-Clause |
| range-parser | 1.3.0 | MIT |
| raw-body | 3.0.2 | MIT |
| require-from-string | 2.0.2 | MIT |
| router | 2.3.0 | MIT |
| safer-buffer | 2.1.2 | MIT |
| send | 1.2.1 | MIT |
| serve-static | 2.2.1 | MIT |
| setprototypeof | 1.2.0 | ISC |
| shebang-command | 2.0.0 | MIT |
| shebang-regex | 3.0.0 | MIT |
| side-channel | 1.1.1 | MIT |
| side-channel-list | 1.0.1 | MIT |
| side-channel-map | 1.0.1 | MIT |
| side-channel-weakmap | 1.0.2 | MIT |
| statuses | 2.0.2 | MIT |
| toidentifier | 1.0.1 | MIT |
| type-is | 2.1.0 | MIT |
| unpipe | 1.0.0 | MIT |
| vary | 1.1.2 | MIT |
| which | 2.0.2 | ISC |
| wrappy | 1.0.2 | ISC |
| ws | 8.23.0 | MIT |
| zod | 4.6.7 | MIT |
| zod-to-json-schema | 3.25.2 | ISC |

## npm: development-only dependencies (`src/node`)

| Package | Version | License |
|---|---|---|
| @bufbuild/buf | 1.75.0 | Apache-2.0 |
| @bufbuild/buf-win32-x64 | 1.75.0 | Apache-2.0 |
| @bufbuild/protoc-gen-es | 2.17.0 | Apache-2.0 |
| @bufbuild/protoplugin | 2.17.0 | Apache-2.0 |
| @jridgewell/resolve-uri | 3.1.3 | MIT |
| @jridgewell/sourcemap-codec | 1.6.0 | MIT |
| @jridgewell/trace-mapping | 0.3.31 | MIT |
| @oxc-project/types | 0.156.0 | MIT |
| @rolldown/binding-win32-x64-msvc | 1.2.19 | MIT |
| @rolldown/pluginutils | 1.1.1 | MIT |
| @types/chai | 5.2.3 | MIT |
| @types/deep-eql | 4.0.2 | MIT |
| @types/estree | 1.0.11 | MIT |
| @types/node | 22.20.7 | MIT |
| @types/ws | 8.18.2 | MIT |
| @typescript/vfs | 1.6.6 | MIT |
| @vitest/mocker | 5.1.2 | MIT |
| @vitest/spy | 5.1.2 | MIT |
| assertion-error | 2.0.1 | MIT |
| chai | 6.3.0 | MIT |
| detect-libc | 2.1.2 | Apache-2.0 |
| es-module-lexer | 2.3.2 | MIT |
| estree-walker | 3.0.3 | MIT |
| expect-type | 1.4.0 | Apache-2.0 |
| fdir | 6.5.0 | MIT |
| lightningcss | 1.33.0 | MPL-2.0 |
| lightningcss-win32-x64-msvc | 1.33.0 | MPL-2.0 |
| magic-string | 1.4.5 | MIT |
| nanoid | 3.3.20 | MIT |
| obug | 3.0.0 | MIT |
| picocolors | 1.1.1 | ISC |
| picomatch | 4.0.7 | MIT |
| postcss | 8.5.33 | MIT |
| rolldown | 1.2.19 | MIT |
| source-map-js | 1.2.4 | BSD-3-Clause |
| std-env | 4.3.0 | MIT |
| tinybench | 6.2.5 | MIT |
| tinyexec | 1.4.0 | MIT |
| tinyglobby | 0.2.17 | MIT |
| typescript | 5.4.5, 5.9.3 | Apache-2.0 |
| undici-types | 6.21.0 | MIT |
| vite | 8.3.8 | MIT |
| vitest | 5.1.2 | MIT |
| why-is-node-running | 3.2.1 | MIT |

## npm: end-to-end tests (`tests/e2e`, development only)

| Package | License |
|---|---|
| @playwright/test, playwright, playwright-core | Apache-2.0 |
