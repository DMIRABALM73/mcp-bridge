# Data model: LLM engine adapter, availability and cloud fallback

## EngineConnection (value object, Endpoints)

One engine instance: id, plugin spec id, engine URL (ADR 0017), listed models, enabled tools, limits, tuned parameter defaults, `allowNonPrivateAddresses` (default `false`). It also lists its start-up warnings.

## EnginePluginSpec (value object, Endpoints)

Id, label, driver id, abort support, operations (relative path and reply mapping) and parameters (target field, type, bounds, default, tools, caller-settable). It validates itself, checks a connection, and resolves neutral options into engine fields.

Parameter precedence: caller value, then connection default, then spec default. A value is never above a connection cap. An output cap is sent even when nothing else sets it.

Error codes: `engine.url`, `engine.address`, `engine.spec`, `engine.connection`, `engine.plugin`, `engine.driver`, `engine.tool`, `engine.model`, `engine.arguments`, `engine.parameter`, `engine.limit`, `engine.reply`. Their mapping to protocol error codes belongs to T008-003.

## DispatchPolicy (aggregate root, Endpoints)

`Decide(job, availability) -> RunLocal | RunCloud | FailOffline`.

| Availability | Fallback | localOnly | Result |
|---|---|---|---|
| Online | any | any | RunLocal |
| Offline | enabled | false | RunCloud |
| Offline | enabled | true | FailOffline |
| Offline | disabled | any | FailOffline |

`OnInterrupted(job)`: if not localOnly, fallback enabled and attempts < 2 -> RunCloud, else Fail.

## Availability (value object)

Online or Offline with since; set by `EndpointRegistered` / `EndpointOffline` events from Channel.

## Job (aggregate root, site side)

States: queued -> running -> done | failed | offline; `source` set when running.
