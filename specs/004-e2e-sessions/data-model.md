# Data model: End-to-end sessions: sealing, rekey and resume

## BridgedSession (aggregate root, Channel; endpoint side)

| Field | Rule |
|---|---|
| Alias | `SessionAlias` from `SessionReady` |
| State | Handshaking -> Accepted -> Suspended (peer offline) -> Accepted (resumed) or Closed |
| ChannelName | set on accept, replaced on rekey |
| SendSeq / LastReceivedSeq | monotonically increasing |
| MessagesSinceRekey / BytesSinceRekey | per direction |
| KeysHeldUntil | set on suspend = now + resume window |

Methods: `Accept(channelName)`, `RecordSent(bytes)`, `RecordReceived(seq, bytes)` (gap or repeat -> `E2E_FAILED`), `NeedsRekey(limits)`, `Suspend(now, window)`, `Resume(peerLastSeq, now)` -> retransmit-from seq or `RESUME_REJECTED`.

Events: `SessionAccepted`, `SessionSuspended`, `SessionResumed`, `SessionRekeyed`, `SessionClosed`.

## ChannelName (value object)

`ChannelName.FromHandshakeHash(byte[32])` = `"EMCH-" + Base32(hash)[0..8]`.
