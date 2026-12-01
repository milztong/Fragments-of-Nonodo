# Local campaign AI worker

This loopback-only service composes roguelike campaign graphs. It never receives
or creates combat values. Unity supplies allowlists of trusted encounter and
reward-template IDs, and `CampaignDraftCompiler` validates every returned draft.

For the first model profile, the worker creates a valid slot skeleton with controlled
diamond branches for the requested campaign length. Every branch pairs a normal safe
battle with an elite risk battle that grants one automatic trusted victory reward.
The model themes every slot and selects only from that slot's encounter or reward allowlist.
IDs, links, node roles, risk/reward structure and reward-slot
IDs are compiled deterministically. This keeps a small local model useful without
letting it invent or break graph structure. Free model-authored topology remains a
later, separately validated schema version.

## Safe smoke test

The deterministic engine exercises the complete HTTP contract without a model:

```powershell
python -m services.campaign_ai_worker --engine template
```

It listens on `http://127.0.0.1:8766`.

## First open-weight model

The initial local model profile is `qwen3:4b` through Ollama. The quantized model
is small enough for the project's 8 GB GPU target, is multilingual, and keeps the
runtime behind a replaceable HTTP adapter.

After Ollama and the model are installed:

```powershell
ollama pull qwen3:4b
python -m services.campaign_ai_worker --engine ollama --model qwen3:4b
```

Ollama remains a worker implementation detail. Unity only knows the versioned
campaign JSON contract and can later use another local runtime unchanged.

## Endpoints

- `GET /health`
- `POST /v1/campaigns/generate`
- `POST /v1/campaigns/repair`

The repair endpoint is invoked at most once by the C# workflow. If generation is
still invalid or the model is unavailable, the game uses its validated static
fallback campaign.
