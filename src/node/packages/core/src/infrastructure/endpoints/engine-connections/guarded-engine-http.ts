import { lookup } from "node:dns";
import { Agent as HttpAgent, request as httpRequest, type IncomingMessage } from "node:http";
import { Agent as HttpsAgent, request as httpsRequest } from "node:https";
import type { LookupFunction } from "node:net";
import { bareHost, isAllowedEngineAddress, parseEngineUrl, requiresLocalNetwork } from "../../../domain/endpoints/engine-connections/engine-address-policy.js";

export type ResolveHost = (host: string, done: (error: Error | null, addresses: { address: string; family: number }[]) => void) => void;

const systemResolve: ResolveHost = (host, done) => lookup(host, { all: true }, done);

/**
 * A DNS lookup that refuses a host unless every address is allowed (ADR 0017). The socket connects to the
 * addresses returned here, so a second, different DNS answer cannot redirect it (DNS rebinding).
 */
export function guardedLookup(resolve: ResolveHost = systemResolve, allowNonPrivate = false, requireLocalNetwork = false): LookupFunction {
  return (hostname, options, callback) => {
    resolve(hostname, (error, addresses) => {
      const refused = error ?? (addresses.length > 0 && addresses.every((a) => isAllowedEngineAddress(a.address, allowNonPrivate, requireLocalNetwork))
        ? null
        : new Error(`'${hostname}' does not resolve only to addresses this connection may use.`));
      if (refused) callback(refused, "", 0);
      else if (options.all) callback(null, addresses);
      else callback(null, addresses[0]!.address, addresses[0]!.family);
    });
  };
}

/**
 * The only way to call an engine. node:http never follows redirects, and a private agent keeps
 * environment proxy settings out of the path.
 */
export function openEngineRequest(
  url: URL,
  options: { method: "GET" | "POST"; body?: string; signal?: AbortSignal; resolve?: ResolveHost; allowNonPrivateAddresses?: boolean; development?: boolean },
): Promise<IncomingMessage> {
  // IP literals skip DNS lookup, so the URL is checked here as well.
  const allow = options.allowNonPrivateAddresses === true;
  const development = options.development === true;
  const checked = parseEngineUrl(url.href, allow, development);
  if (!checked.ok) return Promise.reject(new Error(checked.error.message));
  const secure = url.protocol === "https:";
  return new Promise((done, failed) => {
    const request = (secure ? httpsRequest : httpRequest)(
      {
        protocol: url.protocol,
        host: bareHost(url),
        port: url.port || (secure ? 443 : 80),
        path: url.pathname,
        method: options.method,
        headers: options.body === undefined ? {} : { "content-type": "application/json" },
        agent: secure ? new HttpsAgent() : new HttpAgent(),
        lookup: guardedLookup(options.resolve, allow, requiresLocalNetwork(url.protocol, development)),
        ...(options.signal && { signal: options.signal }),
      },
      done,
    );
    request.on("error", failed);
    request.end(options.body);
  });
}
