# `tools/ci/` — the repo's own checks

| File | What it does |
|---|---|
| `hygiene.py` | Every check CI's `Repo hygiene` workflow runs, runnable on your machine: `python tools/ci/hygiene.py` checks what you have staged, `--list` names the checks, `--install-hook` runs them before every commit |
| `release.py` | The mechanical steps of a release: `prepare`, `check`, `notes` ([`docs/RELEASING.md`](../../docs/RELEASING.md)) |
| `check.py` | Hygiene plus the tests that need no Unity, the one command that says a change is done: `python3 tools/ci/check.py`. CI's `Checks` job runs it, and so does Claude Code's Stop hook (`--stop-hook`) |
| `config.json` | The `checks` list `check.py` runs |

The scripts use the Python standard library only, so they run anywhere Python 3.11+ does.

## `config.json`

| Key | Meaning |
|---|---|
| `checks` | The commands `check.py` runs after hygiene, in order, from the repository root: `[{"name": "Run queue tests", "run": "python3 -m unittest ..."}]`. An optional `windows` key replaces `run` on Windows |

Only commands that run in seconds and need no Unity, GPU or network belong here, because the
Stop hook waits for them and CI has no Unity licence. Unity's EditMode and PlayMode tests stay
on the pull request checklist in [`AGENTS.md`](../../AGENTS.md). A new standard-library test
suite under `tools/` gets a line here.

## Adding a check

A rule a script can check belongs here rather than only in prose. Add a function to
`hygiene.py` that prints an `OK:` line and returns `True` when it passes, calls `error()` for
each problem and returns `False` otherwise. Give it a one-line docstring summary, add it to
`CHECKS`, and give it a step in `.github/workflows/repo-hygiene.yml`. Then break the rule on
purpose once and see the check fail.
