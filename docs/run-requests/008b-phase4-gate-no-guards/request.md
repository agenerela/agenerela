# 008b: the Phase 4 gate's A/B with every target guard off (#150)

Status: done, 1 December 2026 (phase4-runs, home server); [results](results.md)

**Why.** [Request 008](../008-phase4-gate-rerun/results.md) re-ran the gate's A/B on today's defaults and found
that `CheckTarget = false` no longer turns every target guard off. The target-category guard (DR-020) runs
whatever `CheckTarget` says. The tech lead decided the gate must compare every target guard on against none,
because that is what #150's A/B means and what the 3 November and 23 November gates measured.

**What to run.**

| | |
|---|---|
| Arms | `guards-on` (the defaults) against `guards-none`, interleaved prompt by prompt |
| Developer guards | none added |
| Set and agent | the 209-prompt evaluation set and `VillageGuard` |
| Models | `qwen3.5:4b` and `qwen3.5:2b` |
| Code | `test` as it stands when the run starts |
| Machine | the home server, one clean lease a model on `agenerela-runs`, the lease checked at the start and the end |

**How `guards-none` turns the category guard off.** The framework has no switch for it: `Agent` says it
"cannot be removed". So the change is made in the evaluation harness only, with no framework or default
change. `Phase4Run.cs.txt`'s new `gatenone` case gives the off arm:
- `CheckTarget = false`, which turns the grounding guard off, as in 008;
- its own `EvalArm.Legality` (#151), which gives every action of the profile an empty
  `ActionDefinition.TargetCategories`. An action with no categories takes any target
  (`ActionDefinition.AcceptsCategory`), so the category guard passes every decision.

**Why the prompts stay identical.** Categories reach the prompt only through `DecideOptions.LegalTargets`,
which is off by default. Check it from the run: each prompt's token count must match in both arms.

**What stays in both arms.**
- `SchemaLegalityGuard` keeps running, as it did in every gate. It checks that the reply's action and target
  were offered at all; it is not a target guard.
- `TargetAvailabilityGuard` cannot fire here: the runner's handlers make no per-target checks.

**What to record.** As in 008: the gate commit, the lease ids, both arms' outcomes and the noise, the answers
the guards changed, and a `findings.md` entry. Never compare with another Ollama.
