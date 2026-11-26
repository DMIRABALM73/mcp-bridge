# Publication checklist

The repository is private. David decided on 2026-11-26 to make it public a few days later, once the code base is more stable and fewer items are open.

## Done

| Item | Result |
|---|---|
| License, `NOTICE`, third-party notices | Notices accepted by David on 2026-11-26 ([license scope](licensing/license-scope.md)) |
| Security policy, contribution guidelines, code of conduct | In place |
| Pattern scan of the history | 2026-11-26: no secrets in the 16 commits and 588 file versions reachable from GitHub's branches and pull request references. The only credential-like text is a made-up URL in the address test vectors |
| Sign-off check for pull requests from forks | `scripts/check-signoff.mjs`, CI job `signoff` |

## Before making it public

- [ ] **Scan the history with a dedicated secret scanner**, such as gitleaks. The scan above matched known formats only; it does not look for random-looking strings and would miss unknown formats.
- [ ] **Decide about commit identities.** Earlier commits carry the owner's personal commit email address, which becomes public. Changing it means rewriting history before publication.
- [ ] Repeat both scans on everything pushed since 2026-11-26.
- [ ] Review pull request text, comments and CI run logs, which also become public.
- [ ] Review open items: unticked tasks in `specs/` and the open questions in each spec.

## Right after making it public

Branch protection is not available for this private repository on its current GitHub plan, so apply it as soon as the repository is public.

- [ ] Protect `main` (run from the repository root):

  ```bash
  gh api -X PUT repos/{owner}/{repo}/branches/main/protection --input .github/branch-protection-main.json
  ```

  It requires a pull request and all CI checks, blocks force pushes and deletion, and applies to administrators too. It requires no approving review, because a single maintainer cannot approve their own pull request. Consider protecting `development` the same way, since contributions arrive there.
- [ ] Turn on private vulnerability reporting, which [SECURITY.md](../SECURITY.md) relies on.
- [ ] Turn on secret scanning and push protection in the repository's security settings.
- [ ] Check that workflows from first-time contributors need approval (Actions settings).
