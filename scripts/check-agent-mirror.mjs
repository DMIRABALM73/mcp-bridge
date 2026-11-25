#!/usr/bin/env node
// Checks that Claude Code files and their GitHub Copilot mirrors have the same body.
// Frontmatter may differ (each tool has its own keys); the text after it must match.
import { readFileSync, readdirSync, existsSync } from "node:fs";
import { join, dirname } from "node:path";
import { fileURLToPath } from "node:url";

const root = join(dirname(fileURLToPath(import.meta.url)), "..");
const body = (p) => readFileSync(join(root, p), "utf8").replace(/^---\n[\s\S]*?\n---\n\n?/, "").trim();

const pairs = [
  ["CLAUDE.md", ".github/copilot-instructions.md"],
  ["src/dotnet/CLAUDE.md", ".github/instructions/dotnet.instructions.md"],
  ["src/node/CLAUDE.md", ".github/instructions/node.instructions.md"],
  ["proto/CLAUDE.md", ".github/instructions/proto.instructions.md"],
  ["specs/CLAUDE.md", ".github/instructions/specs.instructions.md"],
];
for (const f of readdirSync(join(root, ".claude/commands"))) {
  pairs.push([`.claude/commands/${f}`, `.github/prompts/${f.replace(/\.md$/, ".prompt.md")}`]);
}
for (const f of readdirSync(join(root, ".claude/agents"))) {
  pairs.push([`.claude/agents/${f}`, `.github/agents/${f.replace(/\.md$/, ".agent.md")}`]);
}

let failed = 0;
for (const [a, b] of pairs) {
  if (!existsSync(join(root, b))) { console.error(`missing mirror: ${b} (for ${a})`); failed++; continue; }
  if (body(a) !== body(b)) { console.error(`out of sync: ${a} <-> ${b}`); failed++; }
}
console.log(failed ? `${failed} mirror problem(s)` : `${pairs.length} mirrored pairs in sync`);
process.exit(failed ? 1 : 0);
