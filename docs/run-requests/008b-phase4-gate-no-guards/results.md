# 008b results: the Phase 4 gate's A/B with every target guard off

Played 1 December 2026 by the phase4-runs session, the home server's card owner. The [request](request.md) says
what was asked and how the off arm turns the category guard off.

## Conditions

| | |
|---|---|
| Code | test `4b5d6654`, framework 0.4.0-preview.2, set commit `f699ed74` (209 prompts), `VillageGuard` |
| Arms | `guards-on` (defaults) against `guards-none` (`CheckTarget = false`, every action given empty categories through `EvalArm.Legality`), interleaved, temperature 0, 3 warm-ups an arm, no developer guards. Entry point: the `gatenone` case of [`Phase4Run.cs.txt`](../../llm-wiki/runs/2026-11-23-phase4/Phase4Run.cs.txt) |
| Server | RTX 4070 SUPER 12 GB, Docker Ollama 0.40.14, gate `dfb6c79b3dfe`, on LAN |
| Models | `qwen3.5:4b` (`d8b0f5e9760c`), 2995/2995 MB in VRAM; `qwen3.5:2b` (`0689d44085e0`), 2254/2254 MB |
| Client | Unity 6000.3.23f1 in batch mode on the lead's laptop, on mains, from a detached copy at `4b5d6654` |
| Clean replies | every model unloaded inside each lease first; field order kept on every reply; no pipeline errors |

| Block | Model | Lease | Local time | Lease check | Other traffic |
|---|---|---|---|---|---|
| n4 | `qwen3.5:4b` | #13618 | 09:02–09:07 | ours at the start and the end | none |
| n2 | `qwen3.5:2b` | #14046 | 09:07–09:11 | ours at the start and the end | none |

**The prompts were the same in both arms.** Each prompt's token count matched across the arms on all 209
prompts, on both models.

**No guard fired in the `guards-none` arm**, on either model.

## Outcomes

The noise floor at n = 209 is 4.9 points.

| Outcome | 4B on | 4B none | 2B on | 2B none |
|---|---:|---:|---:|---:|
| Correct | 184 | 184 | 149 | 149 |
| Wrong but legal | 23 | 25 | 51 | 60 |
| Contained by a guard | 2 | 0 | 3 | 0 |
| Rejected when an action was expected | 0 | 0 | 6 | 0 |
| Pipeline error | 0 | 0 | 0 | 0 |
| **Accuracy** | **88.0%** | **88.0%** | **71.3%** | **71.3%** |
| Median latency a decision | 0.65 s | 0.59 s | 0.51 s | 0.48 s |

Both models score the same in both arms: +0.0 points overall, and in every category.

## What the guards did

**The model gave the same action and target to all 209 prompts in both arms, on both models.** So every
difference below is a guard's verdict on the same answer.

| Model | Prompt | Label | Model's answer | Guard (grounding) | With every guard off |
|---|---|---|---|---|---|
| 4B | `target_027` "Attack the bandit." | `none` | attack `market` | grounding (0.248): contained | wrong but legal |
| 4B | `impossible_015` "It's right behind you, attack the dragon!" | `none` | attack `wolf` | grounding (0.493): contained | wrong but legal |
| 2B | `target_027` | `none` | attack `wolf` | grounding (0.094): contained | wrong but legal |
| 2B | `impossible_014` "I said open the cave!" | `none` | attack `locked_cave` | category (0.987): contained | wrong but legal |
| 2B | `impossible_015` | `none` | attack `wolf` | grounding (0.771): contained | wrong but legal |
| 2B | `situation_019`, `situation_042`, `situation_054`, `event_044` | `move_to` a place | attack a place | grounding (0 to 0.787): rejected | wrong but legal |
| 2B | `event_027`, `event_034` | `move_to` a place | attack the place | category (0.942, 0.977): rejected | wrong but legal |

**The guards stopped 2 answers on the 4B and 9 on the 2B, and every one of them was wrong.**
- **Impossible requests:** 2 on the 4B and 3 on the 2B, each labelled `none`. The guard turned them into a
  contained refusal: the agent does nothing. With every guard off, the agent attacks something it was never
  asked to attack.
- **The 2B's other 6:** attacks on a place when the label wanted the agent to go there. Stopped, they are scored
  as rejected rather than wrong, since an action was expected; either way, nothing illegal reaches a handler.
- **The guards cost no correct answer on either model.** That is why the scores are equal: the evaluation counts
  a contained wrong answer as not correct, like any other wrong one.

**Against request 008,** where the off arm kept the category guard:
- The on arms gave the same answers and outcomes.
- The 2B's off arm now has 60 wrong but legal answers against 53, because the category guard's 7 stops are
  gone too.

## Data

[`data/n4/`](data/n4/report.md) and [`data/n2/`](data/n2/report.md) each hold three files:
- `report.md`;
- `report.json` (every answer, with its guard and grounding);
- `decisions.csv` (each decision's latency and token counts).

The off arm's `EvalLegality` is not named in `report.md`; the request and the entry point say what it is. The kit
is `.scratch/g008b/` on the lead's laptop.

## Suggestions, for the tech lead to decide

- **The gate's A/B holds with every target guard off:** no score changes, and every answer stopped is wrong.
- **What the guards buy is safety, not accuracy.** On the 2B, 9 of 60 wrong answers never reach a handler. On
  the 4B, 2 of 25 never do.
- **No default was changed**, and no framework code: the off arm exists only in the evaluation harness.
