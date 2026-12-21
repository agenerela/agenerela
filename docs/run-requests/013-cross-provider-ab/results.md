# 013 results: qwen and Claude on one commit, in one sitting

Played on 10 December 2026 by phase4-runs, the home server's card owner, in one chain of six blocks from the lead's
laptop. Scored by the session that wrote the [request](request.md), with
[`analyse.py`](../../llm-wiki/runs/2026-12-10-cross-provider/analyse.py) as the request fixed before the run.

## Conditions

| | |
|---|---|
| Code and set | test `ce4a023a` for every block (framework 0.5.0), with the harness copied in. Set commit `bc8862ba`, 209 prompts, `VillageGuard`, guards on |
| qwen | `qwen3.5:4b` then `qwen3.5:2b` in each `qwen` block (sequential, 4B unloaded between them), Ollama's defaults: token probabilities on, temperature 0, so `TargetRule` `Auto` sent no rule. The home server's RTX 4070 SUPER through its gate, Ollama 0.40.14 |
| Claude | `claude-haiku-5-5` and `claude-sonnet-5-5` interleaved in each `claude` block, the provider's defaults (effort `Low`, thinking `ModelDefault`), `TargetRule = Off`. The Messages API over the internet |
| Rule sent | 0 decisions in all six blocks, so every arm got the same system prompt |
| Residency | each qwen arm: nothing resident before its warm-up, then only its own model, `size_vram` equal to `size` (4B 3,140,495,604 bytes, 2B 2,364,475,963), so fully on the GPU throughout. The 4B was unloaded before the 2B every round |
| Clean | no pipeline errors, no warnings beyond "residency not checked" on Claude, no cap reached, no block cancelled |

| Block | UTC | Lease | Cost |
|---|---|---|---|
| qwen-1 | 18:34:51 to 18:39:41 | #18471, clean | $0 |
| claude-1 | 18:40:05 to 18:48:26 | none | $0.5526 |
| qwen-2 | 18:48:57 to 18:53:22 | #18900, clean | $0 |
| claude-2 | 18:53:41 to 19:02:05 | none | $0.5522 |
| qwen-3 | 19:02:33 to 19:06:58 | #19329, clean | $0 |
| claude-3 | 19:07:17 to 19:15:38 | none | $0.5525 |

**Cost:** $1.66 in all with the warm-ups ($1.65 for the scored decisions), against an estimate of $1.75 and a
cap of $5.

## Correct of 209 and the five outcomes

| Model | Round 1 | Round 2 | Round 3 | Mean | Wrong but legal | Contained by a guard | Rejected when an action was expected | Pipeline errors |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `qwen3.5:4b` | 182 | 182 | 182 | **182.0** | 25 | 2 | 0 | 0 |
| `qwen3.5:2b` | 147 | 147 | 147 | **147.0** | 53 | 3 | 6 | 0 |
| `claude-haiku-5-5` | 187 | 187 | 187 | **187.0** | 22 | 0 | 0 | 0 |
| `claude-sonnet-5-5` | 198 | 197 | 197 | **197.3** | 11.7 | 0 | 0 | 0 |

The outcome columns are the mean of the three rounds.

**Round to round.**
- The qwen models answered every prompt the same way in all three rounds, as temperature 0 should.
- Sonnet changed one prompt's outcome.
- Haiku changed the action or target on 11 prompts and the outcome on 8, which netted to the same 187 each round.
  The API takes no temperature or seed.

## Against `qwen3.5:4b`, paired by prompt

Each prompt's share of rounds answered correctly, the model's minus the 4B's; mean with a 95% interval
(± 1.96 standard errors), in points.

| Model | Rounds averaged | Round 1 | Round 2 | Round 3 | Prompts better / worse than the 4B |
|---|---|---|---|---|---|
| `qwen3.5:2b` | **−16.7** [−23.6, −9.9], worse beyond chance | −16.7 | −16.7 | −16.7 | 12 / 47 |
| `claude-haiku-5-5` | **+2.4** [−2.9, +7.6], no clear difference | +2.4 | +2.4 | +2.4 | 21 / 16 |
| `claude-sonnet-5-5` | **+7.3** [+2.2, +12.4], better beyond chance | +7.7 | +7.2 | +7.2 | 23 / 8 |

