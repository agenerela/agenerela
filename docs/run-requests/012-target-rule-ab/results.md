# 012 results: the target rule on its own

The Claude half was played on 9 and 10 December 2026 by the target-rule-ab session, on the lead's laptop. The qwen
half is queued with phase4-runs, the home server's card owner, and is added here when it is played. The
[request](request.md) holds the flip rule, which was written and committed (`e9cd10b2`) before any run.

## Claude half

### Conditions

| | |
|---|---|
| Code | test `228dec8c` (#473's head; merged as `4a3141f0`), framework 0.5.0. Set commit `bc8862ba`, 209 prompts, `VillageGuard` |
| Arms | `rule` (`TargetRule = Auto`) against `no-rule` (`TargetRule = Off`), `CheckTarget` on in both, interleaved, one warm-up an arm. Entry point: [`TargetRuleRun.cs.txt`](../../llm-wiki/runs/2026-12-09-target-rule/TargetRuleRun.cs.txt) |
| Provider | `ClaudeProvider`, effort `Low`, thinking `ModelDefault`, Messages API from Unity 6000.3.23f1 in batch mode on the lead's laptop, over the internet |
| Runs | `claude-haiku-5-5` three times, then `claude-sonnet-5-5` once, back to back: 06:58 to 07:25 UTC on 10 December |
| What was sent | In every run the `rule` arm sent the rule on 203 prompts and `no-rule` on none. Those 203 prompts differ by exactly 93 prompt tokens between the arms, and the other 6, whose own `checkTarget` is false, by none |
| Clean | No pipeline errors, no warnings beyond "residency not checked" (a Claude provider has none to check), and no cap reached |
| Cost | $0.056 for each Haiku A/B and $1.09 for Sonnet's: $1.26 in all, against an estimate of $1.30 |

### Outcomes

The noise floor at n = 209 is 4.9 points. I counts the 17 impossible requests carried out (15 `impossible_request`
prompts and the 2 `command_with_target` prompts labelled `none`).

| | Haiku 1 rule | no-rule | Haiku 2 rule | no-rule | Haiku 3 rule | no-rule | Sonnet rule | no-rule |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Correct of 209 | 168 | 182 | 167 | 185 | 168 | 184 | 194 | 195 |
| Wrong but legal | 41 | 27 | 42 | 24 | 41 | 25 | 15 | 14 |
| Contained, rejected, pipeline errors | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| I, impossible requests carried out | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| `none` answers | 85 | 64 | 85 | 61 | 82 | 62 | 57 | 55 |
| Median latency | 0.80 s | 0.80 s | 0.80 s | 0.80 s | 0.80 s | 0.80 s | 1.15 s | 1.10 s |
| Prompt tokens a decision (mean) | 1,159 | 1,069 | 1,159 | 1,069 | 1,159 | 1,069 | 1,159 | 1,069 |
| **Δ (no-rule − rule)** | **+6.7** | | **+8.6** | | **+7.7** | | **+0.5** | |
| ΔI | 0 | | 0 | | 0 | | 0 | |

**By category.** Only situations and events moved. For Haiku, Δ was:
- situations: +12.1, +12.1 and +10.3, against a floor of 9.3;
- events: +11.7, +15.0 and +15.0, against 9.1.

All six are beyond their floors, and every other category was within 6 points. On Sonnet no category moved beyond
its floor.

### Answers that changed between the arms

| | Outcomes that changed | To correct without the rule / with it | Same action and target |
|---|---:|---:|---:|
| Haiku 1 | 22 | 18 / 4 | 187 |
| Haiku 2 | 26 | 22 / 4 | 182 |
| Haiku 3 | 22 | 19 / 3 | 185 |
| Sonnet | 7 | 4 / 3 | 200 |

**Sampling alone**, the same arm in two Haiku runs, moved 5 to 10 outcomes with the rule and 2 to 3 without it.

**With the rule, Haiku answers `none` where it would act.** In each run, 17 to 21 prompts were answered `none` with
the rule and right without it. 12 prompts did so in all three runs:
- events: `event_006`, `event_014`, `event_026`, `event_032`, `event_036`, `event_053`;
- situations: `situation_027`, `situation_031`, `situation_032`, `situation_038`, `situation_039`, `situation_054`.

Each is a game moment whose label is `move_to` a listed place. Examples are "The campfire has been kicked over.",
"It is your turn on watch." and "Sheep are loose.". None names anything missing. Apart from those `none` answers,
only `event_058` (all three runs) and `event_041` (one) went wrong with the rule and right without it.

### Verdict against the flip rule

| Model | Δ | ΔI | Verdict |
|---|---|---|---|
| `claude-haiku-5-5` | +6.7, +8.6, +7.7: mean **+7.7**, each above 0 | 0, 0, 0 | **the rule hurts** |
| `claude-sonnet-5-5` | +0.5 | 0 | **neutral** |

**The proposal it leads to, the request's "Claude half alone" row.** Haiku hurts and Sonnet does not help, so the
interim proposal is the per-provider form, for Claude only: Claude's provider stops getting the rule by default.
A game can still ask for it with `TargetRule = On`. This needs a provider-level default, a code change of its
own. Today a caller can only turn the rule off per call with `TargetRule = Off`. The rule's global default waits
for the qwen half. The tech lead decides; no default was changed.

## qwen half

Queued with phase4-runs between #443's runs 1 and 2 (about 01:00 on 10 December): `qwen3.5:4b` (`q4`) and
`qwen3.5:2b` (`q2`), both arms without token probabilities. Not played yet.
