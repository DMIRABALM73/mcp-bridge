import { createServer, type Server } from "node:http";
import type { AddressInfo } from "node:net";
import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { guardedLookup, openEngineRequest, type ResolveHost } from "../../../../src/infrastructure/endpoints/engine-connections/guarded-engine-http.js";

// FR-008-03, ADR 0017: the address is checked again when the connection opens; redirects are not followed.
let server: Server;
let port: number;
beforeAll(async () => {
  server = createServer((_, response) => response.writeHead(302, { location: "http://8.8.8.8/", connection: "close" }).end());
  await new Promise<void>((done) => server.listen(0, "127.0.0.1", done));
  port = (server.address() as AddressInfo).port;
});
afterAll(() => void server.close());

const answers = (...addresses: string[]): ResolveHost => (_, done) => done(null, addresses.map((address) => ({ address, family: 4 })));
const call = (resolve: ResolveHost) => openEngineRequest(new URL(`http://engine.internal:${port}/`), { method: "GET", resolve });

describe("guarded engine HTTP", () => {
  it("connects to an allowed address and returns a redirect without following it", async () => {
    const response = await call(answers("127.0.0.1"));
    response.resume();
    expect(response.statusCode).toBe(302);
  });

  it("refuses a name that resolves to a public address", async () => {
    await expect(call(answers("8.8.8.8"))).rejects.toThrow("this connection may use");
  });

  it("refuses a name when any one of its addresses is public", async () => {
    await expect(call(answers("127.0.0.1", "8.8.8.8"))).rejects.toThrow("this connection may use");
  });

  it("lets the opt-in through the lookup, but never to cloud metadata", async () => {
    const check = (address: string, allow: boolean) =>
      new Promise<boolean>((done) => guardedLookup(answers(address), allow)("engine.internal", {}, (error) => done(error === null)));
    expect(await Promise.all([check("8.8.8.8", false), check("8.8.8.8", true), check("169.254.169.254", true)])).toEqual([false, true, false]);
  });

  it("refuses public plain http outside development at connect time", async () => {
    const options = { method: "GET" as const, resolve: answers("8.8.8.8"), allowNonPrivateAddresses: true };
    await expect(openEngineRequest(new URL(`http://engine.example:${port}/`), options)).rejects.toThrow("this connection may use");
  });

  it("refuses a public IP literal, which never reaches DNS", async () => {
    await expect(openEngineRequest(new URL("http://8.8.8.8/"), { method: "GET" })).rejects.toThrow("this connection may use");
  });
});
