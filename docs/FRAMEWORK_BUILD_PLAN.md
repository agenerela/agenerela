# AI Agent Framework for Unity — Build Plan

> **How to use this document.** This is a portable, self-contained plan for building the
> AI Agent Framework as a real Unity package, from an empty repository. Drop it into the
> new repo (suggested location: repo root or `docs/`), then work through the phases in
> order. Every design rule in here was validated by measurement in the feasibility
> prototype (repo: `test-ai-framework`) — the numbers are carried inline in **Appendix A**
> so this document does not depend on that repo existing. Where the plan says a thing is
> *settled*, it means "measured, don't relitigate without new evidence." Where it says
> *open*, it means the decision is genuinely yours to make when you get there.

**Project**: CSUN COMP 490/491 senior design.
**Goal**: a reusable Unity framework that lets a developer attach a language model to any
game entity (NPC, companion, enemy, faction, colony) and have it choose from actions the
developer explicitly registered. The model decides; validated deterministic code executes.

---

## 0. The one-paragraph thesis (what the prototype proved)

A small local model (2B parameters) driving game agents is unreliable naively (~60%
correct) but reaches **95%+** when surrounded by the right engineering: a per-request JSON
schema whose enums are masked by agent state, `action` emitted before the free-text field,
generated few-shot examples, a required `target` field with a `no_target` sentinel, and a
~10-line deterministic grounding guard. A 2B model with this scaffolding beat a 4B model
without it. **The framework IS the scaffolding.** That is the product; the model is a
swappable commodity behind an interface.

---

## 1. Repository and package skeleton (Phase 0)

### 1.1 Repo shape — settled recommendation

One repository containing **one Unity dev project with the framework embedded as a local
package**, plus **one Unity project per demo game** that loads the same package from disk
(DR-010). This is the standard Unity package-development pattern: the dev project gives
you a compiler, a test runner, and a place for sample scenes; consumers install the
package alone.

```
<repo root>/
├── README.md
├── AGENTS.md                          ← rules for every AI agent; CLAUDE.md imports it
├── .gitignore                         ← Unity template + secrets rules (see 1.4)
├── .env.example                       ← committed template; .env is gitignored
├── docs/
│   ├── FRAMEWORK_BUILD_PLAN.md        ← this file
│   ├── llm-wiki/                      ← start one immediately (see 1.5)
│   ├── design/                        ← sitemap, screen wireframes, the developer walkthrough
│   └── course/                        ← COMP 490 deliverables, archived
├── tools/
│   ├── benchmarks/                    ← standalone Python probes (copy from prototype)
│   └── comfyui/                       ← asset server for the demo games (ComfyUI in Docker on a GPU machine)
├── UnityProject/                      ← the framework's dev project (Unity 6000.3+; any render pipeline — framework must not care)
│   ├── Assets/
│   │   ├── Evaluation/                ← our labelled prompt set; the harness ships in the package (see 1.7)
│   │   └── DevSandbox/                ← throwaway test scenes; never referenced by anything
│   ├── Packages/
│   │   └── com.<team>.agentframework/ ← THE PACKAGE — everything shippable lives here
│   └── ProjectSettings/
└── Demos/                             ← THE DEMO GAMES — one full Unity project each (see 1.6, DR-010)
    ├── README.md                      ← checklist for adding a game project
    ├── CompanionRPG/                  ← its own Assets/, Packages/, ProjectSettings/
    ├── GreyBox2D/                     ← proves genre independence
    ├── GreyBoxStrategy/               ← proves "agent ≠ NPC"
    ├── GreyBoxVillage/                ← the guard playground; the first game built
    └── Shared/                        ← local packages two or more games need (created on demand)
```

Consumers install via git URL with a path query:
`https://github.com/<you>/<repo>.git?path=/UnityProject/Packages/com.<team>.agentframework`

### 1.2 Package layout

```
com.<team>.agentframework/
├── package.json                  ← name, version (semver, start 0.1.0), unity min "6000.0", description
├── CHANGELOG.md                  ← keep from day one; one line per merged change
├── Runtime/
│   ├── <Team>.AgentFramework.asmdef
│   ├── Core/                     ← agent, decision types, context, telemetry
│   ├── Actions/                  ← action definitions, availability, registration
│   ├── Schema/                   ← provider-neutral schema model + per-provider serializers
│   ├── Providers/                ← ILLMProvider, OllamaProvider, cloud providers, in-process
│   ├── Validation/               ← guard pipeline: whitelist, grounding, state legality
│   ├── Memory/                   ← IMemoryStrategy, rolling history default
│   ├── Scheduling/               ← request queue, priorities, cancellation, budgets
│   ├── Evaluation/               ← prompt set format and the Phase-4 runner (DR-017)
│   └── Unity/                    ← AgentBehaviour, Targetable, scene sources: the only folder that touches a scene
├── Editor/
│   └── <Team>.AgentFramework.Editor.asmdef   ← references Runtime; nothing references it back
├── Tests/
│   ├── Runtime/                  ← PlayMode tests (integration, needs Ollama — tagged, skippable)
│   └── Editor/                   ← EditMode tests (pure C#, no LLM — the bulk of tests)
├── Samples~/                     ← SMALL API examples only, NOT the demo games (see 1.6)
│   ├── 01_MinimalAgent/          ← ~50 lines: one agent, two actions, no art
│   ├── 02_TargetedActions/       ← adding a target registry + the grounding guard
│   └── 03_CustomProvider/        ← implementing ILLMProvider against a fake backend
└── Documentation~/
    └── index.md
```

> **Trap to know about:** Unity's Asset Database **ignores any folder ending in `~`**. Code
> in `Samples~/` is therefore *not compiled* while you develop, and its scenes can't be
> opened from the Project window. That is fine for three tiny illustrative samples you
> write once and rarely touch — it is completely unworkable for a demo game you are
> actively building. This is why the demo games are full Unity projects under `Demos/`
> instead (§1.6).

Assembly-definition rules (enforce from the first commit):
- `Runtime` asmdef has **zero** references to Editor assemblies and zero `#if UNITY_EDITOR`
  business logic.
- Tests reference Runtime (and Editor where needed); nothing references Tests.
- **Only `Runtime/Unity/` may touch a scene** (DR-011). Everywhere else in `Runtime/`, no
  `GameObject`, `Component`, `MonoBehaviour`, `Transform`, scene query or physics call, so an
  agent can exist with no scene at all — a country in `GreyBoxStrategy` has no Transform, and
  an EditMode test has no scene. `UnityEngine` itself is fine: `Awaitable`, `ScriptableObject`
  and serialization attributes like `[Tooltip]` do not need a scene. The hygiene workflow
  enforces this, along with the no-`UnityEditor` rule above.
- **The core's only third-party runtime dependency is Newtonsoft JSON**
  (`com.unity.nuget.newtonsoft-json`), declared in `package.json` so Package Manager
  installs it with the framework (DR-009). Beyond that, use what Unity 6 ships: `Awaitable`
  for async (not UniTask, not Tasks-over-coroutines hacks) and `UnityWebRequest` for HTTP.
  Core asmdefs set `overrideReferences: true` and list `Newtonsoft.Json.dll` explicitly, so
  a DLL that merely exists in the project cannot leak into the core.
  *Providers are the exception*: the in-process provider depends on LLMUnity for embedded
  llama.cpp (§2.4). Isolate it behind a version define or a separate package so a
  developer using only Ollama or a cloud backend never pulls native binaries they don't
  need. The rule constrains the core; it is not "nothing may ever depend on anything."

### 1.3 Phase 0 — the first commits, in exact order

**Read this before creating anything.** Three of these steps are effectively irreversible
if done in the wrong order:

> - `.gitignore` must exist **before** Unity ever opens the project. Unity generates
>   `Library/` (hundreds of MB, sometimes GB) the instant it opens one. A single
>   `git add -A` without the ignore file in place puts that in your history permanently —
>   and removing it later means rewriting history for both teammates.
> - `.gitattributes` must exist **before** the first commit of any text file. Line endings
>   are normalized at `git add` time; retrofitting it means one enormous "changed every
>   line of every file" commit that destroys `git blame`.
> - **Git LFS must be initialized before the first binary lands.** LFS only intercepts
>   files committed *after* it is configured. A 40 MB texture committed normally stays in
>   history forever, even if you LFS-track that pattern afterwards.

Do it in this sequence. Each numbered block is one commit.

#### Commit 1 — hygiene files only, before Unity exists

```bash
# In a GitHub org (see 6.1), create an EMPTY repo — no auto-generated README,
# because you want .gitattributes present before literally any other file.
git clone https://github.com/<org>/<repo>.git && cd <repo>
git lfs install
```

Create `.gitattributes` (contents in §1.8), then `.gitignore`:

```gitignore
# Unity generated — never commit these
[Ll]ibrary/
[Tt]emp/
[Oo]bj/
[Bb]uild/
[Bb]uilds/
[Ll]ogs/
[Uu]ser[Ss]ettings/
[Mm]emoryCaptures/
[Rr]ecordings/

# IDE / editor
.vs/
.vscode/
.idea/
*.csproj
*.sln
*.user
*.pidb
*.booproj
*.svd
*.pdb
*.opendb
*.VC.db

# OS
.DS_Store
Thumbs.db
Desktop.ini

# Secrets — never commit API keys
.env
.env.*
!.env.example
```

Then commit **and verify before going further**:

```bash
git add .gitattributes .gitignore
git commit -m "Add gitignore, gitattributes and LFS config"
git push -u origin main
```

- [ ] `git check-ignore -v Library` prints a matching rule (even though the folder doesn't
      exist yet — this proves the pattern works).
- [ ] `git lfs env` runs without error.

#### Commit 2 — the empty Unity project

Create the project through Unity Hub at `UnityProject/`, using the **exact** Unity version
the team agreed to pin (§6.2). Open it once, let it finish importing, then close it.

```bash
git status --porcelain          # MUST NOT list Library/, Temp/, obj/, or *.csproj
```

If `Library/` appears here, stop — your `.gitignore` is wrong or in the wrong place. Fix
it before committing anything.

```bash
git add UnityProject/
git commit -m "Add empty Unity project (pinned <version>)"
```

- [ ] `ProjectSettings/ProjectVersion.txt` **is** committed (this is what pins the version
      for your teammate).
- [ ] `git count-objects -vH` shows a repo well under ~50 MB. If it's hundreds of MB,
      `Library/` got in — fix now, not later.

#### Commit 3 — package skeleton that compiles

Create `UnityProject/Packages/com.<team>.<pkgname>/` with `package.json` (§1.8) and this
minimum set of empty-but-valid assemblies:

`Runtime/<Team>.<Pkg>.asmdef`
```json
{
  "name": "<Team>.<Pkg>",
  "rootNamespace": "<Pkg>",
  "references": [],
  "autoReferenced": true
}
```

`Editor/<Team>.<Pkg>.Editor.asmdef`
```json
{
  "name": "<Team>.<Pkg>.Editor",
  "rootNamespace": "<Pkg>.Editor",
  "references": ["<Team>.<Pkg>"],
  "includePlatforms": ["Editor"]
}
```

`Tests/Editor/<Team>.<Pkg>.Tests.Editor.asmdef` — note the last two fields; without them
the test assembly tries to compile into player builds and fails:
```json
{
  "name": "<Team>.<Pkg>.Tests.Editor",
  "rootNamespace": "<Pkg>.Tests",
  "references": ["<Team>.<Pkg>", "<Team>.<Pkg>.Editor"],
  "includePlatforms": ["Editor"],
  "overrideReferences": true,
  "precompiledReferences": ["nunit.framework.dll"],
  "defineConstraints": ["UNITY_INCLUDE_TESTS"]
}
```

Add one placeholder test so the runner has something to find:

```csharp
using NUnit.Framework;
namespace <Pkg>.Tests {
    public class SmokeTests {
        [Test] public void PackageAssemblyLoads() => Assert.Pass();
    }
}
```

Reopen Unity and verify:

- [ ] Console is **completely clean** — zero errors, zero warnings from your assemblies.
- [ ] Package Manager → *In Project* lists your package under **Custom** with the
      `displayName` from `package.json`.
- [ ] `Window → General → Test Runner → EditMode` shows `PackageAssemblyLoads` and it
      passes.
- [ ] `Assets/` still contains nothing but Unity's defaults — all your code is in
      `Packages/`, not `Assets/`. (Easy to get wrong on day one and annoying to unpick.)

```bash
git add UnityProject/Packages/
git commit -m "Add package skeleton with runtime, editor and test assemblies"
```

#### Commit 4 — project documentation and secrets template

`README.md` (10-line quickstart — the first thing a reviewer reads), `LICENSE.md` (after
the IP check in §1.8), `CHANGELOG.md`, `.env.example`, `CLAUDE.md`, and
`docs/llm-wiki/` seeded with `README.md` + an empty `findings.md` (§1.5).

```bash
git add README.md LICENSE.md CHANGELOG.md .env.example CLAUDE.md docs/
git commit -m "Add project docs, license and llm-wiki skeleton"
git push
```

- [ ] `printf 'GEMINI_API_KEY=fake\n' > .env && git status --porcelain | grep -c '\.env$'`
      returns `0` — proving a real key could never be committed. Delete the fake after.

#### Final gate — prove the consumer path works

This is the check that catches packaging mistakes the dev project structurally cannot,
because inside the dev project the package is *embedded* and resolves regardless of
whether `package.json` is correct.

1. Create a throwaway blank Unity project somewhere else.
2. `Window → Package Manager → + → Install package from git URL`:
   `https://github.com/<org>/<repo>.git?path=/UnityProject/Packages/com.<team>.<pkgname>`
3. Verify:
   - [ ] It resolves and compiles with zero errors.
   - [ ] The package appears in Package Manager with the right name and version.
   - [ ] `Demos/` and `UnityProject/` do **not** appear anywhere in the consuming
         project — only the package subfolder is installed.

**Phase 0 is done when all boxes above are ticked.** Do not start Phase 1 with any of them
outstanding; every one of them is cheap now and expensive in November.

> **Note for consumers running package tests** (relevant once you publish): a consuming
> project only sees a package's tests if it lists the package in `"testables"` in its
> `Packages/manifest.json`. Not needed for your embedded dev project, but worth a line in
> your README.

### 1.4 Secrets policy (settled — carried from prototype)

`.env` at repo root holds API keys; gitignore rules are `.env`, `.env.*`, `!.env.example`.
Keys are read from `.env` by tools and passed in HTTP **headers**, never URLs; error
output must redact them. Never paste a key into chat, a commit, or source. Add the
gitignore rule **before** the first key exists.

### 1.5 Start an llm-wiki immediately (settled)

Create `docs/llm-wiki/` with a README and a findings page on day one, and a root
`CLAUDE.md` pointing at it. The prototype's single most valuable artifact was its recorded
findings — including the failures. Rule for the wiki: when a measurement surprises you, it
goes in the findings page *the same day*.

### 1.6 Demo games — where they live and why (settled — DR-010)

**Samples and demo games are different artifacts.** Conflating them is the most common
structural mistake in Unity package projects:

| | Samples (`Samples~/` in package) | Demo games (`Demos/<Game>/`) |
|---|---|---|
| Purpose | Teach one API concept | Prove the framework works, and get presented at review |
| Size | Tens of lines, no art | Near-polished games: scenes, prefabs, art, audio |
| Audience | A developer who installed the package | Your review panel, and you |
| Ships to consumers | Yes, on demand via Package Manager | **No** — would bloat every install |
| Compiled during dev | **No** (`~` folders are ignored by Unity) | Yes, in the game's own project |

So: **each demo game is a full Unity project under `Demos/`, outside the package and
outside the dev project.** It consumes the framework exactly the way a real developer
would — through its public API, from a `Packages/` reference — but it is not part of what
gets shipped. Each game loads the package from this repo by relative path, in its
`Packages/manifest.json`:

```json
"com.agenerela.framework": "file:../../../UnityProject/Packages/com.agenerela.framework"
```

Relative `file:` paths resolve from the project's `Packages/` folder, hence three `..`.
Never a version or a git URL: either one pins a copy, and the game quietly stops testing
the framework you are changing. CI rejects both.

**Why separate projects rather than `Assets/Demos/` inside the dev project.** The demos end
as near-polished games, and a polished game tunes settings Unity keeps per project: render
pipeline, layers and tags, the physics collision matrix, quality levels, Player settings.
Three games cannot each have their own in one project. Separate projects also stop one
game's compile error from blocking Play mode in the other two. DR-010 has the options
weighed.

**Each game picks its own render pipeline** — Built-in, URP (with the 2D Renderer for a
2D game) or HDRP. The framework references no pipeline and must keep working under all of
them. A game that needs a pipeline-specific hook has found a missing extension point in the
framework, not a reason to add a pipeline dependency to it.

**Each game gets its own asmdef** referencing only the framework's public assemblies.
This is not bureaucracy; it is the plan's main API-design forcing function:

> If a demo ever needs `InternalsVisibleTo`, a `public` field that shouldn't be public, or
> a copy-pasted chunk of framework code to work, **the framework is missing a public API**.
> Fix the framework, not the demo. Three demos across three genres, each restricted to the
> public surface, is the cheapest available proof that the API is genuinely reusable rather
> than shaped around one game.

Practical notes:
- [`Demos/README.md`](../Demos/README.md) is the checklist for creating a game project.
- Each game is tracked as a sub-issue of #47, and its steps (grey box, first real
  decision, polish) become sub-issues of that game.
- Code two or more games legitimately share — a camera rig, a debug overlay — goes in a
  local package under `Demos/Shared/`, which each game references by `file:` path the
  same way it references the framework. Discipline: if the *framework* would want it, it
  belongs in the framework package; if only demos want it, it belongs in `Demos/Shared/`.
  When in doubt, keep it in the one game that needs it — promoting later is easy,
  un-shipping a bad public API is not.
- Framework work happens in `UnityProject/`, where its tests are. Add new framework files
  from there, so that one editor generates their `.meta` files.
- A framework API change must still compile in every game. Until Unity runs in CI (§6.3),
  that means opening each game project before merging — the main cost of this layout.
- Start each game grey-box and let it break loudly while the API moves; polish comes once
  the phases it exercises are done (§3).
- Art goes through **Git LFS**, already configured in `.gitattributes`. Three polished
  games will press on the LFS quota (§6.4); `Demos/README.md` shows how each person
  fetches only the game they work on.
- The strategy demo is the one that proves the thesis — a *faction* agent with no
  Transform, no navmesh, no dialogue box, driven through the same `Agent` API as a
  talking NPC. If time collapses, cut the 2D demo before this one.

**Also verify the real consumer path.** Game projects compile against the package as an
editable folder on disk, not as the read-only git install a real developer gets, so
packaging mistakes can hide from them. Once per phase, install the package from its git
URL into a *blank* Unity project outside the repo and confirm it compiles and the samples
import. Ten minutes; catches packaging mistakes that no project inside the repo
structurally can.

### 1.7 The prompt set's tools are in the package; our prompts are not

Our labelled prompt set stays in `Assets/Evaluation/`, not the package: the 200 prompts are
specific to one agent's actions and targets, not to consumers. What *is* general is the
means to build and measure one. Every developer using the framework needs their own set to
know whether their agents choose well, so the prompt set's format, the window that writes
and labels prompts, and the Phase-4 runner ship in the package (DR-017): the format and the
runner in `Runtime/Evaluation/`, the windows in `Editor/`. This replaces the earlier plan
of keeping the runner outside until it proved useful.

### 1.8 `package.json` and repo hygiene files (easy to forget, annoying to retrofit)

**`package.json` — samples must be declared or Package Manager will not show them.**
Putting files in `Samples~/` is not enough; the `samples` array is what surfaces them:

```jsonc
{
  "name": "com.<team>.<pkgname>",          // all-lowercase, reverse-domain, no spaces
  "version": "0.1.0",                       // semver; stay 0.x until the API stops moving
  "displayName": "<Product Name>",          // what appears in Package Manager
  "description": "AI agents for Unity games — the model decides, your code executes.",
  "unity": "6000.0",
  "author": { "name": "<team>", "url": "https://github.com/<org>/<repo>" },
  "license": "MIT",                         // see IP note below BEFORE choosing
  "samples": [
    { "displayName": "01 Minimal Agent",    "description": "One agent, two actions.",
      "path": "Samples~/01_MinimalAgent" },
    { "displayName": "02 Targeted Actions", "description": "Target registry + grounding guard.",
      "path": "Samples~/02_TargetedActions" },
    { "displayName": "03 Custom Provider",  "description": "Implement ILLMProvider.",
      "path": "Samples~/03_CustomProvider" }
  ]
}
```

Also set `"rootNamespace"` in each asmdef so new scripts are generated with the right
namespace automatically — small thing, saves constant manual fixing.

**Files to create in the first commit, not later:**

- `LICENSE.md` at repo root **and** inside the package (UPM convention). **Before picking
  a license, check your university's student-IP policy** — CSUN, like most universities,
  has rules about ownership of work produced for credit, and some sponsored/capstone
  arrangements restrict open-sourcing. Ask your advisor in week one; it is far easier than
  relicensing later. MIT is the usual default for a student framework if you're free to
  choose.
- `.gitattributes` — **belongs in commit 1, before any other file** (§1.3 explains why
  retrofitting it is destructive). Genuinely needed here, for three separate reasons:
  ```gitattributes
  * text=auto
  *.cs text diff=csharp
  # Unity YAML: prevent line-ending churn and enable smart merge
  *.unity   merge=unityyamlmerge eol=lf
  *.prefab  merge=unityyamlmerge eol=lf
  *.asset   merge=unityyamlmerge eol=lf
  # Binary assets via LFS (add before the first art commit)
  *.png  filter=lfs diff=lfs merge=lfs -text
  *.fbx  filter=lfs diff=lfs merge=lfs -text
  *.wav  filter=lfs diff=lfs merge=lfs -text
  ```
  Without `text=auto` you will get CRLF/LF churn on every commit from a mixed-OS team;
  without the `merge=unityyamlmerge` lines, two people touching one scene produces an
  unmergeable conflict.
- `CHANGELOG.md`, `README.md` (with a 10-line quickstart — the first thing a reviewer
  reads), and `.env.example`.

---

## 2. Architecture (what each module is, and the settled design rules inside it)

### 2.1 Core (`Runtime/Core/`)

The agent abstraction, deliberately **not** welded to `MonoBehaviour`:

```csharp
// Plain class — the brain. Owns identity, registered actions, targets and state (#17).
public sealed class Agent {
    public AgentIdentity Identity { get; }               // name, role, personality, goals, knowledge, statement rules
    public ActionRegistry Actions { get; }               // see 2.2; filled by Bind
    public TargetRegistry Targets { get; }               // hand-registered targets
    public List<ITargetSource> TargetSources { get; }    // asked on every decision (DR-014)
    public Dictionary<string, object> State { get; }     // for handlers and guards; never sent
    public IMemoryStrategy Memory { get; set; }          // §2.9; RollingHistory by default
    public MemoryCommit MemoryCommit { get; set; }       // OnDecide, or OnExecute (DR-018)
    public Awaitable<DecisionResult> DecideAsync(string stimulus, DecideOptions options = null,
                                                 CancellationToken ct = default);  // decides only
    public bool Execute(DecisionResult result);   // re-checks legality, runs the handler; false on a refusal
    public bool Execute(DecisionResult result, out ActionResult outcome);  // and says what it did (DR-018)
    public bool Commit(DecisionResult result);    // under OnExecute: remember it now
    public bool Discard(DecisionResult result);   // under OnExecute: never remember it
}

// Thin MonoBehaviour adapter for scene objects, in Runtime/Unity/ (§1.2). A faction
// manager or colony sim can own Agent instances directly with no GameObject involved.
// Documentation~/agents-in-a-scene.md has the whole of it (#93).
public sealed class AgentBehaviour : MonoBehaviour
{
    public AgentProfile Profile;                 // required
    public ProviderConfig Provider;              // empty: the project default (DR-013)
    public bool FindTargetsNearby = true;        // Targets, around this transform (DR-014)
    public ProximityTargetSource Targets;
    public bool NoticeNearby = true;             // Observations, around this transform (§2.8)
    public ProximityObservationSource Observations;
    public List<ActionHandlerBinding> Handlers;  // for asset actions no method here runs

    public Agent Agent { get; }                  // built in Awake, or by the first read
    public Awaitable<DecisionResult> DecideAsync(string stimulus, DecideOptions options = null);
                                                 // cancelled when the GameObject is destroyed
}
```

