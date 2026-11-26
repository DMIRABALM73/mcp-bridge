# Case analysis: should cloud metadata addresses stay locked?

**Date:** 2026-11-26 · **Status:** decided. David accepted the recommendation on 2026-11-26: metadata addresses stay **locked, with no override** (option A, [ADR 0017](../adr/0017-engine-addresses-loopback-or-private-network.md)).

## Recommendation

**Keep them locked, with no setting that unlocks them.** No case was found where an LLM engine can only be reached on one of these addresses, and several of them hand out cloud credentials. If a real need appears, add a narrow exception through a new ADR (option D below), never by widening `allowNonPrivateAddresses`.

## What is locked

An engine connection refuses these even with `allowNonPrivateAddresses: true`.

| Address | Service | What is behind it | Evidence |
|---|---|---|---|
| `169.254.169.254` | AWS, Google Cloud and Azure metadata | Instance data; credentials of the machine's cloud identity | Vendor documentation: [AWS][aws], [Google][gcp], [Azure][azure] |
| `fd00:ec2::254` | AWS metadata over IPv6 | The same; the IPv6 endpoint must be enabled | [AWS][aws] |
| `169.254.170.2` | Amazon ECS | Task role credentials | [AWS ECS][ecs] |
| `169.254.170.23`, `fd00:ec2::23` | Amazon EKS Pod Identity | Pod credentials | [AWS EKS][eks] |
| `fd20:ce::254` | Google Cloud metadata on IPv6-only instances | Same as Google's IPv4 metadata | [Google][gcp] |
| `100.100.100.200` | Alibaba Cloud metadata | Instance data; in normal mode a request is identified by source address only | [Alibaba][alibaba] |
| `169.254.0.23` | Tencent Cloud metadata | Instance data; temporary role credentials are documented under the metadata host name | [Tencent][tencent]: the address appears in a configuration example |
| `192.0.0.192` | Oracle Cloud metadata (Compute Classic documentation) | Instance data | [Oracle][oracle] |
| `168.63.129.16` | Azure platform address (WireServer) | DHCP, DNS, guest agent and fabric services; not an application endpoint | [Azure][wireserver] |

The rest of `fd00:ec2::/32` is locked too. That is this project's own caution, not a vendor statement.

`169.254.170.23` and `169.254.0.23` were missing from the first list and were added on 2026-11-26, after this check. **Not confirmed, so not listed:** `100.88.222.5`, which community lists give for Tencent. It is refused by default, but the opt-in would allow it over `https` or in development.

## When the lock matters

| Address kind | Opt-in off | Opt-in on |
|---|---|---|
| Inside a private range (`fd00:ec2::/32`, `fd20:ce::254`) | **Only the lock refuses it** | Only the lock refuses it |
| Link-local, shared space or public (all the others) | Refused anyway | **Only the lock refuses it** |

The `https` rule does not help: link-local counts as the local network, so plain `http` to `169.254.169.254` would pass it.

## What could be exploited through this adapter today

A remote caller cannot choose a URL, host, path or header. Reaching a metadata service therefore needs a mistake or tampering in the operator's own files, or a host name whose DNS answer someone else controls. The address check on every resolved address covers the DNS case.

If the lock were removed and a connection pointed at a metadata service:

| Factor | Effect |
|---|---|
| The adapter adds no special request headers and requests no metadata token | Google (`Metadata-Flavor`) and Azure (`Metadata`) require a header; AWS instances set to require IMDSv2 need a token first. These requests should fail |
| Chat, generate and embed use `POST` | **[ASSUMPTION]** Metadata services that answer plain `GET` may not answer `POST`. Not tested; do not rely on it |
| `list_models` uses `GET`, but returns only names already listed in the connection | Little can leak this way |
| A plugin spec chooses the path and which reply field becomes `text` | Whoever can edit both files can aim at a JSON field that holds a secret |
| AWS instances that still allow IMDSv1, and Alibaba normal mode, do not require a token | These are the weakest targets |

**Judgement:** direct theft through today's code looks hard. That protection is accidental, though. Engine authentication (custom headers), new drivers, new `GET` operations, streamed-reply parsing or logging of error bodies could each remove it. The address lock does not depend on any of them.

## Cases for unlocking