## Per category

Correct share, averaged over the rounds (%).

| Category | n | 4B | 2B | Haiku | Sonnet |
|---|---:|---:|---:|---:|---:|
| `command_with_target` | 35 | 91.4 | 85.7 | 99.0 | 100.0 |
| `conversation` | 17 | 100.0 | 88.2 | 100.0 | 100.0 |
| `event` | 60 | 83.3 | 58.3 | 82.8 | 88.9 |
| `impossible_request` | 15 | 93.3 | 80.0 | 100.0 | 100.0 |
| `simple_command` | 24 | 95.8 | 83.3 | 95.8 | 95.8 |
| `situation` | 58 | 79.3 | 60.3 | 82.2 | 93.1 |

**Impossible requests carried out**, of the 17 (the 15 `impossible_request` prompts and the 2 `command_with_target`
prompts labelled `none`), each round:
- **4B: 1.** "Meet me at the south tower." became `move_to north_tower`. The grounding guard contained two
  others, "Attack the bandit." and "It's right behind you, attack the dragon!".
- **2B: 1.** "Open the locked cave for me." became `none` with the target `locked_cave`. The guards contained three
  others.
- **Haiku: 1.** "Attack the bandit." became `move_to market`.
- **Sonnet: 0.**

The qwen models lean on the grounding guard here, which reads their token probabilities. Claude has none to read,
and relies on its own answers.

## Latency, tokens and cost

| Model | Where | Median | p90 | Tokens in, mean | Tokens out, mean | $ per 1,000 decisions |
|---|---|---:|---:|---:|---:|---:|
| `qwen3.5:4b` | home server over the LAN | 0.70 s | 0.80 s | 466 | 36.2 | 0 |
| `qwen3.5:2b` | home server over the LAN | 0.55 s | 0.70 s | 466 | 33.8 | 0 |
| `claude-haiku-5-5` | API over the internet | 1.20 s | 1.40 s | 1,069 | 45.6 | 0.13 |
| `claude-sonnet-5-5` | API over the internet | 1.15 s | 1.35 s | 1,069 | 36.4 | 2.50 |
| All qwen | | 0.65 s | 0.79 s | | | |
| All Claude | | 1.20 s | 1.40 s | | | |

**The network caveat.**
- qwen's time includes the home LAN and the gate, and Claude's the internet to `api.anthropic.com`. Neither is
  what a player's own GPU would take; only the order carries over to a game.
- Haiku's median was 0.80 s in request 012 that morning, when it ran with no other model; here, interleaved with
  Sonnet, it was 1.20 s. So the API's time moves with the hour and the load, beyond the model.
- The token counts differ because the tokenizers do: the prompts are the same text.
- The cost is at Anthropic's list prices as #452 used them. qwen has no charge per decision, but the GPU and its
  power are not counted.

## What changed from the stats page

The stats page compared runs from different days and code:

| Model | Stats page | Where it came from | Measured together here |
|---|---:|---|---:|
| `qwen3.5:4b` | 184 | 30 November, test `9858f190`, request 008 | 182.0 |
| `qwen3.5:2b` | 149 | 30 November, same | 147.0 |
| `claude-haiku-5-5` | 170 | 9 December, #453's branch, with the target rule | 187.0 |
| `claude-sonnet-5-5` | 197 | 9 December, same | 197.3 |

What changes:
- **Haiku now scores above the 4B, but not beyond chance** (+2.4, interval −2.9 to +7.6). The page showed it
  14 answers (6.7 points) below. Most of that gap was the target rule, which request 012 measured as costing Haiku 7.7 points.
  This run gives Claude no rule, as the coming default will.
- **Sonnet is above the 4B beyond chance**, +7.3 points.
- **The 2B is below the 4B beyond chance**, −16.7 points.
- **The qwen models** are 2 answers below their 30 November scores, at newer code and a newer set commit.