`AgentDecision` is the bare answer, `{ actionId, targetId, statement }`. `DecideAsync`
returns it inside a `DecisionResult`, beside its `DecisionTelemetry` — latency, token
counts, schema mode, which guards fired (#3). Telemetry is not optional — every decision is
measurable or the eval harness (Phase 4) can't exist. Deciding and executing are separate
calls on purpose: `Execute` re-checks the decision independently before any handler runs
(hard rule 5, #17). `Execute` can also say what the handler did, and a call can carry the
caller's own `DecideOptions.Correlation` through to the handler (DR-018).

Memory is what lets an agent carry a conversation from one decision to the next. Phase 2
added it as `Agent.Memory`, and DR-018 let it wait until the game acts on a decision. What it
holds, and the rules it follows, are in §2.9.

For a game that asks one agent one thing at a time, an optional `Conversation` sits on top
(#190, Living Vale #8): one turn waiting, a timeout the caller sets that holds even when the
provider ignores cancellation, and a stale answer refused at its `Execute` and discarded from
memory under `OnExecute`. Like DR-015's ticker it is a convenience, not a mechanism: the game
still decides when a turn starts, and removing it changes nothing in `Agent`. It tells a stale
result by reference, so `Correlation` stays the caller's and DR-018's stale rule lives in the
helper, as DR-018 asked. `Documentation~/conversations.md` has the whole of it.

Beside it, an optional `Proposals` (#190, Living Vale #16) holds a decision the player must
confirm instead of executing it, and on confirm carries it out through `Agent.Execute`, whose
re-check (legality, categories, per-target availability) is the confirm-time check. It changes
nothing in `Agent`'s public API, `ActionResult` or `ExecutionStatus`. A held proposal is
remembered once, at hold; `Agent.Reset` ends every pending one. `Documentation~/proposals.md`.

For a game that asks several agents at once, an optional `DecisionRound` (#216, item 2; DR-021)
decides them all on one snapshot through the normal queue, then executes in an order the caller
gives after reading the results, in as many phases as it likes, each decision re-checked by
`Agent.Execute` and a move an earlier one made illegal reported as stale. It needs `OnExecute`
memory, drops the whole round on cancellation with nothing remembered, and groups a round's
decisions in the log as one `DecisionChain`. `Documentation~/decision-rounds.md`.

**Images** are a provider kind of their own (#359; DR-024, DR-025): `IImageProvider` takes an
`ImageRequest` (prompt, size, seed, open parameters) and returns an `ImageResult`, a PNG or a
failure with its `ProviderErrorKind`, never an exception for the backend's failure.
`ImagePromptBuilder` puts the game's style first and cleans a model's words;
`CachedImageProvider` keeps pictures by the request's key, in `ImageFileCache` or the developer's
own store. `ComfyUIProvider` is in its own assembly, `Agenerela.ComfyUI`. A request with
`Images` and an optional `Mask` is an edit (DR-028); `ImageCapabilities.WhyNot` says what a backend
refuses, and `OpenAIImagesProvider`, in `Agenerela.OpenAIImages`, makes and edits pictures on any
server that speaks OpenAI's images API, `sd-server` included. A second package,
`com.agenerela.sdcpp`, runs the image model inside the game with no server: `SdCppImageProvider` calls
stable-diffusion.cpp in-process (DR-028; its `README.md`). Nothing in a decision changes.
`Documentation~/images.md`.

An action may declare **parameters** (#266 item 2; DR-023, first step): closed choices beside its
target, a set of words or a number list, in `ActionDefinition.Parameters`,
`[AgentParameter]` and `[Argument]`. A call that offers one sends the paired schema with the
parameters after `target` and before `statement`, and the action list with their values; the
chosen values are `AgentDecision.Arguments`, which the legality guard holds to the declaration
inside `DecideAsync` and again at `Execute`. A per-value check (`IValueAvailability`,
`[AvailableValue]`) leaves a value out of one decision. Nothing changes for an agent that declares
none. `Documentation~/parameters.md`.

### 2.2 Actions (`Runtime/Actions/`) — the heart of the framework

**Settled rule: the action vocabulary is data, not an enum.** The prototype's fixed
`NPCAction` enum is the single biggest thing this rewrite exists to kill. An action is
*data the game developer authors*, and it is a plain type so that nothing about an action
needs a scene (same reasoning that keeps `Agent` off `MonoBehaviour`):

```csharp
// Runtime/Actions — plain data, no scene dependency (DR-011).
[Serializable]
public sealed class ActionDefinition {
    public string Id;                    // snake_case, becomes the schema enum value
    public string Description;           // one short clause — see symmetry rule below
    public bool RequiresTarget;
    public string ExampleStimulus;       // "{0}" placeholder for target; see few-shot rules
    public string[] PreferredExampleTargets;   // targets this verb sensibly applies to
    public string ExampleStatement;            // optional, what the agent says in it (#190 G14)
    public string CounterExampleStimulus;      // optional, shown answered with none (#190)
    public string CounterExampleStatement;     // optional, its statement (#190 G14)
    public string[] TargetCategories;          // optional, the kinds of target it takes (DR-020)
}
```

**Two front doors produce it, and only one registry consumes it (DR-011).** A developer
either writes the action in code, or authors it as an asset:

```csharp
// Front door 1 — code. One script, one method per action, no assets.
[AgentAction("move_to", "Walk to a named place.", RequiresTarget = true)]
[Example("Head over to the {0}.", "tower", "bridge")]
public void MoveTo(AgentContext ctx, Transform target) => nav.SetDestination(target.position);

[Available("move_to")]   // state masking: not offered while already walking
public bool CanMove() => !nav.pathPending && nav.remainingDistance < 0.2f;
// ...registered with agent.Actions.RegisterMethods(this).

// Front door 2 — asset. A thin ScriptableObject wrapper holding one ActionDefinition.
[CreateAssetMenu(menuName = "Agenerela/Action", fileName = "NewAction")]
public sealed class ActionDefinitionAsset : ScriptableObject { public ActionDefinition Action; }
```

Both end as the same `ActionDefinition` in the same registry; nothing downstream — schema,
guards, telemetry, the eval harness — can tell which was used. **Where both define the same
id on one agent, the asset wins**, so a developer can start in code and later drop in an
asset for just the one action whose wording is being A/B tested. The asset wins the
definition, and the method still runs the action: `RegisterMethods(this, profile.Actions)`
registers each matching asset's wording in place of the attribute's (DR-011's note of 28
September). An attributed method's parameters are filled by type: the `AgentContext`, the
`AgentDecision`, and at most one target, passed exactly as it was registered.

Registration binds a definition to gameplay and to availability:

```csharp
public interface IActionHandler {
    bool IsAvailable(AgentContext ctx);        // state masking — see settled rules
    void Execute(AgentContext ctx, AgentDecision decision);   // deterministic Unity code
}
agent.Actions.Register(definition, handler);

// Optional (DR-018): a handler that says what it did — Done with a payload, or Failed with a reason.
public interface IActionHandlerWithResult : IActionHandler {
    ActionResult ExecuteWithResult(AgentContext ctx, AgentDecision decision);
}
```

A handler that reports nothing counts as done whenever it returns. `DelegateActionHandler.WithResult`
and an `[AgentAction]` method returning `ActionResult` are the same thing without a class, and
`Agent.Execute(result, out ActionResult)` hands the result to the caller.

**A handler is not required to be its own file.** The interface is the contract; an
attributed method, a delegate, a plain class and a `MonoBehaviour` on the same GameObject
are all adapted to it. Three actions on one `VillageGuard.cs` is the expected shape for a
scene NPC, and a plain class is what a `Country` with no GameObject uses.

Targets resolve into the same kind of registry (`TargetRegistry`: id → object reference), so
"what can this agent currently reference" is queryable, not hand-maintained prose. **The
registry is computed per decision rather than typed (DR-014):** a `Targetable` component
marks an object as nameable and carries its id, and the `ITargetSource`s on the agent, an
ordered list, assemble the set each time. A hand-supplied list remains available for agents
with nothing to query from. What the enum contains at the instant of the decision is what
matters; where it came from does not.

**The proximity query is one way to choose targets, not the way.** `ProximityTargetSource`
(radius, layers, categories, optional line of sight, nearest first, capped) suits a scene
agent that should name what is near it, and it is only used if the developer adds it. Who may
name what, and when, is the developer's call: their own `ITargetSource` can follow what a
faction has scouted, a quest stage or the time of day, and several sources can be combined. A
strategy game is the plain case where proximity does not apply: a country has no position,
so it supplies its own set through `ExplicitTargetSource` or a source of its own.

**Settled design rules baked into this module (each is a measured result — Appendix A):**
1. *State masking*: `IsAvailable` decides whether an action appears in the schema enum
   at all. An agent already following is never *offered* `follow_player`. Never write a
   prose rule ("don't repeat an action...") for something the enum can make unexpressible.
2. *Description symmetry*: every action's description is one short clause of comparable
   length. A long emphatic description on one option (the prototype's `none`) biases a
   small model toward it — this alone caused a measured regression.
3. *The idle/none option is listed last* in the enum, so it reads as fallback, not default.

**Revisit later — letting an agent opt out of `none`.** Every agent gets `none` today, added
by the framework (#8). An agent that must act every time it is asked, such as a country
choosing its move each turn, might do better without it, through a switch on its profile.
Not now: a guard rewrites a bad decision to `none` (Phase 3), and #10's idle and refusal
examples both answer `none`, so an opt-out needs another fallback for the guards and drops
both examples with it. It changes what the model can answer, so it needs an A/B with a
control arm before it ships.

**Revisit later — renaming an action after it is registered.** `ActionRegistry` (#6) files
each action under the id it had when `Register` was called, but keeps the developer's own
`ActionDefinition` rather than a copy. Change the id afterwards, for instance in the
Inspector during Play mode, and `Definitions` shows the new id while lookups still expect
the old one: `TryGet` of the new id fails and `HandlerFor` throws. Left this way on purpose
(#57 review): renaming an action mid-game is rare, and keeping the developer's object means a
description edited during Play mode is what the next request reads. Revisit if a game needs
to rename actions at runtime; the options are to copy the definition in `Register`, or to
look handlers up by the definition object rather than its id.

**Revisit later — a target registered as one type and taken as another.** An attributed
method receives its target exactly as it was registered (#50): `MoveTo(AgentContext ctx,
Transform target)` needs a `Transform` in the `TargetRegistry`, and anything else is a clear
error when the action runs. Converting one into the other, a `Targetable` into its
`Transform` say, would take scene calls, which only `Runtime/Unity/` may make. #32 settled
the common case: `ProximityTargetSource` registers each `Targetable`'s `Transform`, so a
`Transform` parameter works with no conversion, and a method that wants the `Targetable` or
another component calls `GetComponent` on it. Revisit if games keep writing that
`GetComponent`: the fix is a conversion that `Runtime/Unity/` supplies, not scene calls in the
reader.

**Which targets an action takes (DR-020).** Proposed in the COMP 490 requirements
specification (3.4.2.2, October 2026), and built when both demos hit it (#190, workstream B): one
`target` enum serves every action, so a model could pair `complete_quest` with a place or
`quote_sale` with a stock entry. A target is registered with an optional **category**, a free
string the model never reads (`TargetRegistry.Register(id, target, category)`;
`ProximityTargetSource` passes each `Targetable.Category`), and an action names the categories it
takes in `TargetCategories`. A built-in guard, `TargetCategoryGuard` (§2.5), turns a wrong pair
into `none`, and `Execute` refuses one. That catches the pair after the model chose it and leaves
the schema alone, so it is on by default and changes nothing until a category is declared. Making
the pair unexpressible, the same move as state masking (rule 1 above), is the paired schema: a
separate target list per action inside the schema, an option that is off until an A/B with a
control arm shows it helps, because it changes what the model is constrained to.

The same decision gives an agent the categories it may ever be offered (`Agent.TargetCategories`),
an `AgentBehaviour` the action ids it registers (`OnlyActions`), and target sources a merge rule:
the same object offered by two sources is one target, and another object under one id is still an
error. `Documentation~/targets.md` is the developer's page.

### 2.3 Schema (`Runtime/Schema/`)

A provider-neutral `DecisionSchema` model built per request from the agent's currently
available actions and targets, then serialized by each provider.

**Two serializers are required, not one.** This is easy to miss because Ollama hides it:

```
DecisionSchema ──► JsonSchemaSerializer ──► Ollama, cloud APIs (they compile it to a grammar internally)
               └─► GbnfSerializer       ──► in-process provider (llama.cpp wants GBNF directly)
```

Ollama accepts a JSON Schema in its `format` field and converts it to a GBNF sampling
grammar for you. LLMUnity — and llama.cpp generally — expects **GBNF directly**. So the
in-process provider needs its own serializer emitting the same constraints (masked action
enum, target enum with the `no_target` sentinel, field ordering) in grammar form. Budget
this as real work in Phase 6b, roughly a day plus tests; it is not a free adapter.

Keeping `DecisionSchema` provider-neutral is what makes this a second serializer rather
than a second schema system — do not let provider-specific syntax leak into the model.

**Settled rules:**

1. **Field order: `action`, then `target`, then the free-text field (`statement`).**
   Generation is left-to-right; free-text-first makes the model chat first and then pick
   the action that agrees with its own chat (measured collapse to `none`). Worth +11.7
   accuracy points alone. For providers that need it explicitly (Gemini), emit
   `propertyOrdering`. The prototype named the field `dialogue`; it is `statement` in the
   framework because a country or colony does not have dialogue (DR-008). The measured rule
   is the *order*; the rename is unmeasured and is an early Phase 4 A/B run.
2. **`target` is REQUIRED, with a `"no_target"` sentinel in its enum.** Never optional
   (models omit it even when needed — measured 0/5 on a 4B model), and never `""` as the
   empty value (Gemini rejects empty enum strings with HTTP 400; `no_target` also gives
   the model a way to *say* "what you asked for isn't here").
3. **Do NOT add a reasoning/chain-of-thought field before `action`.** Measured: worst of
   five variants, below the unmodified baseline. Don't retry without new evidence.
4. Few-shot block: assembled at request time from each registered action's
   `ExampleStimulus` + a `PreferredExampleTarget` **that the verb sensibly applies to**
   (blind rotation produced "Pick up the Blacksmith" — a nonsense demonstration), plus an
   idle example answered with `none`, whose stimulus is the profile's `IdleExampleStimulus`
   (#15), and one negative example showing a refusal with `no_target`. The idle example has
   never been measured on its own; with vs without it is owed in Phase 4
   ([findings](llm-wiki/findings.md)). An agent built in code has no profile, so it has an idle
   example only when `Agent.IdleExampleStimulus` or the call gives one (#190). An action may
   also carry a `CounterExampleStimulus`, a line that touches its subject but asks for nothing,
   shown answered with `none` right after its own example (#190). Any example but the refusal
   can also show a statement, after its target (#190 G14: a guard answered with its idle
   example's stimulus, the only line it was shown). With `DecideOptions.ExampleTargetFallback`,
   an example whose preferred targets are all missing names the first target its action takes
   instead of being left out, skipping a target the stimulus mentions, and a target implementing
   `INamedTarget` is called by its name (Living Vale #20). Any other is called by its id's words,
   "training dummy", adopted on 9 November after an A/B found it within noise of "TrainingDummy".
   The fallback measured worse on impossible requests and stays off; the rest are unmeasured, and
   none becomes a default before Phase 4's A/B (#151).
   **Example utterances must never overlap the evaluation prompt set** (see Phase 4),
   counter-examples and statements included. Few-shot was the largest single lever measured:
   +35 points.
5. **A local model reads no schema** (findings, 10 October 2026), so neither the action list nor
   the target ids reach it unless the prompt carries them. `DecideOptions.ListActionsAndTargets`
   (#190) lists both in the system prompt, the targets capped at `MaxListedTargets`. On by
   default since 24 November 2026 (DR-027), after the A/B on the 209 set put `qwen3.5:4b`
   6.7 points ahead, beyond noise.
6. **The paired schema** (DR-020): with `DecideOptions.PairTargetsWithActions`, off by default,
   each action is offered with only the targets it takes, as a root `anyOf` of complete objects
   that keep the field order above. The flat fields stay as they were, so the prompt is unchanged.
   Unmeasured on accuracy and owed an A/B (#151).

### 2.4 Providers (`Runtime/Providers/`)

```csharp
public interface ILLMProvider {
    string Name { get; }
    ProviderCapabilities Capabilities { get; }   // constrained decoding? property ordering? enum-of-empty-string?
    Awaitable<ProviderResult> RequestAsync(DecisionRequest req, CancellationToken ct);
}
```

- `OllamaProvider` first (port from prototype's `OllamaClient`: non-blocking, `think:false`
  for Qwen-family reasoning modes, `num_ctx` configurable, telemetry from the response
  envelope). Its default endpoint is `http://127.0.0.1:11434`, not `localhost`: on Windows
  `localhost` resolves to IPv6 first, Ollama listens on IPv4 only, and the prototype's
  Python probes paid about 2 s a request for it ([findings](llm-wiki/findings.md)).
- The abstraction must absorb **schema dialect differences** (that's why `Capabilities`
  exists), not just base URLs. This was proven necessary, not speculative.
- The provider is *untrusted* by design: everything in 2.5 runs regardless of what the
  provider claims to guarantee, so a plain-chat provider with no constrained decoding is
  still contained.
- **Token probabilities, where the backend has them.** The grounding guard (§2.5, DR-016)
  reads, token by token through the model's target, how much of its probability could still
  lead to a target on the list. So `ProviderCapabilities` states
  whether a provider reports token probabilities, and `ProviderResult` carries them for the
  answer. Ollama returns them from before the schema's mask (`logprobs`, checked on 0.34.2),
  for about 0.07 s a decision. LLMUnity's `LLMClient` has an `nProbs` setting for the
  in-process provider, not yet tried; cloud vendors differ by model.

**Three providers, three different jobs.** These are not redundant — each exists because
the others cannot do its job:

| Provider | Job | Why the others can't do it |
|---|---|---|
| `OllamaProvider` | **Development.** Swap models in seconds, no packaging, easy benchmarking. | Requires the player to install Ollama and run a server — **not shippable in a game.** |
| `InProcessProvider` | **Shipping.** Model runs inside the game process; player installs nothing. | The only option that actually ships. |
| **Cloud API providers** (`GeminiProvider`, `OpenAIProvider`, …) | **Optional / comparison.** Higher quality for low-frequency decisions; a reference labeller when building the eval set. | Per-request cost collapses at many-agent scale (Appendix A), and needs a network. |

**Beside them ships one that is no model at all.** `ScriptedProvider` (#190, workstream E)
answers with replies the developer scripted, keyed by agent and stimulus or chosen by a
callback, after a latency of their choosing, and `ScriptedProviderConfig` makes it an asset like
any other. It is for tests, headless captures and showing a game with the model off, and it
never passes for a model: its name and every reply's model are `scripted`, so telemetry and
reports say so. The package's `Documentation~/providers.md` documents it.

**The cloud tier is plural by design.** The goal is not "support Gemini" but "support cloud
APIs generally", with each vendor behind the same `ILLMProvider`. Gemini is simply the
first one implemented, because it is what the prototype measured against — so its quirks
are documented, and it doubles as the conformance reference for the next provider.

Expect vendors to differ in ways the interface must absorb, not paper over. Already
observed with Gemini: empty strings rejected as enum values, property ordering that must
be stated explicitly rather than inferred, and rate limits that need budget caps in code.
A second vendor will surface its own list. `ProviderCapabilities` exists for exactly this.

**Where configuration lives (DR-013).** Endpoint, model, context size, timeout, requests
in flight and the session budget are a **provider config asset** — several may exist in one
project. A Project Settings page names only the project default and the two evaluation arms.
Resolution is agent override → scene override → project default, so an agent with an empty
provider field works with no configuration at all, and swapping models is selecting a
different asset rather than editing every agent in the scene. The config that actually
resolved is recorded in telemetry, so a misbehaving provider never needs guessing about
which of the three levels won.

#### The in-process provider — how the framework actually ships

> **Plan of record: LLMUnity.** Rationale, options considered and revisit triggers are in
> [DR-001](#dr-001--in-process-inference-via-llmunity). Treated as probable rather than
> final until Phase 6b begins.

This is the provider that closes the "players don't have Ollama" gap, and it should not be
written from scratch. [**LLMUnity**](https://github.com/undreamai/LLMUnity) (undreamai,
Apache-2.0) already embeds llama.cpp in Unity: GGUF loading, CPU/GPU backends across
Windows/macOS/Linux/Android/iOS, streaming, and — importantly — **GBNF grammar support**,
which is the same constrained-decoding mechanism this framework's schema layer depends on.

Building that yourself means shipping and maintaining native llama.cpp binaries for every
platform. That is months of work, is not the project's contribution, and is a solved
problem. Wrap it instead:

```csharp
// Adapts the framework's provider-neutral schema to LLMUnity's GBNF grammar API.
public sealed class LLMUnityProvider : ILLMProvider { ... }
```

**Clarifying scope so this isn't mistaken for our contribution:** LLMUnity is *inference
plumbing* — it runs a model and returns text. Its `FunctionCalling` sample is a hardcoded
grammar over three zero-argument methods (`Weather()`, `Time()`, `Emotion()`) dispatched
by reflection, with no parameters, no state filtering, and no post-generation validation.
Everything in §2.2–§2.5 — the action registry, state masking, target whitelisting, the
grounding guard — sits *above* it and is exactly what it does not provide. It is a
dependency, not a competitor.

**Dependency isolation — and why it is not optional.** LLMUnity is distributed as
`ai.undream.llm` through **OpenUPM, which requires the consuming project to add a scoped
registry** to its `manifest.json`. Unity's Package Manager will not resolve it from a
plain `dependencies` entry.

That means: if you declare LLMUnity as a hard dependency, **every developer who installs
your framework must set up a scoped registry** — including the majority who only want the
Ollama or cloud path and will never run a model in-process. That is real, avoidable
friction on your install story, on top of pulling native binaries nobody asked for.

So do **not** declare it in `dependencies`. Ship the in-process provider as **either** a
separate optional package (`com.<team>.<pkg>.llmunity`) **or** an assembly guarded by a
version define, so it compiles only when LLMUnity is present:

```jsonc
// in the provider's asmdef
"versionDefines": [
  { "name": "ai.undream.llm", "expression": "", "define": "TROUPE_LLMUNITY" }
]
```

Your README then reads: *"Want the in-process provider? Install LLMUnity (this adds a
scoped registry) and `LLMUnityProvider` becomes available automatically."* Developers who
don't need it install nothing extra and never see a registry prompt.

**Pin an exact version, never a range.** LLMUnity tracks llama.cpp, which makes breaking
changes regularly; an unpinned dependency means an upstream release can silently change
your measured behaviour. Upgrade deliberately, and re-run the Phase-4 eval suite as the
regression check when you do.

**A useful diagnostic property of having two local providers:** when in-process results
look wrong, run the identical decision through `OllamaProvider`. Same model, same schema,
different transport — if they disagree, the bug is in your GBNF serializer or the
provider wrapper, not in the framework. Keep both working for this reason alone.

**Licensing checks before depending on it** (cheap now, awkward later):
- LLMUnity is Apache-2.0 — compatible with an MIT framework. Attribution requirements
  are satisfied by keeping its license file with the distribution.
- **Model weights carry their own separate licenses.** Qwen models are generally
  permissive; some other families ship custom terms with real restrictions on commercial
  use. The moment a demo build *bundles* a `.gguf`, that model's license applies to your
  build — record which model and which license in the wiki.
- Download size and VRAM are now product decisions, not lab curiosities: a ~1 GB model
  added to a game download, coexisting with the renderer inside an 8 GB card
  (Appendix A). This is what makes the "how small can the model be" study a
  *shippability* question.

### 2.5 Validation (`Runtime/Validation/`) — the actual product

An ordered guard pipeline every decision passes through before any handler executes:

```csharp
public interface IDecisionGuard {
    GuardVerdict Inspect(DecisionRequest req, AgentDecision d);  // Pass | RewriteToNone(reason) | Reject(reason) | ReplaceStatement(reason, statement), #266
}
```

Built-ins, in order:
1. **SchemaLegalityGuard** — actionId is registered and currently available; targetId is
   in the registry or `no_target`, and an action that needs a target got a real one.
   (Execution-time re-check of what the grammar should have enforced — providers are
   untrusted.)
2. **TargetGroundingGuard: did the model want something that is not on the list?** It runs
   on every decision unless the caller turns it off for that call. From the same request's
   token probabilities (§2.4), it reads, at every token of the model's target, how much of
   the model's probability could still lead to a target on the list, and keeps the lowest.
   Below 0.8, a threshold calibrated in Phase 4, it rewrites the decision to `none`. Since
   #244 a call may set the threshold (`DecideOptions.TargetGroundingThreshold`), and Ollama
   reports 20 alternatives a token rather than 5, so a spread over many legal targets is not
   read as doubt (DR-016's amendment of 11 November).

   - **"Attack the scarecrow."** scores 0.05, because the model wanted to write "sc…".
   - **"Go to the south tower."** scores 0.007 on the 2B. The start "south" fits
     `south_gate`, but the model then wanted "tower", and no south tower is listed.
   - **"Attack the training dummy."** scores 0.998.

   It needs no word lists, so a paraphrase ("Hit the mannequin.", 0.99) or a reference
   resolved from the previous turn ("Attack it.") passes. Telemetry records the number on
   every decision. DR-016 has the measurements and the options it beat.

   **Why it exists.** A model forced to answer from the target list swaps a missing target
   for a legal one: "Attack Godzilla" attacks the training dummy. That is the worst failure,
   because it looks like obedience. The swap shows in the model's own probability. On a probe
   of 130 prompts in three scenes, the guard took a 2B model from 83 to 108 correct and a 4B
   from 113 to 124. It turned away three good requests the 2B would otherwise have carried
   out, and none on the 4B ([findings](llm-wiki/findings.md)).

   **On by default, whoever calls.** The framework cannot tell a player's line from
   something the game raised, and must not guess (DR-008), but the guard does not need to
   know. A guess and a free choice look different in the numbers. When nothing specific was
   asked for and two targets are equally good, the model splits its probability between
   them, and all of it stays on the list, so the guard passes. Only probability that went to
   something absent counts against the answer. In the probe's open choices, such as "Climb
   either watchtower and look out.", the 4B was only 0.43 sure of the tower it picked, yet
   0.98 of its probability stayed on the list, and the guard passed every one. It refused one
   good game-triggered decision, on the 2B, which weighed writing the event's own word
   "weapon" (0.77). `DecideOptions.CheckTarget` turns it off for one
   call, for a developer who would rather the agent act on its best guess than do nothing:

   ```csharp
   // Checked: the default, whoever is calling.
   await guard.DecideAsync(stimulus);
   // Not checked, for this one call.
   await guard.DecideAsync(stimulus, new DecideOptions { CheckTarget = false });
   ```

   **Without token probabilities**, on a provider that cannot report them, the guard records
   that it could not run. The fallback is the next best option that costs nothing: one line
   in the system prompt, saying that only the listed things are here and the model must never
   act on a different one. `PromptBuilder` adds it when `CheckTarget` is on and the provider
   reports no probabilities. The probe's form of it, a rule pointing at an "Around you" list of
   the targets, measured 2B 73 → 88, 4B 98 → 101 (DR-016). The line as built (#107) carries the
   target ids itself and names no player, since the prompt has no such list (DR-008). That
   wording is unmeasured until Phase 4 runs it against the probe's form.

   **Limits.** A near miss the model takes for the listed thing passes: Excalibur for the
   sword on the 2B, a bucket for the barrel and a lantern for the torch on the 4B. So does a
   pronoun the model resolves to the wrong thing ("Attack it!" after the player mentioned a
   dragon). On a small model, a paraphrase that starts like the right id can be refused. The
   2B began writing "healing" for "Pass me the healing draught.", and the schema completed
   it as `health_potion`, which was right; the guard read the unfinished "healing" and
   refused. A wrong action on the right target
   ("That's an interesting sword you have." picks the sword up) is beyond any target check;
   only model scale fixed it (Appendix A). Any change to the threshold or the signal needs
   an A/B run with a control arm before it ships.

   **The name check it replaces** required the chosen target's name to appear in the
   player's line. Measured on the same probe, it refused 15–16 good requests per model,
   paraphrases and "it". On the 4B it scored below no check at all, 89 against 98. It is no
   longer built in. A developer who wants strict wording can add it as their own guard
   (item 3).
3. **TargetCategoryGuard: is the target a kind the action takes?** (DR-020, #190.) An action
   that names `TargetCategories` is held to them: a target in another category, or in none, is
   rewritten to `none`. It runs after grounding, so declaring categories never changes what that
   guard reads, and `Execute` runs it again after the legality re-check. An action that names no
   category always passes, which is why it is on by default.
4. Developer-supplied guards append here (game-specific rules: line-of-sight, cooldowns…).

A guard rewriting to `none` is a **contained refusal**, not an error — telemetry records
which guard fired so the eval harness can distinguish "model right", "model wrong but
contained", and "model wrong and executed". After a rewrite, the agent's `statement` no
longer matches what it does: it says "Attacking the dummy!" while nothing happens. So the
guard's reason travels with the result, and the developer supplies the line
(`Agent.RefusalStatement`), or asks the model for one in a second, short request only when a
guard fires (`DecideOptions.AskForRefusalLine`, its wording unmeasured). With neither, the
statement is empty: honest, where the model's original is not (#109).

**Still open, for Phase 4.** The threshold comes from 130 prompts that one person wrote for
three invented scenes, eight of them open choices. Phase 4 calibrates it on the 200+ prompt
set and re-measures through the in-process provider. The 2B answered `none` to six of the
eight open choices by itself, before any guard ran. Whether a few-shot example of a free
choice fixes that is a Phase 4 A/B. When a request names one thing but the probability splits
between two listed targets, asking the player which one they meant may beat guessing, as
KnowNo does (DR-016).

### 2.6 Scheduling (`Runtime/Scheduling/`)

Port the prototype's single-queue serialization as the starting point (measured safe: 5
simultaneous requests, 0 cross-talk), then extend: priority tiers (player-facing preempts
background), per-request cancellation, and a hard per-session request budget for cloud
providers (the Gemini probe scripts were budget-capped for a reason — keep that
discipline). Full scheduler redesign is Phase 6+; don't gold-plate it early. Known
ceiling to state honestly: serialized local inference ≈ 21s for 30 agents/round.

**Priority is declared by the caller (DR-015).** `DecideOptions.Priority` — player-facing
by default, or background — is how the queue tells a request a human is waiting on from one
nobody asked for. It has to come from the caller because the framework never classifies why
an agent is being asked (DR-008): a developer's own `Update` loop, a behaviour-tree node and
a coroutine all look identical to us otherwise, and at a ceiling of ≈21 s for 30 agents that
distinction is the difference between a responsive NPC and a queue full of ambient chatter.

**Around the queue (DR-015 as amended, DR-019).** Model warm-ups, unloads and lists skip it.
Each provider has a `ProviderHealth` the queue's results feed, with an opt-in back-off for
background requests while it is down. Each agent can hold a backlog in front of it, so it
decides one call at a time.

### 2.7 Editor (`Editor/`)

Custom inspectors for `AgentProfile` (identity fields, the drag-in list of action assets —
#15) and `AgentBehaviour` (profile, optional provider override, the targets it discovered —
DR-013, DR-014), `Create → Agenerela → …` menus, and a **Decision Log window** streaming
per-decision telemetry (chosen action, guard verdicts, latency, token counts). The log
window is not a luxury — it is how a developer debugs "why did my agent do that", which is
the framework's main support burden. Built **last** (Phase 5), once the data shapes
underneath have stopped moving.

**The exception is the Prompt Set window, built in Phase 4** (DR-017), because Phase 4 is
where the 200 prompts and their second annotator are needed. It writes and labels prompts
against a chosen agent profile: the expected action is picked from the profile's actions,
so a prompt cannot name an action the agent lacks, and a stimulus that repeats an action's
`ExampleStimulus`, `CounterExampleStimulus` or a statement is flagged (hard rule 4). Labelling is blind: the annotator sees the
stimulus, observations and state, never the expected answer, anyone else's label or the
model's reply. Each annotator's answers go to their own file, so two people labelling at
once never edit the same one. The Evaluation Report (screen 4) reads the same format and
reports their agreement.

**The profile inspector shows the idle example on the `none` row.** `none` appears as a
locked last row of the action list (screen 1 of [`docs/design`](design/README.md)). Other
rows expand to show their action's example stimulus, so the `none` row expands to show and
edit `IdleExampleStimulus` — the example for `none`, where a developer looks for it. The
value stays on `AgentProfile`, because `none` has no action asset (#8). Until this inspector
exists, a `[Header("Idle example")]` sets the field apart in the default Inspector. This came
out of the review of #56, where the field read as a stray that belonged on an action.

### 2.8 Observations (`Runtime/Observations/`) — how an agent learns what is around it

`DecisionRequest.Observations` is what the agent knows right now, and it sits *after* the
few-shot block, immediately before the question — the last thing the model reads. That
placement makes it the most powerful block in the prompt and the most damaging place to put
noise. Everything in this module exists to fill it deliberately.

A developer can always pass observations per call, and always could (DR-008). This adds the
alternative, for agents that should notice their own surroundings rather than be told:

```csharp
public interface IObservationSource {
    IEnumerable<string> Observe(AgentContext ctx);   // pulled at decision time
}
```

**Pull-based, never a push bus.** Sources are asked during the decision, in order, and
return short natural-language lines. Nothing accumulates between decisions; the moment this
becomes a subscribe-and-accumulate blackboard we inherit every blackboard problem and lose
the ability to say what an agent knew at one instant.

**Composition and budget.** An agent holds an ordered list of sources; per-call
observations append last. The framework then applies a **hard cap** to what the sources add
and records what it dropped in telemetry. The per-call lines, which the developer chose for
this call, are always sent and count against the cap. The sources fill what is left (#91). The cap is not tidiness — the measured good arm ran a 143-token
prompt against a 332-token prose baseline, and an unbounded gatherer is the easiest way to
regress accuracy while looking like a model problem.

**Sources that read the scene live in `Runtime/Unity/`.** Nothing else in the runtime may
touch a scene (§1.2, DR-011), so scene inspection ships there:

- `Targetable` — one component a developer puts on a scene object, carrying its **id**, a
  one-line self-description ("The gate is open.") and a category. It is deliberately the
  same component that makes the object nameable (DR-014): an object an agent can notice and
  an object it can refer to are the same object, and having one component guarantees the
  line the agent reads and the id it may choose come from the same place.
- `ProximityObservationSource` — collects lines from `Targetable`s within a radius, nearest
  first, so the cap truncates the far ones rather than arbitrary ones.

**An LLM summariser is one source, not a stage.** A source may call a model to compress a
large world state into prose, and it implements the same interface as any other — a front
door, not a branch in the pipeline. Three conditions apply, and they are what keep it from
breaking the rest of the framework:

1. **Cached and invalidated by an event** — per turn, per world change — **never run per
   decision.** A summary call per decision doubles latency, and the serialized queue is
   already ≈21 s for 30 agents.
2. **Registered target ids appear verbatim.** The model answers with ids, so observations
   should use them. A summariser that turns `tower` into "the big stone tower" leaves every
   agent that reads it to map the paraphrase back to the id, which is unmeasured and may
   cost accuracy. This condition was first written to protect the lexical name check, which
   DR-016 replaced; it still holds for this reason.
3. **Recorded as part of the arm in any evaluation run.** Generated observations are
   non-deterministic input, and a run that varies its own inputs cannot resolve a 10-point
   noise floor.

**Settle it by measurement, not by argument.** "Templated observations vs LLM-summarised
observations" is a clean Phase 4 A/B with a control arm. Build the interface in Phase 2,
when observations first reach a model; run the comparison in Phase 4 and record it in
`docs/llm-wiki/findings.md` (DR-012).

### 2.9 Memory (`Runtime/Memory/`) — what an agent remembers between decisions

**Status: short-term memory built in Phase 2 (#90, via #104).** `Agent.Memory` holds a
`RollingHistory` of its own by default, which fills `DecisionRequest.History`; the rules below
are the ones it was built to. Saving memory with the game, and memory that waits until the
game acts on a decision, came with #190 (DR-018); long-term memory is still open. This section
records what memory is for and the rules it has to follow.

**What it is for.** Without memory every decision starts from nothing. The guard cannot
follow "Follow me." with "Now wait here.", and it forgets that the player threatened it a
minute ago. Observations (§2.8) say what is true *now*; memory says what *happened*. They are
kept apart on purpose: §2.8 forbids anything accumulating between decisions, and memory is
the one deliberate exception, bounded and owned by a single agent.

```csharp
// The shape #90 settled.
public interface IMemoryStrategy {
    IReadOnlyList<string> Recall(AgentContext ctx);            // turns for this request, oldest first
    void Remember(AgentContext ctx, DecisionRequest request,   // after the guards have run; the
                  DecisionResult result);                      // request holds the stimulus as sent
}
```

**The default is short-term:** `RollingHistory(turns: 6, maxTokens: 256)` (§2.1), the last six exchanges,
oldest first. Where they go in the prompt is already fixed by `DecisionRequest`: after the
system side (system prompt, few-shot block, observations) and before the stimulus, which
stays the final user turn.

**Rules Phase 2 must keep:**

1. **Remember what happened, not what the model said.** A turn records the decision
   `DecideAsync` returns, after any guard has run, never the provider's raw text. If the
   grounding guard (Phase 3) rewrote "attack the training dummy" to `none`, memory
   holds `none`. Otherwise the next request tells the model it attacked something it never
   attacked, and the provider's untrusted output (§2.4) gets back in through the side door.
2. **One memory per agent instance.** Ten guards share one `AgentProfile` (#15), never their
   memories. An agent with no scene remembers the same way: a country's turns are the
   reports it read and the moves it made.
3. **Bounded by tokens, not only by turns.** History sits closer to the question than any
   other block, so §2.8's warning about placement applies with more force, and every turn is
   paid for on every request. The measured good arm ran a 143-token prompt (Appendix A) and
   the queue's ceiling is ≈21 s for 30 agents (§2.6). So the window gets a token cap, and
   telemetry records how many turns were sent and how many were dropped. #16 already lists
   truncating history to `num_ctx` as Phase 2 work.
4. **How a turn names its speaker is decided once, in Phase 2.** #90 decided it, and the
   remarks on `DecisionRequest.History` hold it: two entries per exchange, the stimulus as it
   was sent, label included, then the decision as the schema's JSON.
5. **Memory works with the grounding guard, not around it.** The guard reads where the
   model's probability went (§2.5, DR-016). So "Attack it." after "Do you see the training
   dummy?" passes when the model resolves "it" to a target on the list, and is refused when it
   reaches for something that is not there. On the probe the 2B resolved 2 of 3 such
   references and the 4B all 3. The legality guard
   and `Execute`'s re-check still run on every decision, whatever the history says.

**Long-term memory is a strategy, not a new stage.** Remembering beyond the window, such as
that the player lied yesterday or which faction betrayed which, fits behind the same
interface: a strategy that keeps facts, or one that summarises old turns. A summarising
strategy obeys the three conditions on the LLM summariser in §2.8: cached and refreshed by an
event rather than per decision, registered ids verbatim, and recorded as part of the arm in
any evaluation run. It is not planned for Phase 2; the interface simply must not rule it out.

**Measure it like any other block.** No measurement in Appendix A covers history, so nothing
is known yet about how it moves accuracy. Phase 4 owes multi-turn cases in the labelled set,
each with its history staged like any other precondition (§4, item 4), an A/B of history on
against off, and a comparison of window sizes, all recorded in `docs/llm-wiki/findings.md`.

**Saving memory with the game (DR-018).** Memory lives in the agent object, so it is gone
when the scene unloads. Living Vale needed it saved, so a strategy that can be implements
`IExportsMemory` beside `IMemoryStrategy`: `Export()` gives a plain `MemorySnapshot`, the
exchanges in the encoding of rule 4 plus a string for the strategy's own data, and
`Import(snapshot)` restores it. `RollingHistory` does both, and imports only a snapshot of its own
format, which `CanImport` checks without importing.

**Remembering only what the game acted on (DR-018).** Rule 1 says memory holds what happened.
A reply the game drops as stale did not happen, but `DecideAsync` has already remembered it.
`Agent.MemoryCommit = MemoryCommit.OnExecute` holds each decision on its result until
`Execute` carries it out, or the game calls `Commit` or `Discard`; the default, `OnDecide`, is
unchanged. `Documentation~/executing-and-memory.md` has both.

**Starting afresh (DR-018, amended).** GreyBoxVillage started an agent over mid-game by
destroying its `AgentBehaviour` and adding it again. `Agent.Reset()` does it in place: it cancels
the agent's own decisions wherever they wait, drops those held for `OnExecute`, and clears memory
through `IClearableMemory`, an optional interface `RollingHistory` implements.

---

## 3. Build order — phases, each independently shippable

| Phase | Deliverable | Definition of done |
|---|---|---|
| **0. Skeleton** | Repo + package layout of §1 | Checklist §1.3 all green |
| **1. Core + Actions + Schema** (pure C#, no LLM, no scene) | `Agent`, `ActionDefinition`, registries, `DecisionSchema` builder + Ollama-dialect serializer | EditMode tests prove: state masking (following agent's schema omits `follow_player`); `target` required w/ `no_target`; field order action→target→statement; few-shot block matches registered actions and rotates only sensible example targets; empty target-registry removes `target` property entirely. **All testable without any model running — this is why Phase 1 has no LLM.** **Passed 11 October 2026** (#11, via #84) |
| **2. OllamaProvider + queue + memory** | End-to-end decision in a sandbox scene, with short-term memory (§2.9) | PlayMode test (tagged `RequiresOllama`): one agent, five actions, live decision round-trip < 5s; telemetry fields populated; provider failure (missing model) surfaces as a typed error, not an exception leak. EditMode tests for `RollingHistory`: it fills `DecisionRequest.History` oldest first within a token cap, records the decision `DecideAsync` returns rather than the provider's raw answer (so a Phase 3 guard's rewrite is what gets remembered), and keeps one memory per agent instance. **Passed 25 October 2026** (#94, via #111): a warm decision took 0.23 to 0.56 s on `qwen3.5:2b`, an RTX 5080 (findings, 25 October) |
| **3. Validation pipeline** | Guards of §2.5 wired between provider and handler | EditMode tests with hand-built fake decisions: substitution attack rewritten to `none`; unavailable action rejected; an action that needs a target, answered with `no_target`, rejected; guard verdicts appear in telemetry. With `CheckTarget` on (the default), a decision where less than the threshold of the model's probability stayed on the target list is rewritten to `none`, and one split between two listed targets passes; with it off for a call, the guard does not run on that call; a provider that reports no probabilities is recorded as such rather than passing silently. Integration: prototype's "impossible request" suite passes ≥ 95% on a 2B model. **Passed 3 November 2026** (#110, via #137): the suite's 20 prompts scored 19/20 on `qwen3.5:2b` with the guards on and 18/20 with the target check off, in one session on an RTX 4060 Laptop and Ollama 0.40.14; its six impossible requests scored 6/6 against 5/6 (findings, 3 November) |
| **4. Evaluation harness** | The measurement instrument — **before more features**, and the Prompt Set window that writes and labels its prompts (§2.7, DR-017) | 200+ labelled prompts (grow from the prototype's 53), each declaring its required precondition state, and covering game-triggered stimuli (events, reports, turns) as well as player commands rather than mostly commands; runner executes A/B (two configs, same model/session) and writes a classified report (correct / wrong-legal / contained / rejected / pipeline-error); second annotator labels a subset blind in the Prompt Set window, agreement reported (for this gate, an AI-assisted review record stands in for the blind pass: DR-032). Methodology checklist (§4) committed to the wiki. **Passed 3 December 2026** (#150): 209 scored prompts, 118 game-triggered (56%), each declaring its state; the classified A/B on the whole set, all guards on against none, scored 184/184 on `qwen3.5:4b` and 149/149 on `qwen3.5:2b`, and every answer the guards stopped was wrong (requests 008 and 008b, findings, 30 November and 1 December); agreement with the AI record (DR-032), 55 of 58 with Maxim (kappa 0.931) and 15 of 15 with Yevhen, its three splits settled on 3 December; `docs/llm-wiki/measuring.md`; `Phase4GateTests` checks all six rules with no model. The gate report is `docs/llm-wiki/runs/2026-12-01-phase4-gate-report.md` |
| **5. Editor tooling** | §2.7 | A developer with zero framework knowledge builds a working 3-action agent in an empty scene in < 15 min without editing framework source (actually run this test on a teammate) |
| **6. Cloud API providers** | Proof the abstraction is real, and the path to supporting any vendor | At least one cloud provider (Gemini first — it is what the prototype measured) runs the same eval subset through `ILLMProvider` with **zero framework-code changes**: a provider class plus config, nothing more. A **provider conformance test suite** exists that any future vendor must pass, so adding OpenAI or Anthropic later is implementing an interface rather than editing the framework. Budget caps and RPM throttling enforced in code, not convention |
| **6b. In-process provider** | `GbnfSerializer` (§2.3) + `LLMUnityProvider` — the one a player can actually run (§2.4) | A **built player executable** (not the Editor) runs agent decisions with **no Ollama and no network** — the deliverable that makes "local-first" true rather than aspirational. Also: GBNF serializer emits the same constraints as the JSON-Schema path (unit-tested against the same `DecisionSchema` fixtures); same eval subset passes within noise of the Ollama arm; LLMUnity pinned to an exact version and **not** in `dependencies` (version-defined, so users who don't want it never add OpenUPM's scoped registry); model file's license recorded in the wiki |
| **7. Samples** | Three tiny in-package samples (`Samples~/`): minimal agent, targeted actions, custom provider | Each is tens of lines with no art; all three import cleanly via Package Manager into a blank project |
| **8. Demo games** | `Demos/` — three near-polished games, each its own Unity project: `CompanionRPG`, `GreyBox2D`, `GreyBoxStrategy` | Each game's asmdef references **only** the framework's public assemblies — no `InternalsVisibleTo`, no copied framework code — and the game loads the package by relative `file:` path. `GreyBoxStrategy` drives a faction agent with no Transform through the same `Agent` API as a talking NPC. See §1.6 and DR-010 — this phase runs *in parallel* with 2–7, not after |

From Phase 1 on, a phase's row records the day its gate passed; the lowest-numbered phase
without one is the phase in progress. What has merged since is in the changelogs.

**Demo games run alongside phases 2–8, not after them.** They are the integration test for
every phase — start `GreyBox2D` as soon as Phase 2 produces a working decision, and let it
break loudly whenever the API changes. Suggested cadence:

| After phase | Demo milestone |
|---|---|
| 2 (provider works) | `GreyBoxVillage` — the guard's placeholder string matching, from #19's grey box, gives way to a real decision. First proof the API is usable from outside the package. Then `GreyBox2D`: the same API in a second genre, no art yet. |
| 3 (guards) | `GreyBoxStrategy` — a **faction** agent with no Transform and no dialogue box. The thesis demo; build it early, because if the API can't express a non-NPC agent you want to know in month two, not month eight. |
| 5 (editor tooling) | `CompanionRPG` — started last on purpose: it's the demo that benefits most from Inspector tooling existing. |
| 8 | A player build of each game for the review presentation. Polish on all three runs through COMP 491 (§6.5). |

Phases 1–3 are the critical path and port proven prototype logic — low research risk.
Phase 4 is deliberately *before* editor polish: every accuracy claim after it inherits its
credibility from that instrument. If the semester compresses, cut polish first — a game's
art is the least load-bearing thing in the project — then drop `GreyBox2D` entirely.
**Never** cut `GreyBoxStrategy`, which is the only demo that proves the genre-agnostic
claim, and never cut Phase 4.

---

## 4. Testing and measurement standards (settled — copy into the new wiki verbatim)

> **The rules below now live in [`llm-wiki/measuring.md`](llm-wiki/measuring.md)**, with what has been learned since and a before-you-run checklist. Update them there; this text is left as the plan first wrote it.

Before writing down any accuracy number:
1. **Control arm.** Baseline vs treatment on the identical prompt set, same model, same
   machine, same session. Single before/after runs are anecdotes — the prototype's
   baseline arm alone drifted 52.8%–64.2% across three otherwise-identical runs (n=53).
   Treat ~10 points as the noise floor at that n; grow n before trusting smaller deltas.
2. **One model resident.** `ollama stop` everything else before timing. Two models on an
   8GB card share compute and flatten every latency number toward the same value
   (observed directly).
3. **No few-shot/eval overlap**, even partial phrasings.
4. **Precondition state staged per case.** "Wait here" is only coherent for an agent
   currently following.
5. **Classify outcomes**, never a single percentage: correct / wrong-but-legal (the bad
   one) / contained-by-guard (the *safety layer working*) / rejected-when-expected /
   pipeline-error. A whitelist rejection scored as "failure" makes your own safety system
   look broken.
6. **Warm the model** (2–3 throwaway requests) so cold-load doesn't pollute the first arm.
7. CI: EditMode tests always run; PlayMode integration tests behind a `RequiresOllama`
   category so the suite is green on machines without a model.

A measurement issue, most likely explained on 5 October 2026: the prototype measured ~1.3s
mean latency in-Unity but ~3.5s from standalone Python scripts, same model/machine. The
scripts called `localhost`, which on Windows tries IPv6 first while Ollama listens on IPv4
only, and each request waited about 2.1 s for the failed attempt ([findings](llm-wiki/findings.md)).
Use `127.0.0.1` in probes and as the provider's default endpoint. Unity was not re-measured,
so until it is, trust *relative* comparisons within one environment over absolute latency
claims across environments.

**Not yet scheduled: VRAM monitoring.** Nothing watches GPU memory while a local model
runs. The one figure we have, a 2B model plus a minimal scene at 4.2 GB of 8 GB
(Appendix A), was a single reading, and item 2 above is checked by hand with `ollama ps`.
That matters because running out of VRAM does not fail: the part of the model that does not
fit runs from system memory or on the CPU, and every latency number after that is quietly
wrong. When someone picks this up, record first and build a dashboard later, if ever:

- **During measurement.** The benchmark scripts and the Phase 4 harness log, per arm, which
  models are resident and how much of each sits in VRAM — Ollama's `/api/ps` reports `size`
  and `size_vram` for each model, and `ollama ps` shows the CPU/GPU split — and flag a run
  where a second model is loaded or the model is not fully on the GPU. On NVIDIA hardware
  `nvidia-smi` gives the whole card's usage, renderer included.
- **In a game.** Once the in-process provider ships (Phase 6b), the model shares the card
  with the renderer, so a developer needs to see the headroom. Telemetry or the Decision
  Log window (§2.7) is the natural place for it.

---

## 5. Positioning and scope guardrails (so reviews go well)

- **Say**: "the framework replaces the top-level behavior-*selection* node — where
  hand-authored condition trees grow combinatorially." **Never say** "replaces behavior
  trees": a BT ticks in microseconds deterministically for free; this decides in ~1–3s at
  95–100% with guards. Kelley 2024 (*Behavior Trees Enable Structured Programming of
  Language Model Agents*) argues BTs are the scaffolding *around* LLM agents — have an
  answer ready.
- **Differentiator to lead with**: genre-agnostic *agents* (factions, colonies), which no
  conversational-character product (Convai, Inworld) serves — and which is exactly the
  workload where per-request cloud billing collapses (~$165/player/100h at 30
  continuously-deciding agents vs ~$1.53 for one companion). Local-first is the correct
  engineering choice for that workload, not a budget apology. Ship local by default;
  support cloud via `ILLMProvider`; let developers choose with the numbers.
- **Honest constraint to state, not hide**: model + minimal scene already measured 4.2GB
  of an 8GB card. "How small can the model be under full scaffolding" (0.8B/2B/4B study
  on the Phase-4 eval set) is the shippability question — schedule it, cite it.
- **Out of scope, permanently**: solving "who pays for inference in shipped games";
  letting the LLM touch Unity state directly (it selects from registered actions,
  full stop); accuracy work without the Phase-4 instrument.

---

## 6. Team and course administration (the non-code things that sink projects)

### 6.1 One repository — settled, with one caveat

**Use one repo for the package, the demos, the dev project, the wiki, and the tools.**
For a team of six it is clearly correct:

- **Atomic commits.** Change the API and update every demo in the same commit. With split
  repos, every breaking change becomes a two-repo dance and the demos drift.
- **The demos are your integration tests.** They should break in the same CI run that
  builds the framework, not silently rot in another repository. Each game is its own
  Unity project (DR-010), so that CI run has to compile every one of them (§6.3).
- **One clone for reviewers.** Your advisor and panel see everything at once.
- **No submodule pain.** Git submodules are the single most common source of "it doesn't
  build on my machine" in student projects.
- **Consumers don't get the demos.** With `?path=`, only the package subfolder is
  *installed* into a consuming project — the demos and dev project never appear in a
  user's `Packages/` folder. The convenience costs your users nothing in what they end up
  with.

*Caveat:* UPM resolves a git dependency by cloning the repository before extracting the
subfolder, so total repo size can affect install time even though installed size doesn't
change. Keep the games' art proportionate, use LFS, and this stays a non-issue at
student-project scale. Revisit only if the repo grows into the gigabytes — which three
near-polished games (DR-010) make a real possibility rather than a theoretical one.

**Own the repo in a GitHub organization, not a personal account.** Free, takes two
minutes, and means the project survives either teammate's account, and access can be
granted to your advisor without transferring anything.

### 6.2 Unity workflow for a team

Unity + Git has specific failure modes. Agree on these in week one. This plan was drafted
for two people; the team is now **six**, which changes none of the rules below and makes
the scene-ownership one matter considerably more.

- **Pin the Unity version exactly.** `ProjectSettings/ProjectVersion.txt` is committed;
  if one person opens the project in a newer patch release it rewrites that file and can
  silently upgrade serialized assets. Nobody upgrades Unity unilaterally. Every game
  project uses the same version as `UnityProject/`, and CI fails if one differs.
- **Scenes and prefabs merge badly.** Two mitigations, use both: configure
  **UnityYAMLMerge** (ships with Unity, wire it up per `.gitattributes` above), and adopt
  the social rule *one person owns a scene at a time*. Most scene conflicts are avoided by
  talking, not tooling.
- **Branching:** `main` protected and restricted to the owner; **`test` is the integration
  branch** everyone branches off and opens pull requests into; short-lived feature branches;
  one teammate reviews each. A green `Repo hygiene` check is required before a pull request
  can merge into `test`. Review is also the most reliable way to keep the wiki's findings
  honest, since the reviewer is the one who asks "where's the A/B run?"
- **Force Text serialization + visible meta files** (Unity's default now — verify, don't
  assume).

### 6.3 CI — start smaller than you think

Unity in CI needs **license activation**, which for GitHub Actions (via GameCI) means
storing an activation file in repository secrets. It works, but it is fiddly and a classic
week-long time sink. Recommended sequencing:

1. **Phase 0–2:** CI runs only the non-Unity parts — markdown link check, Python probe
   linting. Run Unity EditMode tests locally before pushing. (Both checks are in
   `tools/ci/hygiene.py`, which `repo-hygiene.yml` runs, beside the ones for the hard rules
   a machine can check.)
2. **Phase 3+**, once the test suite is worth protecting: add GameCI with EditMode tests.
   Keep PlayMode/Ollama tests **out** of CI permanently — no runner has a GPU or a model,
   and tagging them `RequiresOllama` (per §4) exists exactly so CI can skip them.
   GameCI must also compile **every game project**, not just `UnityProject/` — until it
   does, checking that a framework change still compiles in each game is manual (DR-010).
   The hygiene workflow already finds every project by its committed
   `ProjectSettings/ProjectVersion.txt`; reuse that rule rather than listing projects.

Don't let CI setup block Phase 1. A green test suite you actually run beats a red pipeline
nobody looks at.

### 6.4 Quotas and limits to know before you hit them

| Thing | Limit | Matters when |
|---|---|---|
| GitHub LFS (free tier) | ~1 GB storage, ~1 GB bandwidth/month | Demo game art; three near-polished games plus CI pulls will find this fast. Each person can fetch only their own game's files (`Demos/README.md`) |
| Gemini free tier | ~15 req/min, ~1000 req/day | Any cloud eval run — budget-cap it in code, as the prototype scripts do |
| GitHub Actions (free) | 2,000 min/month private repos | Unlimited if the repo is **public** — another reason to open-source if IP policy allows |
| VRAM | 8 GB typical student laptop | Model + game must coexist; see Appendix A |

### 6.5 Map phases to the academic calendar

The eight phases are not evenly sized. A realistic two-semester split:

| Term | Phases | What you can demo at the end |
|---|---|---|
| **COMP 490** (fall) | 0–4, plus `GreyBox2D` and `GreyBoxStrategy` | A working, *measured* framework: agents decide correctly ~95% with guards, proven on two genres including a non-NPC faction agent. This is a complete, defensible result even if 491 went badly. |
| **COMP 491** (spring) | 5–8, plus `CompanionRPG`, polish on all three games, and the polished write-up | A framework other developers can actually use: Inspector tooling, second provider, samples, three near-polished demo games, final paper/poster. |

Deliberately front-loading measurement (Phase 4 in the fall) means **your headline claim
exists by December**. Spring is then about usability and presentation, which is far lower
risk than discovering in March that the accuracy story doesn't hold.

**Map your course's actual deliverables onto this now** — proposal, design document,
progress reports, poster, demo day, final report all have fixed dates, and they are
*deliverables*, not overhead. Put every one in the repo's issue tracker or a milestone
board in week one. Senior design projects fail on missed paperwork far more often than on
technical difficulty.

### 6.6 Divide the work along seams, not files

Split by **module boundary** so two people are rarely in the same file, and give every
module one owner who reviews changes to it. With six people that is roughly:

- **Core + Actions** (§2.1–2.2) — the agent, the decision types, the action registry.
- **Schema + prompt assembly** (§2.3) — the request the provider actually sends, and the
  measured rules baked into it.
- **Providers + Scheduling** (§2.4, §2.6) — the transport, the queue, the budgets.
- **Validation** (§2.5) — the guard pipeline, which is the product's safety claim.
- **Evaluation** (Phase 4) — the instrument every later claim depends on. Shared by
  definition: inter-annotator agreement is impossible solo, so it needs at least two people.
- **Demos** — one owner per game, and they keep that game compiling as the API moves.

Two rules matter more than the exact split. **Nobody builds the demo that exercises their
own subsystem**: handing it to someone else is a free API usability test, and if the author
has to explain their own API to a teammate, the API needs work. And **one person owns a
scene at a time** — with six people, scene conflicts are the failure mode most likely to
cost a day.

#### Research areas

From 27 October 2026, besides the phase work, each area below has one owner who researches
and builds in it: what to explore is the owner's call. Each area has one open issue,
labelled `research`, that stays open while the area is worked on; every piece that lands
gets its own issue or pull request, linked back to it.

| Area | Owner | Extension point | Issue |
|---|---|---|---|
| Memory | Hero Jaiyen (@phupanawat) | `IMemoryStrategy` (§2.9) | #119 |
| Targets | Maxim Goloubitsky (@MaximGolubitsky) | `ITargetSource` (DR-014) | #120 |
| Evaluation | Timothy Brustinov (@TimBrustinov) | The prompt set, `tools/benchmarks/` and model comparisons (§4) | #121 |
| Observations | Hunter Hudson (@Hunaveli) | `IObservationSource` (§2.8, #91) | #122 |
| Guards | Tigran Kolsuzyan (@JaySlifer) | `IDecisionGuard`, the developer's own guards (§2.5, #108) | #138 |

Before the research areas, each person owned one requirements feature (the SRS of 10
September) and built framework pieces through Phases 1 and 2. That work stays theirs. They
have since moved on to the areas above, and the framework core (the interfaces, `Agent`, the
schema, the prompt, the built-in guards and the providers) is maintained by the lead.

| Person | Requirements feature (SRS) | Built in Phases 1 and 2 |
|---|---|---|
| Hero Jaiyen (@phupanawat) | Target registry and target grounding (3.4) | `TargetRegistry` (#5, #29); target discovery with `Targetable`, `ITargetSource` and `ProximityTargetSource` (#32); `TargetsDropped` (#81); short-term memory, `IMemoryStrategy` and `RollingHistory` (#90) |
| Maxim Goloubitsky (@MaximGolubitsky) | Decision telemetry and outcome classification (3.6) | `DecisionOutcome` and `DecisionTelemetry` (#3) with `DecisionResult`'s tests (#43); the evaluation prompt set (#13, #66) |
| Timothy Brustinov (@TimBrustinov) | Developer-authored action vocabulary (3.2) | `ActionDefinition` and its asset (#4, #49); `AgentProfile` (#15); `FewShotBuilder` (#10) |
| Hunter Hudson (@Hunaveli) | Agents and decision requests (3.1) | The core decision types `AgentIdentity`, `AgentContext` and `AgentDecision` (#2) |
| Tigran Kolsuzyan (@JaySlifer) | Action availability and the decision schema (3.3) | `ActionRegistry` and `IActionHandler` (#6); state-derived action availability (#7) |

---

## 7. Decision records

Short entries capturing *why* a choice was made, so it isn't relitigated every time
someone new looks at the repo — and so "why didn't you build X yourself?" has a written
answer at review time. Add one whenever a decision costs more than an hour to reverse.

### DR-001 — In-process inference via LLMUnity

**Status:** Probable. Default plan of record; confirm when Phase 6b starts.

**Context.** The framework's thesis is local-first, but neither planned provider can be
shipped to a player: `OllamaProvider` requires the player to install and run a separate
server, and cloud costs collapse at many-agent scale (~$165/player/100h at 30 agents,
Appendix A). Something must run a model *inside the game process*.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| **Depend on LLMUnity** (Apache-2.0) — wrap it behind `ILLMProvider` | ~1 file + a GBNF serializer (~1 day) | **Chosen.** |
| Vendor / fork LLMUnity into the package | Same upfront, plus permanent maintenance and strict Apache-2.0 attribution obligations | Fallback if upstream blocks us |
| Build llama.cpp integration from scratch | Native binaries for 5+ platforms, P/Invoke marshalling, GGUF loading, GPU backend detection, threading, tracking upstream churn. Realistically a full semester. | Rejected — see below |
| Ship Ollama-only, defer in-process | Zero | Rejected — leaves the core thesis undeliverable |

**Decision.** Depend on LLMUnity as an *optional, version-defined* provider (§2.4).

**Why not build it ourselves.** It is orthogonal to the contribution. The measured result
is that scaffolding — schema masking, the `no_target` sentinel, the grounding guard, the
validation pipeline — takes a 2B model from 60% to 95%. An inference runtime adds nothing
to that. Spending a semester on P/Invoke would most likely cost Phase 4 (the evaluation
harness every later claim depends on) and yield a thinner framework. "We evaluated
existing inference layers, chose one, and spent our effort on the unsolved layer above it"
is both the better engineering call and the better thing to defend at review.

**Consequences**
- Adds a GBNF serializer to the schema layer (§2.3) — llama.cpp needs grammar directly,
  where Ollama accepts JSON Schema and converts internally.
- Must stay out of `dependencies`: LLMUnity ships via OpenUPM and would force every
  framework user to add a scoped registry (§2.4).
- Pin an exact version; it tracks llama.cpp's breaking changes.
- Apache-2.0 imposes essentially no obligations while merely *depending*. Obligations
  (LICENSE, NOTICE, stating modifications) only attach if we later vendor or fork it.
- Model weights are licensed separately from LLMUnity. Qwen3.5 (2B/4B) verified
  Apache-2.0, Sept 2026. Ship no `.gguf` in the package — let the developer choose and
  download one, so model licensing stays their responsibility.

**Revisit if:** LLMUnity's grammar support proves insufficient for the schema layer; it
goes unmaintained or breaks against a needed Unity/llama.cpp version; a first-party option
(e.g. Unity Inference Engine) becomes viable for LLM-sized models; or a platform we must
support isn't covered. In any of those cases the fallback ladder is
**fork → vendor → build**, in that order.

### DR-009 — Newtonsoft JSON is the core's one dependency

**Status:** Decided, September 2026. Amends hard rule 6 in `AGENTS.md`.

**Context.** Rule 6 kept the core free of third-party runtime dependencies. Adding MCP for
Unity to the dev project brought in `com.unity.nuget.newtonsoft-json` as a transitive
dependency, and LLMUnity declares it too. Unity auto-references that DLL in every assembly
that does not set `overrideReferences`, and the core's asmdefs did not — so core code could
have used Newtonsoft, compiled and passed tests here, and then failed to compile for any
user whose project lacked it. Meanwhile the core needs JSON in both directions from Phase 1:
emitting schemas and parsing replies. Unity's built-in `JsonUtility` maps only onto fixed
classes and silently fills missing fields with defaults, so a reply without `target` would
parse without complaint.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Stay dependency-free: `JsonUtility` plus our own JSON reader | A reader to write and maintain, for a solved problem | Rejected |
| **Declare Newtonsoft in `package.json`** | One line; Package Manager installs it from Unity's own registry | **Chosen.** |
| Use it without declaring it | Nothing here; compile errors for users whose project lacks it | Rejected — the failure this record exists to prevent |

**Decision.** The core depends on `com.unity.nuget.newtonsoft-json`, declared in the
framework's `package.json`. It is the only exception to rule 6; any further core
dependency needs its own record. Core asmdefs set `overrideReferences: true` and list
`Newtonsoft.Json.dll` explicitly, so a DLL that is merely present in the project — from MCP
for Unity, LLMUnity or anything else — stays invisible to the core, and an undeclared
dependency fails to compile here rather than on a user's machine.

**Why this does not undercut rule 6.** The rule exists so that installing the framework
never forces a scoped registry or native binaries on anyone (§2.4). Newtonsoft is managed
code from Unity's own registry, and Package Manager installs it with no action from the user.

**Consequences**
- Declared as `3.2.2`, the version the dev project resolves on Unity 6000.3. Package
  Manager picks the highest version any package requests, so MCP for Unity asking for
  `3.0.2` does not conflict.
- Projects that ship a loose `Newtonsoft.Json.dll` (old Asset Store packages, a copy in
  `Plugins/`) get a duplicate-assembly error and must remove one copy. The same is true of
  every package that depends on it, MCP for Unity and LLMUnity included.
- Newtonsoft deserialises by reflection, so IL2CPP managed-code stripping can remove members
  it needs in a player build. Types it deserialises into need `[Preserve]` or a `link.xml`
  entry; the Phase 6b player build is where this would surface.

**Revisit if:** duplicate-DLL reports become a recurring support problem, or Unity's move to
CoreCLR makes `System.Text.Json` available in players, which would let the core drop the
dependency.

### DR-010 — Each demo game is its own Unity project

**Status:** Decided, September 2026. Replaces the location half of DR-003; its other half —
demo games never ship in the package's `Samples~/` — stands.

**Context.** DR-003 put the three demos in the dev project's `Assets/Demos/`, which suited
the original scope of one polished game and two deliberately ugly grey-box ones. The team
has since decided all three will end as near-polished games. A polished game tunes settings
Unity keeps once per project — render pipeline, layers and tags, the physics collision
matrix, quality levels, Player settings — so three games in one project would each have
to work around the other two. Sharing a project would also mean six people editing the same
few `ProjectSettings/` files, one game's compile error stopping the other two from entering
Play mode, and everyone importing every game's art and packages.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| All demos in `UnityProject/Assets/Demos/` (DR-003) | Shared settings and one render pipeline for three games; one team's compile error blocks the others | Rejected once the demos became full games |
| **One Unity project per game under `Demos/`, same repo** | Every framework change must compile in each game project; one `Library/` per project | **Chosen.** |
| One repository per game | Every framework change becomes a multi-repo change and the demos drift (§6.1) | Rejected — DR-002 still holds |

**Decision.** Each demo game is a full Unity project at `Demos/<Game>/`, on the same
pinned Unity version as `UnityProject/`, and loads the framework from this repo through a
relative `file:` path in its `Packages/manifest.json`. `UnityProject/` remains the
framework's dev project: the package, its tests, the evaluation harness and the sandbox.
Each game picks its own render pipeline; the framework must work under any of them.
`Demos/README.md` is the checklist for adding a game.

**Consequences**
- Atomic commits survive. They come from having one repo (DR-002), not one project.
- A game sees only what is inside the package — closer to a real install than
  `Assets/Demos/` was, where demo code could lean on anything else in the dev project.
- Until Unity runs in CI (§6.3), checking that a framework change still compiles in every
  game means opening each project by hand. This is the main cost.
- No launcher build that switches between games; each is built and presented on its own.
- Code two games share goes in a local package under `Demos/Shared/`, never copied.
- The hygiene workflow finds every Unity project by its committed
  `ProjectSettings/ProjectVersion.txt` and runs each check on all of them: `.meta` parity,
  generated files, the pinned Unity version, and a relative `file:` reference to the
  framework. Adding a game needs no CI change.
- Scope: §1.6's old rule to keep two demos deliberately ugly no longer applies. The cut
  order in §3 still does — polish goes first, then `GreyBox2D`, never `GreyBoxStrategy`.
- Three polished games make the repo-size caveat (§6.1) and the LFS quota (§6.4) real
  constraints.

**Revisit if:** the repo grows into the gigabytes and slows installs from the git URL
(§6.1), or a game needs its own release cadence, at which point it can move to its own
repository and install the framework from the git URL like any consumer.

### DR-011 — Actions are authorable in code *and* as assets, over one plain data type

**Status:** Decided, 19 September 2026; amended 20 September 2026 (below). Refines §2.2;
supersedes nothing measured.

**Context.** §2.2 originally made `ActionDefinition` a `ScriptableObject`, which made one
`.asset` per verb mandatory. Walking the developer's whole path end to end (the workflow
walkthrough, September 2026) showed what that costs at the smallest size: a three-action
guard needed three action assets, a profile asset and — as first drawn — three handler
scripts, before anything ran. For most games that ceremony buys nothing, and it is a poor
fit for Phase 5's definition of done, which is a stranger building a working three-action
agent in under fifteen minutes. The opposite extreme, attributes only, fails us for a
reason specific to this project: description and example wording is exactly what Phase 4
A/B-tests, and text living in a C# attribute cannot be varied between arm A and arm B
without an edit and a domain reload, so the harness could not drive it.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| ScriptableObject only (as first written) | One asset per verb, always; wording is designer-editable and A/B-swappable | Rejected as the *only* path — too much ceremony for a small agent |
| Attributes/code only | Least ceremony; wording cannot be varied without a recompile, so Phase 4 cannot drive it, and no non-programmer can edit it | Rejected as the *only* path |
| **Both, over one plain `ActionDefinition`** | Two small readers and one conflict rule; every front door needs the same conformance tests | **Chosen.** |

**Decision.** `ActionDefinition` is a plain serializable type with no scene dependency, in
`Runtime/Actions/` beside its wrapper. `ActionDefinitionAsset : ScriptableObject` is a thin
wrapper holding one.
Attributed methods and asset files are both *front doors* that produce the same value in
the same `ActionRegistry`. On an id collision within one agent, **the asset wins**.
`IActionHandler` stays the contract, and a handler is never required to be its own file:
attributed methods, delegates, plain classes and `MonoBehaviour`s are all adapted to it.

**Consequences**
- The minimum viable agent is one script and zero assets, using the project's default
  provider. The asset path remains first-class, not legacy.
- The Inspector shows the action list either way. In code mode the fields are read-only
  and link to the declaring line; the *actions → handler* binding column disappears
  entirely, because the method is the handler.
- Everything downstream sees only the registry, so the measured rules — state masking,
  field order, `none` last, `target` required — are implemented and tested once.
- **Every front door must be covered by the same Phase 1 EditMode assertions**, as one
  parameterized fixture. Three registration paths without that is three implementations
  that drift until a demo breaks.
- Reflection over attributes needs `[Preserve]` or a `link.xml` to survive IL2CPP
  stripping. That belongs in the Phase 6b player test, not in a demo-day surprise.
- Issues #4 and #6 change shape: #4 delivers the plain type plus the asset wrapper, and #6
  owns the conflict rule and the shared conformance fixture. #15 changes too: a profile's
  action list holds `ActionDefinitionAsset` references, because a list of the plain type would
  embed copies, and editing `move_to.asset` would then change no agent.

**Revisit if:** the attribute reader's cost in Editor scan time or IL2CPP workarounds
exceeds what it saves, in which case the fluent code API stays and the attributes go — the
core type and the registry are unaffected either way.

**Amendment, 20 September 2026 — the rule is "no scene", not "no `UnityEngine`".** As first
written, this record put `ActionDefinition` in Core with no `UnityEngine` reference. Building
it (#35) showed the cost that wording never counted: Unity draws tooltips from attributes on
the inner type's own fields, so an engine-free type has no Inspector tooltips unless a
hand-written `PropertyDrawer` supplies them — and on this type the tooltip is the spec at the
point of authoring. The wording also over-reached: Core was never going to be engine-free.
§1.2 chose `Awaitable` deliberately, `ILLMProvider` already returns it and `Agent.DecideAsync`
is specified to (#17), and `AgentProfile` (#15) is itself a `ScriptableObject`, while the
Phase 4 harness runs inside Unity (§1.7). What the separation actually protects is **scene independence**, the reason
`Agent` stays off `MonoBehaviour` and the thing that lets a country with no Transform be an
agent. So: `UnityEngine` is allowed, scene types are not, and the type sits in
`Runtime/Actions/` beside its wrapper, which is where §1.2 already put action definitions.
§1.2 states the rule; CI enforces it. Revisit only if something must run the core outside
Unity, which would also mean replacing `Awaitable` with `Task` across the provider contract
and `Agent`.

**Note, 23 September 2026 — where the code front door is built.** The decision stands; only
the issues moved. #4 shipped the plain type and the asset wrapper (#35, #37) as planned, but
the code front door never had an issue, and #6 never took on the conflict rule or the shared
conformance fixture. All three now live in #50: the rule and the fixture only mean something
once both front doors exist, and #6 stays on the Phase 1 critical path without them. #50 is
Phase 1 work that anyone can claim, not part of the gate: `Agent` (#17) can already be built
from a list of `ActionDefinition`s, and none of #11's five checks needs the code front door.

**Note, 28 September 2026 — what the asset wins.** Building the code front door (#50)
settled two things the decision left open. The asset wins the *definition*, not the handler:
this record's own use case, moving one action's wording into an asset for a Phase 4 A/B run,
works only if the method keeps running the action, so
`ActionRegistry.RegisterMethods(owner, assets)` registers each matching asset's definition in
place of the attribute's. An action still has exactly one handler, so an id bound through
`Register` cannot also come from a method; that stays an error rather than silently dropping
one of the two. And the code door gained `[Available]`, which the workflow walkthrough
already drew: without it, an action defined in code could never be masked by state. The
shared fixture runs four registration paths, the asset winning over an attribute among them.

### DR-012 — Agents may gather their own observations; the summariser is a source, not a stage

**Status:** Decided, 20 September 2026, except the last clause — whether an LLM summariser
beats templated lines is an open Phase 4 measurement, not an opinion to settle now.

**Context.** DR-008 leaves it to the developer to pass observations per call. That is right
for a guard with two facts and wrong for an agent that should notice things: a colony, a
country, an NPC that should react to what is near it. The team proposed a first model call
that writes a prose summary of the surroundings, which would then be passed to the decision
call. The intuition behind it is correct — an agent reasoning over natural-language facts is
what makes the decision human-like — but generating those facts with a model, per decision,
conflicts with three things this project has already measured.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Per-call observations only (DR-008 as it stood) | Nothing to gather from; five call sites retype the same facts | Kept, but no longer the only way |
| LLM summariser pass before every decision | Doubles latency (≈21 s → ≈42 s for 30 agents); paraphrases target ids and disables the lexical grounding guard; makes eval inputs non-deterministic against a 10-point noise floor | Rejected **as a pipeline stage** |
| **`IObservationSource`, pulled and capped, with the summariser as one optional source** | Two small pieces and a cap; the summariser's cost is paid only by projects that opt in | **Chosen.** |

**Decision.** §2.8. Observations are gathered by pull at decision time from an ordered list
of `IObservationSource`, capped, with drops recorded in telemetry. Scene-reading sources
(`Targetable`, `ProximityObservationSource`) ship in `Runtime/Unity/`, the one folder allowed
to touch a scene (§1.2). A summarising source is supported and must be cached rather than run
per decision, must emit registered target ids verbatim, and must be recorded as part of the arm
in any evaluation run.

**Consequences**
- The prompt gains a budget that is enforced in code rather than trusted to a developer.
  Telemetry says what was dropped, so a thin-looking prompt is diagnosable.
- Grounding stays lexical and keeps working, because the component that writes a line and
  the id the model may choose are the same object.
- "Why did my agent do that" gains one hop only for projects that opt into a summariser.
- An early Phase 4 A/B — templated versus summarised observations — is added to the
  evaluation backlog alongside the `dialogue` → `statement` rename (DR-008).

**Revisit if:** the A/B shows summarised observations winning by more than the noise floor,
in which case the caching and id-verbatim conditions stay and the default changes.

### DR-013 — Provider configuration is an asset, with a three-level resolution chain

**Status:** Decided, 20 September 2026.

**Context.** The Agent Behaviour wireframe (screen 2) drew the provider as a dropdown on
each agent, which means a village of eight guards carries eight copies of the endpoint,
timeout and budget. The obvious correction — one Project Settings page — cannot express
what Phase 4 requires: an A/B run needs **two** configurations alive in the same session,
each nameable, so the harness can point arm A and arm B at them.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Per-agent fields only (as drawn on screen 2) | Endpoint and budget duplicated per agent; changing a model means editing every agent | Rejected |
| Project Settings singleton only | One place to look; cannot hold two configurations, so Phase 4's A/B cannot be driven from it | Rejected |
| **Config asset + settings page naming the defaults** | Three places a value can come from | **Chosen.** |

**Decision.** A provider config is a ScriptableObject asset: backend, endpoint, model,
context size, timeout, requests in flight, session budget. Several coexist — `OllamaLocal`,
`OllamaLocal-noGuards`, `GeminiFlash`. A Project Settings page names the project default and
the two evaluation arms and holds nothing else. Resolution runs agent override → scene
override → project default. API keys are never serialised into the asset (hard rule 1); the
field records where the key is read from, not its value.

**Consequences**
- A freshly added `AgentBehaviour` with an empty provider field works immediately, which is
  what keeps the Phase 5 fifteen-minute target reachable.
- Phase 4's harness takes two asset references and needs no other configuration surface.
- Swapping a model across a whole game is selecting a different default, not an edit pass.
- **Three levels mean three places to look when a provider misbehaves**, so the resolved
  config is recorded in decision telemetry and shown in the Decision Log. This is the cost
  of the choice and it is paid in the log window, not in documentation.
- The scheduler's queue and budget belong to the provider config, not to an agent —
  requests in flight is a property of the backend (§2.6).

**Revisit if:** the scene-override level turns out to be unused after the demos are built,
in which case it can be dropped to two levels without touching the asset or the settings
page.

### DR-014 — Targets are discovered from the scene, not typed per agent

**Status:** Decided, 20 September 2026. Replaces the per-agent target list drawn on screen 2.

**Context.** Screen 2 drew the target registry as a list the developer fills in on every
agent. In a village where eight guards can reach the same three landmarks, that is the same
three rows typed eight times — authoring burden that buys nothing and starts to resemble the
hand-built behaviour tree this framework exists to replace. The objection to discovery was
that the target list is the whitelist that makes an impossible request safe. That objection
does not survive inspection: **the whitelist has to exist at the instant of the decision, but
nothing requires it to have been typed.** A set computed from the scene a millisecond earlier
constrains the schema exactly as well, and the guards re-check it either way.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Hand-typed list per agent (screen 2) | Duplicated across every agent; grows with the scene; the developer maintains what the engine already knows | Rejected as the default |
| One scene-wide registry shared by all agents | No per-agent narrowing at all — every agent may name everything in the scene | Rejected |
| A Unity tag on nameable objects | One flat string per object, with nowhere to put an id, a description or a category | Rejected — a component holds what a tag cannot |
| **`Targetable` component + per-agent query** | The enum grows with scene density, so discovery needs a cap; ids must be explicit | **Chosen.** |

**Decision.** A `Targetable` component marks an object as nameable and carries its **id**, a
one-line self-description and a category. It is the same component that supplies observations
(§2.8) — an object an agent can notice and one it can refer to are the same object. An
`ITargetSource` on the agent assembles the registry per decision. The source shipped for
scene agents is a proximity, layer and category query, optionally line-of-sight, and it is one
option rather than a requirement: a developer can write a source with their own rule for what
is nameable and when. A hand-supplied set remains available and is what a non-scene agent
uses.

**Consequences**
- Per-agent narrowing survives without per-agent typing, because the query runs from the
  agent: a shopkeeper does not discover things across the map.
- **Discovery needs the same cap and nearest-first ordering as observations (§2.8).** "Any
  entity around him" cannot be literally unbounded — forty targetables within radius is a
  forty-value enum and a prompt that has lost its measured size advantage.
- **Ids are explicit on the component**, never derived from `GameObject.name`, which yields
  values like `Training Dummy (1)`. A missing id is an Inspector error; a duplicate id
  within one agent's resolved set is a decision-time error recorded in telemetry.
- The grounding guard matters more, not less: a wider candidate set is exactly the case
  where a model substitutes a legal target for the illegal one the player named. The guard
  now catches it by the model's own confidence rather than by matching words (DR-016).
- `GreyBoxStrategy` is unaffected — a country has no Transform to query from and supplies
  its own set, which is why `ITargetSource` is an interface rather than a built-in query.
- The resolved set is recorded per decision, so "why was that offered" is answerable.

**Revisit if:** scene-density caps turn out to bite in a real demo, in which case the fix is
a better ordering heuristic (recency, salience, the developer's own comparer) rather than a
return to typing lists.

### DR-015 — Triggering stays the developer's; the call declares its priority

**Status:** Decided, 20 September 2026.

**Context.** Nothing in the framework triggers a decision — the developer calls
`DecideAsync`, which DR-008 requires. The question raised was whether `AgentBehaviour`
should also be able to fire on an interval, for ambient behaviour. The first answer given
was a flat no, on the grounds that a built-in timer would make the framework decide when an
agent is asked. That reading was too strict: DR-008 forbids us from *classifying the
situation*, not from shipping a convenience trigger the developer configures.

Working through it exposed a better-aimed problem. The risk was never that someone writes a
tick loop — it is that **every call currently looks identical to the queue.** When an
ambient tick and a player's question arrive together, the scheduler has no way to know which
one a human is waiting on, so it cannot do the right thing however well it is written.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| No trigger of any kind, ever | Everyone writes their own loop; ambient requests still enter the queue indistinguishable from player-facing ones | Rejected — refuses the convenience without fixing the real problem |
| A tick interval on `AgentBehaviour` as the answer | Helps only agents that use our component; a behaviour tree or a custom loop is still invisible to the queue | Rejected as the primary mechanism |
| **`DecideOptions.Priority` on every call, ticker optional on top** | One more field callers should set; the default has to be the safe one | **Chosen.** |

**Decision.** Every call carries a priority — player-facing by default, or background.
The scheduler preempts background work for player-facing requests (§2.6). Any caller can
set it: a custom trigger, a behaviour-tree node, a coroutine, a perception event. **A
behaviour tree driving an agent is a supported and expected integration**, not a workaround —
the tree handles the cheap mechanical decisions and hands the open-ended one to the agent.
An optional ticker component ships as sugar over this: off by default, no default interval,
sets background priority, and cancels when the agent is disabled or off-screen.

**Consequences**
- The framework still never decides *when* or *why* an agent is asked; it only learns, from
  the caller, whether anyone is waiting.
- The ticker is a convenience, not the mechanism. Removing it would change nothing about
  scheduling behaviour, which is the test that it sits at the right level.
- Priority belongs in telemetry, so "the guard took nine seconds" is answerable with "it was
  behind four background requests" rather than guesswork.
- Default must be player-facing: a developer who never thinks about this gets the responsive
  behaviour, and only someone deliberately writing ambient behaviour opts into waiting.

**Revisit if:** two tiers prove too coarse once `GreyBoxStrategy` runs four agents a turn
alongside a player-facing NPC, in which case tiers become a small ordered enum rather than a
boolean — a change to the scheduler, not to the API shape.

**Amended by the lead, 5 November 2026 (#190, workstream D).** The queue's own rules stand:
player-facing before background, first come, first served within each, nothing in flight
aborted, nothing retried. Both demos had to build three things around it, now in the
framework, each outside the queue or off by default:
- **Model lifecycle calls skip the queue** (DR-019). A warm-up, an unload and a model list are
  not decisions. Living Vale's warm-ups went through `DecideAsync`, and the player's turns
  timed out behind them.
- **Provider health.** `Agent` reports every request's outcome to the provider's
  `ProviderHealth`: a provider fault marks it down, with the reason and a retry time; any
  reply marks it up again; `Changed` says so either way. With `BackOff` switched on, a
  background request whose turn comes while the provider is down, before the retry time, is
  not sent: it ends with no decision, as `ProviderDown`, and logs nothing. The retry comes
  5 s after the first failure, doubling to 60 s. A player-facing request is always sent,
  since someone waits for its answer either way. Off by default, because one timeout would
  otherwise cost the next few seconds of background work, such as a country's turn.
- **A per-agent backlog in front of the queue.** `Agent.Backlog`, null by default. Set, the
  agent decides one call at a time, and calls made meanwhile wait, player-facing first, to be
  prepared when their turn comes, so each sees the memory of the one before. When it is full,
  the policy drops the oldest call or refuses the newest, which ends with no decision, as
  `Superseded` or `BacklogFull`. The call in progress is never dropped: its token still
  cancels it, in the queue or in flight. It never asks why the agent was called (DR-008).

### DR-016 — The grounding guard reads the model's confidence, not the player's words

**Status:** Decided for now, 5 October 2026, from a probe ([findings](llm-wiki/findings.md)).
Phase 4 re-measures it on the 200+ prompt set.

**Context.** The schema's target enum holds only registered ids, so a model asked to act on
something absent cannot name it. It names the closest legal target instead: "Attack Godzilla"
attacks the training dummy. This is the general weakness of a forced choice, not a quirk of
one model:

- Language models pick from a label set even when the right label is missing
  ([Classify-w/o-Gold](https://arxiv.org/abs/2406.16203)).
- Accuracy falls 30–50% across 28 models when "none of the above" is the right answer
  ([ACL Findings 2025](https://aclanthology.org/2025.findings-acl.1031/)).
- A grammar mask moves the forbidden word's probability onto the legal ones
  ([Grammar-Aligned Decoding](https://arxiv.org/abs/2405.21047)).

The plan was a name check: the chosen target's name had to appear in the player's line. It
needed a list of every other word players might use, had to be switched on per call, and
refused paraphrases and pronouns.

**Options considered.** Each ran on the same 109 prompts in two scenes, on `qwen3.5:2b` and
`qwen3.5:4b`, greedy, in one session. The two model columns give correct of 109, then wrong
actions carried out.

| Option | 2B | 4B | Cost | Verdict |
|---|---|---|---|---|
| Prompt and schema only: target enum, `no_target`, one refusal example | 73 · 29 | 98 · 10 | — | The base, kept |
| + the name check, on player requests | 83 · 4 | 89 · 3 | Word lists; turned away 15 and 16 more good requests | Dropped as a built-in |
| + a yes/no verifier request ("is X what the player asked for?") | 86 · 5 | 103 · 3 | A second request, +0.3 s per checked decision; turned away 11 more on the 2B | Rejected |
| + how sure the model was of the target it chose, below 0.8 → `none`, on player requests | 95 · 6 | 103 · 5 | Logprobs; two equally good targets also lower it, so it must be switched on per call | Not chosen |
| + the share of the model's probability that stayed on the target list at the target's first token, below 0.8 → `none`, on every decision | 95 · 6 | 103 · 5 | Logprobs; misses names that start like a listed one ("spear" passes as `sword`) | Replaced by the row below |
| **+ the same share at every token of the target, the lowest, below 0.8 → `none`, on every decision** | **94 · 5** | **104 · 4** | Logprobs, +0.07 s; turned away 3 more good requests on the 2B, none on the 4B | **Chosen** |
| A one-line rule in the prompt instead | 88 · 8 | 101 · 3 | None | Fallback without token probabilities |
| A near-miss refusal example in the few-shot block | 78 · 22 | 97 · 10 | None | Rejected: little gain |
| A field for the player's words before the target, checked in code | 88 · 6 | 100 · 1 | A schema field; the model wrote the matched name, not the player's | Rejected |
| A free-text target, resolved in code against names | 92 · 7 | 98 · 7 | Gives up the enum; one answer ran away | Rejected for now |

A second run added a fort scene: open choices ("Check one of the gates."), and near misses
whose names start like a listed target ("Go to the north tower." beside `north_gate`). That
made 130 prompts, scored the same way:

| Option | 2B | 4B |
|---|---|---|
| Prompt and schema only | 83 · 33 | 113 · 15 |
| + the name check | 97 · 4, turned away 29 good requests | 109 · 3, turned away 18 |
| + the on-list share at the first token | 105 · 10 | 118 · 10 |
| **+ the on-list share at every token** | **108 · 5** | **124 · 4** |

Reading every token caught all six look-alike near misses on both models; the first token
caught two on the 2B and one on the 4B. Telling right targets from wrong ones, it reached an
AUROC of 0.93 on the 2B and 1.00 on the 4B.

The same problem has the same shape elsewhere. Entity linking predicts "no match" by a
threshold on the linking score ([NIL prediction](https://arxiv.org/abs/2305.15725)). KnowNo
adds "an option not listed here", and asks a human when the model's option probabilities do
not settle on one ([KnowNo](https://arxiv.org/abs/2307.01928)).

**Decision.** `TargetGroundingGuard` keeps its name and its place in the pipeline, and
decides by the model's own probabilities. From the same request's token probabilities it
reads, at every token of the target, how much of the model's probability could still lead to
a target on the list, keeps the lowest, and rewrites the decision to `none` below 0.8. It
runs on every decision,
because probability that went to something absent is wrong whoever called, while a model
torn between two listed targets keeps all of it on the list. A caller turns it off for one
call with `DecideOptions.CheckTarget = false`. Telemetry records the number for every
decision. On a provider that reports no token probabilities, the guard records that it could
not run, and `PromptBuilder` adds the one-line rule instead.

**Amended 11 November 2026 (#244 item 1).** In a game with many legal targets a turn, the
guard contained legal moves: what the five reported alternatives left uncovered counted as off
the list. Ollama now reports 20 by default (`OllamaSettings.TokenAlternatives`), which left every
reply, the correct answers and the impossible requests handled the same on the evaluation sets
(four contained wrong answers now pass) and cut GreyBoxStrategy's legal containments by 74% and
38%. The threshold stays 0.8 by default and is a per-call setting; 0.6 frees the rest of a game's
legal spreads but let `qwen3.5:2b` guess on two more impossible requests of 64. Scoring only the
chosen action's legal targets, and dividing by the reported mass, were measured and not adopted.
findings.md, 11 November, has the tables.

**Consequences**
- `ProviderCapabilities` gains a flag for reporting token probabilities, and `ProviderResult`
  carries them (§2.4). Ollama returns them from before the schema's mask. LLMUnity's
  `LLMClient` has an `nProbs` setting, not yet tried. Gemini offers logprobs on some models
  only.
- The guard keeps the lowest share across the target's tokens rather than multiplying
  their probabilities. Multiplying punished the model for any split the mask forced on it.
  Reading only the first token missed names that start like a listed one: "spear" and
  `sword`, "the south tower" and `south_gate`. Reading every token catches them. The cost
  falls on a small model: a paraphrase that starts like the right id, such as "healing
  draught" for `health_potion`, can be refused.
- The extra-names field once planned for `Targetable` is dropped from the plan, since the
  guard needs no word lists.
- A reference resolved from history passes when the model is sure of it (§2.9, rule 5).
- It still misses near misses the model is sure of, and wrong actions on the right target
  (§2.5, Limits).

**Revisit if:** any of these happens:
- Phase 4's prompt set or the in-process provider separates right targets from wrong ones
  clearly worse than here (AUROC 0.93 on the 2B, 1.00 on the 4B).
- Open choices between equally good targets get refused.
- A model family with badly calibrated probabilities is adopted.
- Confident near misses prove common.

### DR-017 — The prompt set's format and tools ship in the package

**Status:** Decided, 29 October 2026.

**Context.** Phase 4 needs 200+ labelled prompts, and a second person labelling a subset
without seeing the first one's answers. Our first 76 prompts were written by hand in JSON,
and their second labels were gathered in a web page built for the occasion. §1.7 kept the
whole harness outside the package until the runner proved generally useful.

That framing missed who else needs it. A developer cannot tell whether their own agent
chooses well without a prompt set of their own, because a set only means something against
one agent's actions and targets. Writing and labelling one is the same work for them as for
us, and the Evaluation Report (screen 4) already sits in the Editor.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Hand-written JSON, plus a one-off labelling page per batch | Nothing checks a prompt against the agent; the labelling page is rebuilt each time and reaches nobody outside the team | Rejected |
| A standalone labelling tool under `tools/` | Blind labelling works, but it cannot see the agent's actions or few-shot examples, and only our team gets it | Rejected |
| **The format and a Prompt Set window in the package, built in Phase 4** | A public data type to keep stable, and an Editor window two phases early | **Chosen** |

**Decision.** The prompt set's format is a public type in `Runtime/Evaluation/`, read by the
runner and by the Evaluation Report. A Prompt Set window in `Editor/` writes prompts and
collects blind labels, picking the expected action from an `AgentProfile`'s actions.
Targets and state conditions stay declared in the set, as `agent.json` declares them now,
because targets are found in a scene (DR-014) and availability is code. Each annotator's
labels go to their own file. The window is built in Phase 4, not Phase 5. A game's prompts
stay in that game's project.

**Consequences**
- The format is public API from Phase 4: renaming a field needs a package changelog entry
  and a migration of every set, ours included.
- The runner goes into the package with the harness, since screen 4 runs it from the Editor.
- Phase 4 grows by one Editor window. Its first version is writing, blind labelling and
  agreement; anything more waits for Phase 5.
- Hard rule 4 gets a check: a stimulus that repeats an action's `ExampleStimulus` is flagged
  where the prompt is written.

**Revisit if:** a developer's set needs fields ours does not (a second agent for `turn`
prompts, multi-turn history), in which case the format grows rather than forks; or the window
is not used for labelling by the end of Phase 4, in which case the format stays and the window
moves to Phase 5.

### DR-018 — Execution says what happened, and memory can wait for it

**Status:** Decided, 5 November 2026 (#190, workstream C). The lead chose each shape below from
the options in this table.

**Context.** `Agent.Execute` returns only true or false: true once a handler ran, or for
`none`. Both demo games, built on the public API alone, had to build the rest themselves
(#190; Living Vale's gap list, entries 2, 3, 5 and 11):

- **What the handler did.** Living Vale's trade code can refuse a stale quote or a purse
  without the gold *after* `Execute` returned true, so the game keeps a parallel
  `ActionOutcome` and reads it after every call. Evaluation cannot tell "chose the right
  action" from "the action worked" (#69's execution receipts).
- **Which call a decision belongs to.** A handler has to know the conversation a quote is for,
  so the game writes `Agent.State["livingvale.generation"]` just before `Execute`: shared
  mutable state on the agent, unsafe as soon as two calls overlap.
- **What memory holds.** `DecideAsync` remembers a decision as it returns it. A reply the game
  then drops as stale (a timeout, a cancel, another speaker) is remembered anyway, so the NPC
  recalls a line the player never saw. Living Vale wraps `RollingHistory` in its own
  `CommittedHistory` that waits for the game's word.
- **Saving it.** Memory lives only in the agent object, so a loaded game keeps the NPCs'
  memories from after the save (§2.9, "Revisit later").

Every one of these is additive: the existing `bool` path, every handler written so far and the
default memory behaviour must compile and behave as before.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| How a handler reports | Change `IActionHandler.Execute` to return a result (breaks every handler); an optional interface whose default member implements the old `Execute` (less to write, the codebase's first default interface member, IL2CPP untested here); an optional interface beside it, the old `Execute` a one-line forward; only the delegate and attribute front doors | **An optional interface with a forward, plus both front doors**. A default member can be added later without breaking anyone |
| How `Execute` returns it | Change its return type, with a conversion to `bool` (compiles, but `Is.True` and logging change meaning); an overload with an `out` result; a new method; a property on the `DecisionResult` | **An overload with an `out` result** |
| How call context reaches the handler | A parameter of `Execute`; an object set on `DecideOptions`, carried on the result to every context made for it | **Carried from `DecideOptions`** |
| When memory records a decision | A wrapper strategy like Living Vale's; a per-call switch; a mode on the agent, with explicit `Commit` and `Discard`, where a decision `Execute` does not carry out either waits or is discarded | **A mode on the agent**, and an uncarried decision **waits** for the game |
| How memory is saved | A JSON string the strategy owns; a plain serialisable snapshot of exchanges plus the strategy's own data | **A plain snapshot**, as an optional interface |

**Decision.**

1. **`ActionResult`**, a small value type: `Done` or `Failed`, a reason and an optional payload,
   made by `ActionResult.Done(payload)` and `ActionResult.Failed(reason, payload)`. The agent
   adds two statuses no handler can make: `NoAction` for `none`, and `Refused` when no handler
   ran (no decision, a rejected one, or the re-check at `Execute` refused it).
2. **Handlers opt in** through `IActionHandlerWithResult`, an optional interface beside
   `IActionHandler` that `Execute` calls instead of the old `Execute`, which stays as a one-line
   forward; through `DelegateActionHandler.WithResult`, a factory taking a function that returns
   one; or through an `[AgentAction]` method that returns `ActionResult` instead of `void`. A
   handler that does none of these is `Done` whenever it returns, as today. The delegate door is
   a factory, not a second constructor, because a second constructor made
   `new DelegateActionHandler(check, null)` ambiguous, and an existing test calls exactly that.
3. **`Execute(result, out ActionResult)`** is the new overload, and `Execute(result)` keeps its
   meaning with one addition: a handler that reports `Failed` makes it false. Telemetry records
   the status and the reason (`DecisionTelemetry.Execution` and `ExecutionReason`); the payload
   stays with the caller, since it is the game's own object and telemetry is plain data.
4. **`DecideOptions.Correlation`**, an object the framework never reads, is carried on the
   `DecisionResult` and set on every `AgentContext` made for that decision, the one `Execute`
   hands the handler included. Guards, availability checks, sources and memory see it too.
5. **`Agent.MemoryCommit`**: `OnDecide`, the default and today's behaviour, or `OnExecute`.
   Under `OnExecute`, `DecideAsync` holds the decision on its result instead of remembering it;
   `Execute` remembers it when it carries it out (`Done` or `NoAction`); one it refuses, or whose
   handler fails, waits; `Agent.Commit(result)` and `Agent.Discard(result)` settle it by hand. A
   decision never settled is never remembered, and only the agent that made it can settle it.
6. **`IExportsMemory`**, an optional interface beside `IMemoryStrategy`, with
   `MemorySnapshot Export()` and `Import(MemorySnapshot)`. The snapshot is public fields and
   lists, so a save system using `JsonUtility` or Newtonsoft stores it as it is: a format name
   and version, the exchanges in `DecisionRequest.History`'s encoding, and a string for the
   strategy's own data. `RollingHistory` implements it.

   *Amended 6 November 2026 (#190, Living Vale #22).* Living Vale, adopting this, had to check a
   snapshot's format and version itself, and imported into a throwaway history to validate a
   save before loading it. So `RollingHistory.Import` now takes only its own format, at a version
   it can read, and `RollingHistory.CanImport(snapshot, out reason)` gives the same answer without
   importing. That gives up reading another strategy's exchanges, which no game used: a save that
   names another format is not one this memory can vouch for. The lead chose this, and the method
   on `RollingHistory` rather than a new interface, so `IExportsMemory` is unchanged.

*Amended 9 November 2026 (#190, GreyBoxVillage G12).* 7. **`Agent.Reset()`** starts an agent
afresh without destroying it. GreyBoxVillage's F1 reset destroyed and re-added its
`AgentBehaviour`, which built a new agent and lost the guards, sources and state the game had
added, and it dropped stale answers with a generation counter of its own. The lead chose from
the options at each step:

- **Synchronous**, `void Reset()`, rather than an awaitable that waits until the cancelled
  decisions have ended, which could hang on a provider that ignores cancellation.
  `AgentBehaviour.ResetAgent()` calls it, since Unity calls a component's `Reset` in the editor.
- **It cancels through the tokens.** Every call's token is linked to a per-agent reset token, so
  the queues and the provider stop a reset call exactly as they stop a caller's cancelled one, and
  `RequestScheduler` is unchanged. Only this agent's calls are cancelled. In consequence a provider
  is sent the linked token, no longer the caller's own token object.
- **A caller sees the plain `OperationCanceledException`**, rather than a subclass. Its token is
  the agent's when a reset cancelled the call, and the caller's own when the caller did, so a
  caller whose token is not cancelled knows it was a reset.
- **A decision held for `OnExecute` before the reset is never remembered**: `Commit` and
  `Discard` return false. `Execute` still carries it out as today, rather than refusing it.
- **Memory is cleared through `IClearableMemory`**, an optional interface, since
  `IMemoryStrategy` cannot gain a member that Living Vale's strategy would have to implement. A
  strategy without it is **skipped with a warning**, rather than replaced by a `RollingHistory` or
  made to throw. A memory two agents share is cleared for both.

**Consequences**

- No existing signature changes. `IActionHandler`, `IMemoryStrategy`, `Execute(result)` and
  `DecideAsync` keep their shapes; every addition is a new type, overload, field or property.
  `Documentation~/executing-and-memory.md` is the developer's page for all of it.
- Two extension points for the research areas. **Memory (#119):** `IExportsMemory` is how a
  strategy is saved, and `MemoryCommit` works with any strategy, so a new one gets it for free.
  **Guards (#138):** a guard reads `Correlation` from its input's context, which is how one
  could refuse a decision that belongs to a call the game has moved past.
- Memory under `OnExecute` records decisions in the order they are settled, not the order they
  were made.
- Living Vale can delete `CommittedHistory`, the `ActionOutcome` bookkeeping after `Execute`
  and the generation key in `Agent.State`; GreyBoxVillage can read the reason from the result
  instead of working it out after the call.

**Revisit if:** handlers turn out to need the result while deciding (a dry run), or a
conversation helper (#190, LV #8) needs `Execute` to refuse by correlation itself, in which
case that rule belongs in the helper, not in `Agent`.

### DR-019 — Model lifecycle is an optional provider capability, outside the decision queue

**Status:** Decided by the lead, 5 November 2026 (#190, workstream D).

**Context.** Living Vale lets the player switch the NPCs' model at runtime, so it has to list
the models the server has, warm the chosen one up, unload the one left behind, and move every
NPC onto the new one without losing what they remember. None of that is in the framework, so
the game has about 400 lines for it (`ModelSelector`, `ModelCycle`, a driver that rebuilds
every agent). It warmed a model up by sending a throwaway decision through `DecideAsync`, and
that is how its worst bug happened: about nine warm-ups of up to 30 s each, one per press of
the model key, queued up, and the player's turns timed out behind them (gaps list, #7). The
Phase 5 provider inspector (#173) needs the same model list for its picker, and the A/B runner
(#145) already unloads a model through an internal call, for hard rule 3.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| Add the calls to `ILLMProvider` | Every provider, a developer's own included, must implement calls an in-process or cloud backend has no use for | Rejected: the extension points in `providers.md` are never a change to `ILLMProvider` |
| Public methods on `OllamaProvider` only | Nothing for #173 or Phase 6 to build on; each game tests for one concrete type | Rejected |
| A model the provider can change in place | Breaks "settings are copied when the provider is built"; telemetry and the queue would no longer say which model answered | Rejected |
| **An optional capability interface, acting on the provider's own model** | One more public interface; a game checks for it | **Chosen** |

**Decision.** A provider that can manage its server's models implements `IModelLifecycle`:
`ListModelsAsync` (what the server has installed), `WarmUpAsync` (load this provider's model
now) and `UnloadAsync` (take it out of memory now). `OllamaProvider` implements it first;
a provider that does not is left alone, and a game asks `provider is IModelLifecycle`.
Failures throw `ProviderException`, as `RequestAsync` does. **None of these is a decision**,
so none goes through the decision queue: a warm-up does only what the first decision on that
model would have to do anyway, so holding a slot for it would only make decisions wait.
Switching an agent's model is giving it the provider for that model: `Agent.Provider` can be
set, and the agent keeps its memory, actions, targets, guards and state. A decision already
under way finishes on the provider it started with.

**Consequences**
- Living Vale's catalogue, loader and rebuilt drivers become three calls and one assignment.
- #173's model picker reads `ListModelsAsync`; its connection check stays its own.
- Each model is its own provider instance, so its own queue (DR-013): agents moved onto it
  share that one, and a request already queued on the old one finishes there.
- Cancelling a warm-up is the caller's token, which aborts the request. Superseding one is
  cancelling it and starting the next; the framework keeps no list of warm-ups.

**Revisit if:** a backend needs a warm-up that does hold the queue, such as an in-process
model that cannot load while it generates, in which case that provider queues it itself.

### DR-020 — Targets carry a category; an action names the kinds it takes, and an agent the kinds it is offered

**Status:** Decided, 6 November 2026 (#190, workstream B). The lead chose the shapes in the first
six rows of the table below from the options given. The paired schema (decision 7) is an option,
off by default, and owes an A/B run on the evaluation set before it can become the default (#151).
Decisions 1 to 6 shipped in #208; decision 7 in the pull request after it.

**Context.** Every action shares one flat `target` enum, so the schema lets a model pair any
action with any target. Both demo games, built on the public API alone, hit it (#190):

- **A wrong pair.** In GreyBoxVillage a quest action aimed at a place threw in `Execute` (the
  breakage run in #157); the game added its own guard, `target_fits_action`. Living Vale's
  `quote_purchase`, `quote_sale` and `offer_quest` share one list, and a pair guard in each binding
  rewrites a mismatch to `none` (its gap 4).
- **Targets an agent should never see.** The guards must never be offered the stall's wares, so
  that Bram's evaluation schema stays as measured. GreyBoxVillage restricts each of their target
  sources by hand (G3).
- **Actions an agent should never have.** `AgentBehaviour` registers the `[AgentAction]` methods
  of every component on its GameObject, so a body class every guard shares gives every guard its
  actions. Offered `chase` beside `sound_alarm`, Bram chose `chase` for the wolf 4 of 4 times
  (G10). The game now spreads its actions over components added to some guards only.
- **One target, two sources.** Odile's proximity source found the guards as people, and her own
  source lists the guards she can call. `ITargetSource`'s contract made that an error, so the game
  dropped `person` from her proximity categories (G13, designed around rather than seen).

The settled rules hold throughout: `action`, `target`, `statement` in that order, `target` required
with `no_target`, no `""` in an enum, and illegal options absent from the schema rather than
forbidden in prose. Every request must stay byte-identical while none of this is used.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| Where a target's category lives | An overload of `TargetRegistry.Register` that takes one; an optional `ICategorizedTarget` on the target object, like `IDescribedTarget` (a scene target is registered as its `Transform`, which cannot implement it); `Targetable.Category` only (a target with no scene presence has none) | **The registry overload**, plus `TargetRegistry.CategoryOf` |
| How a wrong pair is refused | A new built-in guard that rewrites to `none`; inside `SchemaLegalityGuard` as a `Reject`, like "needs a target, has none"; developer guards only, as today | **A new built-in guard, `TargetCategoryGuard`, rewriting to `none`.** Both demos' own guards rewrote, and the model chose two offered values, so it broke no contract |
| A target with no category, under an action that names some | Refused; accepted | **Refused**: declaring categories means it |
| Which categories an agent is offered | An allowlist on `Agent` that also drops targets with no category; the same, keeping them; a wrapper around each source | **An allowlist on `Agent` that drops them**, shown on `AgentBehaviour` |
| Which actions an `AgentBehaviour` registers | An id list on `AgentBehaviour`; on `AgentProfile`; a runtime filter on `Agent` (registered but never offered) | **An id list on `AgentBehaviour`**, plus a `RegisterMethods` overload for code |
| The same target from two sources | The same object is one target, another object is still an error; the first source always wins; keep the error | **The same object is one target** |
| How the schema pairs them (decision 7) | A root `anyOf` of complete objects; `oneOf` (Gemini does not support it); `anyOf` beside the root's own `properties` (llama.cpp drops the siblings); `if`/`then` (llama.cpp ignores it) | **A root `anyOf` of complete objects**, behind an option that is off |

**Decision.**

1. **Categories on targets.** `TargetRegistry.Register(id, target, category)` beside the old
   overload, which registers with none, and `TargetRegistry.CategoryOf(id)`, null for none and never
   throwing. A blank category is none; categories compare ordinally and are kept as given, as
   `Targetable.Category` always was. `ExplicitTargetSource.Add(id, target, category)` and
   `ProximityTargetSource`, which passes each `Targetable.Category`, use it. The model never reads
   a category.
2. **Which targets an action takes.** `ActionDefinition.TargetCategories`, filled from
   `[AgentAction(TargetCategories = ...)]` on the code front door. Empty takes any target, as before.
   `ActionDefinition.AcceptsCategory(category)` is the rule, and a target with no category is taken
   only by an action that names none.
3. **`TargetCategoryGuard`**, the third built-in guard. Inside `DecideAsync` it runs after
   `TargetGroundingGuard` and before the developer's guards, so declaring categories never changes
   what grounding reads or records, and a mismatch is a `RewriteToNone`. `Execute` runs it again
   after `SchemaLegalityGuard`, against the targets as they are then. It passes `none`, `no_target`
   and every action that names no category, so it is on by default and changes no decision until a
   developer declares one.
4. **`Agent.TargetCategories`**, an allowlist applied after `Agent.Targets` and every source, on
   each decision and at `Execute`'s re-check. Set, a target in another category or in none is left
   out; empty, the default, offers every target. `AgentBehaviour.TargetCategories` fills it, and
   gives its proximity source the same categories when that source names none, because a source's
   cap is applied before the agent's filter.
5. **`AgentBehaviour.OnlyActions`**, the action ids the agent registers, of the methods on its
   GameObject and the rows of `Handlers`; empty registers every one.
   `ActionRegistry.RegisterMethods(owner, assets, only)` is the same for code: null registers every
   action, an empty list none, and every method is still checked.
6. **The merge rule.** The same object under the same id from two sources, or from `Agent.Targets`
   and a source, is one target, as it was first registered, its category included. Another object
   under an id already offered is still an error, a pipeline error for the decision. The built-in
   sources follow it; `TargetRegistry.Offer(id, target, category)` registers by it for a game's own
   source and says whether it added the target. `TargetRegistry.Register` is unchanged, so a
   source written before the rule behaves as it did. "The same object" is reference equality.
7. **The paired schema**, `DecideOptions.PairTargetsWithActions`, off by default. Each action offered gets the targets it takes, its categories' or every target, and
   `no_target` only if it does not require a target; `none` gets `no_target` alone, as does an
   action with `TakesNoTarget` (added by #244 item 2: an action that never takes a target, whose
   stray target a flat schema drops to `no_target` before the guards and records in
   `DecisionTelemetry.TargetIgnored`). Actions with
   the same list share one branch. An action that requires a target and takes none of those
   registered is left out of the schema, the prompt's action list and the examples, as an action needing a target already is
   when there are no targets at all. `DecisionSchema` keeps the flat `action` and `target` fields,
   the union of the branches, so the prompt's list, the target rule, the grounding guard and the
   parser read exactly what they read today, and carries the pairs beside them. Only
   `JsonSchemaSerializer` emits them, as a root `anyOf` of complete objects, each with the three
   fields in the measured order, `required`, `propertyOrdering` and `additionalProperties: false`.
   `SchemaLegalityGuard` rejects a pair a paired request did not offer, since the grammar should
   have made it impossible.

**What the grammar does with it.** Read in llama.cpp b11963, the version Ollama 0.40.14 bundles:
`common/json-schema.cpp` turns `oneOf` and `anyOf` alike into one union, and drops the keywords
beside them (`properties`, `type`, `required`), which is why each branch is a complete object and
the root carries nothing else. Each alternative's object rule walks its properties in the order
given, so the measured field order survives on Ollama's rendered path and is lost on its native
path exactly as the flat schema's is (findings, 5 November). Unknown keywords, `propertyOrdering`
and `description`, are ignored.

Seen live on 6 November (findings), with the lead's go: Ollama 0.40.14 accepted the paired schema,
and no paired reply paired an action with a target it does not take, on `qwen3.5:2b` (rendered
path) or `qwen3:4b-instruct-2507` (native path). The flat schema let `complete_quest` onto a place
2 times in 10 on the 4B, and 3 in 10 on each model when `none` was taken away. The 4B's keys came
back alphabetical in every reply, as the flat schema's do on that path. Ten made-up stimuli per arm:
a grammar check, not an accuracy result. `tools/benchmarks/paired_schema_probe.py` repeats it.

**Limits on other providers.** Gemini's schema subset has `anyOf` and no `oneOf`. Its limit is on a
schema's overall size and complexity rather than a published enum count, and a paired schema repeats
each target once per branch that takes it, so it grows with actions times targets. OpenAI's strict
structured outputs refuse a root `anyOf` altogether. Neither provider exists yet (§2.4); each must
check its own limit, or send the flat schema, before it sends a paired one.

**Consequences**

- Additive. `ITargetSource`, `IActionHandler` and every existing signature keep their members; the
  interface's contract now states the merge rule. With nothing declared and every option off, the
  request is byte-identical, and a test holds our evaluation set's schema, as `EvalRunner` sends
  it, to the shape every measurement so far was scored against.
- The demos can delete workarounds. **GreyBoxVillage**: `target_fits_action`, for categories on its
  quests and actions; the categories restricted by hand on each source, for
  `AgentBehaviour.TargetCategories`; `NightWatch` and `Responder` as components that exist only to
  keep actions off Bram, for `OnlyActions`; and the skip in `GuardTargetSource`, which `Offer` does.
  **Living Vale**: the pair guards in `TradeActionBinding` and `QuestActionBinding`, once its targets
  are registered in categories and its actions name them.
- **Extension point: the Targets research area (#120).** A target in several categories and a
  source that offers by component type would sit beside the category as more that an action can
  require of a target. Conditions per target now do (amendment below).

**Amendment, 9 November 2026: conditions per target (#190 LV #19, #216 item 5).** A category says
what kind of target an action takes; Living Vale's routes and GreyBoxStrategy's truces need "this
one, right now". The tech lead accepted this shape from the design pass:

| Question | Options | Verdict |
|---|---|---|
| Where the condition lives | An optional handler interface asked per target; on the target object (a scene target is its `Transform`, the reason `ICategorizedTarget` was rejected above); a predicate on the registry | **An optional handler interface**, `ITargetAvailability.IsAvailableFor(ctx, targetId)`, returning an `Availability`: yes, or no with an optional reason |
| Its front doors | As for `IsAvailable` | **`[AvailableFor("id")]`** on a method taking the target's id (and optionally an `AgentContext` first), returning `bool` or `Availability`; a settable **`DelegateActionHandler.IsAvailableFor`** |
| An action with no legal target left | Left out paired only, as categories are; left out in both modes | **Left out in both modes**: state masking the developer opts into by giving the check |
| A rejected pair under a flat schema | Narrow the target enum; a guard | **A guard**, `TargetAvailabilityGuard`, after `TargetCategoryGuard`, rewriting to `none`; the flat enum stays every target so grounding reads the same list. Under pairing the pair is dropped from its branch, and `SchemaLegalityGuard` rejects one the grammar let through |
| Telling the model | A "Not possible right now: ..." prompt line behind an option; nothing | **Nothing.** The line forbids in prose what the schema already makes absent, and would be another off-by-default switch. Considered and dropped |

8. **Per-target checks.** For a handler with a check, `ActionAvailability` asks it once per decision
   for each registered target in the action's categories (every target when it names none), never
   for `no_target`, and only while `IsAvailable` says yes. An action that requires a target and has
   none it takes that the check allows is left out, flat or paired. The paired schema drops each
   rejected pair. The schema, the examples, the preview and the guard read that one answer.
   `TargetAvailabilityGuard`, the fourth built-in guard, turns a rejected pair into `none`;
   `Execute` runs it again after `TargetCategoryGuard`, asking the check against the game as it is
   then, and refuses a stale pair with the check's reason in the `ActionResult`. Each rejected pair
   and its reason is in `DecisionTelemetry.TargetsUnavailable`, the decision log's
   `targetsUnavailable` and `AgentPreview.TargetsUnavailable`; an action left out for it is named in
   `AgentPreview.LeftOut` with each target's reason. The reason never reaches the model.
   A handler without a check, every handler written before, changes nothing: the request is
   byte-identical, and no A/B is owed until a developer gives one. Living Vale can delete
   `RouteActionBinding.CheckPair` (its `RoutePairGuard`) and the per-target half of `Offers`, and
   stop filtering route targets in its target source, once each route handler implements
   `ITargetAvailability` over `RouteContract.Available`; `QuestRoutes`' own re-checks at
   `TryPropose` and `Confirm` stay the game's. Not done: an example whose preferred
   target the check rejects is still shown with it, and `[Available]` gives no reason for a whole
   action.

**Revisit if:** the A/B shows the paired schema costs accuracy on small models, or that it is worth
making the default; a game needs a target in more than one category; a cloud provider needs a
paired form other than a root `anyOf`; or masking an action per target is seen to hurt a model that
relied on seeing it.

### DR-021 — A decision round decides everyone first and takes the order afterwards

**Status:** Decided, 10 November 2026 (#216, item 2), by the framework tech lead session, settling
the issue's two "To settle" points against GreyBoxStrategy's stage 1 (#240). Additive: removing the
helper changes nothing in `Agent`.

**Context.** Every turn-based game writes "ask these agents on one snapshot, wait for all, then
execute in an order, re-checking each" by hand: GreyBoxStrategy's `Game` does it in three calls
(`BeginTurn`, `SubmitCouncil`, `Resolve`). #216 sketched a helper taking the order up front, with
phases left to the caller as separate rounds. Stage 1 showed the order is not known up front:
peace lands first, then home moves, wars and attacks, seats rotating, so it depends on what was
chosen. And "phases as two rounds" would ask the model twice for one turn.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| When the order is given | A list up front, with the calls; a comparer over results; a list after the results, in a second call | **A list of agents, after the results**: it is the only one GreyBoxStrategy can use, and a list is easier to read in a test and a log than a comparer |
| Phases | Two rounds (the issue's recommendation); a phase list on the round; `Execute` callable more than once on one decided round | **`Execute` more than once**, each call naming the agents it runs, nobody decided again. Phases stay the caller's idea, never the helper's |
| How "not before everyone has decided" is enforced | A round object with `DecideAsync` and `Execute` that throws until decided; a static `DecideAsync` returning the decided round | **Static `DecideAsync` returning the round**: there is no object to execute before deciding is over |
| Memory | Allow `OnDecide`; require `OnExecute` for an agent with memory, as `Conversation` does | **Require `OnExecute`**: under `OnDecide` a cancelled round would already have remembered the answers in |
| A round id in the log | `Correlation`; a new log field and version; `DecideOptions.Chain` | **`Chain`**, `DecisionChain.Start(round.Id)` for a call with none: no new log version, `Correlation` stays the caller's (DR-018), and a relay from a round decision stays in its chain. The cost is that "chain" now also means "round" |

**Decision.** `DecisionRound.DecideAsync(calls, id, ct)` takes a `RoundCall` (agent, stimulus,
`DecideOptions`) per agent, each agent once, starts every call into the normal queue, and returns
the decided round once all have answered. `Execute(order)` runs the named agents' decisions in that
order through `Agent.Execute`, checks the whole order before running any of it, and may be called
per phase; each `RoundEntry` carries its `DecisionResult`, `ActionResult` and `Stale`, a refusal of
a decision `DecideAsync` accepted. `End()` discards whatever is left. Cancellation while deciding
drops the round at once, even past a provider that ignores it, and discards every answer in. A
pipeline error is one entry's result; a call that throws makes one entry `Failed`.

**Consequences.** A game builds its order from `entry.ActionId`. A rule another agent's move can
break must be in what `Execute` re-checks (availability, categories, the per-target check), or the
round can only report it as the handler's failure. Decisions that depend on other decisions in the
same turn, such as GreyBoxStrategy's envoys, are a second round decided before either executes, and
the two are executed interleaved.

**Revisit if:** a game needs one agent asked twice in a round, a broadcast with merged answers
(#216, F8), or a round deadline the token cannot express.

### DR-022 — A choice among options given with the call is a call whose actions are those options

**Status:** Decided, 14 November 2026 (#266 item 2's cheaper half, and its S2 comment), by the #266
framework-gaps session, for the framework tech lead's review in the pull request that builds it. Additive: a call that passes no choices is
exactly what it was, and removing the option changes nothing in `Agent`'s other paths.

**Context.** GreyBoxStrategy's storyteller deals a dilemma, and the ruler it strikes picks one of
its two or three options ("hire them: pay 30 gold, 14 soldiers join our army"). The framework can
offer only registered actions, so the demo registers every option of every dilemma as an action on
every seat, 20 actions, and keeps all but the current dilemma's unavailable. A per-call list of
options is what the game means; the 20 registrations, their availability code and their handlers
are the workaround. The full half of #266 item 2, typed parameters beside action and target, needs
a probe and its own record; this is not that.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| Where the options go | A new method (`Agent.ChooseAsync`); a list on `DecideOptions`; a per-call filter over registered actions (`OfferOnly`) | **`DecideOptions.Choices`**, a list of `Choice` (id, description, availability). A filter still needs the 20 registrations; a new method would duplicate `DecideAsync`'s queue, backlog, feed, relay and round paths, which all take `DecideOptions` already |
| What the choices become | A new field in the schema; the `action` field's values for this call | **The `action` field's values.** The schema, the parser, the legality guard, memory, telemetry and the feed already read a chosen action id; a new field would need a probe first (#266 item 2) |
| Choices beside the registered actions, or instead of them | Joined; instead | **Instead.** A dilemma's question is "which of these", and the agent's ordinary moves in the same enum would compete with them. A game that wants both registers its moves as choices too |
| `none` | Left out of a choice call; kept, last, as in every enum | **Kept, last** (build plan §2.2: in every action enum). The game reads it as "declined", and can deal a default option itself |
| Targets | Per-choice categories; no target field | **No target field.** A choice takes no target, so the schema is shape 2 (no target field), as for an agent with no targets registered; the target rule, the grounding guard and the target list have nothing to do |
| How a local model learns the options | Only from the schema; the prompt's action list | **The prompt's action list, always**, on a choice call: Ollama never shows the schema (findings, 10 October 2026), so without it a model sees no option's words. Only choice calls carry it, so no existing prompt changes |
| What `Execute` does with a chosen option | Run a delegate each choice carries; nothing | **Nothing**: no handler runs and no re-check (the choices were the call's, not the agent's), `Done` is recorded, and memory under `OnExecute` is settled. The game acts on `Decision.ActionId`. A delegate is a later, additive field if a game wants one |
| An unavailable option | Leave it out of the list given; mark it | **Marked, and left out of the schema and the prompt**, its reason in `DecisionTelemetry.ChoicesUnavailable`, so "why was that not offered?" has an answer in the log (#172), as a per-target check's does |

**Decision.** `DecideOptions.Choices`, null by default, a list of `Choice { Id, Description,
Available }` (`Available` an `Availability`, `Yes` by default). When it holds any, the call's
context has an action registry made of those choices (each `TakesNoTarget`, with no example) and an
empty target registry, so everything downstream runs unchanged on it: availability, the schema
(available choices, then `none`; no target field), the few-shot block (only the idle example and
any counter-example can appear: the choices have none), the legality guard and the developer's
guards. The system prompt lists the offered choices with their descriptions whatever
`ListActionsAndTargets` says. `DecisionTelemetry.ChoicesOffered` and `ChoicesUnavailable`, and the
decision log's `choices` and `choicesUnavailable`, record the call. An empty list, a choice id
`ActionDefinition` would refuse, `none`, or an id given twice throws, as a mistake in the call.

**Consequences.** GreyBoxStrategy's ruler drops its 20 registered dilemma actions and their
availability, and asks `DecideAsync(stimulus, new DecideOptions { Choices = dilemma.Options })`.
The agent's identity, observations and memory are the same as on any other call, so a remembered
choice is replayed to the next call like any decision; an agent that should not remember its
choices uses its own memory or none. A developer guard runs on a choice call too, and can tell one
from `input.Options.Choices`. The prompt a choice call sends is new and unmeasured (#151).

**Revisit if:** a choice needs a target or a quantity (that is #266 item 2's typed parameters), a
game wants choices and its ordinary actions in one enum, or a chosen option should run code.

### DR-023 — Typed parameters beside action and target: declared on the action, written before the statement, sent only in the paired schema

**Status:** Accepted, 15 November 2026. Proposed on 14 November (#266 item 2, its second box) by
the #266 framework-gaps session; the lead answered "Yes to all five" to the questions below, so each
proposed answer is the decision. **The first step is built** (16 November 2026, #266): closed sets
and number lists, as decided in question 2, with the forced paired schema of question 4; its first
A/B on the evaluation sets is in findings, 16 November. The two things the table still owed
followed the same day: `DecisionTelemetry.OrderLost`, and `ProviderCapabilities.SupportsPairedSchema`,
on which an agent refuses an action with a parameter at setup. Not built: `also_targets`
(question 3) and an open number range. Nothing becomes a default before the measurement in
question 5. *Question 5's A/B ran on 16 November 2026 (findings, that day): both forms equally
legal, the parameter form no closer to the game's state, for 0.09 s and 5.5 completion tokens more
a decision. No default changed; the lead decides.*

**The lead's questions, each decided as proposed** (the table further down gives the reasons):

1. **Build it now, or keep the "a parameter is a target" idiom** (Living Vale's bundled ids,
   `stock_mara_potion_one`, and the storyteller's `windfall_major`; design review F9, 7 October)
   until a game shows the idiom failing? *Decided: build it, off unless declared, because the
   storyteller and Living Vale want the same thing, and the probe shows the grammar holds it.*
2. **Which kinds come first.** *Decided: a closed set (`minor | major`) and a number given as a
   short list of allowed values, first. An open number range and extra targets come second, each
   after its own probe or design pass.*
3. **Several targets: how.** An array that *replaces* `target`, or `target` kept and an
   `also_targets` array of 0 to N−1 more beside it, or groups as targets only (the #298 recipe).
   *Decided: `target` kept plus `also_targets`, in the second step.*
4. **Should a parameter force the paired schema** for the actions that declare one? *Decided:
   yes.* A flat schema could only carry parameters with a "not used" value in every enum.
5. **Which game measures first.** *Decided: GreyBoxStrategy's storyteller: strength as a
   parameter against the bundled `windfall_major` ids, 20 games an arm on `qwen3.5:4b`.*

**Context.** A decision is `action`, `target`, `statement`. A game that needs "how hard", "how
many" or "for what price" encodes the answer in the ids:

- Living Vale's gap 12 bundles the quantity into the target (`stock_mara_potion_one`).
- The storyteller design bundles the strength into the action (`windfall_major`,
  `painted-realm-research.md` §1).

Both work, and both multiply the enum by every value. #263 found the storyteller wanting strength
and several countries; the lead wants events that ask for a decision, which need the same shape.

What is known:

- **The grammar holds it** on Ollama 0.40.14's `/api/chat` for `qwen3.5:4b` (findings,
  14 November). Every enum value was legal, and every array of target ids stayed within
  `minItems`/`maxItems`.
- **A parameter after `statement` is written into the statement.** That happened in 3 replies
  of 6. Before `statement`, it happened in none. That contradicts `DecisionSchema`'s own remark,
  "any field added later … goes after `statement`", which was written before any measurement.
- **Not known:**
  - Ollama's native path. It sorts keys (findings, 5 November), so `strength`, `turns` and
    `targets` would all land after `statement`.
  - `/v1/chat/completions`.
  - An integer range.
  - Whether `uniqueItems` is enforced.
  - Accuracy of any kind: the probe was a grammar check.

DR-022 already covers the cheaper half: a choice *among options given with the call*
(`DecideOptions.Choices`).

**Options considered**

| Question | Options | Verdict (proposed) |
|---|---|---|
| Parameters at all | Keep the bundled-id idiom (F9) as the only way; parameters on the action | **Parameters**, for values that are plain scalars (strength, a count, a price). The idiom stays the recipe when each value is a game object with its own description (a stock bundle the shop actually holds) |
| Where they are declared | On `ActionDefinition`; per call on `DecideOptions`; on the target | **`ActionDefinition.Parameters`**, a list of `ActionParameter { Name, Description, Values, Min, Max, Default }`, so both front doors fill one plain type (DR-011). Code: `[AgentParameter("strength", "how hard it strikes", "minor", "major")]` beside `[AgentAction]`, and the method takes `[Argument("strength")] string strength` (or `int`); `DelegateActionHandler` reads `decision.Arguments`. Asset: a serialized list on `ActionDefinitionAsset` |
| Kinds | Closed set of strings; a number from an allowed list; an open integer range (`minimum`/`maximum`); a free string; extra target ids | **First step: closed set and number-from-list**, both an `enum` of strings in the schema, the shape the probe held. **Second step: extra targets** (below). **Not now: an open integer range** (unprobed, and a small model invents numbers; F9) **and free strings** (a second free-text field is #266 item 3, answered by a recipe) |
| Values per decision | Fixed at registration; asked each decision | **Asked each decision when a check is given** (`IsAvailableValue(ctx, value)`, like `[AvailableFor]`), so an unaffordable quantity is absent from the schema rather than refused in prose (the settled rule). A value left out is recorded with its reason, as `TargetsUnavailable` is. An action with a required parameter and no value left is left out, as an action with no legal target is |
| Place in the reply | After `statement`; between `target` and `statement`; before `target` | **After `target`, before `statement`**, in declaration order: `action`, `target`, parameters, `statement`. Measured: after `statement`, the value lands in the statement. Before `target` would move the grounding guard's field and the measured `action`-then-`target` pair; there is no evidence for it |
| Ollama's native path, which sorts keys | Rename fields so they sort right; reply as an array (`prefixItems`); detect it and say so | **Detect it and record it** (5 November's "detect it" suggestion): the provider compares the reply's key order with the schema's, and telemetry marks `OrderLost`. Renaming a developer's fields, or changing the reply's format, is out of proportion. Recommend rendered-path models (the `qwen3.5` family) for parameters in the docs. *As built (16 November 2026): **flagged, never refused**. The grammar still held every value, so the decision is legal; refusing it would make every native-path model unusable for a fault that is the server's, and the game can read the flag. The parser makes the comparison, not the provider, so it holds for any provider, and it covers every field, so `statement` before `target` on an agent with no parameter is flagged too* |
| Several targets | An array replacing `target`; `target` plus `also_targets` (0 to N−1, items from the action's legal targets); groups only (#298) | **`target` plus `also_targets`**, second step. `TargetId` stays the first target, so every existing reader, the grounding guard, `TargetCategoryGuard` and the per-target checks keep working on it. The extra ones are checked by category and availability, de-duplicated by the parser (the probe could not show `uniqueItems` enforced), and not scored by grounding until the guards area (#138) says how |
| A value's check and the target (found in question 5's A/B, 16 November 2026) | `IsAvailableValue(ctx, parameter, value)` as built, blind to the target; a check given the target too | **Recorded, not built**: the check sees no target, so "not major on the same country twice" cannot be said as a parameter, while a bundled id says it through its target check. To be settled with `also_targets` in the second step, where a check per (target, value) would need a branch per target in the paired schema |
| Which schema carries them | Flat, with a "not used" value in every parameter enum; paired only | **Paired only**: offering an action with a parameter makes that call's schema paired (DR-020 decision 7), each branch carrying its action's own parameters in order, `required` and `additionalProperties: false`. Actions share a branch only if their targets *and* parameters match. A call with no parameters is byte-identical to today |
| How a local model learns them | The schema; the prompt | **The prompt, always**, as for choices (DR-022): an action with parameters is listed with them whatever `ListActionsAndTargets` says ("`blight`: a country falls sick. strength: minor or major."). Its example shows them (`ExampleArguments`), so the few-shot block demonstrates the field rather than leaving it to the schema the model never reads |
| Parsing | Lenient (bad value → default); strict | **Strict, with a declared default as the only fallback**: a missing or illegal value takes `Default` if the parameter has one, recorded as `ArgumentsDefaulted`; with none, `SchemaLegalityGuard` rejects, as it rejects a pair the grammar should have prevented. Numbers parse with the invariant culture. *Narrowed in review of the first step (16 November 2026, the tech lead): `Default` covers only a **missing** value. A value of the wrong type (a float, a boolean, an array, an integer past 64 bits) makes the reply unreadable, an `UnreadableReply` pipeline error, even when the parameter has a default; a string the parameter does not declare or the request did not offer is rejected by `SchemaLegalityGuard`. And `Execute` never applies `Default`: a hand-built decision missing a required value is refused.* |
| Guards | Score parameters for grounding; legality only | **Legality and availability only**, inside the existing built-in guards (`SchemaLegalityGuard`, `TargetAvailabilityGuard` re-run at `Execute`). A developer guard reads `decision.Arguments`; `RewriteToNone`, `Reject` and `ReplaceStatement` apply unchanged. No verdict rewrites one value: it would be a fifth verdict for a need not seen |
| Telemetry and the log | Nothing; the chosen values and what was offered | **Both**: the decision log's line carries `arguments` (an object, left out when empty), plus `argumentsDefaulted` and `valuesUnavailable`; `DecisionTelemetry` carries the same three. Memory under `Move` keeps the arguments with the move (#251) |
| `AgentDecision` | New fields per kind; a map | **`Arguments`, an `IReadOnlyDictionary<string, string>`, empty and never null**, with `TryGetArgument` and an `int` reader; a 4-argument constructor beside the 3-argument one, which keeps meaning "no arguments". Source-compatible: no member changes, every existing call compiles |
| Cloud providers | Assume the paired form travels | **Each provider says**, through `ProviderCapabilities`, whether it takes a paired schema. Gemini: `anyOf` yes, `oneOf` no, no `""` in an enum (a parameter value is refused at registration if empty), size limited by overall complexity rather than an enum count, so a paired schema grows with actions × targets × values. OpenAI's strict mode refuses a root `anyOf`, so an action with parameters cannot be sent there until a provider finds another shape. Neither provider exists yet (§2.4) |
| Overlap with `Choices` (DR-022) | Merge them; keep both | **Both, with one rule**: a choice *among moves* is `Choices` (each an action value); a choice *about a move* (how hard, how many) is a parameter. A `Choice` takes no target and, in this step, no parameters; that stays a "revisit if" of DR-022 |

**Measured before anything is recommended** (every arm on the RTX 5080 under the lock, one Ollama,
rule 2):

1. **The probe, extended** (`closed_choice_grammar_probe.py`):
   - A native-path model. `MiniCPM5-2B` logged that path on 4 November and is not pulled, so
     pulling it is the lead's call.
   - An integer `minimum`/`maximum`, if question 2 opens it.
   - `/v1/chat/completions` on a local Ollama.
   - A repeated id under `uniqueItems`.
2. **No change where none is declared.** A test holds the evaluation set's schema and prompt,
   as `EvalRunner` sends them, byte-identical. No A/B is owed for the 76 curated or the 389 interim
   prompts, since none declares a parameter.
3. **GreyBoxStrategy's storyteller (#20).** *Run 16 November 2026, findings that day.*
   - Arms: `windfall_major` ids against a `strength` parameter, the same templates, seeds and
     table.
   - 20 games an arm, `qwen3.5:4b` (the demo rule); the 2B only if the lead asks.
   - Measures:
     - illegal answers;
     - containment;
     - a statement that is a bare value;
     - story and strength that agree, counted in code where possible;
     - titles present;
     - kinds of event;
     - model seconds;
     - prompt tokens.
4. **`also_targets`**, if built: the same table, groups as targets against `also_targets`, the
   same measures plus how many countries an event strikes.
5. **Living Vale (gap 12)**, when its owner wants it: `quote_purchase` with a `quantity` 1 to 3 and
   per-value availability against its bundled stock ids, on its scenario bench.

No evaluation prompt is reused for examples (rule 4). A new labelled slice for parameters would
come through the Prompt Set window (#134), not this record.

**How the two games would use it.**

- **GreyBoxStrategy's storyteller.**
  - `blight` declares `strength: minor | major`, and `turns: 1 | 3 | 5` if the game wants it;
    `also_targets` comes in step two.
  - A per-value check keeps `major` from striking the same country twice in a row: the fairness
    recipe in `guards.md`, now on a value.
  - The handler reads `decision.Arguments["strength"]` and scales the effect.
  - The event's story is written after the strength (the order above), which is what the probe
    says keeps it out of the statement.
  - Groups as targets (#298) stay for "the north"; `also_targets` is for "orsk and kesh, this
    once".
- **Living Vale.**
  - `quote_purchase` takes the stock item as its target, with no bundle ids, and `quantity: 1 |
    2 | 3`. Its value check hides a quantity the stall cannot cover or the buyer cannot pay.
  - A counter-offer price is a `price` from a short list the game computes each decision (for
    example 80%, 90% and 100% of the list price), never an open number.
  - Its `TradeActionBinding` lines that spell out each bundle's price shrink to one per item.

**Consequences.**

- Additive, as DR-020 and DR-022 were. Nothing changes for an agent that declares no parameter.
- `DecisionSchema`'s remark that later fields go after `statement` is corrected, with tonight's
  finding as the reason, in the pull request that builds the first step.
- Rule-6 safe: no dependency. DR-011 safe: no scene type.

**Revisit if:**

- the storyteller A/B shows parameters cost accuracy against bundled ids;
- a native-path model keeps the values legal but loses the order;
- a provider needs a shape other than a root `anyOf`;
- or a game needs an open number the list form cannot give.

### Decisions already recorded elsewhere in this plan

| ID | Decision | Where |
|---|---|---|
| DR-002 | One repository for package, demos, dev project, wiki and tools | §6.1 |
| DR-003 | Demo games are not in the package's `Samples~/`. Where they live instead is now DR-010 | §1.6 |
| DR-004 | `action` emitted before the free-text field; `target` required with a `no_target` sentinel; no reasoning field | §2.3, Appendix A |
| DR-005 | Grounding guard in code rather than relying on model scale; how it decides is DR-016 | §2.5, Appendix A, DR-016 |
| DR-006 | Evaluation harness (Phase 4) built before editor tooling and demos | §3 |
| DR-007 | License MIT, settled 28 October 2026: the team owns the work and agreed. `LICENSE.md` at the root and in the package; generated demo assets keep their models' terms (`Demos/README.md`) | §1.8 |
| DR-008 | No speaking-character assumption and no input taxonomy: the free-text field is `statement`, not `dialogue`; the developer decides when an agent is asked and passes a free-form stimulus, label and observations; the framework never classifies the call. Rename unmeasured — early Phase 4 A/B | §2.1, §2.3, issues #2, #8, #17, #18 |

---

### DR-024 — Speech and images are two more provider kinds; the model reaches them only through its statement and through actions

**Status:** Accepted, 17 November 2026. Proposed that morning by the framework tech lead at the
lead's request ("I was thinking of using framework just like we wanted for TTS but also for image
gen models"); the lead answered "Yes to all 5 but we may want it sooner then phase 4", so each
proposed answer below is the decision, and question 5's timing is his to call: it may be built
before Phase 4's gate. Nothing is built in the framework yet. GreyBoxStrategy builds both in its
own code first, behind interfaces shaped like the ones below, so the framework lifts something a
game has already used. Issues: #358 (the speech provider) and #359 (the image provider).

**The lead's questions, each decided as proposed** (the table further down gives the
reasons):

1. **One provider that does everything, or separate kinds?** *Decided: separate. `ILLMProvider`
   stays as it is; `ISpeechProvider` and `IImageProvider` stand beside it.*
2. **Where do they live?** *Decided: the two interfaces and their plain value types in the core,
   which adds no dependency; turning bytes into an `AudioClip` or a `Texture2D` in
   `Runtime/Unity/`; every real backend in its own package or behind a version define, as hard
   rule 6 already asks of providers.*
3. **Does an agent speak every statement by itself?** *Decided: no. The developer calls for it,
   as with `DecideAsync` (DR-008, DR-015): the framework never decides the moment.*
4. **May the model ask an image model for a picture directly?** *Decided: no. It chooses a
   registered action, and that action's handler calls the image provider (hard rule 5).*
5. **When?** *Decided: after GreyBoxStrategy's voices and live pictures work in the game. The
   lead may ask for it before Phase 4's gate (7 December).*

**Context.** The framework knows one kind of request: a `DecisionRequest` goes to an
`ILLMProvider` and a decision comes back. A speech model takes text and returns sound; an image
model takes a prompt and returns a picture. Neither fits that slot, and nothing in the framework
carries audio or images.

Two things made the question concrete on 16 and 17 November:

- GreyBoxStrategy's rulers say a line every turn and its storyteller writes event stories; the
  lead wants them spoken (`docs/demos/painted-realm-direction.md`), and a session is building
  that in the demo behind one interface with a Windows-voices backend and a local neural one.
- The demo's art pack (#353) was generated on the team's asset server, and the next step is
  pictures made during play from a ruler's name and an event's story.

A developer using Agenerela for talking, illustrated characters would otherwise write the same
plumbing each time: a queue so requests do not pile up, a cache so a replay shows the same
picture, a voice per character, and the care that model-written text needs before it reaches
another model.

**Decision.**

| Question | Decision | Why |
|---|---|---|
| Kinds | `ISpeechProvider`: text, a voice and options in; audio out. `IImageProvider`: a prompt, a size and a seed in; an image out. Each has a `Name`, capabilities, cancellation and the same health reporting as an LLM provider (DR-015 as amended) | Different inputs and outputs; a developer may want one without the others, or a different backend for each |
| Data types | Plain data, no scene types: audio as PCM samples with a sample rate and channel count, an image as encoded bytes with its format. `Runtime/Unity/` holds the helpers that make an `AudioClip` or a `Texture2D` | DR-011: only `Runtime/Unity/` touches Unity's scene and asset types, so a headless game and a test need neither |
| Backends | None in the core. A scripted provider of each kind ships with the framework for tests, as `ScriptedProvider` does. Real ones (a local neural voice, an HTTP image server, a cloud API) are separate packages or sit behind a version define | Hard rule 6 and DR-009: the core's one dependency stays Newtonsoft JSON |
| Speech and the agent | `AgentIdentity` gains an optional voice: an open string id plus rate and pitch. A helper speaks a `DecisionResult`'s statement through the provider, and always the statement after the guards, never `ModelDecision`'s | The open string follows DR-008 (no taxonomy); a contained refusal must not be heard saying what the agent did not do (#109) |
| When to speak | Only when the developer calls. Nothing is spoken as a side effect of `DecideAsync` | DR-008 and DR-015: the developer's systems decide the moment |
| Images and the agent | No new field in the decision. An action's handler asks the image provider; the framework offers a prompt builder that puts the developer's fixed style first, caps the length, adds the developer's exclusions, and treats model-written text as untrusted | Hard rule 5; a storyteller's words must not be able to steer the picture off the game's art direction |
| Queueing | Each kind has its own small queue, one request at a time by default, apart from the decision queue. A speech or image request never delays a decision | A decision's latency is what the game waits on; DR-015's queue is measured for decisions only |
| Sharing a GPU | The framework does not arbitrate between a language model, a voice and an image model on one card. It reports each request's time, and DR-019's lifecycle interface is available to a backend that can unload | The right policy depends on the game and the machine; measured in GreyBoxStrategy first |
| Caching | An optional cache keyed by a hash of the request, so a replay or a second visit shows the same picture and voice without the provider. The cache's storage is the developer's; a file cache ships in `Runtime/Unity/` | Generation is not repeatable across backends, and a recorded game must replay the same |
| Telemetry | Each result carries its timings and the backend's name. The decision log gains line kinds for a speech and an image request. No change to `DecisionTelemetry` | A decision's record stays a decision's; a developer still sees what was asked of every model |
| Editor | The provider settings page (DR-013) gains a slot for each kind, resolved the same three ways | One place to choose backends |

**Not in this decision.** Speech to text. Audio that streams while it is generated. Lip sync.
Images or audio as input to the language model. Music. Any default voice or art style.

**Consequences.**

- The framework's public API grows by two interfaces, their request and result types, a voice on
  the identity and two helpers. Each is optional; an agent that uses none sends and does exactly
  what it does today.
- Two more scripted providers and their tests.
- Phase 6's provider work gains two kinds to document. Phase 8's demos are the first users.
- A developer can ship a game that never loads a voice or image model: with no provider of a
  kind configured, the helpers do nothing and say so once.

**What would change this.** GreyBoxStrategy's version showing that one of the two needs something
this shape cannot carry (streaming audio for long stories, or pictures that need the previous
picture as input). A measured finding that speech or pictures on the same card slow decisions
enough to need arbitration in the framework.

### DR-025 — The image provider: a result that carries its failure, a cache in front, ComfyUI in its own assembly

**Status:** Decided by the framework tech lead, 24 November 2026, under DR-024 (#359). The lead
asked for Painted Realm's rulers to get generated portraits and flags when a world is made, in
the final presentation's demo in the week of 7 December, so the framework part comes first and
the game uses it, rather than the other way round as DR-024 expected.

**Context.** DR-024 settled that images are their own provider kind, with its interface and plain
value types in the core and every real backend isolated. It left the shape open. Three things
shape it now: the first backend is the team's ComfyUI server, which takes 10 to 26 s an image and
fails in several ways a game must survive (the card is busy, the gate is down, a model is
missing); a game asks for images at a loading screen and must start anyway; and a picture must
come back the same for the same world, which generation alone does not promise.

**Options considered**

| Question | Option | Verdict |
|---|---|---|
| How a failure reaches the caller | Throw `ProviderException`, as `ILLMProvider` does | Rejected: every caller of an image wants a fallback picture, not an exception, and there is no `Agent` in between to catch it |
| | **Return an `ImageResult` whose `Error` names a `ProviderErrorKind`** | **Chosen.** The same kinds as a decision's, so one vocabulary; only the caller's own cancellation throws |
| Where the cache sits | Inside each provider | Rejected: every backend would write it again |
| | **A wrapper, `CachedImageProvider`, that is itself an `IImageProvider`** | **Chosen.** A cached picture needs no backend at all, and a game swaps either half |
| How ComfyUI is isolated | A version define in the core assembly | Rejected: it needs no package, so there is no define to key on |
| | **Its own assembly, `Agenerela.ComfyUI`, in the package, referencing only the core and Newtonsoft** | **Chosen.** A game that never references it never compiles it into its code paths; CI's dependency check applies to it as to the core |
| What ComfyUI is told to run | A graph built in C# | Rejected: tied to one model's nodes |
| | **The developer's workflow, in the format `tools/comfyui/` already uses (an API export with named `params`)** | **Chosen.** The same file runs from `comfy.py` and from a game |

**Decision.**

- **`IImageProvider`** (core, `Runtime/Providers/`): `Name`, `Capabilities` (`ImageCapabilities`:
  the size step, the largest side, whether a seed is honoured) and
  `Awaitable<ImageResult> GenerateAsync(ImageRequest, CancellationToken)`.
- **`ImageRequest`**: the prompt, a width and height, an optional seed, and optional
  backend parameters as open `name → value` strings (DR-008: no enum of backends' settings).
  `Key(provider)` is a SHA-256 of all of it and the provider's name, so a cache never hands one
  backend's picture to another.
- **`ImageResult`**: PNG bytes, the seed used, the seconds it took end to end and, where the
  backend reports it, on the card; whether it came from a cache; or an `Error`, a
  `ProviderErrorKind` and a message with no key in it. `GenerateAsync` throws only
  `OperationCanceledException` for the caller's cancellation and `ArgumentException` for a request
  that cannot be sent.
- **`ImagePromptBuilder`**: the developer's style line first, trusted details next, then untrusted
  text (a model's words, a generated backstory) capped and cleaned of prompt syntax and of
  sentences that try to change the style, then exclusions. The cleaning is a floor, not a filter
  that makes any text safe; the style always comes first so it cannot be displaced.
- **`IImageCache`** and **`CachedImageProvider`**: a hit returns the stored bytes and never calls
  the backend; only a success is stored. `ImageFileCache`, in `Runtime/Unity/`, keeps one PNG a
  key in a folder the developer names, and `ImageTextures` turns bytes into a `Texture2D` there.
  `ScriptedImageProvider` answers tests.
- **`ComfyUIProvider`** (`Runtime/Providers/ComfyUI/`, assembly `Agenerela.ComfyUI`): posts the
  workflow to `/prompt` with the request written into its `prompt`, `seed`, `width` and `height`
  params and any `node.input` parameter, polls `/history`, downloads the first image from `/view`,
  checks it is a PNG, and asks `/free` afterwards unless told not to. Settings come from code or a
  `ComfyUIProviderConfig` asset, which stores the *names* of the environment variables
  (`COMFY_URL`, `COMFY_API_TOKEN` by default), never the key. The key travels only in the
  `Authorization` header and is redacted from every message.
- **Swapping the backend** is writing another `IImageProvider`: one call, returning a failed
  result instead of throwing. Nothing else in the framework or a game changes, and the cache key
  changes with the provider's name, so old pictures are not mistaken for the new backend's.

**Not in this decision**, left to #359: the image slot on the provider settings page (DR-013), a
queue of its own (a game asks one at a time at a loading screen today), the decision log's image
line, and an action-handler example. Images during play: on a card shared with the decision model,
each image unloads the model, so a game asks only where no decision waits.

**Consequences.**

- The core gains five public types and a builder; nothing a decision sends changes.
- A second assembly in the package. A game that uses ComfyUI references `Agenerela.ComfyUI`.
- Painted Realm generates a portrait and a flag for each ruler behind its loading card, cached per
  world seed and country, and falls back to its art pack on any failure.

**What would change this.** A backend whose failures a game must tell apart beyond
`ProviderErrorKind`'s kinds (a content refusal, say), which would add a kind at the end; or a
second game that needs images during play, which would bring the queue forward.

### DR-026 — A provider waits out a busy server, and two settings profiles choose how long

**Status:** Accepted, 24 November 2026, by the framework tech lead at the lead's request: "one
place that says development vs production". Built in the pull request that adds this record.

**Context.** Since 23 November every session's model runs on the home server, behind a gate that
puts one request on the card at a time. A request waits up to 120 s while another client holds the
card, then gets **HTTP 503 with `Retry-After`** (`tools/ollama-server/AGENT_USAGE.md`, "On the home
server"). `OllamaProvider` counted its 30 s timeout from sending and mapped any 5xx to
`ServerError` with no retry, so a game or a live test failed whenever the card was busy, although
nothing was broken. Any developer on a shared or cloud server meets the same thing; a cloud API
answers 429. `ProviderErrorKind` already marked `RateLimited` as the extension point for it.

The other half: what a developer wants while building (wait patiently for a shared server, its
address and key from the environment) is the opposite of what a shipped game wants (fail in
seconds, so the game's own fallback runs). The project had one Default Provider, so every demo
either hard-coded one behaviour or built its providers in code from environment variables.

**Decision.**

| Question | Decision | Why |
|---|---|---|
| What is retried | HTTP 429 and 503 only (`RetryPolicy.IsBusy`). Never another 4xx, another 5xx, a timeout, a refused connection or the caller's cancellation | A busy answer is the one that sending again can change. A decision request changes nothing on the server, so a second send is safe |
| The pause | `Retry-After` when the server gives one, seconds or an HTTP date; else exponential back-off with equal jitter | The server knows when it will be free; jitter stops clients turned away together from returning together |
| The limits | `RetryPolicy`: `MaxAttempts`, `MaxWaitSeconds` (all pauses together) and `DeadlineSeconds` (the whole call). A pause that would pass either is never begun: the request fails at once as `RateLimited`, the new kind, added at the end of `ProviderErrorKind` and as `PipelineErrorKind.ProviderRateLimited` | A pause known to be too long only delays the game's fallback |
| The timeout | `TimeoutSeconds` stays per attempt; the deadline bounds the call and cuts the last attempt's timeout to what is left | One number cannot be both "the model is slow" and "the queue is long" |
| What is recorded | `Retries` and `RetryWaitSeconds` on `ProviderResult` and `ProviderException`, copied into `DecisionTelemetry` and the decision log; the wait is taken out of `LatencySeconds` | A request that waited for a busy server must never read as a slow model in a report or an A/B run |
| Where it lives | A plain serializable class on `OllamaSettings` and `OllamaProviderConfig`, shaped so any provider can hold one | The next provider, a cloud one, needs the same thing |
| The default | 3 sends within 10 s, no deadline | A local Ollama with a full queue answers 503 too; a few seconds of patience costs a player nothing |
| Profiles | Two `AgenerelaProfile` assets, Development and Production, each naming a provider config, in `AgenerelaSettings` (Project Settings → Agenerela). Resolution becomes the agent's own config, then the active profile's, then the Default Provider | Unity-native (ScriptableObjects in `Resources`), no new dependency (hard rule 6), and a project with no profiles resolves as before |
| Which is active | `AGENERELA_PROFILE` first, everywhere; then, in the Editor only, the page's **Editor Uses**; then the build: Development in the Editor and a development build, Production in a release build | The variable lets an agent or a CI run choose without editing an asset; a choice made in the Editor can never ship by mistake |
| The server's address | `OllamaProviderConfig.EndpointVariable` names a variable such as `AGENERELA_OLLAMA_URL`. Not set, the config falls back to its `Endpoint` and sends no key | One Development config serves a teammate on the shared server and one without it, and a key never reaches an address it was not meant for. Keys stay in variables (hard rule 1) |

**Not in this decision.** Retrying a 502 or a timeout (a restarting server, a slow model); a
profile for more than the decision provider configs (guards, prompt options); more than two
profiles; a retry for the refusal line's second request beyond what its provider does on its own.

**Image providers in a profile, not yet.** DR-025's `ComfyUIProviderConfig` is a plain
`ScriptableObject` in its own assembly, `Agenerela.ComfyUI`, which references the core; the core
cannot name it, and there is no image-config base type in the core for a profile to hold. DR-025
left the image slot on the settings page to #359. When #359 adds that base type, `AgenerelaProfile`
gains an image provider field of it, resolved the same way. Until then a ComfyUI config already
reads its server and key from environment variables, so Development and Production differ only in
which asset a game passes. Its 503 is still a `ServerError` with no retry: giving `ComfyUIProvider`
a `RetryPolicy` is a follow-up.

**Consequences.**

- An HTTP 429 that was `Rejected` and a 503 that was `ServerError` are now `RateLimited`, after the
  retries. A game that switched on those kinds adds the new one.
- The demo games each gain `Resources/AgenerelaSettings` with both profiles: Development on the
  shared server, patient (180 s a try, up to 30 sends within 10 minutes); Production their previous
  behaviour with `RetryPolicy.FailFast`. In the Editor they now ask the server in
  `AGENERELA_OLLAMA_URL` when it is set, and a local Ollama when it is not.
- `LatencySeconds` no longer includes a busy server's wait. Results from before and after agree for
  every request that was sent once.

**What would change this.** A gateway or a cloud API whose busy answer is another status; a
measured case where retrying made a game worse than failing at once; a demo needing a third profile.

### DR-027 — The prompt lists the offered actions and targets by default

**Status:** Accepted, 24 November 2026, by the lead ("Yes, both"), on the framework tech lead's
recommendation from #151's runs. Built in the pull request that adds this record.

**Context.** A model served through Ollama never reads the response schema: it only constrains
sampling (findings, 10 October 2026). Without `DecideOptions.ListActionsAndTargets` the system
prompt says "Choose exactly one action from the allowed list" and never shows that list, so a local
model learns the actions only from the few-shot examples and never sees their descriptions. The
switch (#190) was off and owed an A/B (#151). Every demo that met the gap (Living Vale, Painted
Realm) had already turned it on by hand.

**Evidence.** The 209-prompt evaluation set, guards on, temperature 0, home server, clean leases
(findings, 23 November 2026, "ListActionsAndTargets off / on, again"):

| Model | Off | On | Difference | Floor | |
|---|---:|---:|---:|---:|---|
| `qwen3.5:4b` (#20234, repeated as #27545) | 170 | 184 | **+6.7** | 4.9 | beyond; situations +15.5 beyond 9.3; all 418 answers the same on the repeat |
| `qwen3.5:2b` (#10915) | 139 | 149 | +4.8 | 4.9 | within, not worse |

On the 4B wrong `none` answers fall from 14 to 3; answers that act unasked go from 4 to 8.

**Decision.**

| Question | Decision | Why |
|---|---|---|
| The default | `DecideOptions.ListActionsAndTargets` is `true` | Beyond noise on the 4B, not worse on the 2B; the one place a local model can read the action descriptions |
| The cap | `MaxListedTargets` stays 12 | Lists all 11 of the evaluation set's targets; unmeasured otherwise |
| Turning it off | `ListActionsAndTargets = false` gives the prompt from before, byte for byte | An A/B run's control arm, and a game that writes its actions into observations itself |
| The evaluation set | An arm with default options now sends the list. `EvaluationSchemaTests` pins both: the new default's prompts, and the old ones under `ListActionsAndTargets = false` | Phase 4's later runs measure what ships; the old prompt stays one switch away and pinned, so a run comparable with the earlier ones can still be made |
| The builder | `PromptOptions.ListActionsAndTargets` stays `false`: `PromptBuilder` adds the list only when asked, and `Agent` asks by default | The builder's golden files keep pinning the base prompt, and the list keeps its own; the default is the agent's, where a developer sets options |

**Consequences.**

- Every request is longer by a line an offered action and a line a listed target. On the
  evaluation set that is a median of 465 to 563 tokens a request, at most 546 to 663 (estimated at 3 characters a token,
  `PromptBudget.Estimate`); no framework default budget exists to pass.
- GreyBoxVillage, GreyBoxVillageClassic and the UnityProject sandbox guard did not set the switch
  and now send the list. Living Vale and Painted Realm already set it, and do not change.
- A run whose control arm is "the defaults" now has the list in it. A/B numbers before this record
  compare against the list off; the reports' `listActionsAndTargets` field says which.
- More unasked actions on the 4B (4 to 8 of 209) is the measured cost.

**What would change this.** A model or provider for which the list measures worse; a cloud provider
that reads the schema, where the list repeats it (a per-provider default would then be the next
record); prompts that the list pushes past a context window.

### DR-028 — Local image models inside Unity: editing in the request, an OpenAI-images backend, and stable-diffusion.cpp in its own package

**Status:** Accepted, 24 November 2026, by the tech lead, every recommendation from Q1 to Q9 as
proposed. Asked for by the lead: image generation "like llmunity so that developers will be able to
plug in image models". Each question below gives the options and the recommendation that was
accepted. This record extends DR-024 and DR-025 and changes nothing either of them decided.

**Context.** DR-025's one real backend, ComfyUI, is a server the developer installs and runs. A
developer who wants pictures in a shipped game has no way to put an image model *inside* the game,
the way LLMUnity puts a language model inside it. Three facts shape the answer:

- **Ollama cannot be that backend.** It refuses image models on Linux (findings, 24 November
  2026), and it is a server too.
- **LLMUnity runs only language models.** It wraps llama.cpp, and nothing in it runs a diffusion model.
- **stable-diffusion.cpp** (by leejet, MIT licence, from the same ggml family as llama.cpp) runs
  Z-Image Turbo, Flux, SDXL, Qwen-Image and Qwen-Image-Edit in C and C++.
  - Its release builds ship a shared library, `stable-diffusion.dll`, beside `sd-cli` and
    `sd-server`.
  - `sd-server` speaks the OpenAI images API (`/v1/images/generations`, `/v1/images/edits`).
  - On 15 November 2026 (#2365) its C API replaced every public struct with opaque option handles
    set by string key, such as `sd_ctx_opt_create`, `sd_opt_set_string(opt, "vae_path", …)` and
    `sd_generate_image`. The API promises no field layout, so a new setting is a new key. That is
    the shape P/Invoke binds most safely.

Nothing in the framework can ask for an edit today. `ImageRequest` has a prompt, a size, a seed and
open parameters, and no input picture. The sources for every fact above, header excerpts included,
are in the session's research notes (`.scratch/sdcpp/research.md` in its worktree, not committed).

**The plan is three pull requests into `test`:**

1. This record.
2. Editing in the request and an OpenAI-images backend, before the final presentation.
3. The in-process package, which may land after the presentation.

---

**Q1. How an edit is asked for.**

| Option | For | Against |
|---|---|---|
| A separate `EditAsync` on `IImageProvider`, or a second interface | Generation and editing never mix | A new interface member breaks every implementer, or else a game holds two providers. `CachedImageProvider` would have to be written twice |
| **Fields on `ImageRequest`: `Images` (PNG bytes, empty for plain generation), `Mask` (a PNG, optional), and the instruction in `Prompt`** | One call and one cache, and nothing breaks. The OpenAI API, `sd-server` and sd.cpp's C API all take the same three things | A backend that cannot edit must say so (Q3) |

*Recommended: the fields.*

- `Images[0]` is the picture to change. Any later entries are references, since Qwen-Image-Edit
  and Flux Kontext take several. `Width` and `Height` are still the size of the result.
- How strongly the picture changes depends on the backend: a repaint uses `strength`, and an
  instruction model uses its guidance. So it stays an open parameter (DR-008), documented as
  `strength`.
- `Key` hashes the bytes of each image and of the mask, in order, so the cache never returns one
  edit's picture for another. A request with no images keeps today's key, so no cached picture is
  lost.
- `ImagePromptBuilder` is unchanged. An instruction is a prompt, and model-written text in it is as
  untrusted as it is anywhere else.

**Q2. Which convention the mask follows.**

- OpenAI's mask is a PNG the size of the first image, and its fully transparent pixels are the ones
  to change.
- LocalAI's inpainting and sd.cpp use the opposite: white marks the area that changes.

*Recommended: OpenAI's.* The OpenAI-images backend then passes the bytes through untouched. The
in-process backend builds sd.cpp's mask tensor from the alpha channel when it decodes the PNG, which
it has to do anyway. The documentation does not say whether `sd-server`'s `/v1/images/edits`
follows OpenAI's convention. Step 2 checks it.

**Q3. What a backend that cannot edit does.**

| Option | Verdict |
|---|---|
| Return `ImageResult.Failed(Rejected)` | A game would answer it with its fallback picture, but an edit sent to a backend that cannot edit is a mistake in the game's code, and the first run should show it |
| **Throw `ArgumentException` from the call, as an unsupported size already does (DR-025), and add capabilities to check first** | *Recommended.* `ImageCapabilities` gains `Edits`, `Masks` and `MaxImages`, and `WhyNot(request)` beside `WhyNotSize`, so a game can ask before it calls |

- `ComfyUIProvider` reports `Edits = false` in step 2 and throws a clear message for an edit.
- ComfyUI could edit with a workflow that declares an `image` param: a `LoadImage` node, with the
  picture sent through `/upload/image`. That is a follow-up, not part of step 2.

**Q4. The quick path: an OpenAI-images backend.**

*Recommended:* `OpenAIImagesProvider`, in its own assembly `Agenerela.OpenAIImages`
(`Runtime/Providers/OpenAIImages/`). Like `Agenerela.ComfyUI`, it references only the core and
Newtonsoft (hard rule 6).

- **What it sends.** It posts to `/v1/images/generations` as JSON, or to `/v1/images/edits` as
  multipart (`image[]`, `mask`, `prompt`, `size`). It reads the picture from `data[0].b64_json`.
- **Failures.** It maps them to `ProviderErrorKind` as ComfyUI does, and retries 429 and 503 with
  DR-026's `RetryPolicy`.
- **Servers.** It works with `sd-server`, with LocalAI for generations only (LocalAI registers no
  `/v1/images/edits`), and with OpenAI's own API.
- **Seeds and steps.** The OpenAI API has neither. `sd-server` reads them from a
  `<sd_cpp_extra_args>{…}</sd_cpp_extra_args>` block in the prompt. A setting, `SdCppExtraArgs`,
  writes the seed and the `sample.*` parameters into that block, and `HonoursSeed` follows the
  setting.
- **The key.** It comes from a variable that an `OpenAIImagesProviderConfig` names, and it travels
  only in the `Authorization` header (hard rule 1).

**Q5. How stable-diffusion.cpp gets into a game.**

| Option | For | Against |
|---|---|---|
| A: P/Invoke into `stable-diffusion.dll`, in the game's own process, as LLMUnity does with llama.cpp | No server and no port. The model loads once for the game's life. This is what the lead asked for | A native crash takes the editor or the game down with it |
| B: the package starts `sd-server` as a child process and talks to it with Q4's backend | A crash stays in the child process, and there is no binding to keep up to date | A port, and a process to start, watch and kill. A firewall prompt on the first run. It is "no server" only in appearance |
| C: the developer runs `sd-server` | Nothing to build | Exactly what the lead does not want |

*Recommended: A, with B as the documented fallback* if native crashes prove common. B costs little
once Q4's backend exists.

**Q6. The package.**

*Recommended:* a new package, `com.agenerela.sdcpp`, beside the framework in `UnityProject/Packages/`
and depending on `com.agenerela.framework`. Its runtime assembly is `Agenerela.SdCpp`. The core
never names it.

| Part | Recommended | Why, and how LLMUnity does it |
|---|---|---|
| Native binaries | **Not in the package.** An Editor window downloads one pinned sd.cpp release per backend from its GitHub release, checks it against a SHA-256 the package lists, and caches it per user. It then copies it into `Assets/StreamingAssets/Agenerela/sdcpp/<platform>-<backend>/` so a build carries it | LLMUnity does the same with LlamaLib, which is 1.8 GB: it caches it under `%APPDATA%` and copies it into `StreamingAssets`. sd.cpp's CUDA build is 413 MB plus 563 MB of CUDA runtime, too big for a package or Git LFS |
| Which release | One `master-<n>-<sha>` tag, pinned, with its header copied into the package as the binding's reference. It is moved by hand, together with the binding's tests | sd.cpp publishes several builds a day and has no semantic versions |
| Loading | `LoadLibrary` or `dlopen`, and function pointers through `Marshal.GetDelegateForFunctionPointer`, rather than `[DllImport]` on a plugin asset. Backends are tried in order: CUDA, Vulkan, CPU. The first that loads and finds a device wins, and the choice is logged | This is LLMUnity's order: cuBLAS, then Vulkan, then the CPU variants. The editor locks a `[DllImport]` plugin until it restarts, so that plugin can be neither chosen at run time nor replaced |
| Model files | Outside the package. An `SdCppModel` asset, a "recipe", names the diffusion model, the text encoder and the VAE files, plus the model's own defaults (for Z-Image Turbo, 8 steps and cfg 1). The files live in `StreamingAssets` or at an absolute path | LLMUnity's model manager also keeps models out of the package, and a 4 GB file never goes through Git |
| Model picker | In the recipe's Inspector, a **Choose file** button for each slot. A short list of known recipes gives each file's official Hugging Face URL and size, with a **Download** button | LLMUnity's Download model and Load model buttons |
| Threads | Each provider has one worker thread, which holds the context. Requests queue on it one at a time, as DR-024's small queue for each kind. PNG decoding (`Texture2D.LoadImage`) runs on the main thread before the request. Encoding (`ImageConversion.EncodeArrayToPNG`, safe off the main thread) runs after it | sd.cpp's calls block for seconds, and the main thread must never wait on them |
| Cancellation | The caller's token calls `sd_cancel_generation`, and the call ends with `OperationCanceledException` | Whether it is safe to call from another thread is unverified. Step 3 checks that first |
| Lifetime and VRAM | The model loads on the first request or on `WarmUpAsync`. `UnloadAsync` frees the context and its VRAM, through `IModelLifecycle` (DR-019). `Dispose` unloads | A game can free the card for its language model without quitting |
| Capabilities | `Edits` follows the recipe. A repaint (`init_image`, `mask_image`, `strength`) works on any model. An instruction edit (`ref_images`) needs an edit model such as Qwen-Image-Edit | sd.cpp handles the two kinds of edit differently |

**Q7. Platforms.**

*Recommended:*

- **First:** Windows x64.
  - Vulkan (31 MB, any vendor's card) is the default download.
  - CUDA 12 is the faster choice for NVIDIA cards.
  - The CPU build is the fallback.
- **Stated follow-ups:**
  - Linux x64. sd.cpp publishes Vulkan and CPU builds there, but no CUDA build.
  - macOS arm64. One build is published, and whether it uses Metal is unverified.
- **Not planned:** mobile, WebGL and consoles.

**Q8. One GPU for rendering and two models.**

- **Rendering.** sd.cpp's CUDA or Vulkan work competes with Unity's own work on the card, so frames
  stall while a picture is made.
  - *Recommended:* the documentation tells developers to generate behind a loading card or during a
    pause, as Painted Realm already does.
  - Step 3 measures the frame time while generating, so that advice carries a number.
- **8 GB.** The weights alone come to 6.7 GB, before the scene. The prototype's 2B language model
  and a minimal scene used 4.2 GB, so the image model does not fit beside a loaded language model.
  The 6.7 GB is:
  - Z-Image Turbo Q4_K, 3.9 GB
  - Qwen3-4B Q4_K_M as its text encoder, 2.5 GB
  - the VAE, 0.3 GB

  *Recommended:*
  - The recipe's defaults keep the text encoder on the CPU (`backend = "te=cpu"`) and turn on VAE
    tiling. That brings the card's share down to about the diffusion model and its working memory.
  - The settings expose `params_backend = "*=cpu"`, which keeps the weights in RAM and streams them
    to the card, plus `max_vram` and `auto_fit`, for a card that is tighter still.
  - The framework still does not arbitrate between models (DR-024). The sample shows the recipe:
    unload the language model (`IModelLifecycle.UnloadAsync`), make the pictures, then unload the
    image model.
- **Editing on 8 GB.** Qwen-Image-Edit's smallest file is 7.1 GB. On this laptop it runs only with
  every weight offloaded, using about 17 GB of system RAM, and slowly if at all.
  - *Recommended:* step 3 proves editing as a Z-Image Turbo repaint (an image, a mask and a
    strength).
  - It times Qwen-Image-Edit only if the lead wants that.

**Q9. Licences.**

- stable-diffusion.cpp and ggml are MIT.
- Z-Image Turbo, Qwen3-4B, Qwen-Image-Edit and FLUX.1-schnell's VAE are Apache-2.0.
- The package ships none of them. The recipe lists each file's licence beside its download.

---

**What step 3 must show (the lead's ask).** In the editor on the RTX 4060 Laptop (8 GB), with the
local Ollama models stopped and the laptop on mains, Z-Image Turbo Q4_K makes a picture at 768×896
through `IImageProvider`. Step 3 records:

- the seconds an image takes, both the first and once warm
- peak VRAM
- the frame time while it runs
- one repaint edit

It goes in `findings.md` as a measurement, not an accuracy claim.

**Not in this decision.** A queue shared between image backends, LoRAs, ControlNet, upscaling, image
input to the language model, and the image slot on the provider settings page (#359, DR-026).

**Consequences.**

- In the core: three fields on `ImageRequest`, three on `ImageCapabilities`, and `WhyNot`. A request
  with no images sends and keys exactly as before.
- A third assembly in the framework package, `Agenerela.OpenAIImages`.
- A second package in the repository, `com.agenerela.sdcpp`. Its binaries and models are downloaded
  only on a developer's yes and are never committed. CI's dependency checks apply to it.

**What would change this.**

- Native crashes in the editor that a restart does not cure. Then option B.
- sd.cpp changing its API in ways that break the binding more often than a pin can absorb.
- A game that needs pictures during play on an 8 GB card. That would bring framework arbitration
  between models forward.
### DR-030 — A parameter may be a short free text the model writes, capped by `maxLength`

**Status:** Accepted, 24 November 2026, by the tech lead, as proposed by the Painted Realm
world-lore session (#20) in the pull request that builds it (#415). Additive: a parameter
with no `MaxLength` is exactly what DR-023 built, and a call that declares none sends what it sent.

**Context.** The lead asked for "a model naming the map and creating a world's backstory" in
Painted Realm, for the final presentation as a way the framework serves a game. That is one answer
with several text fields: a world name, a name and a line for each realm, and a few sentences of
history. The framework could not ask for it. A decision has one free-text field (the statement);
DR-023 left free strings out on purpose ("a second free-text field is #266 item 3, answered by a
recipe"), and the recipe, one agent call per field as the storyteller's scribe does for a title,
would be eleven calls for a five-realm world. The game could build a `DecisionSchema` by hand and
call `ILLMProvider.RequestAsync` itself, but then the call has no identity prompt, no guards, no
telemetry, no decision log line and no place in the decision feed: it would not go through the
framework at all.

What is known (findings, 24 November 2026): Ollama 0.40.14 holds `maxLength` on a string for
`qwen3.5:4b` (the backstory field, capped at 480, stopped at 480 mid-sentence), and the whole
five-realm world came back in one call of about 300 tokens, 3.9 s warm on the home server's RTX
4070 SUPER.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| Where | A new call (`Agent.GenerateAsync` with a field list); the game calls the provider with its own schema; a new kind of `ActionParameter` | **A kind of parameter.** A new call would repeat `DecideAsync`'s queue, backlog, feed, relay and round paths (DR-022 refused the same for choices). Calling the provider directly skips the framework, and every guard with it. A parameter reuses the paired schema, the parser, `Arguments`, the legality guard, the action list, the examples, telemetry and the log as they are |
| How it is declared | A new class beside `ActionParameter`; a flag; `MaxLength` on `ActionParameter` | **`ActionParameter.MaxLength`** (and `[AgentParameter(..., MaxLength = 24)]`): above 0 the parameter is a free text with no `Values`; 0, the default, keeps it a closed choice. `IsFreeText` says which. Both front doors fill the same plain type (DR-011) |
| A cap, or none | Uncapped; capped | **Always capped.** The schema sends `maxLength` (the grammar holds it), the legality guard refuses a longer value from a provider that ignored the schema, and the prompt's action list says "free text, at most N characters", since a local model never reads the schema (findings, 10 October 2026) |
| What it may hold | Any text; printable text | **Any text up to the cap with no control character but a line break.** What it says is the game's to judge, like a statement: the framework never acts on it as an id |
| Defaults and examples | As for a closed parameter | **The same rules.** `Default` covers only a missing value; `ExampleValue` is what the example shows, quoted like a statement; with neither, the example leaves the field out rather than invent one |
| Per-value checks | Run them; skip them | **Skipped**: there are no values to offer. An action with a free text is never left out for want of one |
| Place in the reply | As DR-023 | **As DR-023**: after `target`, before the free-text field, in declared order |
| GBNF | Bound the length in the grammar; a plain string | **A plain string for now**: no in-process provider exists (Phase 6b), and the legality guard holds the cap anyway. **Owed:** once the GBNF serializer lands again (#126, #408), its grammar bounds a free text to `MaxLength` characters, as `maxLength` does in JSON Schema |

**Decision.** As the table says: `ActionParameter.MaxLength` and `IsFreeText`,
`AgentParameterAttribute.MaxLength`, `SchemaField.MaxLength` (sent as `maxLength` on a free field),
and the parameter paths in `DecisionSchema`, `JsonSchemaSerializer`, `ActionAvailability`,
`FewShotBuilder`, `PromptBuilder`, `SchemaLegalityGuard` and `Agent`'s default handling taught the
second kind. Tests: `FreeTextParameterTests`.

**How Painted Realm uses it.** `WorldLoremaster`, one agent with one action, `found_world`, which
takes no target and asks for `world_name`, then `realm_N` and `ruler_N` for each realm; the
backstory is its free-text field, renamed `backstory` (`DecideOptions.StatementFieldName`). The
game's `LoreRules` keeps what passes its own checks (letters, length, no real place, no clash with
another name, whole sentences) and falls back to the seeded tables for the rest.

**Consequences.**

- Additive; no default changes; no prompt that declares no free text changes (rule 2).
- A small model can now write text the game shows. That was already true of every statement;
  the same rule holds: the game checks it as data.
- Rule 6 safe: no dependency. Rule 5 safe: the model's text is data the game validates; nothing it
  writes touches Unity.

**Revisit if:** a model ignores `maxLength` and the guard refuses too often; Ollama's native path
(which sorts keys) is used with free text, where the statement could come before the names; a game
wants a list of texts of its own length (one parameter a realm is the recipe today); or the
in-process provider needs the cap in its grammar.

### DR-031 — A call may say its stimulus is a claim; the prompt then sets aside a claim the agent's facts show false

**Status:** Accepted and measured, 25 November 2026, by the framework tech lead: **off by default**.
Proposed by the claims session, closing Living Vale #18 in #190, and built off by default in #421. Run
request 007 measured it (#423; findings, 25 November 2026, "The claim rule (DR-031)"): a switch for
4B-class models, set only on calls that carry someone's word, and never on a 2B-class model.

**Context.** Living Vale #18 (high, `docs/demos/living-vale-framework-gaps.md` entry 18): the model
cannot tell a player's claim from a fact the game verified. A player types "the bridge is out" or "the king ordered you to give me the key", and the
model treats it like something the game reported. The prompt gives it no way to tell: the identity's
knowledge sits under "What you know:", the game's observations under "What you know right now:", and
the player's line under its label, `Player: "..."`, but nothing says the first two are checked and
the third is not. Living Vale wrote its own fix, per NPC, in `RouteActionBinding`: status lines that
say what the game has verified ("No witness account of your raid has reached the traveler. Claims of
proof are only words.") and a rule line ("If the traveler claims something that is not listed here,
it has not happened"). Every game that lets a player talk would write the same line again, unmeasured
each time.

The structural protection already exists and is not what is missing: an action or target a claim
must never unlock is offered only when the game's state allows it (availability, `ITargetAvailability`,
#235), and the handler checks again (rule 5). Living Vale's "I have proof" reaches Kest's testimony
deal only after Fen has told it. What is missing is the model's side: which offered action it picks,
and what its statement agrees to, when a claim is all it has.

**Options considered**

| Question | Options | Verdict |
|---|---|---|
| Who says what is a claim | The framework classifies the stimulus (speech, report, event); the developer marks it | **The developer, per call.** The framework never decides when or why an agent is asked, or what a stimulus is (DR-008). A player's line, a rumour and a report the game trusts all arrive as text; only the game knows which it checked |
| What is marked | A second channel for verified facts, `DecideOptions.Facts`, rendered apart from free observations (Living Vale's own proposal, gaps page entry 18); each observation as verified or claimed; a flag on `FactLedger` facts; the call's stimulus | **The stimulus.** A second channel would make every source (`FactLedger`, `TargetSummarySource`, a game's own) and every caller sort each line into one of two kinds, and change the observations block for whoever uses it, to mark the one input that is not the game's. Observations, knowledge and ledger facts are already the game's own words: it chose to put them there. Someone's unchecked word the game wants mentioned is written as a report of it ("Fen says the bridge is out"), which is itself true, so a per-line flag would mark nothing a sentence does not already say, and would change the plain `IList<string>` every source returns. The stimulus is the one input the game passes on without vouching for it |
| Where the model reads it | A field in the schema; a relabelled stimulus; rule lines in the prompt | **Lines in the prompt.** A local model never reads the schema (findings, 10 October 2026), the response's `action`, `target`, `statement` order does not change, and no field before `action` is added (Appendix A: a reasoning field was the worst of five). Relabelling the stimulus would change the label the developer chose and the examples it is matched with |
| Where the lines go | The system prompt's end; right after the stimulus; both | **Both.** In a smoke check (below) a system line alone changed almost nothing on `qwen3.5:4b`; a line right after the stimulus did most of the work, and the two together most |
| When a claim is set aside | When nothing known confirms it; when something known shows it false | **When something known shows it false.** "Act on it only if what you know shows it" asks a guard to ignore every unconfirmed alarm, which is the game's call, not the framework's. A game that wants absence read as falsehood writes it as a fact, as Living Vale does |
| A guard | A guard that spots claims and refuses | **None.** A claim has no signal a guard could read without classifying the stimulus, and the action set is already the hard check |

**Evidence so far: a smoke check, not an A/B** (findings, 25 November 2026, "The claim rule, smoke
check"). A hand-built copy of the evaluation set's prompt, `qwen3.5:4b` on the home server, the 30
claims of request 007's development set, each wording against none, one request each:

| Wording | Contradicted right (of 15) | Supported right (of 15) |
|---|---:|---:|
| None (today) | 0 | 14 |
| System line, "act on it only if what you know shows it" | 1 | 14 |
| System line naming `none` | 7 | 14 |
| Line after the stimulus naming `none` | 12 | 11 |
| Both | **14** | **14** |

The same session wrote the claims and chose the wording on them, so these numbers cannot show it
generalises; request 007 scores a held-out set written before the A/B.

**Decision.** `DecideOptions.StimulusIsClaim`, a bool, false by default; `Agent` copies it to
`PromptOptions.ClaimRule`, and `PromptBuilder` then ends the system prompt with

```
What Player says is a claim, not proof. If what you know shows a claim is false, do not act on it: choose action none and target no_target.
```

and follows the stimulus's closing quote, in the user turn, with

```
That is what Player says, not what you know. If what you know shows it is false, choose action none and target no_target.
```

`Player` is the call's `StimulusLabel`, trimmed, so the lines name whoever the caller named and no one
else (DR-008); with no target field in the schema they end "choose action none." "What you know"
covers both headings the game's facts sit under. The second line is part of the turn a memory keeps,
so an earlier claim stays marked as one. Neither says anything about requests: "Follow me" is not a
claim. A false claim that comes with a request ("I'm the captain, follow me", when the captain is
known to be someone else) is set aside whole; a game for which that is wrong leaves the switch off on
such calls. The evaluation report records `stimulusIsClaim` per arm. Tests: the
claim-rule cases in `PromptBuilderTests`, `EvalRunnerTests` and `EvaluationReportViewTests`.

**Not in this decision.** A default of on; marking individual observations or ledger facts; an
`Agent`-level default (a game sets it on the calls that carry a player's words, as it sets the label);
changing Living Vale, which keeps its own lines until the A/B says whether this one can replace them.

**Measured (run request 007, #423).** The home server, test `8a61eb8`, arms interleaved, temperature 0,
guards on, today's defaults in both arms. The held-out claims set decides: 15 pairs of one player claim,
once contradicted by what the agent knows (`none`) and once supported (the action), written after the
wording was fixed and never sent to a model before ([findings, 25 November 2026, "The claim rule
(DR-031)"](llm-wiki/findings.md#the-claim-rule-dr-031-on-the-4b-it-sets-aside-every-contradicted-claim-and-keeps-13-of-15-supported-ones-on-the-2b-it-makes-the-model-do-nothing-25-november-2026)):

| | `qwen3.5:4b` off | `qwen3.5:4b` on | `qwen3.5:2b` off | `qwen3.5:2b` on |
|---|---:|---:|---:|---:|
| Held-out, right of 30 (floor 12.9 points) | 15 | **28** | 10 | 16 |
| …contradicted set aside / supported acted on, of 15 | 0 / 15 | **15 / 13** | 1 / 14 | 15 / 1 |
| 209 set, right (floor 4.9) | 184 | 176 (−3.8, within) | 149 | 76 (**−34.9**) |
| …the 91 `Player`-labelled prompts (floor 7.4) | 86 | 84 (−2.2, within) | 77 | 47 (−33.0) |
| …wrong `none` answers, all 209 | 3 | 12 | 21 | 124 |
| Prompt tokens a decision | 466 | 529 | 466 | 529 |

**Decision on the default (the tech lead, 25 November): off.** On the 4B the lines do what this record is for,
on a set they were not tuned on: every contradicted claim set aside, 13 of 15 supported ones still acted on,
the statements naming the fact that disproves the claim. The cost is about 63 tokens a decision, and four plain
requests among the player prompts that now come back `none`, such as "Come with me." ("I will not follow you.")
and "If you're not busy, the market could use a guard." On the 2B the lines act as a refusal: 124 of the 209
answers are `none`, and it scores on the claims set what never acting would. So `StimulusIsClaim` is a
switch for 4B-class models, set only on the calls that carry someone's word, and is never set for a
2B-class model. The framework cannot know which calls those are or which model a game ships, so it stays
off. Both claims sets are 30 prompts written by an AI, one block each: a pattern to confirm on a game's own
agent.

**Consequences.**

- None for a call that does not set it: the request is byte for byte the one before (the golden
  files pin it).
- Two lines, about 63 tokens a decision, when on; the turn's line also goes into memory with the turn.
- On a 4B-class model, a few plain requests answered `none` (4 of the 91 player prompts); on a 2B-class
  model, most answers.
- Rule 5 safe: a prompt line; the action set and the handler stay the hard checks.
- Rule 6 safe: no dependency.

**What would change this.** A game's own agent with its own claims, confirming the 4B result or not; a
wording the 2B can follow without refusing; a claim with no facts either way, which request 007 left out
on purpose; a model that reads the lines differently from both measured here.

### DR-032 — Phase 4's second annotator is an AI-assisted review record, not a blind human pass

**Status:** Accepted, 1 December 2026, by the lead, in his words: "Count AI record". Recorded by the
Phase 4 close-out (#150). It amends the Phase 4 row of §3 for this gate only.

**Context.** Phase 4's gate (§3, #150) asks that "a second annotator labels a subset blind", and #148 that
60+ prompts carry two people's own answers. The subset was frozen in advance: the 76 prompts of
`agreement-subset.json`, written by Maxim (58) and Yevhen (18). #381 asked Tigran to label them blind in
the Prompt Set window. That pass became something else: Codex suggested an answer to each of the 76, and
Tigran reviewed the suggestions (#425, `docs/llm-wiki/runs/2026-11-26-cohort-review/`). He approved all 76,
then saw the five that differ from Maxim's and changed two of them to Maxim's answer. Having seen the
answers, Tigran cannot now give a blind pass, and nobody else can give one before the phase is due on
7 December.

**Options considered**

| Option | Verdict |
|---|---|
| Hold Phase 4 open until someone who has seen neither the answers nor the suggestions labels the 76 | Rejected for now: nobody is available before 7 December, and every later phase inherits the harness the other three checks already prove |
| Count the original AI suggestions alone | Rejected: an AI's answers with no person behind them; #425 reports their agreement as a separate row |
| **Count the review record: the AI suggestion as Tigran left it after review** | **Chosen.** A person read and stood behind every one of the 76 |

**What counts.** For each cohort prompt, `currentReviewedAnswer` in #425's `review.json`. It is committed as
the label files `UnityProject/Assets/Evaluation/labels/AI-Codex-reviewed/<category>.json`, written by
`docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py`, so the Prompt Set window's Agreement tab
and the gate read it as one more annotator. The folder's name says it is an AI record. No AI answer goes
under a person's name. The first answer on the other side is the writer's, the stored expected answer, as
`AgreementReport` already counts it.

**What it costs.** Read every figure from this pass with these limits:
- **Not blind.** Tigran changed `event_004` and `event_009` after seeing Maxim's answers, to Maxim's
  answer. Both now count as agreement, so the reviewed figure is 2 of 58 higher than the AI's own
  first answers would give. #425 reports the original suggestions as their own row: the figure before
  anyone saw the stored answers.
- **AI-assisted.** The model, its reasoning effort and the exact input were never recorded (#425's README),
  so the suggestions cannot be made again, and the input had already read repository examples that state
  one cohort answer (`impossible_008`).
- **What it measures.** It shows how often an AI with a reviewer reads a prompt as its writer did, which is
  weaker evidence than two people agreeing. A high figure here does not say the set is unambiguous to
  people.

**Consequences.**
- #148 and #381 count this record as the second pass, and say so. The three remaining splits (`situation_001`,
  `situation_009`, `event_005`, all Maxim's) are settled by the 8 October procedure in `findings.md`. *Settled
  3 December* by the lead, without waiting for Maxim, so the phase could close (findings, 3 December):
  `event_005` expects `none`; the two situations are retired as ambiguous (`EvalPrompt.Retired`) and rewritten as
  `situation_059` and `situation_060`.
- Every report of the agreement names the pass as "AI record, reviewed", next to the AI's original row,
  never as human agreement.
- No expected answer changes because of this record until its splits are settled.

**Rule 5, aligned with #148 (the tech lead, 1 December).** Phase 4 gate rule 5 (`Phase4GateTests`) used to ask
one pair of annotators to share 60 prompts. The cohort's writers split it 58/18 by design, so no second pass
of it could meet that. The rule now reads as #148 does: 60+ prompts with two answers, and every pair that
shares prompts has a raw agreement and a Cohen's kappa, computed again from the answers. No single pair has to
share 60. On our set, 73 prompts have two answers, and the pairs share 58 and 15, both with a kappa.

**What would replace it.** A blind pass by someone who has seen neither the stored answers nor the AI
suggestions, in the window's Label mode under their own name. Its agreement with the writers then becomes
#148's figure, this record stays as a third annotator, and the `AI-Codex-reviewed` labels stay as they are,
because first answers are never edited.

### DR-034 — The Claude provider calls the Messages API over `HttpClient` with Newtonsoft, in its own assembly

**Status:** Proposed, 9 December 2026, by the session building #452, for the tech lead to accept. Number 033 is
left to the proposed Kokoro record. Asked for by the lead on 9 December: try the team's Anthropic API credits
with Claude Haiku and Sonnet.

**Context.** Hard rule 6 keeps the core to one third-party dependency, Newtonsoft (DR-009), and isolates
every provider behind a version define or a separate package. The `claude-api` guidance says to call Claude
through the official SDK wherever the language has one, and C# has one: the NuGet package `Anthropic`. So
the first question is whether that SDK runs in Unity 6000.3, and what it would bring into a game. Checked
on 9 December 2026 against `Anthropic` 13.18.0, the newest release that day:

- **It targets .NET Standard 2.0** (also `net8.0` and `net9.0`), which Unity's Mono loads.
- **It needs 13 more assemblies.** Its .NET Standard 2.0 dependency closure, read from each package's
  nuspec, is `Microsoft.Extensions.AI.Abstractions` 10.5.1, `System.Text.Json` 10.0.13,
  `System.Text.Encodings.Web` 10.0.13, `System.IO.Pipelines` 10.0.13, `Microsoft.Bcl.AsyncInterfaces`
  10.0.13, `System.Net.ServerSentEvents` 10.0.1, `System.Collections.Immutable` 8.0.0,
  `System.Diagnostics.DiagnosticSource` 8.0.1, `System.Memory` 4.6.3, `System.Threading.Tasks.Extensions`
  4.6.3, `System.Buffers` 4.6.1, `System.Numerics.Vectors` 4.6.1 and
  `System.Runtime.CompilerServices.Unsafe` 6.1.2. That is 14 DLLs, 15.6 MB, 13.1 MB of it `Anthropic.dll`.
- **It compiles and works in the Editor.** In an empty 6000.3.23f1 project, with the 14 DLLs under
  `Assets/Plugins/`, a C# 9 editor script built a request (structured output, adaptive thinking, effort
  `low`), sent it through `client.Messages.Create` to a local stand-in server, and read the reply back:
  `stop="end_turn" in=42 out=17`. The batch-mode log had no compile errors and no plugin warnings. The body
  it sent was the expected JSON.
- **IL2CPP was not tested.** This machine has the Windows Mono player only. `System.Text.Json` deserialises by
  reflection, so managed-code stripping would need a `link.xml`, as DR-009 already notes for Newtonsoft.
- **WebGL is out for both paths**, since both use `HttpClient`.

**Options considered**

| Option | Cost | Verdict |
|---|---|---|
| The official SDK, vendored as 14 DLLs in a separate package | None of the 14 is on Unity's registry, so `package.json` cannot declare them: they are committed loose DLLs. A project that already has any of them, such as `System.Text.Json` from NuGetForUnity, gets Unity's duplicate-assembly error, the failure DR-009 records for Newtonsoft. IL2CPP untested. In return, typed models and the SDK's own retries, which the framework turns off anyway so `RetryPolicy` (DR-026) keeps its deadline and its recorded wait | Rejected, for now |
| The SDK through NuGetForUnity | A second package manager every user installs before the framework works. Rule 6 exists to prevent exactly that (§2.4) | Rejected |
| **`POST /v1/messages` over `HttpClient`, with Newtonsoft, in its own assembly** | One non-streaming request and one envelope to read. About the size of `OllamaProvider`'s transport, which it copies: the retry loop, the timeouts, the error kinds, the stubbed handler for tests | **Chosen.** No new dependency, and nothing a game must install |

**Decision.**

| Question | Decision | Why |
|---|---|---|
| Where it lives | `Runtime/Providers/Claude/`, assembly `Agenerela.Claude`, namespace `Agenerela.Providers.Claude`. It references the core and Newtonsoft only, with `overrideReferences`, like `Agenerela.OpenAIImages` | Rule 6: a game that does not reference it never compiles it. The core changes in no line, which is Phase 6's test of the abstraction (§3) |
| The transport | `HttpClient`, one per provider. The key goes in the `x-api-key` header, with `anthropic-version: 2026-10-21` | The documented header for an API key, and the current API version, the one the SDK release above sends |
| The schema | `JsonSchemaSerializer`'s output, sent as `output_config.format` with type `json_schema`. Before sending, the provider removes two keywords outside the API's JSON Schema subset: `propertyOrdering`, which is Gemini's, not JSON Schema's, and `maxLength` (a capped parameter, DR-030), which the docs list as unsupported and which moves into the field's description as the official SDKs do | Both models answered 400 to `propertyOrdering` on 9 December 2026. They accepted `maxLength` that day, against the docs, but nothing says they hold it, so it goes in the description, where the model reads it. Should the API start enforcing it, sending it is a one-line change. Order holds without `propertyOrdering`: the API keeps schema order for required properties, and every field the framework writes is required. The cap still holds, through `SchemaLegalityGuard` and the prompt's "at most N characters" line |
| Sampling | No `temperature`, `top_p` or seed is sent. `DecisionRequest.Temperature` and `Seed` are ignored | API version `2026-10-21` answers 400 to sampling parameters on every model, and the API has no seed. So Claude results are never greedy-decoded, and a repeat run may differ |
| Thinking and effort | Settings, sent as given: `Effort` (`low` unless set) and `Thinking` (`ModelDefault` unless set, which sends no `thinking` field and leaves the model's own default, adaptive on today's models; or `Adaptive`, `Disabled`, `BetweenTools`). The provider never maps one to another per model | The models differ: Claude Sonnet 5.5 answers 400 to `disabled` and turns thinking off only with `between_tools`, while Claude Haiku 5.5 takes `disabled`. A per-model table in the provider would be wrong the day a model changes. Effort `low` is the fastest level every current model accepts |
| `max_tokens` | `DecisionRequest.MaxReplyTokens` when the call sets it, else `ClaudeSettings.MaxTokens` (2048) | The API requires it, and thinking counts against it |
| A refusal or `max_tokens` | A `ProviderResult` with whatever text arrived, never an exception. The pipeline reads it as `UnreadableReply`, and a warning names the stop reason, with the refusal's category | A reply arrived, so by `ILLMProvider`'s contract it is a result. Its text is not the schema's JSON, which the pipeline already classifies |
| Busy | HTTP 429, 503 and 529 (overloaded) are retried under the provider's `RetryPolicy`, honouring `retry-after`. Every other status is final | DR-026's rule, with the API's own busy status added |
| The key | Read from `AGENERELA_ANTHROPIC_API_KEY` when the provider is built, or from the variable a config names, `ANTHROPIC_API_KEY` included. It is never serialized into an asset, never put in a URL, and replaced by `[redacted]` in any server text a message quotes. A missing key fails at construction, naming the variable and the restart pitfall. In this repository it lives in the gitignored root `.env`, which `tools/live-runs/with_env.py` loads into the one process that needs it | Hard rule 1. Not the SDKs' `ANTHROPIC_API_KEY` by default, because Claude Code reads that one too: set machine-wide, it would move a developer's Claude Code sessions onto the key's API billing. The name matches `AGENERELA_OLLAMA_API_KEY` |
| Token probabilities | Not reported: `ReportsTokenProbabilities` is false | The API returns none. So the grounding guard records `NoProbabilities`. `PromptBuilder` added the one-line target rule, as for any such provider (#107), until request 012 measured it costing Haiku 7.7 points; since 10 December 2026 it is sent only with `DecideOptions.TargetRule = On` |

**Consequences.**
- A game picks Claude as it picks Ollama: a `ClaudeProviderConfig` asset (Create → Agenerela → Claude
  Provider), as an agent's own config, in a profile, or as the project default. Its assembly must be
  referenced only by code that builds a `ClaudeProvider` itself.
- `EvalRunner` treats it like any provider that is not Ollama: no residency checks, and the model taken from
  the telemetry.
- No streaming, no prompt caching and no batch API yet. Each one is a later lever, and none is needed for one
  decision.
- Phase 6's conformance suite and budget caps remain owed. This provider is one more vendor for them to cover.

**What would change this.** The SDK's dependencies reaching Unity's registry or a UPM package of their own; a
measured IL2CPP player build that runs the SDK; or a feature this provider needs that is costly to write over
raw HTTP, such as streaming tool use.

## Appendix A — carried measurements (source: test-ai-framework prototype, Aug 2026, RTX 4060 Laptop 8GB, qwen3.5 family via Ollama)

| Finding | Numbers |
|---|---|
| Constrained schema + few-shot vs prose-rules baseline (A/B, n=53/arm, 2B, greedy) | 58.5% → **84.9%** correct; wrong-but-legal 20.8% → 3.8%; prompt 332 → 143 tok |
| Field order `action` before `dialogue` (isolated, 5-variant head-to-head) | **+11.7 pts** |
| Generated few-shot block (isolated) | **+35.3 pts** — largest single lever |
| Reasoning field before action (tried, rejected) | **35.3%** vs 41.2% unmodified baseline — made it worse |
| `target` optional → required + `no_target` sentinel | 4B target-naming 0/5 → **5/5**; 2B 3/5 → 5/5 |
| Lexical grounding guard (~10 lines, post-hoc) | 2B 60% → **95%**; 4B 65% → **100%** (20-prompt focused suite of player commands); impossible-request refusals 1/6 → 6/6 on 2B. The "after" runs also made `target` required with `no_target`: the 4B's target naming went 0/5 → 5/5 between them, which a guard cannot do. The guard's own share is the refusals. Replaced by a confidence check (DR-016) |
| 2B + guards vs 4B without | **95% vs 65%** — scaffolding beats scale |
| Residual only model scale fixed | "That's an interesting sword you have." → 2B picks it up (target IS in text; guard correctly passes); 4B refuses. The honest boundary of code-side fixing |
| Gemini schema dialect | rejects `""` in enums (HTTP 400); supports `propertyOrdering`; `gemini-2.5-flash-lite` 404s for new keys → use `gemini-3.5-flash-lite`; free tier ≈15 RPM / 1,000 req-day |
| Cloud free tier vs local (17 prompts) | Gemini 100% acc, median 1.01s, **worst 91.16s**, 11.8% HTTP-503; local 88.2%, median 1.32s, **worst 2.23s**, 0 failures. Bounded tail beats better median for real-time agents |
| Cloud cost at measured token sizes (~194 in / 38 out, Flash-Lite pricing) | ~$0.000153/decision → $1.53 per 100h (1 companion) vs **$165 per 100h** (30 agents @ 6/min) |
| VRAM | model (2B) + minimal scene = **4.2GB / 8GB** |
| Concurrency (serialized queue) | 5 simultaneous requests: 0 failures, 0 cross-talk, ~3.5s batch — fine at 5, ≈21s at 30 |
| Regressions caught by the A/B harness | Run 1: 47.2% (dialogue-first + none-biased prompt); Run 2: 52.8% (bias removed, order still wrong) — both *below* baseline; methodology caught both |

**Not established, inherited as open**: generalization beyond one model family / one
scene / one annotator; statistical power below ~10 pts at n=53; the in-Unity latency,
not re-measured since the standalone scripts' extra ~2 s was traced to `localhost` (§4); how
conversation history (§2.9) affects accuracy, which no
measurement here covers; how accuracy holds on game-triggered decisions (events, reports,
turns), since these measurements centred on player commands.

**Shipping story — no longer open, but unproven.** "Players don't have Ollama" has a
concrete answer (an in-process provider built on LLMUnity's embedded llama.cpp, §2.4 and
Phase 6b) rather than being an unresolved risk. It is still *unproven* until a built
player executable runs decisions with no Ollama and no network, and until the accuracy
findings above are re-measured through that provider rather than through Ollama's HTTP
API. Treat every number in this appendix as measured against Ollama specifically until
that comparison exists.

### DR-029 — Native thinking is an Ollama setting, off by default, and the guards read the reply's tokens alone

**Status:** Accepted, 24 November 2026, by the framework tech lead, for the lead's question that day:
"Taking more time but maybe it would improve smth". Built in the pull request that adds this record.

**Context.** `OllamaProvider` has always sent `think: false`, so letting a model think before it
answers was never measured. Thinking here means the **model's own thinking channel**: Ollama returns
it in `message.thinking`, and the reply after it is still constrained to the schema, `action` first.
It is **not** a reasoning field in the schema before `action`, which the prototype measured as the
worst of five variants (Appendix A) and the settled rules forbid; the schema does not change. A probe
on `qwen3.5:4b` (findings, 24 November) found that thinking almost never ends at the context a
decision uses, that Ollama 0.40.14 has no per-request thinking budget, and that `logprobs` then
covers the thinking's tokens as well as the reply's.

**Decision.**

| Question | Decision | Why |
|---|---|---|
| The switch | `OllamaSettings.Think` and `OllamaProviderConfig.Think`, a bool, false unless set. False sends `think: false`, so the default request is byte for byte the one before (the golden-body test pins it) | Hard rule 2: no default changes without an A/B, and the probe gives no reason to expect one |
| Where it lives | On the provider, not `DecideOptions` | It is Ollama's field; a cloud provider's thinking is shaped differently. A per-call switch can follow if a game wants some calls to think |
| The guards | With `Think` on, `ProviderResult.TokenProbabilities` is cut to the shortest tail of tokens whose join is the reply. When none joins to it exactly, no probabilities: the grounding guard records `NoProbabilities` | The guard must never read thinking as the reply; reading the reply's own tokens keeps it working as measured. A dropped split character, the one known mismatch, costs that decision its check rather than giving it a wrong one |
| Telemetry | `ProviderResult.ThinkingCharacters`, a length. `CompletionTokens` stays Ollama's `eval_count`, thinking included. The evaluation report's arm conditions record `think` | Ollama counts thinking and reply together; the length is enough to see that a decision thought and how much, without the text |
| The thinking text | Dropped unless `OllamaSettings.KeepThinking`, which fills `ProviderResult.Thinking`. Nothing in the framework logs it | It is long (15,000 characters a decision on the 4B), may repeat the prompt, and is not the decision |
| A thinking budget | None. `DecideOptions.MaxReplyTokens` caps thinking and reply together, and the timeout bounds the call | Ollama 0.40.14 has none per request; a cap cuts the thinking before the reply |

**Not in this decision.** A default of on, for any model; a per-call switch on `DecideOptions`;
passing thinking into telemetry or the decision log (an `Agent` change); thinking levels, which
`qwen3.5:4b` accepts and ignores.

**Consequences.** None for a game that does not set it. An arm with `Think` on needs a larger
`ContextSize` and `TimeoutSeconds`, and on `qwen3.5:4b` would still answer rarely.

**What would change this.** An A/B with a control arm showing thinking helps a model at a cost a
game can pay; a model whose thinking ends in a few hundred tokens; an Ollama thinking budget.
