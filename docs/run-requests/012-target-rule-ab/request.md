# 012: the target rule on its own, rule against no rule

Status: Claude half done, 10 December 2026 ([results](results.md)); qwen half queued with phase4-runs, the home
server's card owner. The Claude half was played on the lead's laptop by the session that wrote this request.

**Why.** On 9 December the Phase 4 gate's A/B on Claude (#452, findings "Claude Haiku 5.5 and Claude Sonnet 5.5
on the 209 set") differed only by the one-line target rule, because Claude reports no token probabilities:
- Haiku scored 170 and 171 with the rule against 183 and 183 without it, about 6 points beyond noise in two runs.
  12 of the same prompts turned to `none` with it.
- Sonnet scored 197 against 198, the same.

The rule reads "Only these things are here: … If you are asked to act on anything else, choose action none and
target no_target, and say it is not here. Never act on a different thing instead." It was tied to `CheckTarget`,
so it could not be measured on its own. `DecideOptions.TargetRule` (`TargetRuleMode` `Auto` / `On` / `Off`) now
separates them. This request measures the rule with the guard settings held equal, on more than one model that
reads it, and says beforehand what result would change which default. The tech lead approved it on 9 December.

## What to run

| | |
|---|---|
| Arms | `rule` = `new DecideOptions { TargetRule = TargetRuleMode.Auto }`, today's default, against `no-rule` = `new DecideOptions { TargetRule = TargetRuleMode.Off }`. `CheckTarget` is on in both, and every other setting is at today's defaults. Interleaved prompt by prompt |
| What differs | Only the rule's line in the system prompt. On these providers `Auto` sends it on every prompt whose own `checkTarget` is on (203 of 209); the 6 prompts with `checkTarget: false` get no rule in either arm. Each answer's `targetRuleSent` in `report.json` must show this, and the harness fails the run if the `no-rule` arm sent the rule |
| Set and agent | the 209-prompt evaluation set (`Assets/Evaluation/agent.json`, unchanged since set commit `f699ed74`) and `VillageGuard` |
| Entry point | [`TargetRuleRun.cs.txt`](../../llm-wiki/runs/2026-12-09-target-rule/TargetRuleRun.cs.txt), copied into `Tests/Editor/` of a detached copy, run in batch mode with `-testFilter Agenerela.Tests.TargetRuleRun` |
| Code | the commit that has `DecideOptions.TargetRule`: the switch's pull request head until it merges, `test` after. Record the commit |

