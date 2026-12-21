# Request 012's runs: the target rule on its own (9 and 10 December 2026)

The raw data behind the findings entry "The target rule on its own" (10 December 2026), and request
[012](../../../run-requests/012-target-rule-ab/request.md).

- `TargetRuleRun.cs.txt`: the entry point. Copy it into a detached copy at a commit that has
  `DecideOptions.TargetRule` (test `4a3141f0` or later) as
  `UnityProject/Packages/com.agenerela.framework/Tests/Editor/TargetRuleRun.cs`, and run it in batch mode with
  `-testFilter Agenerela.Tests.TargetRuleRun`. `AGENERELA_TR_PROVIDER` picks `claude` or `ollama`,
  `AGENERELA_TR_MODEL` the model, and `AGENERELA_TR_TAG` the run's name. For Claude, run it through
  `tools/live-runs/with_env.py --require AGENERELA_ANTHROPIC_API_KEY`, and `AGENERELA_TR_CAP` caps the spending.
- `haiku-1/`, `haiku-2/`, `haiku-3/`, `sonnet/`: `EvalRunner`'s report of each A/B (`report.md`, `report.json`),
  and `decisions.csv`, which has each decision's latency, its tokens and whether its prompt carried the rule.
  Played on the lead's laptop at test `228dec8c`.
- `claude-run-log.txt`: each Claude run's cost, rule count and duration, as the harness logged them.
- `analyse.py`: scores one or more A/B folders against the request's flip rule:
  `python analyse.py haiku-1 haiku-2 haiku-3`.
- `q4/`, `q2/`: the qwen half, from the home server (Ollama 0.40.14, leases #17615 and #18043), played by
  phase4-runs at test `228dec8c` with `TokenProbabilities = false` in both arms.