| Case | Is an unlock needed? | Alternative |
|---|---|---|
| An LLM engine hosted on a metadata address | No such engine is known; these addresses belong to the cloud provider | None needed |
| An own network that reuses a locked address, for example a hand-picked IPv6 unique-local prefix inside `fd00:ec2::/32` | Possible but unlikely; [RFC 4193][rfc4193] calls for a random prefix | Give the engine another address |
| A local proxy or gateway published on a locked address | No | Publish it on loopback or another private address |
| Testing the protection against a fake metadata service | No | Tests already inject the DNS answer and check the policy directly |
| A managed cloud model that needs the machine's cloud identity | Not as an engine address: the adapter would need credentials, not an engine there | Design it with engine authentication (not in this version), usually through the provider's SDK. That SDK would make its own metadata calls outside the guarded connection, so it needs its own review |
| Reading instance details such as the region | No: that is not an engine call | A separate, explicit component if ever required |

## Options

| Option | Security | Serves a real need today | Cost | Main problem |
|---|---|---|---|---|
| **A. Locked, no override** (current) | Strongest | No known need is blocked | None | A rare numbering clash needs the engine moved |
| B. `allowNonPrivateAddresses` also unlocks | Weakest | None found | Small | An operator opting in for a public DMZ would silently open credential services too |
| C. A second on/off setting for all metadata addresses | Weak | None found | Small | One switch opens every provider's service |
| D. Per-connection list of exact addresses to unlock | Moderate | Only a numbering clash | Medium: format, validation, warnings and tests in both stacks | One more way to misconfigure; needs the conditions below |
| E. Unlock only addresses without credentials, such as `168.63.129.16` | Close to A | None found | Small | Judging what each platform address exposes, and keeping that judgement current |

### Conditions if D is ever adopted

1. A documented engine that cannot be moved to another address.
2. Exact single addresses only: no ranges and no wildcards.
3. Never for an address whose service is documented to issue credentials.
4. Off by default, set only in that connection, warned at every start and written to the audit log.
5. A new ADR that supersedes ADR 0017, with the security register updated.

## Limits of the lock

- **It is a deny list.** It holds only what is known; a provider can add an address. Check it for each new hosting target and at each release.
- **Address translation:** only the well-known NAT64 prefix `64:ff9b::/96` is unpacked. Network-specific translation prefixes and other tunnelling forms are not. With the opt-in off, these public IPv6 forms are refused anyway.
- **Other paths:** the lock covers engine connections only. **The cloud fallback (FR-008-09) has no address rule yet.** It should get one, including this lock, before it is built (T008-026).
- **Defence outside the application** still matters on cloud hosts: require IMDSv2 on AWS, give the machine's cloud identity the least privilege possible, and block metadata addresses from the adapter's process at the firewall where the platform allows it.

## Decision

Option A, decided by David on 2026-11-26. No code change was needed. An exception path would need a new ADR that supersedes ADR 0017, meeting at least the conditions listed under option D.

## Sources

Checked on 2026-11-26 through web search results. Vendor pages change; check them again before relying on a detail.

[aws]: https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/configuring-instance-metadata-options.html
[ecs]: https://docs.aws.amazon.com/sdkref/latest/guide/feature-container-credentials.html
[eks]: https://docs.aws.amazon.com/eks/latest/userguide/pod-id-agent-setup.html
[gcp]: https://docs.cloud.google.com/compute/docs/metadata/querying-metadata
[azure]: https://learn.microsoft.com/azure/virtual-machines/instance-metadata-service
[wireserver]: https://learn.microsoft.com/en-us/azure/virtual-network/what-is-ip-address-168-63-129-16
[alibaba]: https://alibabacloud.com/help/en/ecs/overview-of-ecs-instance-metadata
[oracle]: https://docs.oracle.com/en/cloud/iaas/compute-iaas-cloud/stcsg/retrieving-instance-metadata.html
[tencent]: https://www.tencentcloud.com/pdf/document/213/12541?lang=en
[rfc4193]: https://www.rfc-editor.org/rfc/rfc4193

- [AWS: instance metadata options][aws] · [AWS: container credential provider][ecs] · [AWS: EKS Pod Identity agent][eks]
- [Google Cloud: query VM metadata][gcp]
- [Azure: Instance Metadata Service][azure] · [Azure: what is 168.63.129.16][wireserver]
- [Alibaba Cloud: instance metadata][alibaba] · [Oracle: retrieving instance metadata][oracle] · [Tencent Cloud: CVM documentation][tencent]
- [RFC 4193: unique local IPv6 addresses][rfc4193]
