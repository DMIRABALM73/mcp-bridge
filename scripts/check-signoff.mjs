// Fails when a commit lacks a Developer Certificate of Origin sign-off by its own author (CONTRIBUTING.md).
// Usage: node scripts/check-signoff.mjs <base>..<head>
import { execFileSync } from "node:child_process";

const range = process.argv[2];
if (!/^[A-Za-z0-9_./-]+\.\.[A-Za-z0-9_./-]+$/.test(range ?? "")) {
  console.error("Usage: node scripts/check-signoff.mjs <base>..<head>");
  process.exit(2);
}

// NUL separates the fields and RS the commits, so commit messages cannot break the parsing.
const log = execFileSync("git", ["log", "--no-merges", "--format=%h%x00%ae%x00%s%x00%B%x1e", range, "--"]).toString();
const commits = log.split("\x1e").map((c) => c.trim()).filter(Boolean).map((c) => c.split("\0"));

const unsigned = commits.filter(([, authorEmail, , message]) => {
  const signers = [...message.matchAll(/^Signed-off-by: .+ <([^<>\s]+)>\s*$/gm)].map((m) => m[1].toLowerCase());
  return !signers.includes(authorEmail.toLowerCase());
});

for (const [hash, , subject] of unsigned) console.error(`No sign-off by the author: ${hash} ${subject}`);
if (unsigned.length) {
  console.error('Sign off with "git commit -s". For existing commits: "git rebase --signoff <base>".');
  process.exit(1);
}
console.log(`${commits.length} commit(s) signed off`);
