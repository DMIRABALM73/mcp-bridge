# WebSocket binding (spec 003, US4; M3)

One WebSocket per node; each binary message is one `Frame`; multiplexed by `stream_id` with per-stream credit.
Listener path `/mcpbridge` on the site's normal HTTPS port (shared or managed hosting). Heartbeat 15 s.
