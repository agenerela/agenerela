# Agenerela — instructions for AI coding agents

Unity framework that lets a language model drive game agents — NPCs, companions,
factions, colonies — by choosing from actions the developer has explicitly registered.
Senior design project, CSUN COMP 490 / 491.

> **This file is the single source of truth for every AI agent working in this
> repository** — Codex, Claude Code, Cursor, Copilot, Gemini CLI, Aider, and others.
> Agent-specific files (`CLAUDE.md`, `.github/copilot-instructions.md`) are thin pointers
> to this one. **Put rules here, not in those.**
>
> Humans should read it too — it is the shortest description of how this project works.

## Read this first

**Before doing any work, read [`docs/FRAMEWORK_BUILD_PLAN.md`](docs/FRAMEWORK_BUILD_PLAN.md).**

It is the plan of record: architecture, build phases with definitions of done, testing
standards, and decision records explaining *why* things are the way they are. **Appendix A
carries measured results from the predecessor prototype** — several intuitive-sounding
changes were tried there and made accuracy *worse*. The appendix says which, so they are
not repeated.

## Where knowledge lives

| What | Where | Write to it when |
|---|---|---|
| Goals, phases and their gates, design decisions | [`docs/FRAMEWORK_BUILD_PLAN.md`](docs/FRAMEWORK_BUILD_PLAN.md) | A phase opens or closes, or a decision costs more than an hour to reverse (a decision record, §7) |
| What changed | [`CHANGELOG.md`](CHANGELOG.md) for the repository, the package's [`CHANGELOG.md`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md) for its public API | In the pull request that makes the change, under `[Unreleased]` in whichever file it belongs, never both |
| What we measured and learned, and how to set a machine up | [`docs/llm-wiki/`](docs/llm-wiki/README.md) | The day you measure something, negative results included, in [`findings.md`](docs/llm-wiki/findings.md) |

Neither changelog nor the wiki is loaded into every session; read the one you need.

## Hard rules

1. **Never commit secrets.** `.env` holds API keys and is gitignored; `.env.example` is
   the committed template. Keys go in HTTP headers, never URLs, and are redacted from
   error output.
2. **Never claim an accuracy change without an A/B run** — same model, same machine, same
   prompt set, same session. Single before/after runs are anecdotes. At n≈50 the observed
   noise floor was about 10 points. The checklist is [`docs/llm-wiki/measuring.md`](docs/llm-wiki/measuring.md).
3. **Unload other models before timing one** (`ollama stop <model>`). Two models resident
   on an 8GB card share compute and flatten every latency measurement.
4. **Few-shot examples must never reuse evaluation prompts.** Demonstrating a phrase and
   then scoring on that same phrase invalidates the result.
5. **The LLM never touches Unity directly.** It selects from a registered action set; the
   executor validates independently and runs the Unity code.
6. **The framework core's only third-party dependency is Newtonsoft JSON**
   (`com.unity.nuget.newtonsoft-json`), declared in the package's `package.json` so it
   installs with the framework. Adding any other needs a decision record (DR-009). Core
   asmdefs set `overrideReferences` and list their DLLs explicitly, so a DLL that merely
   exists in the project cannot leak in. Providers are the exception, and must be
   isolated behind a version define or a separate package.
7. **No attribution trailers in commits or pull requests.** No `Co-Authored-By`, no
   "Generated with &lt;tool&gt;". The history should read as the team's work; authorship is
   already recorded by the committer field.

## Settled design rules

Each of these was measured, and the intuitive alternatives lost. Change one only with new
evidence from an A/B run (rule 2); without it, the change repeats a known loss.

- Response field order is `action`, then `target`, then the free-text field (`statement`;
  the prototype called it `dialogue`). Emitting the free text first makes the model
  rationalise its own reply and collapses commands to "no action". The rule is about
  order; the rename is unmeasured and is an early Phase 4 A/B run (DR-008).
- The framework never assumes a speaking character, and never classifies *when* or *why*
  an agent is asked. Inputs are open: a free-form stimulus, a free-form label, a list of
  observations. The developer's own systems decide the moment (DR-008).
- `target` is required, with a `no_target` sentinel value. Never optional, never `""`
  (Gemini rejects empty enum strings outright).
