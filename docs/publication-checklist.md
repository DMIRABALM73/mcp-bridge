# Publication checklist

The repository is private. David decided on 2026-11-26 to make it public a few days later, once the code base is more stable and fewer items are open.

## Done

| Item | Result |
|---|---|
| License, `NOTICE`, third-party notices | Notices accepted by David on 2026-11-26 ([license scope](licensing/license-scope.md)) |
| Security policy, contribution guidelines, code of conduct | In place |
| Pattern scan of the history | 2026-11-26: no secrets in the 16 commits and 588 file versions reachable from GitHub's branches and pull request references. The only credential-like text is a made-up URL in the address test vectors |
| Commit identity | 2026-11-26: David chose the alternative address, the one in the code of conduct. `main`, `development` and the open pull request branch were rewritten to use it; only commit email addresses changed. Commit ids from before that date are no longer on any branch |
| Sign-off check for pull requests from forks | `scripts/check-signoff.mjs`, CI job `signoff` |

## Before making it public

- [ ] **Scan the history with a dedicated secret scanner**, such as gitleaks. The scan above matched known formats only; it does not look for random-looking strings and would miss unknown formats.
- [ ] **Remove the old commits from GitHub.** The rewrite does not remove them: they can still be opened by commit id, and merged pull request 1 still lists them with the previous address. Either ask GitHub Support to remove the cached commits and pull request references, or create a new repository, push only the branches to it, and publish that one. A new repository does not carry over pull requests, so it is the surer way.
- [ ] **Fix the GitHub account's email settings before merging anything on GitHub.** A merge made on GitHub takes its author address from the account, not from the local Git setting. Add and verify the chosen address, and make it the one used for web commits (or use GitHub's `noreply` address). Until then the address is also not linked to the account. Check the author of every merge commit.
- [ ] Repeat both scans on everything pushed since 2026-11-26.
- [ ] Review pull request text, comments and CI run logs, which also become public.
- [ ] Review open items: unticked tasks in `specs/` and the open questions in each spec.

## Right after making it public

Branch protection is not available for this private repository on its current GitHub plan, so apply it as soon as the repository is public.

- [ ] Turn the CI workflow back on (`gh workflow enable ci.yml`) and see every job pass. It was disabled on 2026-12-01. Do this before the next step: the protection requires its checks, so with CI disabled no pull request could be merged.
- [ ] Protect `main` (run from the repository root):

  ```bash
  gh api -X PUT repos/{owner}/{repo}/branches/main/protection --input .github/branch-protection-main.json
  ```

  It requires a pull request and all CI checks, blocks force pushes and deletion, and applies to administrators too. It requires no approving review, because a single maintainer cannot approve their own pull request. Consider protecting `development` the same way, since contributions arrive there.
- [ ] Turn on private vulnerability reporting, which [SECURITY.md](../SECURITY.md) relies on.
- [ ] Turn on secret scanning and push protection in the repository's security settings.
- [ ] Check that workflows from first-time contributors need approval (Actions settings).
