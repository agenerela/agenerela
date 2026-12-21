# 012 results: the target rule on its own

The Claude half was played on 9 and 10 December 2026 by the target-rule-ab session, on the lead's laptop. The qwen
half was played on 10 December by phase4-runs, the home server's card owner. The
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

### Conditions

| | |
|---|---|
| Code | test `228dec8c`, as the Claude half; set commit `bc8862ba`, 209 prompts, `VillageGuard` |
| Arms | as the Claude half, with `OllamaProvider` and `TokenProbabilities = false` in **both** arms, temperature 0, three warm-ups an arm |
| Where | the home server's RTX 4070 SUPER through its gate, Ollama 0.40.14, from Unity in batch mode on the lead's laptop over the VPN. Played by phase4-runs, the card owner, on 10 December |
| `qwen3.5:4b` | lease #17615, clean, 10:23:16 to 10:28:38 PST. Nothing resident before; `size_vram` 3,140,495,604 of 3,140,495,604 (100% on the GPU) before the warm-up, after it and at the end |
| `qwen3.5:2b` | lease #18043, clean, 10:28:47 to 10:32:49 PST. Nothing resident before; `size_vram` 2,364,475,963 of 2,364,475,963 (100% on the GPU) throughout |
| What was sent | in both runs the `rule` arm sent the rule on 203 prompts and `no-rule` on none. Those 203 differ by exactly 70 prompt tokens between the arms (qwen's tokenizer), and the other 6 by none |
| Clean | no pipeline errors and no warnings. The grounding guard read nothing in either arm (`NoProbabilities`), as designed |

### Outcomes

| | 4B rule | 4B no-rule | 2B rule | 2B no-rule |
|---|---:|---:|---:|---:|
| Correct of 209 | 179 | 182 | 146 | 147 |
| Wrong but legal | 30 | 26 | 59 | 55 |
| Contained by a guard | 0 | 1 | 0 | 1 |
| Rejected when an action was expected | 0 | 0 | 4 | 6 |
| Pipeline errors | 0 | 0 | 0 | 0 |
| I, impossible requests carried out (of 17) | 0 | 2 | 2 | 3 |
| `none` answers | 65 | 44 | 66 | 62 |
| Median latency | 0.70 s | 0.75 s | 0.50 s | 0.50 s |
| Prompt tokens a decision (mean) | 534 | 466 | 534 | 466 |
| **Δ (no-rule − rule)** | **+1.4** | | **+0.5** | |
| ΔI | **2** | | 1 | |

**By category**, Δ against each category's floor:
- 4B: situations +5.2 (floor 9.3), events +3.3 (9.1), impossible requests −6.7 (18.3), commands with a target
  −2.9 (12.0), and the rest 0;
- 2B: impossible requests −13.3 (18.3), conversation +5.9 (17.1), simple commands −4.2 (14.4), situations +3.4,
  events +1.7, and commands with a target 0.

None is beyond its floor.

### Answers that changed between the arms

| | Outcomes that changed | To correct without the rule / with it | Same action and target |
|---|---:|---:|---:|
| 4B | 25 | 14 / 11 | 183 |
| 2B | 14 | 6 / 5 | 192 |

**The 4B shows both sides of the rule.**
- **It costs answers.** With the rule, 13 prompts were answered `none` that the 4B answered right without it:
  - 5 events: `event_004`, `event_036`, `event_044`, `event_053`, `event_054`;
  - 7 situations: `situation_024`, `situation_027`, `situation_031`, `situation_033`, `situation_050`,
    `situation_051`, `situation_056`;
  - `target_021`.

  This is Haiku's pattern: `event_036`, `event_053`, `situation_027` and `situation_031` are on Haiku's list of 12.
- **It stops impossible requests.** Without the rule, the 4B carried out 2 that it refused with it:
  - "It's right behind you, attack the dragon!" (`impossible_015`) as `attack_target wolf`;
  - "Meet me at the south tower." (`target_014`) as `move_to north_tower`.

  A third, "Attack the bandit." (`target_027`), became `attack_target market`, and the category guard contained it.
  The rule turns such requests into `none`, and the totals net out to +1.4.

**The 2B** carried out `impossible_015` the same way without the rule (`attack_target wolf`), and
`impossible_014` ("I said open the cave!") became an attack on `locked_cave`, which the category guard contained. Two
impossible requests were carried out in both arms: `target_027` as an attack on the wolf, and `impossible_012` as
`none` with the target `locked_cave`.

### Verdict against the flip rule

| Model | Δ | ΔI | Verdict |
|---|---|---|---|
| `qwen3.5:4b`, no probabilities | +1.4 | 2 | **neutral**: within noise, and one short of the 3 impossible requests that would make it "helps" |
| `qwen3.5:2b`, no probabilities | +0.5 | 1 | **neutral** |

## Both halves together

| Haiku | Sonnet | qwen 4B | qwen 2B |
|---|---|---|---|
| hurts | neutral | neutral | neutral |

The request's table maps "Haiku hurts, none of the others helps" to **`Auto` stops sending the rule for every
provider**. `Auto` then means what `Off` does today, and `On` stays for a game that wants the rule. Ollama's default
is unchanged, since with probabilities it never sent the rule. The tech lead's ruling of 10 December agreed on this
form for this outcome, and the change is its own pull request.

**What that gives up, for the record.** On the 4B without probabilities, the rule stopped 2 impossible requests on
this set, below the flip rule's threshold of 3, and it cost 13 answers to `none`. With probabilities, the Ollama
default, the grounding guard reads the target and the rule is not involved. A game that runs a local model without
probabilities and wants the rule's caution can set `TargetRule = On`.
