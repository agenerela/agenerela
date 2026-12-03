# Claude Opus 5.5's blind labels of the 209 prompts (3 December 2026)

An AI annotator's blind pass over the whole evaluation set, asked for by the lead. Findings, 3 December.

- `make_blind.py` writes `blind/prompts.json` (not committed) from `tools/labelling/label.py`'s own blind view:
  each prompt's label, stimulus, observations, state and earlier turns, with the actions and targets it is
  offered. No expected answer, note, category or other annotator's answer is in it.
- A fresh Claude Opus 5.5 agent (effort high), with no other context, read only that file and the labellers'
  instructions from `tools/labelling/index.html`, and wrote `answers.json`. It was told not to open the
  repository; it reported opening nothing else.
- `apply_and_compare.py answers.json` checks every answer against what the prompt offers, scores agreement
  (raw and Cohen's kappa) with the set's answers and with `labels/AI-Codex-reviewed/`, and with `--write`
  writes `UnityProject/Assets/Evaluation/labels/Claude-Opus-5.5/` through `label.py`. An open choice (a list of
  targets) counts as the same when the pick is any of them.
