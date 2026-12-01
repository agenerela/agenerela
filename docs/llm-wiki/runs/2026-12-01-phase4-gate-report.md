# Phase 4 gate report (#150), draft of 1 December 2026

A draft for the tech lead to check and post on #150. It closes nothing by itself. Phase 4 is due
7 December.

## The build plan's four checks (§3, Phase 4 row)

| Check | State | Evidence |
|---|---|---|
| 200+ labelled prompts, each declaring its precondition state, covering game-triggered cases | **Done** | 209 prompts (#147), 118 of them game-triggered (56%); gate rules 1 and 2 pass on our set |
| The runner executes an A/B and writes a classified report | **Done** | Gate rules 3 and 4 pass; requests 008 and 008b below are the live runs |
| A second annotator labels a subset blind, and the agreement is reported | **Done in part, by DR-032** | The second pass is the AI-assisted review record, not blind. Figures below. Three splits are not settled yet, and gate rule 5 is still ignored |
| The methodology checklist is in the wiki | **Done** | `docs/llm-wiki/measuring.md`; gate rule 6 passes |

## #150's definition of done

| Item | State | Evidence |
|---|---|---|
| `Phase4GateTests` passes with no model | **Not yet: rule 5** | Headless EditMode suite, 1 December, on this branch with rule 5's `[Ignore]` removed: 2,118 passed, 1 failed, 30 skipped. The one failure is rule 5's pair check: "no pair of annotators answered 60 prompts in common with a Cohen's kappa". 73 prompts have two answers, so the rule's first check (60+) passes, but the largest pair, Maxim and the AI record, shares 58 and Yevhen and the record share 15. The `[Ignore]` stays, with that reason |
| Prove the gate can fail | **Done** | #416: each of the six rules was switched off in turn on a throwaway worktree and failed with its own message |
| One live A/B over the whole set, guards on against guards off, `qwen3.5:2b`, recorded in `findings.md` with its report | **Done** | First on 23 November (`runs/2026-11-23-phase4/gate/`). Requests 008 and 008b repeated it on today's defaults, on both models (below) |
| AGENTS.md "Current state", the build plan's Phase 4 row and the root CHANGELOG say what it proved | **Not yet** | This is written when the phase closes, in the pull request that closes it |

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
- **Still open:** `situation_001`, `situation_009` and `event_005`, all Maxim's. They wait for the authors.
- Script: `docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py`. Findings, 1 December.

## What #150 still lacks

1. **Rule 5's pair check.** It asks one pair of annotators to share 60 prompts, and the cohort's writers split
   58 / 18. #148 asks for 60+ prompts with two answers, which 73 meet. The choice is the tech lead's. Either
   rule 5 counts the 73 and requires a kappa for each pair (the rule changes, then the `[Ignore]` goes), or
   it stays as written and waits for something no pass of this cohort can give.
2. **The three splits**, settled with Maxim by the 8 October procedure (#148's second item).
3. **The closing paperwork:** AGENTS.md "Current state", the build plan's Phase 4 row, and the root CHANGELOG.
