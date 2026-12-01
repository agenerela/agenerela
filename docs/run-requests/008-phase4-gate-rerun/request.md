# 008: the Phase 4 gate's A/B again, on today's defaults (#150)

Status: done, 30 November 2026 (phase4-runs, home server); [results](results.md)

**Why.** The tech lead asked for it before 0.5.0. Several defaults have changed since the gate's live A/B on
23 November (`1f12636`):
- the guard prompt went back to its wording before #384;
- the claim rule (DR-031) is off by default;
- the court prompt is trimmed.

This run repeats that A/B on `test` as it stands.

**What to run.** The gate's own A/B, unchanged, with no new arms:

| | |
|---|---|
| Arms | `guards-on` (the defaults) against `guards-off` (`CheckTarget = false`), interleaved prompt by prompt |
| Developer guards | none added, as before |
| Set and agent | the 209-prompt evaluation set (`Assets/Evaluation/agent.json`) and `VillageGuard`. The gate never used the interim 389-prompt set, so it is not run here |
| Models | `qwen3.5:4b`, then `qwen3.5:2b`. The gate ran only the 2B; the tech lead asked for both |
| Code | test `9858f190`. `Phase4Run.cs.txt`'s `gate` case ([`runs/2026-11-23-phase4/`](../../llm-wiki/runs/2026-11-23-phase4/README.md)), from Unity in batch mode |
| Machine | the home server (RTX 4070 SUPER), one clean lease a model on `agenerela-runs`, the lease checked at the start and the end |

**What to record.**
- The gate commit, the lease ids and the card.
- Both arms' outcomes, and the noise.
- Which answers the guard changed.
- A `findings.md` entry.

Never compare these results with another Ollama.
