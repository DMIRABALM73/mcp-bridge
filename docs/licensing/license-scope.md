# License scope

**For:** the project owner, contributors and anyone who reuses or distributes this project.
**Checked:** 2026-11-26, against the dependency sets resolved that day.
**This is an engineering analysis, not legal advice.**

## The owner's intent

Decided by David on 2026-11-26: the repository is not meant to be commercially restricted, forks are not prohibited, and what is asked is a fair reference to where the work came from. Apache-2.0 allows this: anyone may use, change, fork, sell and redistribute the project's own code. Its conditions when redistributing ([LICENSE](../../LICENSE), section 4) are how that reference is kept:

- pass on a copy of the license;
- keep the copyright, patent, trademark and attribution notices in the source;
- carry the attribution notices of [NOTICE](../../NOTICE), which names this project's origin;
- mark the files that were changed.

Apache-2.0 also grants patent rights, which end for anyone who brings a patent claim over the work (section 3), grants no trademark rights (section 6) and gives no warranty (sections 7 and 8). These terms cover this project's own work. Third-party parts keep their own licenses.

**Under consideration:** switching to the MIT License when additional contributors join (David, 2026-11-26). MIT asks only for the copyright line and license text to be kept, which matches the intent above more simply; Apache-2.0 is kept meanwhile for its patent grant and its rule that contributions come under the same terms (section 5). Earlier releases would stay Apache-2.0. Contributors license their contributions under both Apache-2.0 and MIT ([CONTRIBUTING.md](../../CONTRIBUTING.md)), so the switch needs no further agreement from them. Every current dependency and the copied MIT code are compatible with either license.

## In short

- This project's own code is **Apache-2.0**.
- Everything third-party that is part of it today is **permissive or public domain**, with one exception: `lightningcss` (**MPL-2.0**), a tool used only for development.
- **No GPL, LGPL or AGPL component** was found among the declared licenses.
- Publishing the **source repository** needs the license texts that travel with the copied material. Two were missing until this check; they are now included.
- Publishing **packages, binaries or container images** brings further duties that are **not yet met**, because nothing is published that way today.

## What is under which license

| Part | License | Where the text is |
|---|---|---|
| This project's code and documents, including the Node Noise handshake written for it | Apache-2.0 | [LICENSE](../../LICENSE), [NOTICE](../../NOTICE) |
| Copied and changed .NET Noise library and its upstream tests | MIT. It stays MIT | [src/dotnet/vendor/LICENSE](../../src/dotnet/vendor/LICENSE) |
| Copied test data | CC0-1.0, MIT, Unlicense; snow offers MIT or Apache-2.0 and its MIT text is kept | [Vectors/licenses](../../src/dotnet/vendor/Noise.Tests/Vectors/README.md) |
| Third-party packages, direct and indirect, downloaded at build time | Each keeps its own | [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md) names each license; the texts come with the packages |

The Apache-2.0 license of this project does not replace any of the others.

### Inventory by declared license

| Set | Count | Licenses |
|---|---|---|
| NuGet, direct | 22 | MIT, Apache-2.0, BSD-3-Clause, ISC |
| NuGet, indirect | 57 | MIT, Apache-2.0 |
| npm, runtime | 96 rows | MIT, ISC, BSD-2-Clause, BSD-3-Clause, one `Apache-2.0 AND BSD-3-Clause` |
| npm, development only | 44 rows | MIT, Apache-2.0, ISC, BSD-3-Clause, and MPL-2.0 (`lightningcss`) |
| npm, platform-restricted packages in the main lockfile (all systems) | 35 | MIT, Apache-2.0, MPL-2.0 (`lightningcss` binaries) |
| Browser tests (`tests/e2e`) | 3 | Apache-2.0 |

Six NuGet packages are used only by test projects: `coverlet.collector`, `Microsoft.NET.Test.Sdk`, `Newtonsoft.Json`, `xunit`, `xunit.runner.visualstudio` and `NetArchTest.Rules`.

## What is outside this scope

Whether a license reaches this project depends on how the other software is used.

| Use | Effect on this project's license | Note |
|---|---|---|
| Tools you only run: editors, compilers, Git, the operating system | In general none, GPL tools included. The [GNU FAQ][gplfaq] says the copyright on tools does not cover the code you write, and program output is in general not covered | Check any tool that copies its own code into what it produces, such as some code generators |
| A separate program reached over a network, socket or pipe, such as an LLM engine | Normally a separate work. The [GNU FAQ][gplfaq] adds that very intimate communication, such as exchanging complex internal data structures, can make two parts one program | This project calls engines over HTTP and does not include them. **An engine's license and a model's license are the operator's responsibility** |
| Using or changing GPL code privately, without distributing it | The GPL does not require releasing it ([GNU FAQ][gplfaq]) | The **AGPL** differs: offering a changed version to users over a network can require offering them its source |

## The license families

"Part of the project" means copied into the repository, linked or imported by code that is shipped, or included in anything distributed.

