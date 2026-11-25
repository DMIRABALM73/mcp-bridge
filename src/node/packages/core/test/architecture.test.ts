import { readdirSync, readFileSync, statSync } from "node:fs";
import { join } from "node:path";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";

// Constitution V and VI for the Node stack: layers point inward, domain contexts stay isolated.
const src = fileURLToPath(new URL("../src", import.meta.url));
const files = (dir: string): string[] =>
  readdirSync(dir).flatMap((f) => (statSync(join(dir, f)).isDirectory() ? files(join(dir, f)) : f.endsWith(".ts") ? [join(dir, f)] : []));
const imports = (file: string) => [...readFileSync(file, "utf8").matchAll(/from\s+"([^"]+)"/g)].map((m) => m[1]!);

describe("architecture", () => {
  it("domain has no Node, application or infrastructure imports", () => {
    for (const f of files(join(src, "domain"))) {
      for (const i of imports(f)) {
        expect(i.startsWith("node:") || i.includes("/application/") || i.includes("/infrastructure/"), `${f} imports ${i}`).toBe(false);
      }
    }
  });

  it("application does not import infrastructure", () => {
    for (const f of files(join(src, "application"))) {
      for (const i of imports(f)) expect(i.includes("/infrastructure/"), `${f} imports ${i}`).toBe(false);
    }
  });

  it("domain contexts do not import each other (except channel -> messaging)", () => {
    const contexts = ["trust", "channel", "messaging", "endpoints", "operations"];
    for (const ctx of contexts) {
      for (const f of files(join(src, "domain", ctx))) {
        for (const i of imports(f)) {
          for (const other of contexts) {
            if (other === ctx || (ctx === "channel" && other === "messaging")) continue;
            expect(i.includes(`/${other}/`), `${f} imports ${i}`).toBe(false);
          }
        }
      }
    }
  });
});
