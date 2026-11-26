# Security policy

## Reporting a vulnerability

**Do not report vulnerabilities in public issues, pull requests or discussions.**

Report privately through GitHub: open the repository's **Security** tab and choose **Report a vulnerability**. If that button is not available, open a public issue that only asks the maintainer for a private contact channel, with no details about the problem.

Please include:

- the affected component, file or protocol section, and the commit you tested;
- what an attacker needs, and what they gain;
- steps or a test that reproduces the problem.

Never include real private keys, tokens, `.env` content or other people's data. Use test values.

## Supported versions

The project is pre-release (`0.3.0-dev`). Only the latest code on the default branch receives fixes.

## Project status

- Large parts of transport, cryptography and the hosts are not implemented yet. Do not use this project in production.
- No external cryptographic review has been done. The protocol requires one before 1.0.
- There is no guaranteed response time yet.

## Design references

- [Threat model](docs/security/threat-model.md)
- [Protocol specification](docs/protocol/mcpbridge-protocol-v0.3.md)
