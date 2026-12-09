# Claude runs of 9 December 2026 (#452)

The raw data behind the findings entry "Claude Haiku 5.5 and Claude Sonnet 5.5 on the 209 set" (9 December 2026).

- `ClaudeRun.cs.txt`: the entry point. Copy it into a detached copy of the repository as
  `UnityProject/Packages/com.agenerela.framework/Tests/Editor/ClaudeRun.cs`, and run it in batch mode through
  `tools/live-runs/with_env.py --require AGENERELA_ANTHROPIC_API_KEY -- Unity.exe -batchmode ... -runTests -testFilter Agenerela.Tests.ClaudeRun`.
  `AGENERELA_CLAUDE_RUN` picks `smoke`, `probes` or `gate`, and `AGENERELA_CLAUDE_MODEL` the model.
  `AGENERELA_CLAUDE_CAP` is a spending cap in dollars: the run counts each decision's tokens from `DecisionFeed`
  and cancels itself once the cap is reached.
- `haiku/`, `haiku-repeat/`, `sonnet/`: `EvalRunner`'s report of each gate A/B (`report.md`, `report.json`), and
  `decisions.csv` with each decision's latency and tokens.
- `smoke-and-probes.txt`: the smoke decisions by thinking setting, and the schema probes.