| Family | What it asks for | Effect if part of this project | Rule here |
|---|---|---|---|
| Permissive and public domain: MIT, BSD, ISC, Apache-2.0, 0BSD, CC0, Unlicense | Keep copyright and license texts; Apache-2.0 also has notice-file and changed-file duties | Compatible. Our code stays Apache-2.0 | **Allowed** |
| MPL-2.0 (copyleft per file) | When distributing: say where the source of the MPL files is, and keep changes to those files under MPL ([MPL FAQ][mplfaq]) | Our own files keep their license | **Allowed unchanged** as a dependency. Copying or changing it needs the owner's decision |
| LGPL | With a combined work: notices, license copies, and a way for users to swap in a changed library ([LGPL-3.0, section 4][lgpl]) | Our code can keep its license if those conditions are met | **Owner's decision first** |
| GPL | A distributed combined work must be offered under the GPL | With **GPLv3**, Apache-2.0 code may be included, but the combined whole goes out under GPLv3. **GPLv2-only is considered incompatible** with Apache-2.0, so such a combination should not be distributed ([ASF][asf]) | **Owner's decision first** |
| AGPL | The GPL's terms, plus a source offer to network users of a changed version | Significant for a network service such as this bridge | **Owner's decision first** |
| Source-available, proprietary or custom terms, for example SSPL, BUSL or a vendor's own library terms | Varies; may restrict use or distribution | Unknown until read | **Owner's decision first** |
| No license stated | No permission is granted | May not be used | **Not allowed** |

## The rule, clarified

The first wording required a review before adding any GPL, LGPL or AGPL **dependency**. It did not say whether development tools counted, and it said nothing about proprietary, custom or unlicensed code. The rule is now:

1. **Permissive or public domain:** allowed. Record it and keep its texts.
2. **MPL-2.0, unchanged, as a dependency:** allowed. Record it.
3. **Anything else that would be part of the project** (LGPL, GPL, AGPL, source-available, proprietary or custom terms, or copying or changing MPL code): needs a review and the owner's recorded decision **before** it is added.
4. **Development tools that are only run**, never shipped and never copied into our output: any license that permits that use. List the ones that appear in our dependency files. **No approval is needed** (confirmed by David on 2026-11-26).
5. **No stated license:** not allowed.
6. A tool or test library that starts to be shipped, or that puts its own code into our output, moves from rule 4 to rules 1 to 3.

Using a library unchanged does not remove its license duties. It only means there are no changes of ours to publish or mark. The rule is in Constitution Principle XIII. **Nothing enforces it automatically yet**: reviewers check it when dependencies change.

## Duties by way of distributing

| How the project goes out | What is needed | Status |
|---|---|---|
| **Public source repository** | `LICENSE`, `NOTICE`, the MIT text for the copied library, texts for the copied test data, notes on changed files | **Met** with this change |
| Running it yourself as a service | No distribution duties from the licenses found today | Met |
| NuGet or npm packages of this project | Each package carries `LICENSE` and `NOTICE`. A package containing the copied Noise code also carries its MIT text. This applies to the planned .NET bridge package (spec 009) | **Not met.** Nothing is packaged today |
| Binaries or JavaScript bundles | The license texts and required notices of **every** included component, including indirect ones and native libraries; Apache-2.0 `NOTICE` files where components have them; the MPL source location if MPL code is included | **Not met.** No collection step exists |
| Container images | All of the above, plus the licenses of the base image, which usually includes GPL system software. Review it separately | **Not met.** No images exist |

## Contributions

[Section 5 of the Apache License](../../LICENSE) says that contributions intentionally submitted for inclusion are under the same terms unless the contributor states otherwise. Decided by David on 2026-11-26: contributors agree that each contribution is licensed under both Apache-2.0 and MIT, and sign off every commit under the [Developer Certificate of Origin 1.1](https://developercertificate.org/) ([CONTRIBUTING.md](../../CONTRIBUTING.md)). CI checks the sign-off on pull requests from forks. Contributors must not submit code they have no right to license this way.

## Limits of this check

- Package licenses are what each package **declares**. Package contents were not scanned. Entries marked `[1]` in the notices were checked by hand in their repositories.
- **Native libraries inside packages** (for example libsodium and SQLite) were not audited one by one.
- `Blake2s.cs` in the copied library credits earlier work (BlakeSharp and the BLAKE2 reference C# code). **Their terms were not checked**; the copy relies on upstream publishing the file under MIT.
- Test data was compared with the original projects ([details](../../src/dotnet/vendor/Noise.Tests/Vectors/README.md)). Why some snow key fields are absent is not known. License texts were taken from each project's latest version.
- The summary of the GNU FAQ on tools and separate programs came partly from a summary of the page, not quoted text. The LGPL conditions were read from the opensource.org copy. The AGPL network rule rests on secondary summaries.
- Trademarks, patents beyond license terms, and cryptography export rules were **not assessed**.

## When to check again

When a dependency is added or upgraded to a new major version, before publishing any package, binary or image, and at each release.

## Sources

- [Apache Software Foundation: GPL compatibility][asf]
- [GNU: GPL frequently asked questions][gplfaq]
- [Mozilla: MPL 2.0 FAQ][mplfaq]
- [Open Source Initiative: LGPL-3.0][lgpl]
- [SPDX: AGPL-3.0][agpl]

[asf]: https://apache.org/licenses/GPL-compatibility.html
[gplfaq]: https://www.gnu.org/licenses/gpl-faq.html
[mplfaq]: https://www.mozilla.org/en-US/MPL/2.0/FAQ/
[lgpl]: https://opensource.org/license/lgpl-3-0
[agpl]: https://spdx.org/licenses/AGPL-3.0.html