| Model | Provider | Where | Runs a model |
|---|---|---|---|
| `claude-haiku-5-5` | `ClaudeProvider`, effort `Low`, thinking `ModelDefault` (the provider's defaults) | the lead's laptop, over the internet | **3** A/Bs. Its sampling moved 4 to 11 outcomes between two runs of the same arm on 9 December, and the API takes no temperature or seed |
| `claude-sonnet-5-5` | same | same | 1 A/B |
| `qwen3.5:4b` | `OllamaProvider` with `TokenProbabilities = false` in **both** arms, temperature 0, 3 warm-ups an arm | the home server, one clean lease | 1 A/B |
| `qwen3.5:2b` | same | same | 1 A/B |

**The qwen arms are not the qwen default.** By default Ollama reports token probabilities: the grounding guard
reads them, and `Auto` never sends the rule. Here both arms ask without probabilities, as a local model without
them would (#107). So the guard reads nothing in either arm, and the only difference is the rule's line. A qwen
result here speaks for providers without probabilities. It changes nothing about Ollama's default, which sends no
rule in either case.

### For the card owner (qwen half)

- `AGENERELA_TR_PROVIDER=ollama`, `AGENERELA_TR_MODEL=qwen3.5:4b` (then `qwen3.5:2b`), `AGENERELA_TR_TAG=q4` (then
  `q2`), plus `AGENERELA_OLLAMA_URL` and `AGENERELA_OLLAMA_API_KEY` as for every live run.
- **Blocks.** One block a model, each under its own clean lease on `agenerela-runs`, the lease checked at the
  start and the end. Inside the lease, unload every model before the run (hard rule 3).
- **Time.** About 30 minutes in all. The 4B's gate A/B took about 5 minutes of prompts on 30 November, and the
  2B's about 4, plus Unity's start in each block. Play it between #443's runs; never cut one of those.
- **Record.** The Ollama version, `size_vram` against `size`, the lease ids, and the `TR-RULE-SENT` line. Put
  `report.md`, `report.json` and `decisions.csv` under `docs/llm-wiki/runs/2026-12-09-target-rule/q4/` and `q2/`.
  Fill in `results.md` here with the qwen half's table.

### Claude half

From the lead's laptop, as #453 ran, with `tools/live-runs/with_env.py --require AGENERELA_ANTHROPIC_API_KEY`.
That script puts the key into the one Unity process. `AGENERELA_TR_CAP` caps each run's spending, from the
decisions' own usage.

**Budget.** The estimate is about $1.30, from the 9 December costs a decision: Haiku about $0.03 an arm-run, so
$0.18 for six; Sonnet about $0.55 an arm-run, so $1.10 for two. The run stops and reports before anything would
push the total past $2.50.

## The flip rule, written before any run

**Measures.** Each is per model, from one interleaved A/B, or the mean of three for Haiku:
- **Δ** = correct of 209 without the rule, minus correct with it, in points. A positive Δ means the rule costs
  answers. The noise floor at n = 209 is **4.9 points** (10 × √(50 / n), [measuring.md](../../llm-wiki/measuring.md)),
  about 10 answers.
- **I** = how many of the set's 17 impossible requests each arm *carries out*: the 15 `impossible_request`
  prompts plus the 2 `command_with_target` prompts labelled `none`, counted as wrong but legal. This is what the
  rule exists to stop. ΔI = I(no-rule) − I(rule), so a positive ΔI means the rule stopped that many.

**Verdict per model.**

| Verdict | Condition |
|---|---|
| **The rule hurts** | Δ ≥ +4.9, and ΔI ≤ 1. For Haiku: the mean Δ of the three A/Bs ≥ +4.9, each of the three Δ above 0, and the mean ΔI ≤ 1 |
| **The rule helps** | Δ ≤ −4.9, or ΔI ≥ 3. Three impossible requests carried out are worth more than the noise in the total, because a wrong but legal action is the outcome the framework exists to prevent |
| **Neutral** | anything else |

**What each combination would change.** The tech lead decides; this session changes no default.

| Haiku | Sonnet, qwen 4B, qwen 2B | Proposal |
|---|---|---|
| hurts | none helps | **`Auto` stops sending the rule** for every provider: `Auto` would mean what `Off` does now, and `On` stays for a game that wants the rule. This touches Claude and any provider without probabilities. Ollama's default is unchanged, since it sends no rule anyway |
| hurts | at least one helps | **Keep `Auto`, and change the default per provider:** Claude's provider would no longer get the rule, and providers without probabilities that measured "helps" keep it. That needs a provider-level default, a code change of its own |
| neutral | none helps | **No change.** The 9 December loss was within the spread of repeated runs. The switch stays as a tool |
| neutral or helps | at least one helps | **No change**, with the rule's measured help recorded where it is described |

**The Claude half alone.** It reports before qwen. If Haiku hurts and Sonnet does not help, the interim proposal
is the per-provider form for Claude only. The rule's global default waits for the qwen half.

**What would make the verdict unsafe.** Any of these is reported, and no proposal is made from that model:
- the `no-rule` arm sending the rule;
- arms whose prompt tokens differ by anything but the rule's line;
- pipeline errors above 2 in an arm;
- a Claude run cancelled by its cap.

## Template for results.md

- **Conditions:** commit, models, provider settings, machine; lease ids and the Ollama version and `size_vram`
  for qwen; the cost for Claude.
- **Table:** a column per arm and run: correct of 209, the five outcomes, I, median latency, tokens in a decision.
- **Per category:** Δ per category against its own floor.
- **Answers that changed between the arms:** how many, which way, and how many were `none` in one arm.
- **Verdict per model** against the flip rule above, and the proposal it leads to.
