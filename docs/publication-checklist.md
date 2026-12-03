# Publication checklist

The repository is private. On 2026-12-03 it was created anew with only `main` and `development`. The previous repository, which had been made public, was made private the same day and is kept as an archive.

## Done

| Item | Result |
|---|---|
| License, `NOTICE`, third-party notices | Notices accepted by David on 2026-11-26 ([license scope](licensing/license-scope.md)) |
| Security policy, contribution guidelines, code of conduct | In place |
| Dedicated secret scan | 2026-12-03, gitleaks 8.30.1: `main` and `development` (54 commits), the archive with its pull request references (59 commits), the owner's local history and the files then on `main`. **No secret found.** Every finding was in the published BLAKE2 test vector file ([notice](security/blake2-kat-test-data.md)); [`.gitleaks.toml`](../.gitleaks.toml) excepts only its two published keys. A clean result is not proof: a scanner recognizes patterns and random-looking text |
| Commit identity | David chose the alternative address, the one in the code of conduct. Commits were rewritten to use it on 2026-11-26. One later merge made on GitHub still carried the previous address; the new repository was built on 2026-12-03 with it replaced, which changed five commit ids and no files |
| Old commits and pull requests | Not in this repository. They remain only in the private archive. Copies made while the previous repository was public cannot be recalled |
| Sign-off check for pull requests from forks | `scripts/check-signoff.mjs`, CI job `signoff` |

## Before making it public

- [ ] Run the secret scan again on everything pushed since 2026-12-03, from the repository root: `gitleaks git . --redact --log-opts="--all --full-history -m"`
- [ ] Check the author and committer address of every new commit, merges made on GitHub included. Such a merge takes its address from the account's settings, not from the local Git setting.
- [ ] Turn GitHub Actions and CI back on and see every job pass. CI was disabled on 2026-12-01, and Actions are off in this repository: `gh api -X PUT repos/{owner}/{repo}/actions/permissions -F enabled=true`
- [ ] Ask everyone with a clone made before 2026-12-03 to clone again and to push nothing from the old one. This repository has the address the previous one had, so an old clone points here and could bring the old history back.
- [ ] Decide who keeps access to the archive. It must stay private.
- [ ] Review pull request text, comments and CI run logs of this repository, which also become public.
- [ ] Review open items: unticked tasks in `specs/` and the open questions in each spec.

## Right after making it public

Branch protection was not available for the private repository on its GitHub plan, so apply it as soon as the repository is public. Turn CI on first: the protection requires its checks.

- [ ] Protect `main` (run from the repository root):

  ```bash
  gh api -X PUT repos/{owner}/{repo}/branches/main/protection --input .github/branch-protection-main.json
  ```

  It requires a pull request and all CI checks, blocks force pushes and deletion, and applies to administrators too. It requires no approving review, because a single maintainer cannot approve their own pull request. Consider protecting `development` the same way, since contributions arrive there.
- [ ] Turn on private vulnerability reporting, which [SECURITY.md](../SECURITY.md) relies on.
- [ ] Turn on secret scanning and push protection in the repository's security settings.
- [ ] Check that workflows from first-time contributors need approval (Actions settings).