- No reasoning or chain-of-thought field goes before `action`: it measured as the worst of
  five variants, below the unmodified baseline.
- Action availability is derived from agent state, so illegal options are absent from the
  schema rather than forbidden in prose.
- A model served through Ollama never reads the response schema: it only constrains
  sampling, so field and action descriptions in it reach no local model (findings,
  10 October 2026). Anything a local model must read goes in the prompt, which is why the
  prompt lists the offered actions and targets by default (`DecideOptions.ListActionsAndTargets`,
  DR-027: +6.7 points on `qwen3.5:4b`, beyond noise). Re-run
  `tools/benchmarks/schema_visibility_probe.py` after an Ollama upgrade.

## Where things go

Read the code for what each folder holds; this table only says where new things belong.

| Path | Contents |
|---|---|
| `UnityProject/Packages/com.agenerela.framework/` | The package: everything shippable. Framework work happens here, never in a game |
| `UnityProject/Packages/com.agenerela.sdcpp/` | Local image models (DR-028). Its native builds and model files are downloaded into `StreamingAssets` and never committed |
| `UnityProject/Assets/Evaluation/` | The labelled prompt set and `agent.json`, the agent it is measured against; its `README.md` documents the format |
| `Demos/<Game>/` | One full Unity project per demo game, loading the package by relative path (DR-010); [`Demos/README.md`](Demos/README.md) lists them |
| `docs/` | Build plan, llm-wiki, screen designs and course materials — [`docs/README.md`](docs/README.md) maps them |
| `tools/benchmarks/` | Standalone Python probes, no Unity required |
| `tools/live-runs/` | Kits that `docs/run-requests/` points to, so any machine repeats a live run exactly |
| `tools/ci/` | `hygiene.py`, every check CI runs, runnable on your machine and as a pre-commit hook; `check.py`, hygiene plus the tests that need no Unity, the one command that says a change is done; `release.py`, the mechanical steps of a release |

## Working conventions

**Branches.** `test` is the default and integration branch; `main` is protected and
restricted. Branch off `test`, open pull requests **into `test`**. Never target `main` —
pushes there are restricted to the repository owner.

**Releases** are tags on `main`, one minor version per closed phase, published by the
`Release` workflow; [`docs/RELEASING.md`](docs/RELEASING.md) is the process. Never change
the version in `package.json` or `AgenerelaInfo.Version` by hand:
`tools/ci/release.py prepare` moves both and the changelog together, and CI fails the two
disagreeing. Never push a tag unless the repository owner asked for that release.

