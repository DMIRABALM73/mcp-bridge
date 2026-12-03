# Security documentation

| Document | Scope | Audience |
|---|---|---|
| [threat-model.md](threat-model.md) | Protocol- and architecture-level risks (replay, downgrade, SSRF, DoS classes) mapped to OWASP API/LLM Top 10 and CVE classes | Reviewers checking the protocol design |
| [cloud-metadata-address-analysis.md](cloud-metadata-address-analysis.md) | Whether cloud metadata addresses should stay locked for engine connections: cases, options, recommendation | The project owner deciding, and security reviewers |
| [identity-signature-analysis.md](identity-signature-analysis.md) | Whether identity signatures could be built as first specified: the contradiction, options, further findings, affected security claims, and the owner's decisions of 2026-12-01 (ADR 0030, ADR 0031) | The project owner deciding, and security reviewers |
| [ed25519-cofactor-explained.md](ed25519-cofactor-explained.md) | Plain-language note: what the Ed25519 cofactor check is, the values 0 and 3, why the project uses 0, and the extra rules for weak keys (ADR 0033) | The project owner, and collaborators who are not cryptographers |
| [crypto-compliance-register.md](crypto-compliance-register.md) | Per-library CVE/OWASP tracking, with severity and status, for every cryptographic component in both stacks | Collaborators auditing a specific dependency or library |
| [noise-dotnet.md](noise-dotnet.md) | The C# Noise handshake implementation: what it is, where it came from, what's been verified | Stakeholders and collaborators evaluating trust in the C# crypto build |
| [noise-node.md](noise-node.md) | The Node Noise handshake implementation: same questions, for the Node build | Stakeholders and collaborators evaluating trust in the Node crypto build |
| [blake2-kat-test-data.md](blake2-kat-test-data.md) | Exactly what the test data file `blake2-kat.json` is, why secret scanners flag it, the narrow exception, and how to verify it | Anyone who sees the findings, and reviewers |

Every vendored or hand-written cryptographic component gets its own notice like the two above —
written for someone deciding whether to trust it, not for someone implementing it (that's the ADR
and the source). A new one is added here whenever a new component is vendored or built
(Constitution XIII), alongside its ADR.
