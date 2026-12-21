# Phase 4 gate report (#150), 1 December 2026, final 3 December

Drafted on 1 December; the gate passed and Phase 4 closed on 3 December, once the lead settled the three splits
(findings, 3 December). Posted on #150.

## The build plan's four checks (§3, Phase 4 row)

| Check | State | Evidence |
|---|---|---|
| 200+ labelled prompts, each declaring its precondition state, covering game-triggered cases | **Done** | 209 prompts (#147), 118 of them game-triggered (56%); gate rules 1 and 2 pass on our set |
| The runner executes an A/B and writes a classified report | **Done** | Gate rules 3 and 4 pass; requests 008 and 008b below are the live runs |
| A second annotator labels a subset blind, and the agreement is reported | **Done, by DR-032** | The second pass is the AI-assisted review record, not blind. Figures below. Its three splits were settled on 3 December |
| The methodology checklist is in the wiki | **Done** | `docs/llm-wiki/measuring.md`; gate rule 6 passes |

## #150's definition of done

| Item | State | Evidence |
|---|---|---|
| `Phase4GateTests` passes with no model | **Done** | All ten tests pass in the headless EditMode suite of 1 December (2,121 passed, 0 failed, 30 skipped), rule 5 on our set included. Rule 5 first failed on its pair check: the largest pair, Maxim and the AI record, shares 58. The tech lead then aligned it with #148's wording (DR-032, "Rule 5"): 60+ prompts with two answers (73 here) and a kappa for every pair. Its new kappa check was switched off once and the fixture that guards it failed |
| Prove the gate can fail | **Done** | #416: each of the six rules was switched off in turn on a throwaway worktree and failed with its own message |
| One live A/B over the whole set, guards on against guards off, `qwen3.5:2b`, recorded in `findings.md` with its report | **Done** | First on 23 November (`runs/2026-11-23-phase4/gate/`). Requests 008 and 008b repeated it on today's defaults, on both models (below) |
| AGENTS.md "Current state", the build plan's Phase 4 row and the root CHANGELOG say what it proved | **Done** | In the commit that closed the phase, 3 December |

## The classified A/B (requests 008 and 008b)

The 209 set (set commit `f699ed74`), `VillageGuard`, interleaved, temperature 0, on the home server (RTX 4070
SUPER, Docker Ollama 0.40.14), one clean lease per model, every model unloaded first. The noise floor at
n = 209 is 4.9 points.

| Request 008b, 1 December: all guards on against none | 4B on | 4B none | 2B on | 2B none |
|---|---:|---:|---:|---:|
| Correct | 184 | 184 | 149 | 149 |
| Wrong but legal | 23 | 25 | 51 | 60 |
| Contained by a guard | 2 | 0 | 3 | 0 |
| Rejected when an action was expected | 0 | 0 | 6 | 0 |
| Pipeline error | 0 | 0 | 0 | 0 |

- **Accuracy:** 88.0% against 88.0% on the 4B, and 71.3% against 71.3% on the 2B. The difference is +0.0
  points overall and in every category, within noise.
- **The model gave the same answer to all 209 prompts in both arms**, on both models, so the arms differ only
  in what the guards did with an answer.
- **The guards stopped 2 answers on the 4B and 9 on the 2B, and every one was wrong.** None of them reached a
  handler. The guards cost no correct answer.
- **Request 008** (30 November, guards on against `CheckTarget = false`) gave the same correct counts: 184/184
  and 149/149. Its off arm kept the target-category guard, which is why 008b was run.
- Results: `docs/run-requests/008-phase4-gate-rerun/results.md`, `docs/run-requests/008b-phase4-gate-no-guards/results.md`;
  findings, 30 November and 1 December.

## Agreement (#148, DR-032)

| Pair | Comparable | Same | Raw | Cohen's kappa |
|---|---:|---:|---:|---:|
| Maxim / AI record, reviewed | 58 | 55 | 94.83% | 0.9310 |
| Yevhen / AI record, reviewed | 15 | 15 | 100.00% | 1.0000 |
| Maxim / AI-Codex, original | 58 | 53 | 91.38% | 0.8825 |
| Yevhen / AI-Codex, original | 15 | 15 | 100.00% | 1.0000 |

- **Excluded:** Yevhen's three open choices, so 73 of the 76 cohort prompts are comparable.
- **Not blind.** The reviewed row counts two answers that Tigran changed to Maxim's after seeing them.
- **Settled 3 December** by the lead (findings): `event_005` now expects `none`; `situation_001` and `situation_009`
  are retired as ambiguous and rewritten as `situation_059` and `situation_060`. The A/B above was scored on the
  labels before this and is not rescored.
- **Two blind AI passes over all 209**, 3 December (findings): Claude Opus 5.5 agrees with the set on 203 (kappa
  0.968) and with the AI record on 73 of 76; Claude Sonnet 5.5 on 197 (kappa 0.935) and 71 of 76. They are AI
  annotators and do not replace a person's blind pass.
- Script: `docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py`. Findings, 1 December.

## What #150 still lacks

Nothing. The phase closed on 3 December. Still open beside it, and not part of the gate: the A/B runs it makes
possible (#151), and a person's blind pass to replace the AI record as #148's figure (DR-032).
