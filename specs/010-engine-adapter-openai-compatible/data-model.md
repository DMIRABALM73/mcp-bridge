# Data model: OpenAI-compatible engine plugins

This feature adds no types. It uses `EngineConnection`, `EnginePluginSpec`, `DispatchPolicy`, `Availability` and `Job` from [spec 008's data model](../008-llm-engine-adapter/data-model.md).

What it adds is data and one driver:

| Item | Where |
|---|---|
| `openai-compatible` driver (server-sent events) | built in, both stacks |
| Baseline plugin spec | `plugins/engines/openai-compatible.json` |
| One plugin spec per client that differs from the baseline | `plugins/engines/` |
