# Request 013's runs: qwen and Claude on one commit, in one sitting

Raw data for request [013](../../../run-requests/013-cross-provider-ab/request.md): `qwen3.5:4b`, `qwen3.5:2b`,
`claude-haiku-5-5` and `claude-sonnet-5-5` on the 209 set at test `ce4a023a`, three rounds.

- `CrossProviderRun.cs.txt`: the entry point. Copy it into a detached copy at `ce4a023a` as
  `UnityProject/Packages/com.agenerela.framework/Tests/Editor/CrossProviderRun.cs`, and run it in batch mode with
  `-testFilter Agenerela.Tests.CrossProviderRun`. `AGENERELA_XP_BLOCK` picks the block:
  - `qwen` runs the 4B, unloads it, then runs the 2B;
  - `claude` runs Haiku and Sonnet interleaved, with `TargetRule = Off`.

  `AGENERELA_XP_ROUND` names the round. For `claude`, run it through
  `tools/live-runs/with_env.py --require AGENERELA_ANTHROPIC_API_KEY`, and `AGENERELA_XP_CAP` caps the block's
  spending.
- `analyse.py`: what `results.md` reports, from the block folders:
  `python analyse.py qwen-1 claude-1 qwen-2 claude-2 qwen-3 claude-3`.
- `qwen-1/` to `claude-3/`, played on 10 December by phase4-runs (leases #18471, #18900 and #19329, Ollama
  0.40.14): each block's `EvalRunner` report (`report.md`, `report.json`), and
  `decisions.csv`, which has each decision's round, latency, tokens, cost and whether it carried the target rule.
