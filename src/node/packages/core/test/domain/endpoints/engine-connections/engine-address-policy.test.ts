import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { describe, expect, it } from "vitest";
import { isAllowedEngineAddress, parseEngineUrl } from "../../../../src/domain/endpoints/engine-connections/engine-address-policy.js";

// FR-008-03, ADR 0017: the vectors shared with the C# stack.
const file = fileURLToPath(new URL("../../../../../../../../testvectors/engine/address-policy.json", import.meta.url));
type Lists = { allowed: string[]; optInOnly: string[]; never: string[] };
const vectors = JSON.parse(readFileSync(file, "utf8")) as Lists & {
  urls: Lists & { plainHttpNeedsDevelopment: string[] };
  plainHttp: { localNetwork: string[]; needsDevelopment: string[] };
};
const verdicts = (address: string) => [isAllowedEngineAddress(address), isAllowedEngineAddress(address, true)];
const urlVerdicts = (url: string) => [parseEngineUrl(url).ok, parseEngineUrl(url, true).ok];

describe("engine address policy", () => {
  it.each(vectors.allowed)("allows %s", (address) => expect(verdicts(address)).toEqual([true, true]));
  it.each(vectors.optInOnly)("allows %s only with the opt-in", (address) => expect(verdicts(address)).toEqual([false, true]));
  it.each(vectors.never)("refuses %s even with the opt-in", (address) => expect(verdicts(address)).toEqual([false, false]));
  it.each(vectors.urls.allowed)("accepts the URL %s", (url) => expect(urlVerdicts(url)).toEqual([true, true]));
  it.each(vectors.urls.optInOnly)("accepts the URL %s only with the opt-in", (url) => expect(urlVerdicts(url)).toEqual([false, true]));
  it.each(vectors.urls.never)("refuses the URL '%s' even with the opt-in", (url) => expect(urlVerdicts(url)).toEqual([false, false]));
  it.each(vectors.plainHttp.localNetwork)("lets plain http reach %s", (address) =>
    expect(isAllowedEngineAddress(address, true, true)).toBe(true));
  it.each(vectors.plainHttp.needsDevelopment)("keeps plain http away from %s outside development", (address) =>
    expect([isAllowedEngineAddress(address, true, true), isAllowedEngineAddress(address, true)]).toEqual([false, true]));
  it.each(vectors.urls.plainHttpNeedsDevelopment)("needs development and the opt-in for %s", (url) => {
    expect(parseEngineUrl(url, true)).toMatchObject({ ok: false, error: { code: "engine.transport" } });
    expect([parseEngineUrl(url, true, true).ok, parseEngineUrl(url, false, true).ok]).toEqual([true, false]);
  });
  it("judges an IPv4 address written as one number by the address it means", () => {
    expect(parseEngineUrl("http://2130706433:8000").ok).toBe(true); // 127.0.0.1
    expect(parseEngineUrl("http://134744072:8000").ok).toBe(false); // 8.8.8.8
  });
});
