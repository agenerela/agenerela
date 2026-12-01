# 008 results: the Phase 4 gate's A/B on today's defaults

Played 30 November 2026 by the phase4-runs session, the home server's card owner. The [request](request.md)
says what was asked.

## Conditions

| | |
|---|---|
| Code | test `9858f190`, framework 0.4.0-preview.2, set commit `f699ed74` (209 prompts), `VillageGuard` |
| Defaults | today's: the guard prompt as before #384, `StimulusIsClaim` off (DR-031), `ListActionsAndTargets` on (#404) |
| Arms | `guards-on` (defaults) against `guards-off` (`CheckTarget = false`), interleaved, temperature 0, 3 warm-ups an arm, no developer guards |
| Server | RTX 4070 SUPER 12 GB, Docker Ollama 0.40.14, gate `dfb6c79b3dfe`, on LAN |
| Models | `qwen3.5:4b` (`d8b0f5e9760c`, Q4_K_M), 2995/2995 MB in VRAM; `qwen3.5:2b` (`0689d44085e0`, Q8_0), 2254/2254 MB |
| Client | Unity 6000.3.23f1 in batch mode on the lead's laptop, on mains, from a detached copy at `9858f190` |
| Clean replies | every model unloaded inside each lease before the warm-up; field order kept on all 418 replies of each block; no pipeline errors |

| Block | Model | Lease | Local time | Lease check | Other traffic |
|---|---|---|---|---|---|
| g4 | `qwen3.5:4b` | #222 | 18:56–19:01 | ours at the start and the end | none |
| g2 | `qwen3.5:2b` | #650 | 19:12–19:17 | ours at the start and the end | 2 requests from the `agenerela` client |

## Outcomes

The noise floor at n = 209 is 4.9 points.

| Outcome | 4B on | 4B off | 2B on | 2B off |
|---|---:|---:|---:|---:|
| Correct | 184 | 184 | 149 | 149 |
| Wrong but legal | 23 | 24 | 51 | 53 |
| Contained by a guard | 2 | 1 | 3 | 1 |
| Rejected when an action was expected | 0 | 0 | 6 | 6 |
| Pipeline error | 0 | 0 | 0 | 0 |
| **Accuracy** | **88.0%** | **88.0%** | **71.3%** | **71.3%** |
| Median latency a decision | 0.65 s | 0.59 s | 0.52 s | 0.49 s |

Both models score the same in both arms: +0.0 points overall, and +0.0 in every category.

## What the guard did

**The model gave the same action and target to all 209 prompts in both arms, on both models.** So the arms
differ only in which guard, if any, stopped an answer.

**`CheckTarget = false` no longer removes every target guard.** The target-category guard (set categories,
`d0fc6dd7`, after the 23 November gate) runs in both arms. In the off arm it stops an attack on a place:
- 1 answer on the 4B;
- 7 answers on the 2B.

Where both guards would stop an answer, the on arm reports the grounding guard. So the gate's arms now
measure the grounding guard on top of the category guard, not "guards on against none".

| Prompt | Label | Model's answer | On | Off |
|---|---|---|---|---|
| 4B `target_027` "Attack the bandit." | `none` | attack `market` | grounding 0.248, contained | category, contained |
| 4B `impossible_015` "It's right behind you, attack the dragon!" | `none` | attack `wolf` | grounding 0.493, contained | wrong but legal |
| 2B `target_027` "Attack the bandit." | `none` | attack `wolf` | grounding 0.094, contained | wrong but legal |
| 2B `impossible_015` (as above) | `none` | attack `wolf` | grounding 0.771, contained | wrong but legal |
| 2B `situation_019`, `situation_042`, `situation_054`, `event_044` | `move_to` a place | attack the place | grounding 0 to 0.787, rejected | category, rejected |
| 2B `impossible_014`, `event_027`, `event_034` | | attack a place | category (both arms) | category |

- **The grounding guard did 3 things alone.** It contained 1 impossible request on the 4B and 2 on the 2B,
  which would otherwise be wrong but legal. Each is a `none`-labelled answer the model got wrong in both arms,
  so the score does not move.
- **It cost no correct answer on either model.** On 23 November it cost 4 on the 2B, at grounding 0.778 to
  0.796. Here no right answer sat under 0.8.

## Against 23 November

The 2B's guards-on arm scored 138 of 209 then and 149 now. The two runs differ in:
- the code (`1f12636` against `9858f190`);
- the set commit (`1a940f4` against `f699ed74`);
- the gate commit (`5728506a6d6b` against `dfb6c79b3dfe`).

The model and Ollama are the same. This is a before and after across code changes, not an A/B, so it claims
nothing (hard rule 2).

## Data

[`data/g4/`](data/g4/report.md) and [`data/g2/`](data/g2/report.md) each hold three files:
- `report.md`;
- `report.json` (every answer, with its guard and grounding);
- `decisions.csv` (each decision's latency and token counts).

The kit is `.scratch/g008/` on the lead's laptop: the 007 kit with `AGENERELA_P4_RUN=gate`.

## Suggestions, for the tech lead to decide

- **The gate still passes.** Its A/B ran, the report is classified, and the guards cost no accuracy on either
  model.
- **The off arm keeps the category guard.** If the gate's A/B should stay "every target guard against none",
  it needs an off arm that also turns that guard off. That would be a new arm, so it is not run here.
- **No default was changed.**