**Commits.** An imperative subject of at most 72 characters with no type prefix ("Add retry
to the order sync"), and, when the diff does not show the reason, a body saying why: the
diff already shows what changed, and `git log` and `git blame` are where the next person
looks for why. No attribution trailers (rule 7).

**Only `Runtime/Unity/` touches a scene.** Everywhere else in the framework's `Runtime/`,
no `GameObject`, `Component`, `MonoBehaviour`, `Transform`, scene query or physics call, so
an agent can exist with no scene at all — a country in GreyBoxStrategy has no Transform.
`UnityEngine` itself is fine (`Awaitable`, `ScriptableObject`, `[Tooltip]`), and `UnityEditor`
in `Runtime/` must sit inside `#if UNITY_EDITOR`. CI enforces both (DR-011, build plan §1.2).

**Demo games are separate Unity projects** under `Demos/`, one per game (DR-010). Read
[`Demos/README.md`](Demos/README.md) before creating or changing one. A game loads the
framework through a relative `file:` path in its `Packages/manifest.json` — never a
version or git URL — and uses only the framework's public API. Framework work happens in
`UnityProject/`.

**In-game checks go through the Unity CLI** (`unity`), not computer use. To see a change working
in a running game — Play mode, the console, a captured frame, a value read with C# — an agent
opens the game's editor with `unity open` and drives it with `unity command`, so the user keeps
their mouse and screen. It needs the experimental `com.unity.pipeline` package in the game;
GreyBoxVillage and Living Vale have it, and every new game adds it. Batch-mode tests
(`unity test`) need the project closed. Use computer use only for a check the CLI cannot make, and
say why. The commands, in order, are in
[`docs/llm-wiki/environment.md`](docs/llm-wiki/environment.md#the-unity-cli-in-game-checks).

**Generated assets come from the asset server** in [`tools/comfyui/`](tools/comfyui/README.md).
Before asking it for anything, read
[`tools/comfyui/AGENT_USAGE.md`](tools/comfyui/AGENT_USAGE.md): connecting a machine, the
three workflows, judging what comes back, and what to do when a run fails. In short: ask with
`python tools/comfyui/comfy.py run <workflow>` (`list` shows the workflows), which reads
`COMFY_URL` and `COMFY_API_TOKEN` from `tools/comfyui/.env`. For a 3D model, make and look at
the image first, then run `mesh` on it; below 50,000 faces, add `--set decimation=qem`, or
the mesh can break into shards. Look at every model before reporting it:
`python tools/comfyui/preview_glb.py <the .glb>` renders it from six angles with Blender. The
`comfyui-assets` skill, in [`.agents/skills/`](.agents/skills/comfyui-assets/SKILL.md) for
Codex with a pointer in `.claude/skills/` for Claude Code, runs this whole procedure. Never
open or print `.env`, and never put the token in a URL or a chat. Setting the server up is
its own runbook,
[`tools/comfyui/AGENT_SETUP.md`](tools/comfyui/AGENT_SETUP.md): that machine also runs the
user's own ComfyUI, so touch only this stack's containers, image and volume. Never run a
`docker ... prune`, and never stop, remove or reconfigure another container, or restart WSL
or Docker Desktop, without the user's say-so. Generated files are drafts until a person
puts them in a game.

**Models on the RTX 5080 from another machine** come from the Ollama server in
[`tools/ollama-server/`](tools/ollama-server/README.md). Before using it, read
[`tools/ollama-server/AGENT_USAGE.md`](tools/ollama-server/AGENT_USAGE.md): connecting, the
checks, running the sweep kit and the live tests against it, and what each failure means. In
short: `python tools/ollama-server/ollama_remote.py check`, which reads
`AGENERELA_OLLAMA_URL` and `AGENERELA_OLLAMA_API_KEY` from `tools/ollama-server/.env`; Unity reads
the same two from the environment. As with the asset server, never open or print `.env`, never
put the key in a URL, a command line or a chat, and never touch the machine's other containers.
That server runs Ollama's Linux build, so its results are never compared with another Ollama's.

**Before opening a pull request:**
- Unity console clean — no new errors or warnings
- EditMode tests pass (`Window → General → Test Runner`)
- No secrets, no generated files (`Library/`, `Logs/`, `*.csproj`)
- Every new file and folder in a Unity project or package has its `.meta` committed with
  it. Unity only creates one when it sees the file, so if you made files in an IDE or on
  GitHub, open that project in Unity before committing
- If the framework's public API changed, every game project under `Demos/` still
  compiles. CI cannot check this yet; open each one
- Any accuracy claim has a control arm and is recorded in `docs/llm-wiki/findings.md`
- An entry under `[Unreleased]` in the root `CHANGELOG.md`, or the package's for a public
  API change. CI warns on a pull request that changes anything outside `docs/` and
  Markdown without one, and the reviewer asks for it; a line `No changelog: <reason>` in
  the description says why there is none
- Every doc and `docs/llm-wiki/` page that describes what you changed is updated in the same
  pull request. No check can see this one, so the reviewer asks
- `python3 tools/ci/check.py` passes: hygiene and the tests that need no Unity in one run,
  the same command CI's `Checks` job and Claude Code's Stop hook run. It does not replace
  the EditMode tests above

**Never merge a pull request with a failing CI check.** `Repo hygiene` catches missing
`.meta` files, a committed `.meta` whose GUID changed in place or when its asset moved,
broken JSON and committed generated files in every Unity project, plus a binary file that
bypassed Git LFS, a `.gitignore` rule that ignores tracked files, a project on the wrong
Unity version or a game not loading the framework from this repo; a red check is a blocker,
not a warning. Run the same checks before committing with `python tools/ci/hygiene.py`,
which reads what is staged; every check, and why it exists, is in that file. When it
reports a missing or changed `.meta` for an asset that already existed, restore the
committed one (`git checkout origin/test -- <path>.meta`; for a moved asset, its message
gives the two commands). Never commit the copy Unity regenerates: its GUID is new, so every
reference to the asset stays broken. `Checks` runs the tests that need no Unity, such as the
run queue's, through [`tools/ci/check.py`](tools/ci/check.py); a rule in this file that a
script can check belongs there too ([`tools/ci/README.md`](tools/ci/README.md)).

**Reviewing a pull request** follows [`REVIEWING.md`](REVIEWING.md): the checks in order,
the four finding labels, and the summary template. A green check is not a review, because
CI never compiles C# or runs a Unity test. An agent that cannot open Unity says so in the
review rather than implying the code builds. The `review-pull-request` skill, in
[`.agents/skills/`](.agents/skills/review-pull-request/SKILL.md), is the procedure an agent
follows to meet it.

Never commit `Library/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.slnx`, or `.env`. They are
gitignored, so if one appears in `git status` something is wrong: investigate rather than
force-adding.

**Scratch work goes in `.scratch/<topic>/`** at the repository root: experiment scripts,
renders, downloaded files, logs, drafts. Git ignores the folder, so it stays with the
checkout where the user can find it, and never in a tracked folder or a system temp
directory. Give each topic a short `README.md` saying what is there. Anything worth keeping
moves into the repository proper.

**Unity version is pinned** to 6000.3.23f1 by each project's
`ProjectSettings/ProjectVersion.txt`, and CI fails if any project differs. Do not upgrade
it; opening a project in a newer patch rewrites that file for everyone.

## Lessons

Mistakes that cost real time here, each with the habit that prevents it. Add one when a
one-line habit would have saved an hour; a measurement goes in `findings.md` instead. When a
CI check or a test starts enforcing a lesson, delete it from this list.

- **Prove a new test can fail.** Break the rule it guards once and watch it go red. A target
  test in #61 could not fail, and was caught only in review; the Phase 1 gate (#84) was
  checked this way, one rule switched off at a time.
- **Await every async test through `Fixtures.NotCancelled`.** The Test Framework counts a
  test whose `Task` ends cancelled as passed, so a cancelled decision hides a failure.
- **After merging `test` into a branch, diff it against the branch's head before the merge.**
  A merge with `test` silently dropped #90's memory tests and docs; c9d6160 restored them.
- **Before every push, read `git diff --stat origin/test...HEAD` and `git diff --diff-filter=D --name-only origin/test...HEAD`.**
  The first must list only your files and the second is usually empty. A `git reset --soft origin/test` after
  `test` has moved commits your old tree on top of the new head and silently reverts everything merged since:
  #343 would have deleted typed parameters (#342) and #344 a UI slice, both on 16 November, both green in CI.
- **Check a pull request is still open before pushing to it** (`gh pr view <n> --json state`).
  Green pull requests merge fast: a commit pushed to #37 after its merge never reached `test`
  and had to become #38.
- **Call Ollama at `http://127.0.0.1:11434`, never `localhost`.** On Windows `localhost`
  tries IPv6 first, which costs about 2 s per request (findings, 5 October). The `ollama` CLI
  hangs in Git Bash; use the HTTP API there.
- **Unity batch-mode test runs take no `-quit`**, and a fresh worktree spends 3 to 4 minutes
  importing before the first test runs. Give it time before calling it hung.

## Agent-specific configuration

Behavioural rules belong in this file. Only tool-specific *configuration* belongs in the
files below.

| Agent | Entry point | Notes |
|---|---|---|
| Claude Code | [`CLAUDE.md`](CLAUDE.md) → imports this file | Settings in [`.claude/`](.claude/README.md) |
| Codex, Cursor, Copilot, Gemini CLI, Aider, Zed, Windsurf, Devin | **this file**, natively | AGENTS.md is an open standard stewarded by the Linux Foundation's Agentic AI Foundation |

If you add an agent that reads a different filename, create a **pointer** to this file
rather than a copy. Duplicated rule files drift apart, and the drift is invisible until
two agents behave differently for reasons nobody can explain.

Skills follow the same rule. Each lives once, in `.agents/skills/<name>/`, where Codex reads
it; Claude Code reads `.claude/skills/`, so each skill there is a pointer `SKILL.md` with the
same name and description that sends Claude Code to the one in `.agents/skills/`. Use plain
files, not symlinks: git checks symlinks out as text on many Windows machines.
