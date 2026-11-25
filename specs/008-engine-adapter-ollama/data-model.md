# Data model: Ollama engine adapter, availability and cloud fallback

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
