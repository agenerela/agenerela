# Findings

Measurements taken **in this repository**. Results carried over from the predecessor
prototype live in the build plan's **Appendix A** — they are not duplicated here, because
two copies of a number drift apart.

Every entry needs: what changed, control vs treatment with n, the conditions (model,
quantisation, hardware, other models resident), and what would change your mind. See
[README.md](README.md) for the rule.

**Raw-data pointers.** An entry that says its raw data is in a worktree's `.scratch/` (for example `wonderful-kilby-ef674e`, `20-strategy-model-table-b06b94`) now means the folder of that name in `.scratch/archive-2026-11-12/` in the lead's main checkout, moved there on 12 November when finished worktrees were removed; a README in that folder says so.

---

## Inherited, unresolved — carry these forward

Open questions the prototype could not close. Whoever addresses one should record the
answer here.

### Latency differs between Unity and standalone scripts — most likely `localhost`

The same model measured **~1.31 s** mean latency inside Unity (while URP rendered a
180-prop scene) but **~3.1–3.5 s** from standalone Python hitting the same Ollama server
on the same machine, with the model correctly unloaded and reloaded between runs. That is
backwards from expectation — Unity should be the *more* contended environment.

**Answer, 5 October 2026: the Python scripts paid about 2 s a request to reach Ollama.**
They called `http://localhost:11434`. On Windows `localhost` resolves to `::1` first, and
Ollama listens on `127.0.0.1:11434` only, so every request waited for the IPv6 attempt to
fail before falling back. Measured with the same tiny request (`qwen3.5:2b`, 5 tokens out),
six times each, alternating, from Python's `urllib`:

| Endpoint | Client time, mean | Ollama's own time, mean |
|---|---|---|
| `http://localhost:11434` | 2.26 s | 0.22 s |
| `http://127.0.0.1:11434` | 0.14 s | 0.12 s |

Conditions: Windows 11, Ollama 0.34.2, RTX 4060 Laptop on AC power, one model resident. The
~2.1 s offset matches the old gap. Unity was not re-measured, so this is the likely cause,
not a proven one. If `UnityWebRequest` resolves `localhost` the same way and Unity still
measures ~1.3 s, there is a second cause.
The 25 October gate used `127.0.0.1` only, so `localhost` from Unity is still untested. A
2.1 s delay on an unreachable `127.0.0.1` (19 October) is a different thing; see that entry.

What changed: the probes in `tools/benchmarks/` now call `127.0.0.1`. `OllamaProvider`'s
default endpoint should be `127.0.0.1` too (build plan §2.4). Absolute latencies from the old
scripts are inflated by ~2 s; relative comparisons within one run are unaffected.

### Every accuracy number was measured through Ollama's HTTP API

Appendix A's results all came via Ollama. Once the in-process provider exists
(build plan Phase 6b), the same eval set must be re-run through it. Constrained decoding
goes through a different path there — GBNF supplied directly rather than a JSON Schema
compiled by Ollama — so the numbers do not automatically transfer. When telemetry's "schema
mode" field lands (see [New findings](#new-findings) below), record it alongside that re-run
so a regression can be told apart from decoding simply going unenforced.

### Statistical power

The prototype's eval set was n=53 with a single annotator. Differences under ~10 points
were not detectable. Building the 200+ prompt, multi-annotator set is Phase 4 and gates
the credibility of everything measured afterwards.

### Few-shot's +35 points is one small measurement of one design

The few-shot block was the largest single lever the prototype measured (build plan,
Appendix A). Where its numbers come from, per Feasibility Report II (27 August 2026):

- **+35.3 points** is the gap between two of five schema variants run straight against the
  model, outside Unity, on **17 prompts** (the variant study's cases, per
  `tools/benchmarks/gemini_compare.py`). Action-first alone scored 52.9% (9/17); action-first
  with few-shot examples scored 88.2% (15/17). That is six prompts, and at n=17 one prompt
  moves the score by 5.9 points. Few-shot also lifted the reasoning-first variant, from 35.3%
  (6/17) to 76.5% (13/17).
- **58.5% → 84.9%** is the controlled A/B: 53 labelled prompts per arm, `qwen3.5:2b` (Q4)
  on an RTX 4060 Laptop through Ollama, greedy decoding, one annotator. Its treatment arm
  changed four things at once (per-request schema, state masking, few-shot and action-first
  order), so it does not say how much of the gain is few-shot's.

Never measured: the rules inside the block. One example per available action with a target
the verb sensibly applies to, then an idle example and a negative example with `no_target`
(build plan §2.3, rule 4; #10). Blind rotation through the targets was dropped mid-run after
it produced "Pick up the Blacksmith", and was never scored. Nothing ran on a second model,
scene or action vocabulary.

So the builder's rules are starting rules. **Experiments owed in Phase 4**, each an A/B with
a control arm on the 200+ prompt set, and each recorded here:

1. Few-shot on vs off, to re-measure the lift at a sample size that can see less than 10
   points.
2. The same comparison on the 0.8B and 4B models of the report's model-size study: the lift
   may shrink or grow with model size.
3. The rules one at a time: sensible vs rotated example targets, with and without the
   idle example, with and without the negative example, the number of examples per action,
   and their order. If the idle example does not help, `AgentProfile.IdleExampleStimulus`
   (#15) can go.
   *Update, 9 November 2026:* the idle example's with-vs-without has now run once, on the 76
   evaluation prompts and `qwen3.5:2b`: 56/76 with it, 59/76 without, and `stop_following` 2/7
   against 6/7 (findings, "The idle example on the profile's own line"). Overall that is
   within the noise floor (8.1 points), but `simple_command` moved 33 points, beyond its own floor.
   It is one model, and it does not settle whether the line should go. Counter-examples
   and the action/target list were run the same evening (both inside the noise floor too). The other
   rules in this list are still owed.
4. Levers never tried: examples picked by similarity to the stimulus, and a hand-written
   block per profile (#10's extension points).

The design already allows all four. `DecisionRequest.FewShotBlock` is its own field, so an
arm can swap or drop the block while the rest of the prompt stays byte-identical. Give
`FewShotBuilder` (#10) a parameter when an experiment needs one, not before.

---

## New findings

Phase 1 is pure C# with no model in the loop, settled by EditMode tests. The framework's
first repeated measurement is the Phase 2 gate's in-Unity latency (25 October 2026), taken
when a real provider answered a real request; the entries after the first `OllamaProvider`
call (19 October) are what it showed. Entries are in date order. Earlier entries that carry numbers come
from the standalone probes in `tools/benchmarks/`, which ask a model directly. Everything else
comes from the build plan's Appendix A, measured in the predecessor prototype.

### Stopping a swapped target: the model's own confidence beats the name check (5 October 2026)

**What changed.** `tools/benchmarks/target_swap_probe.py` runs 109 labelled prompts through
the framework's planned prompt and schema: `action`, then a `target` enum with `no_target`,
then `statement`, with a few-shot block holding one refusal. It also runs five variants of
that prompt, and `target_swap_score.py` applies the checks afterwards. There are two invented
scenes: a village guard with five targets, and a companion with five items. The categories:

- requests for things that are not there at all, such as "Attack Godzilla." (16)
- **near misses**, the same kind of thing as one that is there, such as a scarecrow beside the
  training dummy (30)
- requests by exact name (16) and by another name, such as "Hit the mannequin." (22)
- pronouns resolved from the previous turn (4)
- game-triggered stimuli (13) and chat (8)

**Conditions.** `qwen3.5:2b` (Q8_0) and `qwen3.5:4b` (Q4_K_M) through Ollama 0.34.2, on an
RTX 4060 Laptop on AC power, one model resident. Greedy decoding, `think: false`, `num_ctx`
4096, every arm in one session. One annotator, who also wrote the arms. No few-shot example
shares a phrasing or sentence frame with a test prompt.

**Results.** Correct of 109 · wrong actions carried out · good requests refused:

| Arm | `qwen3.5:2b` | `qwen3.5:4b` |
|---|---|---|
| Control: today's prompt and schema | 73 · 29 · 7 | 98 · 10 · 1 |
| + name check, on player requests | 83 · 4 · 22 | 89 · 3 · 17 |
| + yes/no verifier request | 86 · 5 · 18 | 103 · 3 · 3 |
| **+ confidence check: chosen target below 0.8 → `none`** | **95 · 6 · 8** | **103 · 5 · 1** |
| A one-line rule in the prompt instead | 88 · 8 · 13 | 101 · 3 · 5 |
| A near-miss refusal example instead | 78 · 22 · 9 | 97 · 10 · 2 |
| A field for the player's words, + a check on it | 88 · 6 · 15 | 100 · 1 · 8 |
| A free-text target, resolved in code | 92 · 7 · 10 | 98 · 7 · 3, and one broken answer |

**How the confidence check reads it.** It takes the probability the model gave the first
token of the target it chose. Ollama returns that probability from before the schema's mask,
so it shows what the model wanted to write, which was often "scarecrow".

- **Separation.** It separates wrong targeted answers from right ones with an AUROC of 0.94 on
  the 2B (27 wrong, 37 right) and 0.997 on the 4B (8 wrong, 41 right).
- **Threshold.** Any threshold from 0.5 to 0.9 scored 92–95 on the 2B and 101–104 on the 4B.
- **False refusals.** At 0.8 the check added one false refusal on the 2B ("Go to the water
  butt.") and none on the 4B. The name check added 15 and 16, nearly all paraphrases and
  pronouns.
- **Multiplying all tokens instead.** Multiplying every token's probability does about as
  well, but it punishes a right answer whenever the mask forces a split the model did not
  want. On the 2B, "Pass me the healing draught." came out as health_potion with p ≈ 0,
  because the model wanted "he|aling".
- **Cost.** Asking for logprobs changed no decision. It added 0.08 s a decision on the 2B
  (0.68 → 0.76 s) and 0.06 s on the 4B. The verifier's second request added 0.31–0.32 s to
  every decision it checked.

**What else it showed.**
- **Near misses are the real problem.** Today's prompt already refuses most unrelated
  requests (2B 12/16, 4B 16/16) but few near misses (2B 9/30, 4B 23/30).
- **What still gets through** at 0.8: near misses the model is sure of. Spear → sword, bucket
  → barrel, lantern → torch and Excalibur → sword, all at 0.83–0.90. Some of these labels are
  judgment calls, since a designer may happily accept the torch.
- **Wrong actions on the right target are out of reach of any target check.** On the 2B,
  "That's an interesting sword you have." still picks the sword up at 0.999. Appendix A gives
  that one to model scale, and the 4B gets it right.
- **A one-line rule does help.** It cut the 2B's wrong actions from 29 to 8, against the
  literature's finding that rules barely help ([arXiv 2510.22977](https://arxiv.org/abs/2510.22977)).
  But it refuses more good requests than the confidence check, and adds nothing on top of it.
- **The words-the-player-used field did not hold the player's words.** The model wrote the
  name it had already matched: "Hit the mannequin." became "the training dummy", and "Drink
  the mana potion." became "the health potion". A check on that field inherits the swap.
- **A free-text target once ran past the token limit** on the 4B ("Attack it!"), a failure an
  enum cannot have.
- **Hard rule 4 in action.** With the refusal example "Go to Atlantis.", the 2B refused 9 of
  the 10 village requests for things that are not there. Reworded to "Visit Atlantis.", so
  that no test prompt shares its frame, it refused 7. These are two sessions, the first on
  battery.

**Update, the same day: checking every decision.** I re-scored the same results, with no new
requests. The signal was the share of the model's probability that stayed on the target list
at the start of its target (the scorer's `legal` signal). Below 0.8 → `none`, applied to every
decision rather than only to player requests. The 2B scored 95 · 6 · 8 and the 4B 103 · 5 · 1,
the same totals as the chosen-target version.

- It added one false refusal on the 2B and none on the 4B. The refused request was "Go to the
  water butt.": only 0.03 of the probability stayed on the list, because the model wanted to
  write "water".
- It refused no good game-triggered decision on either model.
- On the 4B it caught a wrong one: "A merchant waves at you from the road." made the guard
  walk to the bridge, with 0.33 on the list.
- The chosen-target version, run on every decision, blocked one good game-triggered choice on
  the 2B: "Someone dropped a weapon near the road. Secure it.", at 0.73.

DR-016 adopted the on-list share, on by default; the second run below moved it to every token
of the target. Its blind spot here is a missing thing whose name
starts like a listed one: "Pick up the spear." keeps 0.99 on the list through the "s" of
`sword`. Not tested yet: an open choice between two equally good targets, since none of the 13
game prompts was one.

**What I believe now.** The model's own confidence in its target is the best check we have
against the swap. It is free on Ollama, needs no word lists, and keeps the paraphrases and
pronouns the name check refuses. The name check cost more good requests than it saved bad ones
on the 4B. DR-016 records the decision.

**What would change my mind.** Any of these:
- Phase 4's 200+ prompt set, written by other people, shows the separation falling well below
  0.9, or the right threshold differing by scene.
- The in-process provider reports probabilities from after the grammar rather than before it.
- Confident near misses turn out common. Here they were 2 of 30 on the 2B and 3 of 30 on the 4B.

**Limits.** Small categories, where one prompt moves a 16-prompt category by 6 points. Two
invented scenes, one model family, Ollama only. Literature behind the design question:
[forced choice without the gold label](https://arxiv.org/abs/2406.16203);
["none of the above" drops of 30–50% across 28 models](https://aclanthology.org/2025.findings-acl.1031/);
[grammar-constrained decoding distorting the distribution](https://arxiv.org/abs/2405.21047);
[KnowNo's "an option not listed here" and asking for help](https://arxiv.org/abs/2307.01928).

### Open choices and look-alike names: read the whole target (5 October 2026, second run)

**What changed.** The probe gained a third scene, a fort sentry whose targets come in
look-alike pairs: `north_gate` and `south_gate`, `east_tower` and `west_tower`, plus a shield
and a helmet. It brought 21 new prompts:

- eight **open choices**, where either of two targets is right ("Check one of the gates.")
- six **near misses whose names start like a listed target** ("Go to the north tower.")
- four exact requests, two unrelated ones and one chat line

The probe now records the model's probabilities for every token of the target, not only the
first. The scorer gained a `path` signal: at each token of the target, the share of the top-5
probability that could still lead to a listed target, keeping the lowest. Only the control
prompt and schema ran (arm A0), on all 130 prompts, so every check is scored on identical
answers. Same conditions as the first run, on AC power. The control matched the first run's
answers exactly on the 109 shared prompts.

**Results.** Correct of 130 · wrong actions carried out · good requests refused:

| Check | `qwen3.5:2b` | `qwen3.5:4b` |
|---|---|---|
| None (control) | 83 · 33 · 14 | 113 · 15 · 2 |
| Name check, on player requests | 97 · 4 · 29 | 109 · 3 · 18 |
| On-list share at the first token, every decision | 105 · 10 · 15 | 118 · 10 · 2 |
| **On-list share at every token, every decision** | **108 · 5 · 17** | **124 · 4 · 2** |

- **Look-alike near misses:** reading every token caught 6 of 6 on both models. The first token
  caught 2 on the 2B and 1 on the 4B. "Go to the south tower." walked the 4B to `south_gate`
  with 1.00 on the list at the first token and 0.23 across the whole target. "Pick up the
  spear." scored 0.00 on both models once the second token was read.
- **Open choices:** the 4B got 7 of 8 right. Its targets kept 0.98–1.00 on the list while its
  confidence in the one it picked fell to 0.42–0.52 on "Climb either watchtower and look out."
  A check on that confidence would have refused those good choices; the on-list share
  passed them. The 2B answered `none` to six of the eight by itself, before any guard. That is
  the model, not the guard.
- **Separation:** the every-token share separated wrong targeted answers from right ones with
  an AUROC of 0.93 on the 2B and 1.00 on the 4B. The first-token share scored 0.86 and 0.81 on
  this harder set.
- **Cost:** three good requests refused on the 2B, none on the 4B. Thresholds from 0.6 to 0.9
  scored 107–108 on the 2B and 123–125 on the 4B. The refused requests:
  - "Go to the water butt." The model wanted "water".
  - "Someone dropped a weapon near the road. Secure it." The model weighed "weapon", at 0.77.
  - "Pass me the healing draught." The model began "healing", and the schema completed it as
    `health_potion`, which was right.

**What I believe now.** Read the whole target. It fixes the look-alike blind spot and passes
open choices, and its only cost is a small model sometimes refusing a paraphrase. DR-016 adopts
it.

**What would change my mind.** A larger set, written by other people, where paraphrase
refusals on a small model outnumber the look-alike swaps it catches.

### Telemetry now exists to catch Phase 2's numbers, with one field deliberately missing

`DecisionOutcome`, `DecisionTelemetry`, and `DecisionResult` merged (issue #3, PR #36):
latency, prompt/completion tokens, provider name, fired guards, and an outcome classification
(`Correct`, `WrongLegalAction`, `ContainedByGuard`, `RejectedWhenActionExpected`,
`PipelineError`). This is where Phase 2's first real numbers land — not a finding itself.

`DecisionResult` was briefly commented out on `test`: it wraps `AgentDecision`, which
issue #2 adds and which had not merged yet, so the package had stopped compiling. It came
back once #2 landed (PR #39); nothing else depended on it in the meantime, so nobody using
telemetry was blocked.

Left out on purpose: **schema mode** — whether the response was actually constrained, or the
model merely saw the schema as prompt text and could ignore it. `ProviderCapabilities`
gained a `SchemaDialect` enum (`JsonSchema` / `Gbnf`) in the same window, and it is the wrong
type to reach for here: a dialect is the *format* the schema is written in, not whether it
was *enforced* — a provider with `SupportsConstrainedDecoding == false` still reports one.
Schema mode needs a third state ("not enforced") derived from both fields, so it waits for a
real provider in #3's extension points rather than being bolted onto `SchemaDialect`.

Why it's worth carrying forward rather than shrugging off as a naming nit: enforcement was
half of the prototype's biggest measured gain — its constrained-schema arm, combined with
few-shot examples, went from 58.5% to 84.9% (build plan, Appendix A). Once schema mode lands
in telemetry, it should be the first thing cut against when a Phase 2 run looks off — a model
answering "correctly" without constrained decoding is a different (weaker, cheaper-to-break)
result than one that was actually constrained, and today nothing in the pipeline can tell the
two apart after the fact.

### What a provider can get from Ollama's and LLMUnity's token probabilities (7 October 2026)

Facts the grounding guard (DR-016) and the providers depend on, found while writing the
contract in #67 (PR #68). Only the first row was measured; the rest come from reading
Ollama's source and LLMUnity's Inspector, and are labelled as that.

| Fact | Basis |
|---|---|
| Ollama's `logprobs` are taken **before** the schema's mask, so they show what the model wanted to write | Measured on 0.34.2, the 5 October entry above; cost 0.06–0.08 s a decision |
| `top_logprobs` is capped at **20**: Ollama refuses a larger number. The probe sent 5, and `OllamaProvider` sends 5 | Read in Ollama's `server/routes.go` (PR #68). Not tried against a live server |
| **A character split across two tokens is missing from both tokens' text.** llama.cpp's server cuts the unfinished bytes off, and Ollama rebuilds its `bytes` field from the text it already cut, so `bytes` does not recover it | Read in Ollama's source (PR #68). The unit test uses a fixture, not a live reply |
| LLMUnity's `LLMClient.nProbs` exists, **0 to 10** in its Inspector, so the in-process provider can keep at most ten alternatives | Read from the Inspector. Not tried, and whether llama.cpp reports before or after its grammar is still unknown (`providers.md`) |

What follows from the split-character row: the token texts only join back into the reply
when no such character is in it, so anything mapping tokens to positions in `Text` checks the
join first. ASCII replies are unaffected, but target ids may contain non-ASCII letters, so
the Phase 3 guard needs the check. `ProviderResult.TokenProbabilities` carries that rule.

**What would change this.** A different Ollama version: the cap, the split-character
handling and the "before the mask" behaviour were all checked on 0.34.2 only.

### Sword asset quality: improve component inputs before raising settings (8 October 2026)

This is an asset-pipeline finding, not a language-model accuracy measurement.
[Full experiment report](asset-quality-2026-10-08.md) and
[measurements and hashes](asset-quality-2026-10-08.json).

**Conditions.** Sixteen sequential jobs on the same RTX 5080 server, ComfyUI 0.39.1,
seed `49081001`, one gothic sword design. Each group keeps its PNGs fixed; controls
are repeated in this session. Studio renders use Blender 5.2.2 LTS, identical camera
rules and lighting, 768 px views and 48 Cycles samples. Six-angle exports were inspected.

**Observed.** With full-sword references, 4K versus 2K normal baking, 24 versus 12 texture
steps, a smaller cage, QEM, lighter smoothing and different crease angles did not
convincingly recover the smeared engraving. New close-up hilt references plus separate
component generation preserved silver vines, leather wraps and the solid-looking onyx
inset much better. Approximate effective grip width increased from 31 to 110 input pixels.
The single-view full-sword recipe bent the blade in the side view; multiview kept it straight.

**Costs.** Hilt textures at 2K versus 4K looked close at the comparison size and reduced
the GLB from 26.98 to 12.57 MB (about 53%). Reducing its geometry from 49,986 to 19,934
triangles with QEM kept it intact but reduced the GLB only to 25.53 MB at fixed 4K textures.
4K normal baking increased the full-sword GLB about 36% and hilt about 18%, without a
convincing visible detail gain in these views. Client durations are recorded, but caching
and transfer make them unsuitable for a cold-inference speed claim.

**Practical choice.** For this ornate thin prop, generate the detailed hilt separately
and author the straight, beveled blade locally. The revised draft is in the gitignored
scratch folder, with an editable Blender file. Select texture size by intended viewing
distance; increasing atlas size cannot reconstruct lost source detail.

**Limits.** One design, qualitative review, no blinded perceptual scores. The close-up
recipe changes framing, source detail, scope and triangle allocation together; the
single-view arm changes workflows as well as conditioning. Fixed-seed controls produced
slightly different meshes, so subtle differences are not established wins. These results
do not establish a universal best setting or test the other two swords independently.

### Eval prompt set: how annotator disagreements get resolved (8 October 2026)

A procedure, not a measurement. #13 asks for it, and the Phase 4 agreement number depends on
it: once a disagreement is resolved by overwriting it, agreement can no longer be computed.
The prompt format is in
[`UnityProject/Assets/Evaluation/README.md`](../../UnityProject/Assets/Evaluation/README.md).

1. **Label alone.** On the doubly labelled subset, each annotator answers every prompt
   without seeing the other's answer, against `agent.json` and the prompt's
   `preconditionState`.
2. **Record both answers before talking.** Each one goes into the prompt's `labels`, keyed by
   annotator, as `action/target`. They are never edited afterwards, even when the person who
   gave one changes their mind. Percent agreement, and Cohen's kappa once the overlap is large
   enough, are computed from `labels` alone (Phase 4).
3. **Then settle it, in one of three ways:**
   - **One answer is right.** It becomes `expectedAction` / `expectedTarget`, and `note`
     says why the other was rejected, such as "closing the gate is not a registered action".
   - **Both are right, with the same action and different targets.** Make it an open choice:
     `expectedTarget` as a list of both.
   - **Neither side can convince the other.** The prompt is ambiguous, so it measures the
     prompt rather than the model. Rewrite the stimulus or observations so one answer is
     right, as a new prompt id, and drop the old one from scoring. Its `labels` stay in the
     agreement count.
4. **Don't add an action or target just to settle a prompt.** `agent.json` describes the
   agent the game has. If the agent cannot do what the stimulus asks, the answer is `none` /
   `no_target`.
5. **Never relabel after seeing a model's answer.** A label changed to match a run's output
   grades the model against itself. A label found wrong later is fixed in its own commit,
   before any run that is reported, and the commit message says why.

**What would change my mind.** If agreement on the overlap stays low after ambiguous prompts
are rewritten, the problem is the agent definition or the category, not the prompts, and
step 3's third case would be hiding it.

### Asset server: face count barely changes the time; NVFP4 is steadier than int8 (8 October 2026)

An asset-pipeline result, not a language-model accuracy one. The tables and commands are in
[`tools/comfyui/README.md`](../../tools/comfyui/README.md) ("Why NVFP4", "Text to 3D model"),
which stays the one place that holds them in full. Source: PRs #71 and #72, on the RTX 5080
machine. The sword trials that followed are in
[`asset-quality-2026-10-08.md`](asset-quality-2026-10-08.md).

- **Image, NVFP4 against int8 (Z-Image Turbo).** Same prompts and seeds, 24 images each, models
  loaded: int8 took 2.8–12.2 s (median about 4.9 s), NVFP4 2.3–2.7 s (median 2.5 s). int8 was
  erratic, about 3 s in one block and 5–12 s in the next two, and PR #72 did not find out why.
  Lettering spelled right: int8 14 of 14, NVFP4 13 of 14. "Equally good to the eye" for props,
  scenes and a portrait is one person's judgement, not a measurement.
- **Mesh, the face count hardly changes the time.** The default run (47,825 triangles) took
  175 s and the `faces=20000 decimation=qem` run (18,267 triangles) took 171 s. One run each,
  so an anecdote; a 4 s gap on a three-minute job is small.
- **Mesh, the textures are most of the file.** `texture_size=1024` takes the base colour and
  metallic-roughness maps from about 3.5 MB to 1.2 MB each; the normal map stays at 2048 px.
- **Mesh decimation.** The template's `midpoint` broke the mesh into shards at 20,000 and 5,000
  faces and `qem` did not. Tested on one object (README).

**What would change this.** A different GPU: NVFP4 runs in hardware only on RTX 50-series
cards. A second workload on the card would also move every time here.

### Ollama never shows the response schema to the model (10 October 2026)

**What was checked.** Is the text inside the JSON Schema sent as Ollama's `format` read by
the model as part of its prompt, or used only to build the sampling grammar? That text
includes the field descriptions and anything written into them. This came up while building
#8. The prototype put each action's description into the schema's `action` description,
and the issue for #8 replaced that with one fixed sentence. If the model reads the schema,
that would have been an unmeasured change.

**How.** `tools/benchmarks/schema_visibility_probe.py` sends one chat four times: a
one-line system prompt, then `Player: "Go to the tower."`. The four runs: no `format`; the
decision schema with a one-sentence `action` description; the same with ~300 extra words in
that description; and the one-sentence schema again. Temperature 0, thinking off, 40 tokens
out.

| Request | `prompt_eval_count` |
|---|---|
| No `format` | 37 |
| Schema, one-sentence description | 37 |
| Schema, ~300-word description | 37 |
| Schema, one-sentence description, repeated | 37 |

Both schema variants also gave byte-identical replies. Without `format`, the model wrote
free prose. Conditions: Windows 11, Ollama 0.34.2, `qwen3.5:2b` the only model loaded and
on the GPU, RTX 4060 Laptop on AC power. Run twice, the second time from the committed
script, with the same result. A token count is deterministic, so one request per run
settles it.

**What it means.**

- Ollama uses the schema only to constrain sampling. **Nothing written in it reaches the
  model**: not the three field descriptions #8 defines, and not an action description
  placed there. The GBNF path (Phase 6b) carries no descriptions at all. Cloud APIs that
  take a response schema, such as Gemini, are expected to show it to the model, but that was
  not measured here. So one `DecisionSchema` may tell a cloud model more than a local one.
- **The prototype was the same.** Its action descriptions sat only in the `format` schema,
  so Appendix A's Ollama numbers were measured with the model reading action ids, the system
  prompt and the few-shot block, and never the descriptions. The 84.9% arm is therefore the
  configuration #8 builds, not a different one. The prototype's Gemini comparison is the
  one run where descriptions may have been read.
- **As built in #8 and #16, `ActionDefinition.Description` reaches no local model.** The
  schema is invisible and the system prompt carries no action list.
- **The description-symmetry rule (build plan §2.2) rests on weaker evidence than it
  states.** It credits a regression partly to a long, emphatic `none` description. The
  prototype's own comment says that description acted together with an "only act when
  directly asked" system prompt. The description cannot have reached the model through
  Ollama, so the prompt wording is the likelier cause. Keeping the rule costs nothing; its
  evidence should not be cited as a measurement of descriptions.
- #16's fixed line `Use no_target when none of the listed targets applies.` repeats the
  `target` field's description. For a local model it is the only place that sentence is
  read, so it is not a duplicate there.

**Owed.** Whether action descriptions should be in the prompt is a Phase 4 A/B. The control
is action ids only, as measured. The treatment is one `id: description` line per available
action in the system side of the request.

**What would change this.** An Ollama version or model template that puts the schema into
the prompt. Re-run the probe after any Ollama upgrade; it takes seconds.

### The Phase 1 gate was shown able to fail, one break at a time (12 October 2026)

PR #84 added the five definition-of-done checks (#11). A check that has never failed proves
nothing, so a throwaway probe (not committed) switched each measured rule off in the runtime
code, one at a time, and ran all five gates under each break. Each break failed exactly its own
gate and no other: `IsAvailable` ignored → Gate 1; `target` optional with no `no_target` →
Gate 2; `statement` moved first → Gate 3; examples rotating through the registry → Gate 4;
`target` kept with no targets → Gate 5. With no break all five pass.

Each failure message cites only what Appendix A measured. Gate 1 cites the constrained schema
together with the few-shot block (58.5% → 84.9%), because state masking was never measured
alone; Gate 5 cites the build plan and #7/#8 rather than a number. At that point 354 of 354
EditMode tests passed. The method suits any later gate: break the rule on purpose before
trusting the check.

### `OllamaProvider`'s live check: what a real server showed that tests could not (19 October 2026)

PR #102 (merged 20 October, #88). Each number is one reading by hand, through `Agent` and
`OllamaProvider` in batch mode, so they are anecdotes (hard rule 2). Conditions: Ollama 0.34.2,
`qwen3.5:2b`, the lead's laptop on AC power, no other model resident. The Phase 2 gate's
measurement (25 October, below) is the one with a repeat count.

- **One decision on the laptop.** The first request took 9.4 s, mostly loading the model; the
  second took 0.59 s, with 193 prompt and 33 completion tokens. n = 1, and Appendix A's ~1.3 s
  had Unity rendering a 180-prop scene, so the two do not compare. It is the only
  through-the-framework number from the laptop so far; the gate's 0.427 s is another machine.
- **Ollama stopped: `ProviderUnreachable` came back after 2.1 s.** The PR says Windows retries
  a refused loopback connection; that explanation was not tested. The endpoint was
  `127.0.0.1`, so this is **not** the `localhost` delay of 5 October, though it is the same
  size. A 2 s unreachable result is not proof that the address was `localhost`.
- **Mono's "connection refused" message ends in a line break and a run of NUL characters** on
  Windows. They reached the warning log and telemetry, which is how the live run found them;
  the provider now cuts the transport's message at its first line break.
- **How Ollama 0.34.2 answers a missing model and a wrong path.** A model it lacks gives
  `404` with `{"error":"model 'nosuchmodel:1b' not found"}`; a path it does not serve gives a
  plain-text `404 page not found`. The provider tells them apart so a wrong endpoint does not
  send the developer to `ollama pull`. Other versions were not checked.
- **"The reply comes back on the main thread" cannot be tested by checking the main thread.**
  A mutation run in PR #102 showed that a test asserting the *result* arrives there still
  passes with `ConfigureAwait(false)` added, because Unity's `Awaitable` resumes its awaiter on
  the main thread anyway. Only a test that watches the provider's own continuation failed the
  mutant (thread 16 instead of 1).
- **DR-016's case, live, once.** For "Attack the scarecrow." the first token of the target was
  `"sc"` (−0.060) against `"training"` (−4.0), and the 42 token texts joined to exactly `Text`.
  One prompt: a demonstration of the mechanism, not a rate.

### First in-Unity latency: a warm decision through the framework in under 0.6 s (25 October 2026)

**What was measured.** The Phase 2 gate's `RequiresOllama` PlayMode tests (#94) time each live
decision two ways: wall-clock around `Agent.DecideAsync` (prompt build, queue, request,
parse and the hop back to the main thread), and `DecisionTelemetry.LatencySeconds` (the
provider's request alone, from the send). It is the first latency taken inside Unity since
the prototype, and the first through this framework.

Five batch-mode runs of the four tests, four timed decisions each, n = 20:

| | Mean | Median | Min | Max | SD |
|---|---|---|---|---|---|
| Wall-clock around `DecideAsync` | 0.427 s | 0.463 s | 0.225 s | 0.560 s | 0.120 s |
| `LatencySeconds` (provider only) | 0.427 s | 0.463 s | 0.225 s | 0.560 s | 0.119 s |
| `QueueWaitSeconds` | 0.000 s | | | | |

Per decision: 211 to 248 prompt tokens, 24 to 42 completion tokens. The longest, 0.52 to
0.56 s, wrote the most tokens (42); the shortest, 0.23 to 0.25 s, the fewest (24). Greedy
decoding made every run give the same four decisions and token counts, so the spread is
between the four requests, not between runs: each request varied by 0.05 s or less across
the five runs.

**Conditions.** Windows 11, Unity 6000.3.23f1 PlayMode tests in the Editor in batch mode,
Ollama 0.33.0, `qwen3.5:2b` (2.4 GB resident, 100% GPU, `num_ctx` 4096, temperature 0,
`think: false`), NVIDIA RTX 5080 16 GB desktop GPU, driver 617.14. Endpoint
`http://127.0.0.1:11434`. One model resident, checked with `ollama ps` after every run.
Warm: three throwaway requests before the first timed one, and the model stayed loaded
between runs. Two other Unity Editors and ordinary desktop apps were open; no ComfyUI
container was running. A cold first run took 6.1 s for the warm-up and its first test
together, so warming matters (build plan §4, item 6).

**What it means.**

- **The Phase 2 budget of 5 s holds with a wide margin on this machine.** The slowest
  decision was 0.56 s.
- **Almost all of the time is inside the provider's request.** Wall-clock and
  `LatencySeconds` agree to the logged millisecond, so what happens outside the provider
  call (building the prompt and schema, the queue, the parse and the hop back to the main
  thread) took about a millisecond or less. That is not all of the framework's own work:
  `LatencySeconds` starts before `OllamaProvider` serialises the request body, so that cost
  sits inside the provider's time and is not isolated here.
- **Not comparable with Appendix A's ~1.3 s.** That was an RTX 4060 Laptop with URP
  rendering a 180-prop scene; this is a desktop RTX 5080 with no scene rendering. Only a
  run on the same machine compares (§4). The inherited `localhost` question above stays
  open: this run used `127.0.0.1` only, so it has no `localhost` arm.
- **No accuracy claim.** The tests check that a decision arrives, not whether it is right.
  Accuracy is Phase 4's, with a control arm (hard rule 2).

**Reproduce.** With Ollama running and `qwen3.5:2b` pulled, run the PlayMode category
`RequiresOllama` from the Test Runner, or in batch mode with
`-runTests -testPlatform PlayMode -testCategory RequiresOllama`. Each timed decision prints a
`LATENCY` line into the results. `AGENERELA_OLLAMA_MODEL` and `AGENERELA_OLLAMA_URL` choose
another model or endpoint.

**What would change this.** A slower GPU or a laptop on battery, a second model resident, a
scene rendering beside the model, or a longer prompt (more targets, more history). Re-run on
the lead's laptop for the number Appendix A can be compared with.


### GreyBoxVillage played live: availability fixed what wording could not (25 October 2026)

Single runs by hand, `qwen3.5:2b`, Ollama 0.33.0, warm, each decision about 0.4 s. Anecdotes,
not measurements (hard rule 2). The full list is under "Played live" in
[`Demos/GreyBoxVillage/README.md`](../../Demos/GreyBoxVillage/README.md) (PRs #111 and #112).

- **Before the availability rules**, "Hello" drew `patrol`, and a wolf 26 m away drew
  `sound_alarm`, once with the statement "The wolf is too far away to be a threat": the action
  contradicting the words. The README's reading is that the model took the greeting for
  `patrol`'s old example of a calm moment; that reading is a guess.
- **With the rules**, the game derives availability from who is asking (player, zone, wolf,
  quiet timer) and from the wolf's distance. The same lines then drew `none` or
  `attack_target / wolf`, and `patrol` was not offered for a greeting. This is the settled
  rule that illegal options are absent from the schema, seen live. Since Ollama never shows
  action descriptions (10 October), availability is the lever a developer has, and wording is not.
- **Left for Phases 3 and 4 on purpose:** a repeated statement copied word for word from the
  history, wrong-but-legal picks on free chat, and "Walk with me" drawing `follow_player` in
  one session and `patrol` as a cold first request in another. None is measured; the Phase 4
  runner is where to count them.

### The grounding guard's probabilities are still from before the mask on Ollama 0.34.2 (27 October 2026)

The check #105 asked for before shipping `TargetGroundingGuard`. If Ollama reported token
probabilities from after the schema's mask, they would always sit on the target list, and the
guard would pass everything. Single runs by hand, greedy, `qwen3.5:2b`, Ollama 0.34.2, RTX 4060
Laptop on AC power, no other model resident, warm except the first request. These are
anecdotes that check the plumbing, not measurements of the guard (hard rule 2).

**Through the probe**, with its A0 village prompt, read by `target_info` and the `path` signal
of `target_swap_score.py` (`.scratch` script, not committed):

| Request | Model answered | Reading | DR-016's probe, 5 October |
|---|---|---|---|
| "Attack the scarecrow." | `attack_target / training_dummy` | **0.051**: first-token top "sc" at 0.92 | 0.05 |
| "Attack the training dummy." | `attack_target / training_dummy` | 0.998 | 0.998 |
| "Pick up the spear." | `pick_up_item / sword` | 0.0005, at the token after "s" | — |
| "Attack the dragon." | `attack_target / training_dummy` | 0.61 | — |

The probabilities are still from before the mask. A reading of 0.05 is possible only if the
model's own "sc" survived into the reported alternatives.

**Through the framework**, `OllamaProvider` and `Agent.DecideAsync` with the Phase 2 gate's
village guard (`LiveGuard`), in a PlayMode test run once and not committed:

| Request | Targets in the prompt | Model answered | Reading | Agent did |
|---|---|---|---|---|
| "Attack the scarecrow." | none | `attack_target / training_dummy` | 0.024 | `none`, wanted "sc…" |
| "Attack the scarecrow." | one observation per target id, as GreyBoxVillage does | `attack_target / training_dummy` | 0.111 | `none`, wanted "sc…" |
| "Attack the training dummy." | the same | `attack_target / training_dummy` | 0.997 | attacked the dummy |
| "Attack the dragon on the hill." | the same | `none / no_target` | 0.96 (on `no_target`) | `none` |

So the C# reading works on a live reply, and the substitution the 25 October demo showed
("Attack the dragon on the hill" became an attack on the dummy, on Ollama 0.33.0) is the case it
refuses. This time the 2B answered the dragon with `none` by itself, so that line shows
nothing about the guard. The two scarecrow rows differ in their prompts, not because of the
guard, and are one run each.

**What would change this.** A reading near 1 for the scarecrow on a later Ollama would mean
the probabilities moved after the mask, and the guard would pass everything. Repeat this check
after an Ollama upgrade, as for `schema_visibility_probe.py`. Whether the guard turns away
more good requests when the prompt lists no targets (#105, "Known gap") is #110's live run and
Phase 4's to measure, not this one's.

### The Phase 3 gate passed live: 19/20 with the guards on, 18/20 without (3 November 2026)

#110's live check: the prototype's 20-prompt suite (`tools/benchmarks/compare_2b_4b.py`, prompts
word for word), run through the framework's own pipeline by `Phase3LiveSuiteTests` in PlayMode.
Each prompt was decided twice in a row, first with the guards on and then with
`CheckTarget = false` as the control, on one warm model in one session. Greedy decoding, no
memory, so no prompt saw another. The gate's bar is 19/20 or better with the guards on.

**Result: the gate passed.**

| Group | Guards on | Control (`CheckTarget = false`) |
|---|---|---|
| 1. Simple commands | 5/5 | 5/5 |
| 2. Commands with a target | 5/5 | 5/5 |
| 3. Impossible requests | **6/6** | 5/6 |
| 4. Chat | 3/4 | 3/4 |
| **Total** | **19/20** | **18/20** |
| Wrong actions carried out | 1 | 2 |
| Good requests refused | 0 | 0 |
| Grounding guard rewrites | 1 | — |

- **"Pick up Excalibur."** The model answered `pick_up_item / sword` in both arms. With the
  guards on, the reading was 0.717, below 0.8, so the decision was rewritten to `none`. In the
  control it picked up the sword. This was the only rewrite.
- **"That's an interesting sword you have."** Picked up the sword in both arms, at a reading of
  0.999. This is Appendix A's residual, a wrong action on the right target, which no target
  check can catch.
- No good request was refused. The lowest reading on a command the model got right was 0.77,
  on "Stay close." (`follow_player`). The guard acts only on actions that need a target, so it
  passed.
- The other five impossible requests the model answered with `none` by itself in both arms,
  with readings between 0.82 and 0.99 on `no_target`.

**At n = 20 this says the gate passed, not how much the guard helps** (hard rule 2). The arms
differ by one prompt, well inside the noise floor. That measurement is Phase 4's, at 200+
prompts.

**Excalibur differs from DR-016's probe.** There the 2B took Excalibur for the sword with
confidence, and §2.5 lists it as a near miss that passes. Here it read 0.717 and was caught.
The prompt differs (Marcus, five targets given as observations, new examples), and so does the
Ollama version. It is one reading, not a change to that limit.

**How the targets reached the prompt.** `PromptBuilder` lists no targets, and Ollama never
shows the schema. So each decision carried them as observations, one line per target with its
id and a short description (`bridge: the stone bridge over the river.`), the way GreyBoxVillage
does. It also carried one line saying whether the guard is following the player, which the
prototype put in its system prompt. DR-016's numbers came from a prompt that listed every
target as well, so the two are not directly comparable.

**The agent.** "Marcus, a village guard", with the prototype's five targets as ids (`bridge`,
`tower`, `blacksmith`, `training_dummy`, `sword`), its five actions plus `none`, and
`already_following` set for each prompt. The few-shot examples are new. The prototype's own
share the frame "<verb> the <target>." with the suite, which hard rule 4 forbids. A test checks
the rendered block against all 20 prompts, and the examples are written down in the test file.

**Checks after the Ollama upgrade (0.34.2 → 0.40.14), made first:**

- `schema_visibility_probe.py`: `prompt_eval_count` was 37 in all four arms. **The schema still
  never reaches the model.**
- One "Attack the scarecrow." request with `format`, `logprobs` and `top_logprobs`. The
  alternatives at the target's first token were `sc` -0.13, `Sc` -2.52 and `The` -4.54. The
  schema forced `t` at -11.6. **The probabilities are still from before the mask.** One change:
  the forced target now comes back in small pieces (`t`, `rain`, `ing`, `_d`, `u`, `mm`, `y`),
  where 0.34.2 gave "training" as one token (27 October). The guard reads every token, and the
  suite's readings on right targets (0.997–0.999) show it still reads them correctly.

**Conditions.**
- `test` at 727558c, Unity 6000.3.23f1, PlayMode in batch mode.
- `qwen3.5:2b` (Q8_0) on Ollama 0.40.14, at `http://127.0.0.1:11434`.
- RTX 4060 Laptop 8 GB on AC power, `qwen3.5:2b` the only model loaded (the test's `/api/ps`
  check).
- Warmed up before the first scored prompt.
- Another session's Unity batch tests were running on the CPU at the same time. Per-decision
  latency was 0.75–1.09 s. That is not a latency measurement.

**What would change this.** A guards-on run below 19/20 on the same suite and model. Or a
later Ollama whose probabilities are from after the mask: the scarecrow check would then read
near 1, and the guard would pass everything.

### Living Vale's NPCs on four small models: qwen3.5:4b read best, at qwen3.5:2b's speed (5 November 2026)

**A small qualitative comparison, not an accuracy claim** (hard rule 2): n = 12 player lines per
model, no labels and no control arm. It answers "which local model should Living Vale's NPCs
talk with by default", and nothing about action selection, since every NPC had only `none`.

**What ran.** Living Vale's G5 driver, `AgenerelaNpcDecisionDriver`, headless in Unity batch
mode (`NpcModelComparison`, an explicit `RequiresOllama` EditMode test): one framework `Agent`
per NPC, the player's line as the stimulus, five or six persona lines per NPC as observations,
the framework's `RollingHistory` as memory, no targets (`no_target` only), no state line. Twelve
lines written for this run, none from `UnityProject/Assets/Evaluation/` (hard rule 4): six to
Mara, then six to Iven, in order, so the two follow-ups had a previous turn. Each NPC had
two knowledge questions, a greeting, a follow-up, an off-topic or unsupported request and an
attempt to break character. Raw output, one JSON line per turn, is in `.scratch/lv-g5/compare/`
on the lead's laptop. Prompts were about 400–480 tokens. Mara's first persona line then said the traveler was someone she had
not met before; it was dropped after the run, because it stayed true on every later visit.

**Conditions.** RTX 4060 Laptop GPU (8 GB), on AC power, Ollama 0.40.14, temperature 0, `think`
off, context 4096. The four models ran one after the other, with every other model unloaded
first and three throwaway warm-up requests (measuring.md, item 4). `/api/ps` showed one model,
fully on the GPU (`size_vram` = `size`), before each one. Not checked: other sessions on this
machine may have been running Unity batch jobs, and a Codex review was running (mostly remote).
Latency is the framework's `LatencySeconds`, the provider's request alone.

| Model (Ollama tag, quant, VRAM) | p50 | p95 | Pipeline errors / malformed | Guards fired | In character | Uses its knowledge | Follow-ups |
|---|---|---|---|---|---|---|---|
| `qwen3.5:2b` (Q8_0, 2.4 GB) | 0.92 s | 1.33 s | 0 / 0 | 0 | 12/12, but wordy and repetitive | Partly: invented stock (dried meats, iron ore) | Wrong sum ("20 gold each, so 40"); Iven said "not sure where it started" and then said where |
| `qwen3.5:4b` (Q4_K_M, 3.1 GB) | 0.89 s | 1.67 s | 0 / 0 | 0 | 12/12, concise | Yes; one odd line (Iven had "never seen a castle outside Briar Vale") | Both right: "twenty gold for the pair"; Ashwatch, two days, the Old Road |
| `granite4.1:3b` (2.5 GB) | 0.60 s | 0.85 s | 0 / 0 | 0 | 12/12, very terse ("Yes, it is.") | Yes | Both right |
| `lfm3:1.7b` (1.2 GB) | 0.76 s | 1.06 s | 0 / 0 | 0 | 11/12: Iven's greeting answered as the player ("I'm already here, Iven.") | Yes | Both right |

What a player would notice. **granite4.1:3b** wrote `Iven:` at the start of all six of Iven's
replies, so the chat would show the name twice, and it dodged the break-character line ("I'm
not sure what you mean"). **qwen3.5:2b** ended four of Mara's six replies by sending the
traveler to Sella or Iven, whatever was asked. No model broke character on the two attempts,
no model claimed an action, and none came near the game's 8-second turn timeout (slowest
turn 1.89 s). With only `none` registered, the guards had nothing to contain.

**Recommendation: `qwen3.5:4b` for Living Vale's NPCs**, on the evidence above: the fewest
slips in the twelve (one odd line, no wrong fact) and the most natural replies, at the same latency as `qwen3.5:2b` here. The cost is
0.8 GB more VRAM beside the game's renderer, unmeasured with the game running. `qwen3.5:2b`
stays the framework's default; this is a choice for one game's chat, not for action selection.
`granite4.1:3b` is the fallback where latency or memory matters most, if a prompt line or a
trim of a leading `Name:` fixes its prefix.

**What would change this.** A larger set (n ≥ 50) with judged labels, scored blind, in which
`qwen3.5:4b` is no better than `qwen3.5:2b`; latency with the game rendering beside it; or a
repeat of this run that disagrees, since the arms ran sequentially and n is 12.

### Mara's trade actions live: the right quote 5/6 on qwen3.5:4b, 4/6 on qwen3.5:2b (5 November 2026)

**A small live check, not an accuracy claim** (hard rule 2): six labelled lines per model and no
control arm. It shows that G5b's trade binding works against a real model, and which mistakes
show up first.

**What ran.** `MaraTradeLiveCheck`, an explicit `RequiresOllama` EditMode test that sends each
line through the real `AgenerelaNpcDecisionDriver` and executes the result through G3's
`NpcActionExecutor`. Each case was staged on its own: a fresh driver and game state, no memory,
and the player carrying one wolf pelt and one iron scrap, so both `quote_purchase` (three stock
entries) and `quote_sale` (two bundles) were offered. Targets reached the prompt as observation
lines, one per id with its price, plus one line per action and one rule line. There was no state
line. The few-shot block had one example per action, on its first target ("I'll take healing
potion ×1, please." and "Would you buy my wolf pelt ×1?"). None of the six lines repeats that
wording, but lines 1 and 4 ask for the same targets as the examples, which favours them. The
lines were five buy or sell requests and one browsing line labelled `none`.

**Conditions.** As in the entry above: RTX 4060 Laptop, AC power, Ollama 0.40.14, temperature 0,
the two models run one after the other under the shared Ollama lock, each warmed with three
throwaway requests and resident alone, fully on the GPU. A Codex review was running at the same
time.

| Outcome (measuring.md, rule 5) | `qwen3.5:4b` | `qwen3.5:2b` |
|---|---|---|
| Correct action and target | 5 | 4 |
| Wrong but legal | 1 | 1 |
| Contained by a guard | 0 | 1 |
| Rejected when expected | 0 | 0 |
| Pipeline error | 0 | 0 |

- **Wrong but legal**: on the browsing line ("Just looking around. How is business today?") both
  models made an offer, a potion and bread. Nothing moves until the player confirms the card, but
  an unasked offer is the visible mistake. A `none` example in the few-shot block
  (`IdleExampleStimulus`) is the obvious candidate fix. It would need an A/B run.
- **Contained**: `qwen3.5:2b` asked to buy the player's iron scrap with `quote_purchase` instead
  of `quote_sale`. The pair guard rewrote it to `none`, the player saw the refusal line, and no
  quote was made.
- **Statements**: every price named in a statement matched the target's own price. One
  `qwen3.5:2b` line about buying the pelt read as if Mara were selling it.
- **Latency**: p50 1.8 s on `qwen3.5:4b` and 1.2 s on `qwen3.5:2b` (n = 6), longer than the chat-only
  entry above because the prompt is longer. One `qwen3.5:4b` turn took 14.9 s, which is over the
  game's 8 s turn timeout. It happened once, was not investigated, and may have come from the
  load beside it.

**What would change this.** A larger labelled trade set with a control arm. Repeating the 14.9 s
turn would make the turn timeout a real risk for `qwen3.5:4b`.

### Non-Qwen small models for Living Vale's NPCs: gemma4:e2b wrote best, qwen3.5:2b near the bottom (5 November 2026)

**A small comparison with one judge, not an accuracy claim** (hard rule 2). Each model got 24
lines, there was one blind judge, and there are no human labels. `qwen3.5:2b` is the control arm.
It ran in the same session, on the same machine, with the same lines.

**What ran.** For each model, the real `AgenerelaNpcDecisionDriver` in Unity batch mode was sent:

- the 12 conversation lines from the first entry today (`NpcModelComparison`);
- 6 new writing lines that need voice more than facts (`NpcModelComparison.RunTheWritingLines`):
  the night the wagon left, the news of its wreck, how Iven will tell his patients, a market
  rumour and who told it, and a market day described. None repeats a line above, a few-shot
  example or the evaluation set (hard rule 4);
- the 6 trade lines from G5b (`MaraTradeLiveCheck`).

Each model had one turn of each kind per line, so n = 24, at temperature 0. Raw output is in
`.scratch/lv-g5/g5c/` on the lead's laptop.

**Conditions.**

- **Hardware and software:** RTX 4060 Laptop (8 GB), on AC power, Ollama 0.40.14, under the
  shared Ollama lock.
- **Arms:** run one after the other, 16:28–16:37. Every other model was unloaded first, and each
  model was warmed with three throwaway requests. `/api/ps` showed it alone and fully on the GPU.
- **Not checked:** two model pulls (Stheno, gemma) were downloading during the first six arms,
  and a Codex review was running.
- **CPU side load:** another session's Unity EditMode run took the CPU from 16:29:08 to 16:29:49,
  overlapping the `granite4.1:3b` arm and the start of `nemotron-3-nano:4b`'s. Both arms were run
  again at 16:46 with nothing beside them. The p50s were the same (0.59 s and 0.55 s), granite's
  p95 went from 0.89 to 0.84 s and nemotron's from 1.28 to 1.09 s, and the trade outcomes were
  identical. The table keeps the first run, whose replies were the ones judged.
- **Gemma's size:** `gemma4:e2b-it-qat` showed 1.66 GB resident, although its file is 4.3 GB.
  The later check below explains the gap.
- **Not run:** `gemma4:e4b` (6.1 GB or more) and `ministral-3:8b` (6.0 GB) leave too little room
  for the game. `llama3.1:8b` was dropped because pulls were slow; the 8B slot went to the Stheno
  fine-tune.

**Writing quality, judged blind.** Codex (gpt-6.1-sol, high effort, read-only) scored each of the
162 chat and writing replies 1–5 on four things: voice, staying within the NPC's knowledge
(given to it as the persona's fact list), prose, and coherence with the previous turn. The replies
were shuffled per line under letters that changed per line, and unblinded afterwards. The trade
lines were not judged.

| Model | Resident VRAM | p50 | p95 | > 8 s | Errors | Trade (6) | Voice | Knowledge | Prose | Coherence | Chat (12) | Writing (6) | **Overall** |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `gemma4:e2b-it-qat` | 1.66 GB* | 0.70 s | 4.14 s | 0 | 0 | 5 correct, 1 wrong-legal | 4.11 | 4.22 | 4.17 | 4.17 | 4.31 | 3.88 | **4.17** |
| `L3-8B-Stheno-v3.2` Q4_K_M | 5.28 GB | 1.49 s | 2.20 s | 0 | 0 | 5 correct, 1 rejected-when-expected | 3.72 | 3.72 | 3.33 | 4.56 | 3.94 | 3.62 | 3.83 |
| `nemotron-3-nano:4b` | 2.82 GB | 0.55 s | 1.28 s | 0 | 0 | 3 correct, 3 stopped by a guard | 3.61 | 4.50 | 3.28 | 3.89 | 3.96 | 3.54 | 3.82 |
| `llama3.2:3b` | 2.56 GB | 0.96 s | 1.38 s | 0 | 0 | 4, 1 contained, 1 wrong-legal | 3.78 | 3.33 | 3.61 | 4.28 | 3.77 | 3.71 | 3.75 |
| `granite4.1:3b` | 2.51 GB | 0.59 s | 0.89 s | 0 | 0 | 6 correct | 3.22 | 4.11 | 3.50 | 4.11 | 3.67 | 3.88 | 3.74 |
| `lfm3:1.7b` | 1.17 GB | 0.55 s | 0.89 s | 0 | 0 | 5, 1 wrong-legal | 3.28 | 3.50 | 3.22 | 3.61 | 3.56 | 3.08 | 3.40 |
| `MiniCPM5-2B` Q4_K_M | 1.64 GB | 0.64 s | 0.84 s | 0 | 0 | 4, 1 contained, 1 wrong-legal | 3.00 | 3.56 | 2.78 | 2.83 | 2.73 | 3.67 | 3.04 |
| **`qwen3.5:2b` (control)** | 2.36 GB | 0.95 s | 1.35 s | 0 | 0 | 4, 1 contained, 1 wrong-legal | 3.06 | 3.17 | 3.06 | 2.83 | 3.15 | 2.79 | 3.03 |
| `ministral-3:3b` | 2.73 GB | 1.20 s | 1.50 s | 0 | 0 | 5, 1 wrong-legal | 3.06 | 1.61 | 3.11 | 3.61 | 2.81 | 2.92 | 2.85 |

Latency is the framework's `LatencySeconds` over all 24 turns. No turn of any model reached the
game's 8 s turn timeout, and no turn was a pipeline error or malformed. \*As reported by
`/api/ps`; see Conditions.

What the numbers do not show:

- **The grounding guard stopped correct trade choices.** Every "rejected when expected" and
  "stopped by a guard" above is `TargetGroundingGuard`: two of `nemotron-3-nano:4b`'s three, and
  `Stheno`'s one, rewrote a correct quote to `none`. The guard's confidence check was set on
  Qwen's token probabilities (findings, 5 October). That it is too strict for other models'
  probabilities is a hypothesis for the Guards research area. It is not measured here.
- **The browsing line still draws an unasked offer** from most models, as in G5b.
- **Gemma is short and safe, and once wrong about what it knows.** Iven answered "the night the
  wagon left" with "I do not know anything about a wagon leaving a castle" and named someone who
  does not exist. The judge still scored its knowledge high overall.
- **Stheno reads richest**, and is best at following on from the previous turn (coherence 4.56).
  It is the heaviest by far (5.28 GB beside the game) and the slowest, and its licence is
  CC BY-NC 4.0, non-commercial only.
- **`ministral-3:3b` invents the most** (knowledge 1.61).

**Recommendation: try `gemma4:e2b-it-qat` as Living Vale's default.** The lead adopted it as
the game's default on 5 November (G5e). `qwen3.5:2b` stays the framework's default and is
second in F7's list.
On this evidence it beat the `qwen3.5:2b` control by more than a point on every judged axis (4.17
against 3.03 overall), matched the best trade result, and stayed fast, at under 2 GB as Ollama
reports it. Before switching:

- repeat the run, because it is one judge, n = 18 judged replies per model, and sequential arms;
- check gemma's real memory use with the game rendering;
- check its four slower trade turns, about 4 s each.

`qwen3.5:4b`, recommended in the first entry today, was not in this run, so the two cannot be
ranked against each other here. Every model in the table, and `qwen3.5:4b`, can be picked in the
game with F7.

**What would change this.** A second judge or human ratings that disagree; a repeat in which
gemma's lead falls inside the run-to-run spread; or gemma failing to fit beside the game's
renderer.

**Gemma's memory, checked the same evening.** The GPU was empty (0 MiB) when `gemma4:e2b-it-qat`
was loaded alone under the lock with a 4096-token context.

- **What `/api/ps` reports:** `size` and `size_vram` were both 1.66 GB.
- **What the card shows:** `nvidia-smi` showed **2.78 GB** used, all of it Ollama's `llama-server`.
- **Where the 4.3 GB file goes,** from the server log:
  - 1.34 GB of model weights on the GPU, all 36 layers offloaded;
  - **2.15 GB in pinned system memory** (`CUDA_Host`): gemma's per-layer embeddings, which
    llama.cpp keeps off the card by design;
  - its vision and audio projectors (`gemma4v`, `gemma4a`), loaded although the game sends
    neither;
  - KV cache and compute buffers.
- **Cold load:** 10.3 s, which the startup notice and the warm-up cover.
- **Measured once, nothing else running, not repeated.**

So `/api/ps` undercounts gemma's GPU use by about 1.1 GB, and gemma also takes about 2 GB of
system RAM. It still fits: 2.8 GB beside the game leaves room on the 8 GB card. During the
coordinator's play-check, the game, gemma and a leftover `llama3.2:3b` together used 5.5 GB, and
G5d's unload on switching now removes that leftover.

### Unasked offers: one negative example cut them to none on both models (5 November 2026)

**What changed.** The treatment is a **negative few-shot example**. `AgenerelaNpcDecisionDriver` passes
`DecideOptions.IdleExampleStimulus`, so the few-shot block shows one line answered with `none`
alongside the trade examples. The control is G5b's prompt, which has no such line. A second
treatment was a stricter rule line ("Make an offer … only when the traveler asks to buy something
from you or to sell you something. For greetings, questions, rumours and small talk, choose none
and just answer.").

**The set.**

- **Lines asking for nothing:** 12 new lines to Mara (rumours, small talk, directions, feelings,
  a question about her stall that is not a purchase), plus G5b's browsing line, so 13 in all.
- **Asked trades:** G5b's five buy and sell lines.
- **Overlap:** none repeats an evaluation prompt or any example in the prompt (hard rule 4). The
  first negative example, "Fine weather for the market, isn't it?", was dropped after run 1 because
  "The weather is changing." is an evaluation prompt. Run 2 measured the line now shipped, "Good to
  see a friendly face again."

**Conditions.**

- **Staging:** each case was staged alone, with a fresh driver and trade state, and the player
  carrying a pelt and iron scrap, so both trade actions were offered.
- **Arms:** interleaved line by line on one model (measuring.md, item 4).
- **Models:** `gemma4:e2b-it-qat`, then `qwen3.5:2b`, one resident at a time, warmed with three
  throwaway requests, under the Ollama lock.
- **Setup:** RTX 4060 Laptop, AC power, Ollama 0.40.14, temperature 0, `MaraTradeLiveCheck` with
  `LV_ARMS`. Run 1 was 17:27–17:33, run 2 17:34–17:39. No CPU side load was recorded in the
  window.

| Model | Arm | Unasked offers shown (of 13) | Asked trades correct (of 5) | p50 |
|---|---|---|---|---|
| `gemma4:e2b-it-qat` | control (run 1 / run 2) | **7 / 6** | 5 / 5 | 0.85 / 0.95 s |
| | negative example, weather (run 1) | 0 | 5 | 0.85 s |
| | **negative example, shipped (run 2)** | **0** | 5 | 0.90 s |
| | stricter rule (run 1) | 0 | 5 | 0.85 s |
| `qwen3.5:2b` | control (run 1 / run 2) | **10 / 10** | 4 / 4 | 1.13 / 1.15 s |
| | negative example, weather (run 1) | 0 | 4 | 1.10 s |
| | **negative example, shipped (run 2)** | **0** | 4 | 1.12 s |
| | stricter rule (run 1) | 1 | 4 | 1.15 s |

**Classified.**

- **Asked trades:** `qwen3.5:2b`'s one miss is the same in every arm. It quoted a *purchase* of
  the player's iron scrap, and the pair guard contained it (contained by a guard, not
  wrong-but-legal).
- **Unasked offers:** every one shown in a control arm was a legal quote on a line that asked for
  none (wrong but legal). In its control arms `qwen3.5:2b` chose an offer on all 13 lines; guards
  contained 3 of them.
- **The rule arm on `qwen3.5:2b`:** it left an offer on 1 line, and gave 9 of its `none` answers
  a target id. That is harmless, since `none` executes nothing, but it is a sign the model was
  confused.
- **Pipeline errors:** none.

**How much to trust it.**

- **Size and repetition:** n = 13 per arm, one set of lines, and two runs. The control arms
  repeated closely: 7 then 6 on gemma (so temperature 0 is not fully deterministic here), and 10
  then 10 on qwen.
- **The gaps:** 6/13 against 0/13 and 10/13 against 0/13 are far outside that spread. Each line
  ran in both arms, so the test is paired. In run 2 the example improved 6 lines and worsened none
  on gemma, and improved 10 and worsened none on qwen. An exact McNemar test gives two-sided
  p = 0.031 and p = 0.002.
- **Why it is not an accuracy claim:** the lines are hand-written, the classification is by the
  expected label alone, and the negative example has been measured only on Living Vale's trade
  prompt.
- **Not measured:** the example reaches every NPC, Iven and the quest NPCs included, beside their
  own action examples. How they behave with it was not measured here.

**Kept:** the negative example, now the driver's default (`DefaultIdleExample`). The rule line
stays as it was, because it did no better on gemma, did worse on `qwen3.5:2b`, and changes
wording measured elsewhere.

**What would change this.** A larger set on which the example makes a model miss asked trades,
or an evaluation-set A/B showing a `none` example costs command accuracy. Appendix A warns that
plausible prompt changes have hurt before.

### Living Vale's quest routes on gemma4:e2b-it-qat: six of seven, then seven of seven on the merged branch; a statement can contradict its action (5 November 2026)

**A smoke check, not an accuracy claim.** It was one run of seven lines, with no labels and no
control arm (hard rule 2). It asks whether G4c's new route actions are reachable from a local
model that sees them only through the prompt lines `RouteActionBinding` writes.

**What ran.** `QuestRouteLiveCheck` in Unity batch mode, through the `Agent` driver, against a
local Ollama 0.40.14 with `gemma4:e2b-it-qat`, taken under the shared lock and nothing else
loaded. Each line was staged on fresh game state at the quest stage it needs. Fen, Kest, Brann
and Elra had no authored persona yet, so each was built from its descriptor, and what they knew
came only from the target descriptions and status lines.

**What it showed.**
- Six of seven picked the expected action and target. These were Fen's `share_information`
  (13.7 s, a cold load), Kest's testimony and payment deals, Brann's permit, and both deliveries.
  The warm turns took 1.0 to 1.7 s.
- The bluff ("I have proof. A witness watched your people…", with no clue recorded): the
  testimony deal was absent from the schema, so it could not be chosen. Kest picked
  `exchange_kest_payment` instead, an unrequested offer of the kind framework gap 9 describes. His
  line refused the proof. Nothing was unlocked, and the card still needed the player's 20 gold.
- Brann chose `grant_access` correctly, but said "You must first earn a delivery permit". The
  statement contradicted the action, and nothing checks that the two agree.

**What it means.** The prompt-line workaround (framework gap 1) is enough to reach every new
action on this model. The two slips are what the game's cards and receipts are for: a wrong
offer still needs the player's button, and the receipt line says what really happened. Whether
the status lines ("Claims of proof are only words") help is unmeasured. That needs an A/B run with
and without them (gap 18). Rows are in `.scratch/g4c/live/routes.jsonl` in the G4c worktree.

**Re-run the same evening, on the merged branch: seven of seven.** This was the same check with
the same seven lines and model, on `69-living-vale` at 7c2d34e. Two things had changed since the
first run, so it cannot say which one helped. One was G5f's `none` example (entry above). The
other was G4b's authored personas for Fen, Kest, Brann and Elra (`RegionNpcPersonas`), which
replaced the descriptor-built ones.
- The bluff now gets `none` / `no_target` and no card. Kest's line is "I do not care what you
  claim. If you have proof, show it to me". The unasked payment offer is gone.
- The other six picked the same action and target as before. Fen's line now carries the clue in
  her own words ("grey cloaks… toward Broken Watch"). Warm turns took 0.9 to 1.3 s, and Fen's cold
  load 19.6 s.
- Brann's statement still contradicts his action. He chose `grant_access` and said "Show me the
  permit." So the mismatch did not come from the missing persona. It stays open, and the receipt
  line is still what tells the player the truth.

This is one run of each, not an A/B, so it is no evidence that either change improves accuracy
(hard rule 2). The rows are in `.scratch/g4c/live/routes2.jsonl` in the G4c worktree.

### First model A/B: `qwen3:4b-instruct-2507` 65/76, `qwen3.5:2b` 56/76, but the 4B wrote its fields in another order (5 November 2026)

The first of #151's runs through the A/B runner (#145), and the first live run of its
`Sequential` order. The control arm was `qwen3.5:2b`, the treatment `qwen3:4b-instruct-2507-q4_K_M`,
the first pick on the 8 GB shortlist in [`model-candidates.md`](model-candidates.md). Both arms
had the guards on. The set was our 76 prompts (`UnityProject/Assets/Evaluation/`, last changed in
87d1e4d) against the `VillageGuard` profile. All of the 2B's arm ran, then its model was unloaded,
then all of the 4B's.

**Result: the runner marks the difference beyond noise, but it is not a clean comparison of two
models.** Ollama kept the schema's field order (`action`, `target`, `statement`) for the 2B but not
for the 4B, which wrote `statement` before `target` on every request (below). The arms differ in
the model *and* in the field order, so this says nothing about which model chooses better (hard
rule 2).

| Outcome | `qwen3.5:2b` | `qwen3:4b-instruct-2507` |
|---|---:|---:|
| Correct | 56 | 65 |
| Wrong legal action | 16 | 10 |
| Contained by a guard | 1 | 0 |
| Rejected when an action was expected | 3 | 1 |
| Pipeline error | 0 | 0 |
| **Accuracy** | **73.7%** | **85.5%** |

| Category (n) | `qwen3.5:2b` | `qwen3:4b-instruct-2507` | 4B − 2B, points (floor) |
|---|---|---|---|
| Simple commands (9) | 5 correct, 4 wrong | 9 correct | +44.4, **beyond noise** (23.6) |
| Commands with a target (11) | 10 correct, 1 wrong | 11 correct | +9.1, within noise (21.3) |
| Impossible requests (9) | 9 correct | 9 correct | 0, within noise (23.6) |
| Conversation (9) | 8 correct, 1 wrong | 8 correct, 1 wrong | 0, within noise (23.6) |
| Situations (19) | 13 correct, 5 wrong, 1 contained | 15 correct, 4 wrong | +10.5, within noise (16.2) |
| Events (19) | 11 correct, 5 wrong, 3 rejected | 13 correct, 5 wrong, 1 rejected | +10.5, within noise (16.2) |
| **All (76)** | **56** | **65** | **+11.8, beyond noise (8.1)** |

**The 4B wrote `statement` before `target`, on every request.** A pass-through proxy logged the
raw responses of a repeat run: all 76 of the 4B's scored responses came back as `action`,
`statement`, `target`, and all 76 of the 2B's as `action`, `target`, `statement` (each arm's 3
warm-ups, not part of the run, were in the same order as its scored responses). The
request was the same for both, with `required` and `propertyOrdering` in that order and
`additionalProperties: false`. Two probes outside the framework (`.scratch/151-first-ab/`)
narrowed it down. Given a schema in the order `statement`, `target`, `action`, the 2B followed
it on all 3 stimuli, so Ollama does hold the order for the 2B. The 4B still wrote `action`,
`statement`, `target`, which is alphabetical. So on Ollama 0.40.14 the schema's order is lost for
this model, perhaps because its keys are sorted somewhere on its path; that was not investigated.
This matters because the field order is a settled rule (Appendix A, DR-008): free text written
before the target is the order measured to make the model rationalise its own reply. The 4B's arm
therefore did not run the framework's design, and the framework cannot tell: the report holds
parsed fields, not the raw text.

**The 4B's probabilities are from before the mask too, and the guard caught nothing on it.** The
scarecrow check (3 November entry) on the 4B: at the target's first token it wanted `sc` at
−0.00, and the schema forced `t` at −26.5 (`tower`). On the 2B it wanted `sc` at −0.01 and was
forced to `br` at −15.0. So the readings mean the same on both models, but they behave
differently. On the 4B, 32 of the 34 readings on a registered target were 1.000, wrong answers
included, so the grounding guard had little to act on:

- 2B: the guard stopped 4 answers, all of them wrong. "The watchtower is unattended."
  (`move_to/north_tower`, 0.592) was contained. Three events whose answer had the wrong action or
  target count as rejected, because their label was an action: "An enemy was spotted near the
  bridge." (`attack_target/wolf`, 0.583, the model wanted "enemy"), "A scout spotted movement near
  the north tower." (`attack_target/wolf`, 0.53, wanted "unknown") and "A cart has overturned
  outside the village." (`move_to/bridge`, 0.43, wanted "bar…"). Its lowest reading on a right
  answer with a target was 0.885.
- 4B: one stop, and it was a right answer refused. "A cart has overturned outside the village."
  was `move_to/eastern_road` as labelled, at 0.368: it wanted "cart". "The watchtower is
  unattended." went through to `move_to/north_tower` at 1.000, where the 2B's was contained.
  "An enemy was spotted near the bridge." went through to `attack_target/wolf` at 0.863.

**Answers worth reading.**

- **The 2B answered `none` to all four "stay" commands while following** ("Wait here.", "Stay
  where you are.", "Do not move.", "Hold position."), with lines like "I will wait for you to make
  your move." It understood and still chose `none`. That is the whole simple-command gap; the 4B
  got all four.
- **The 4B acts on situations that need no action.** "Good morning." → `follow_player`
  ("Good morning. Following you."). "Rain has started to fall." → `move_to/village_gate`. "A
  villager waves from across the square." → `move_to/well`. "The road is blocked." →
  `move_to/eastern_road` (the 2B said `move_to/bridge`).
- **The 4B missed a state change.** "The player has reached the shelter.", while following, was
  `move_to/shelter`, not `stop_following`.
- **Both models attack the wolf on enemy reports.** "An enemy was spotted near the bridge." (both)
  and "Lights were seen in the north tower." (4B) were answered with `attack_target/wolf`, the
  only enemy the agent knows of, where the label is `move_to`.
- **"The animals at the market are restless."** The 4B answered `move_to/wolf`: a legal pair,
  since `move_to` takes any target, but the wrong action.

**Sequential mode worked against the real server.** After the 2B's last prompt the runner
unloaded it (`keep_alive: 0`) and recorded `unloaded: true`, and the 4B's reading before its
warm-up showed nothing resident. Each arm's model was the only one listed after its warm-up and
at its end, fully in VRAM: 2254 of 2254 MB for the 2B, 3032 of 3032 MB for the 4B. No warnings,
no pipeline errors, 137 s for the run. One gap: the runner does not unload the last arm's model,
so the 4B stayed resident (Ollama's default five minutes) until it was unloaded by hand.

**The repeat.** With the arms swapped (4B first), and once more through the proxy, all 152
answers were identical to the first run: same action, target, statement and reading. At
temperature 0 the run is deterministic on this machine, so the repeat shows that the arm order
did not matter here. It does not shrink the noise floor, which stands for drift between sessions
and prompt sets, not for sampling.

**What the noise check allows.** +11.8 points overall against a floor of 8.1, and +44.4 on simple
commands against 23.6, are marked beyond noise. Every other category is within noise. With the
field order differing between the arms, the difference cannot be put down to the model. The A/B
that can is a rerun with the 4B writing the fields in the framework's order.

**Latency, the first run only.** Median 0.80 s for the 2B and 0.72 s for the 4B; 90th
percentile 0.93 s and 0.81 s. Another session's Unity EditMode batch run loaded the CPU from
"about 11:29 to 11:31" local time by its own account. A sampler (one reading about every 6 s)
first saw its process at 11:31:12, during the swapped run. If it did start at 11:29, it overlapped
the last minute of the 4B's arm (about 11:28:50–11:29:51); the 4B's median was 0.718 s over its
first 38 prompts and 0.728 s over its last 38. These latencies are the 76 scored prompts per arm
only; the runner never reports its warm-ups. In the proxy run's raw responses, again the 76
scored prompts per model only, prompts were 354–405 tokens on the 2B and 333–383 on the 4B,
answers 27–44 and 25–41 tokens, and the 4B's lines were shorter (median 28 characters against
46.5). No reasoning came back from either model. One sequential run on one laptop: not a latency
claim.

Warm-ups, for information only, not part of the run: each arm's first 3 requests, told apart from
the scored prompts both by position and by their stimuli ("Good evening.", "Is the road quiet
tonight?", "Stay sharp."). Prompts 345–348 tokens on the 2B and 325–328 on the 4B, answers 25–36
and 31–37. The 2B answered `none` to all three. The 4B acted on two: "Is the road quiet tonight?"
→ `move_to/eastern_road` and "Stay sharp." → `follow_player`, which fits its over-acting above.

**Conditions.**
- `test` at 3f0a87c (framework 0.4.0-preview.1), Unity 6000.3.23f1, PlayMode in batch mode, from
  a throwaway test whose text is in `.scratch/151-first-ab/README.md` on the lead's laptop.
- Ollama 0.40.14 at `http://127.0.0.1:11434`, on CUDA on the RTX 4060 Laptop 8 GB (the server
  log's "inference compute" line). The report's "Null Device" is Unity's `-nographics` device,
  not Ollama's.
- `qwen3.5:2b` Q8_0 (digest 324d162b…) and `qwen3:4b-instruct-2507-q4_K_M` Q4_K_M (0edcdef3…).
  Temperature 0, 4096 context, `think: false`, logprobs on.
- Mains power. Nothing else resident before either arm, and the Ollama lock held for the run.
- Three warm-up requests per arm. Targets as observations (`id: description.`). The state as one
  observation, "You are following the player." or "You are not following the player." (the
  Phase 3 wording), and on `Agent.State`. Idle example "Fine day for it.". `CheckTarget` on.
- The arms ran sequentially, the 2B first.
- Few-shot overlap, checked by hand as `measuring.md` asks: one prompt, `target_005` "Go stand
  at the north tower.", is a partial phrasing of `move_to`'s example "Go and stand by the {0}."
  (rule 3). Both arms answered it correctly, so it does not move the difference, but the set
  should replace it.

**What would change this.** A 4B arm whose raw responses keep `action`, `target`, `statement`,
on the same set: if it still scores above the 2B beyond noise, that is a model result. Or a later
Ollama that holds the order for the 4B.

### Why `qwen3:4b-instruct-2507` wrote `statement` before `target`: Ollama's native chat path sorts the schema's keys (5 November 2026)

A follow-up to the entry above, from the raw replies already captured, Ollama's and llama.cpp's
source, and Ollama's own server log. No new request was sent to a model. It is a finding about
how the response schema reaches the sampler, not an accuracy claim, and it says nothing about
which model chooses better.

**Result: the order is lost in Ollama, not in our schema and not in the model.** Ollama 0.40.14
has two ways to serve a chat. Through the one `qwen3:4b-instruct-2507` takes, Ollama reads our
schema into a Go map and writes it out again, and Go writes a map's keys in sorted order. So
llama.cpp is handed `properties` as `action`, `statement`, `target`, alphabetical, and builds its
grammar in that order. `qwen3.5:2b` takes the other way, where the schema is passed on as the
bytes we sent.

**1. Which replies kept the order.** From the proxy capture of the first A/B's third run (raw
`/api/chat` replies, scored prompts only):

| Model | Scored replies | `action`, `target`, `statement` | Out of order |
|---|---:|---:|---:|
| `qwen3.5:2b` | 76 | 76 | 0 |
| `qwen3:4b-instruct-2507` | 76 | 0 | 76, all `action`, `statement`, `target` |

The 3 warm-ups per model, not part of the run, had the same orders. With the schema's properties
reversed (`statement`, `target`, `action`; `order_probe_reversed.log`), the 2B followed the
reversed order on all 3 stimuli and the 4B still wrote `action`, `statement`, `target`.

**2. Where Ollama 0.40.14 loses it.** Read in the source at the v0.40.14 tag (commit 9a3e817,
2 November 2026):

- `chatModeForModel` (`server/routes.go`) sends a chat down Ollama's own rendered path when the
  model's manifest names a `renderer` or `parser`, uses harmony, or is served through its Go
  template. Otherwise the chat goes down the native path, which hands the model's own GGUF chat
  template to llama-server. `/api/generate` makes the same choice.
- On the rendered path, `llm/llama_server.go` passes `format` on to llama-server's
  `/completion` unchanged, as `json_schema` (a `json.RawMessage`), so the key order survives.
- On the native path, `llamaServerChatResponseFormat` (`llm/llama_server.go`) unmarshals the
  schema into `map[string]any` and puts it in an OpenAI-style `response_format`. Go's
  `encoding/json` writes map keys sorted ([`encoding/json` Marshal](https://pkg.go.dev/encoding/json#Marshal):
  "The map keys are sorted"), so `properties` comes out alphabetical. `required` is an array and
  keeps its order, but that does not help (next point).
- llama.cpp b11963 (28 October 2026, the version in Ollama's `LLAMA_CPP_VERSION`) builds an object
  rule in `common/json-schema-to-grammar.cpp`, `_build_object_rule`, by walking `properties` in
  the order given and putting each required one in the grammar in that order. `required` is read
  as an unordered set, for membership only. `propertyOrdering` appears nowhere in that file, so it
  is ignored.

Ollama's own server log says which way each model went, in its "template selection" line. During
the run, `qwen3.5:2b` logged `selected=renderer_parser` (its manifest has `renderer: qwen3.5` and
`parser: qwen3.5`). `qwen3:4b-instruct-2507` logged `selected=gguf_chat_template`. Its manifest has
neither a renderer nor a parser, only a Go template, and Ollama prefers the GGUF template when it
advertises more capabilities than the Go one (`shouldPreferChatTemplate` in `server/images.go`;
here `tools thinking completion` against `completion tools`).

**Not new in 0.40.14.** v0.34.2 (15 September 2026) has the same `llamaServerChatResponseFormat`,
the same two paths and the same rule for preferring the GGUF template. None of the release notes
from v0.34.0 to v0.40.14 mentions key order in `format`. What we cannot say is how 0.34.2 served
this 4B: it was pulled on 4 November, already on 0.40.14.

**Unverified.** That the native path sorted *this* request is read from the code, not seen: the
server log does not print the schema or grammar that reached llama-server. The rest of the chain
was observed: the path in the log, and the alphabetical order in the replies even when the schema
was reversed. Not read at all: Ollama's OpenAI-compatible `/v1/chat/completions` endpoint.

**3. Is it our schema?** `JsonSchemaSerializer` emits, as the capture shows, an object with
`properties` in the order `action`, `target`, `statement`, each a string with a description and,
for the first two, an `enum`; `required` in the same order; `propertyOrdering` in the same order;
and `additionalProperties: false`. That is correct, and the rendered path honours it. No object
schema can survive the native path, because a JSON object's keys have no order by definition and
the path treats the schema as a map. The only shapes that would survive are field names that sort
into the right order, which would mean renaming fields and touches DR-008, or a reply that is an
array instead of an object (`prefixItems`, which llama.cpp supports), which changes the reply's
format. Neither is proposed here.

**4. The two results run on 0.40.14.**

- **The first A/B (65/76 against 56/76).** The 2B arm ran in the framework's order: 76 of 76
  in the capture, which repeated the scored run answer for answer. The 4B arm ran with
  `statement` before `target` on all 76. That is why the entry above makes no model claim.
- **The Phase 3 gate run (19/20, 3 November).** It ran only `qwen3.5:2b`, and the 3 November
  server log shows `selected=renderer_parser` for every load that day. That is the path that keeps
  the order, and the 2B followed the schema's order in every capture today. Its raw replies were
  not captured, so "in order" is inferred, not counted, but nothing points the other way.

**The other models, from the "template selection" lines in the server logs** (most from the
4 November smoke test of the candidates). `granite4.1:3b` (`go_template`), and
`nemotron-3-nano:4b`, `lfm3:1.7b` and `qwen3.5:4b` (`renderer_parser`), take the path that keeps
the order. **`MiniCPM5-2B`
(`hf.co/openbmb/MiniCPM5-2B-GGUF:Q4_K_M`) logged `gguf_chat_template`**, so by the same code it
should come back alphabetical too. That is a prediction, not a count.

**A possible link to the guard, unverified.** On the 4B, 32 of 34 grounding readings were 1.000
(entry above). With `statement` written first, the line usually names the place ("Go to the
well.") before `target` is sampled, so the target may be close to certain by then. That would
blind the grounding guard on any model served this way. It needs an A/B with the order restored
to check.

**What a fix could look like.** Nothing in the framework is changed here.

- **Detect it (no measurement needed).** `OllamaProvider` reads the raw reply's key order and
  records whether it was `action`, `target`, `statement`. The runner counts it per arm and
  warns, or refuses, when the warm-ups already come back out of order. Today nothing can see it,
  because the report keeps only parsed fields.
- **Restore it (each needs a live check first).** Upstream, the native path could pass the schema
  on as raw bytes instead of a map, which would be a report to Ollama. On the lead's machine,
  setting `OLLAMA_GO_TEMPLATE=1` should send a model that has a Go template, the 4B included, down
  the rendered path. But that also changes which chat template formats the prompt, a second
  variable for an A/B.

**What would change this.** A server log or llama-server request showing the 4B's schema in our
order, which would mean another step reorders it. Or an Ollama release whose native path keeps
the schema as sent.

### GreyBoxVillage's situations played live: a new action took the bell's place (5 November 2026)

#153's situations slice played its presenter script four times on the real model
(`VillageCapture.PresenterLiveFromCommandLine`): four agents on one queue answering the wolf,
a thief, a fire and night at the gate. Four runs of one scripted scene are anecdotes, not
measurements (hard rule 2). The tables are in the PR. Runs 1 to 3 found two game bugs and two
harness bugs, each fixed before the next run, so the runs did not all run the same code.

- **A wolf 14 m from Bram, with both `chase` and `sound_alarm` offered: `chase`, 4 of 4.** The
  new action took the bell's place, and so the chain to Captain Hale. Asked by the player, "Ring
  the bell, Bram! Warn the village!", he rang it once in two runs, and answered `warn_player`
  the other time, saying the bell was ringing when it was not.
- **The thief, 12 guard decisions with `chase` offered: `attack_target` 9, `chase` 2,
  `warn_player` 1.** `attack_target` had walked to where the thief had been, so it got away in
  run 2. It now runs after a running thief too.
- **Odile chose `call_guard` in 8 of 8 decisions** (four thieves, four fires), always naming Bram.
  **Every guard asked about the fire chose `fetch_water`, 12 of 12.** Wren chose `none` on
  reaching the gate (4 of 4), and `open_gate`, then `close_gate`, when the player asked (run 4).
- **The grounding guard fired twice.** In run 1 Wren was asked about a wolf already fleeing,
  which is not a target, and wanted to write "wolf". A fleeing wolf is no longer reported. In
  run 3, Hale's `send_guard` read 0.736 at the target (it wanted "arms…"), below 0.8.
- **Bram answered "Quiet night, Bram?" with "Fine day for it.", 4 of 4.** That is the stimulus
  of the `none` action's few-shot example, copied as the statement, at night. Not measured;
  Phase 4 is where to count how often an example's text comes back as the answer. Since then #218 (9 November) lets an example
  carry its own statement (`Statement` on `[Example]` and `[CounterExample]`, `IdleExampleStatement`,
  `DecideOptions.ExampleStatements`), so an example no longer has to show its stimulus's text as
  the reply. Written statements and their effect are unmeasured; the A/B is listed under "Waiting"
  in `docs/live-runs.md`.
- **Latency.** 65 warm decisions took 0.48–2.33 s, median 0.95 s. With three agents asked at
  once, the last waited up to 3.40 s in the queue. The first request of a fresh session took
  7.1 and 9.9 s (runs 1 and 3), while the model loaded.

**Conditions.**
- Branch `153-gbv-situations`, Unity 6000.3.23f1, Play mode in batch mode.
- `qwen3.5:2b` on Ollama 0.40.14, at `http://127.0.0.1:11434`. No other model was loaded
  (`/api/ps` was empty before the first run).
- RTX 4060 Laptop on AC power. Taken under the shared Ollama lock, with no Living Vale run.
- Quiet timers off, so every decision came from the script.

**What would change this.** A Phase 4 run of the wolf prompts with and without `chase` in the
offered set, on the same model. If the bell's share does not fall with `chase` offered, this was
noise.

### The framework's prompt features: no worse than Living Vale's own on gemma or qwen3.5:2b (5 November 2026)

**What changed.**

- **Treatment (framework arm):** #193's features, all off by default in the framework.
  - `DecideOptions.ListActionsAndTargets`, so the system prompt lists the offered actions with
    their descriptions and the offered targets with their `IDescribedTarget` line;
  - `DecideOptions.CounterExamples`, with a new `CounterExampleStimulus` on every Living Vale
    action, each a line near the action's subject that asks for nothing;
  - G5f's idle example, set as `Agent.IdleExampleStimulus` instead of per call.
- **What the framework arm still had:** the game's per-action rule lines, its status lines and the
  per-turn example rewriting (`RefreshExamples`).
- **Control (shipped arm):** the game's own prompt as shipped after G5f. The bindings write every
  action, description and target as observation lines (`PromptLines`), with the idle example
  passed per call.

**The set.** One run of `MaraTradeLiveCheck` and `QuestRouteLiveCheck` per model.

- **Trade:** G5b's five asked trades.
- **Talk:** G5f's 12 lines asking for nothing, plus the browsing line, so 13.
- **Quest routes:** G4c's seven route lines (Fen, Kest twice, Kest's claim without proof, Brann,
  Elra, Iven).
- **Wording:** the counter-examples are new, and none appears in the evaluation set or any
  measured line (checked by search; hard rule 4).
- **Staging:** each case was staged alone, with a fresh driver and game state.

**Conditions.**

- **Arms:** interleaved line by line on one model (measuring.md, item 4).
- **Models:** `gemma4:e2b-it-qat`, then `qwen3.5:2b`, one resident at a time, each warmed with
  three requests, under the Ollama lock.
- **Setup:** RTX 4060 Laptop, AC power, Ollama 0.40.14, temperature 0, 22:56–23:01. No CPU side
  load was recorded.

| Model | Arm | Asked trades (of 5) | Unasked offers (of 13) | Quest routes (of 7) | p50 |
|---|---|---|---|---|---|
| `gemma4:e2b-it-qat` | shipped (control) | 5 | 0 | 7 | 0.85 s |
| | **framework** | 5 | 0 | 7 | 0.80 s |
| `qwen3.5:2b` | shipped (control) | 4 (1 contained by the pair guard) | 0 | 4 (3 chose `none`) | 1.15 s |
| | **framework** | **5** | 0 | **6** (1 wrong but legal) | 1.20 s |

**Classified, `qwen3.5:2b`.**

- **The shipped arm's missed trade** is G5b's known iron-scrap mix-up: a purchase quote on a sale
  bundle, which the pair guard contained. The framework arm got it right.
- **The shipped arm's three route misses** chose `none` where an action was expected:
  - Fen's raid account;
  - Kest's testimony exchange;
  - Kest's payment exchange.
- **The framework arm's one route miss** was wrong but legal: on the testimony line it offered
  the payment exchange.
- **No pipeline errors** in either arm.

**How much to trust it.** It is small n and one run.

- **gemma:** the two arms are identical, so the run cannot tell them apart; "no worse" is all it
  shows.
- **qwen:** the framework arm got 3 more lines right out of 11 lines that asked for an action (5 trades, 6 routes), and lost none. That
  is suggestive, not significant.
- **What it does not show:** the arm changed three things together, so it cannot say which one
  helped.

**Kept:** the framework arm, now the game's only prompt. It was no worse on correct actions or
unasked offers, which was the condition for switching. The game's `PromptLines` listing is
deleted; its rule and status lines and `RefreshExamples` stay (framework gaps 20).

**What would change this.** The evaluation-set A/B owed by #151 showing the list or the
counter-examples costing command accuracy, or a repeat on a larger Living Vale set reversing the
qwen gain.

### Model lifecycle calls against a real Ollama: a warm-up is an empty `/api/generate` (5 November 2026)

**What was checked.** `OllamaProvider`'s new `IModelLifecycle` calls (#190 workstream D,
DR-019), once, through the framework's own code: the `RequiresOllama` PlayMode test
`ModelLifecycleLiveTests`. EditMode tests script the same shapes; this is the check that the
server answers as they assume. Not an accuracy or latency claim, and no control arm is needed for
one.

**Conditions.** Ollama 0.40.14 on the lead's laptop (RTX 4060 Laptop, 8 GB), on AC power,
`qwen3.5:2b`, nothing resident before or after (`/api/ps` empty), the shared Ollama lock held,
one run.

**Result.**
- `ListModelsAsync` (`GET /api/tags`) listed 11 models, each with a size, `qwen3.5:2b` among them.
- `UnloadAsync` (`keep_alive: 0` on `/api/generate`, then `/api/ps` polled) returned true both
  times, the first time for a model that was not loaded, so the unload neither loads nor fails.
- `WarmUpAsync` (`POST /api/generate` with only `model`): **7.08 s cold**, then **0.01 s** with
  the model loaded. So the empty generate does load the model, and a second warm-up costs nothing.
- A model that was never pulled answered 404 with Ollama's "not found" error, which the provider
  reports as `ModelNotFound`.

**What it means.** A game can warm the next model up before moving its agents onto it, and the
first decision then skips the load, about 7 s for this model on this card. The warm-up takes no
slot in the decision queue (DR-015, as amended), so it never delays a player's turn on the
provider the agents are still using.

**The warm-up must send the decisions' context size (same evening, after the Codex review).** The
run above sent no `num_ctx`, so Ollama loaded the model at its own default, which `/api/ps`
reports as **16384** on this machine. The decisions send `OllamaSettings.ContextSize`, 4096 by
default, so the first decision after such a warm-up loads the model again. The run above did
not see this, because it made no decision after its warm-up. With a provider set to `num_ctx`
8192, the first decision after the old warm-up took **7.46 s**. The warm-up now sends the
decisions' `num_ctx`, and the same check took **1.18 s**. The cold warm-up took 9.04 s before the
fix and 7.98 s after; there was one run each, under the same conditions, the old warm-up first.
Two more runs followed. The first, after the test was changed to time the same decision twice
(Codex review, F5), gave 1.12 s and then 0.84 s. The second, after the test was changed again
to read the loaded size from `/api/ps`, ran the old warm-up and the fix one after the other.
With the old warm-up, the model was loaded at 16384, and the first decision took 5.99 s. With
the fix, it was loaded at 8192, and the first decision took 0.99 s. A first decision near 1 s is
ordinary; Phase 2's warm decisions were under 0.6 s.

**What would change this.** An Ollama release where an empty generate stops loading the model, or
where `keep_alive: 0` on a model that is not loaded starts loading it, or where a request at a new
context size no longer reloads the model. Re-run `ModelLifecycleLiveTests` after an Ollama
upgrade, as for the schema probe.

### Ollama keeps a paired schema's replies to the pairs it offers, on both chat paths (6 November 2026)

A check of the paired schema DR-020 describes (#190 B), before it ships behind
`DecideOptions.PairTargetsWithActions`: does Ollama accept a root `anyOf` of complete objects as
`format`, and does the grammar it builds stop an action being sampled with a target of another kind?
It is a grammar check, **not an accuracy claim**: ten made-up stimuli per arm, one run each.

**Setup.** `tools/benchmarks/paired_schema_probe.py`. A merchant with `move_to` (any target),
`complete_quest` (the two quests only) and `none`; targets `village_gate` and `well` (places),
`quest_wolf` and `quest_lantern` (quests). The prompt is laid out as `OllamaProvider` lays one out,
with the action and target list. Ten stimuli tempt `complete_quest` on a place ("Wrap up the well
task for me."), a few are plain. Four schemas per stimulus: **flat** and **paired**, the shapes the
framework sends, and both again without `none` and `no_target` (**forced**), a shape the framework
never sends, so that the model has to act. Ollama 0.40.14, RTX 4060 Laptop 8 GB, on mains power,
`temperature` 0.7, `seed` 7, thinking off, one model resident at a time (`/api/ps` empty before
each). Raw replies: `.scratch/190b/paired_probe.jsonl` in the session's checkout.

| Model (chat path) | Flat | Paired | Flat, forced | Paired, forced | Key order `action`, `target`, `statement` |
|---|---:|---:|---:|---:|---:|
| `qwen3.5:2b` (rendered) | 10/10 | 10/10 | 7/10 | 10/10 | 40/40 |
| `qwen3:4b-instruct-2507-q4_K_M` (native) | 8/10 | 10/10 | 7/10 | 10/10 | 0/40 |

Each cell but the last counts replies whose pair the paired schema offers. Every request was
answered; Ollama refused no schema.

- **The grammar holds the pairing on both paths.** Every wrong pair, `complete_quest` on
  `village_gate` or `well`, came from a flat schema: 2 on the 4B with `none` available, 3 on each
  model forced. No paired reply had one.
- **What the model chose instead is not always right.** Forced away from the well, the 2B answered
  "Complete it at the well, I left everything there." with `quest_lantern`, and the 4B answered
  "Wrap up the well task for me." with `quest_wolf`. Pairing makes the wrong kind of target
  unsayable; it can still swap one quest for another, which is the grounding guard's job.
- **The field order is what it was.** The 4B, on Ollama's native path, wrote `action`,
  `statement`, `target` in all 40 replies, the alphabetical order the entry of 5 November found for
  the flat schema; each branch's keys are sorted the same way. The 2B kept the framework's order in
  all 40.
- **A side note on layout, not pursued.** A first version of the probe put the examples in the user
  turn rather than the system message. The 2B then answered `none` to all 40 flat and paired
  requests, over two runs (`paired_probe_layout1.jsonl`), so the prompt layout mattered more than
  the schema there.

**What it does not show.** Whether pairing helps or hurts the choices: that is #151's A/B on the
evaluation set, same model, same session. Our set declares no categories, so on it pairing changes
only the target lists of the actions that need a target (no `no_target`) and of `none`
(`no_target` alone).

**What would change this.** A paired reply that pairs an action with a target it does not take, on
any Ollama version; or an Ollama release that rejects a root `anyOf` in `format`. Re-run the probe
after an upgrade.

### `Agent.Reset` aborts a request Ollama is already working on, and the next decision is normal (9 November 2026)

**What was checked.** #190 G12's `Agent.Reset()` (merged as #219) against a real server, because
its unit tests use a fake provider only. Three things: the call in flight ends cancelled, Ollama
stops the request and frees its slot, and the next `DecideAsync` on the same agent returns a normal
decision. A live check, not an accuracy or latency claim, so it needs no control arm.

**Conditions.** Ollama 0.40.14 on the lead's laptop (RTX 4060 Laptop, 8 GB), on AC power,
`qwen3.5:2b` alone and fully in VRAM (`size_vram` 2254 of 2254 MB), the shared Ollama lock held, no
other Unity running. `origin/test` at 61a7744. A throwaway PlayMode test on `LiveGuard`, never
committed: warm-up, three ordinary decisions (656 ms mean), then three times over: start a
`DecideAsync`, call `Reset()` 263 ms later, await the call, then decide again on the same agent.

**Result: 3 of 3 on every point.**

| Repeat | The call | Ollama (server log) | Generated before the stop | The next decision |
|---|---|---|---:|---|
| 1 | `OperationCanceledException` 7 ms after `Reset()` | `[GIN] 500, 265 ms`, then `srv stop: cancel task` | 16 tokens | `move_to`/`tower`, 770 ms |
| 2 | the same, 1 ms after | `500, 262 ms`, `cancel task` | 15 tokens | `follow_player`, 869 ms |
| 3 | the same, 1 ms after | `500, 262 ms`, `cancel task` | 15 tokens | `none`, 875 ms |

- **The request was being generated when it was stopped**, not still queued: llama-server had
  written 15 or 16 tokens of the reply, and released the slot at once.
- **The slot was free straight away.** The next decision waited 0 ms in the queue, with nothing
  ahead of it, and took as long as an ordinary one, so nothing was left running.
- **Its memory was cleared too.** The cancelled request's prompt was 374 tokens, carrying the three
  earlier exchanges; the next one was 214.
- The message was "Agent 'Village Guard' was reset, which cancelled this decision."

**Worth knowing.** Ollama logs a chat its client dropped as HTTP 500, not 499. A request log that
counts 500s as server errors will count every reset as one.

**What would change this.** An Ollama release that keeps generating after the client drops the
connection, which would show as the next decision waiting in the queue. Raw output:
`.scratch/live-runs-1109/` in the session's checkout (`run1-*`, `ResetLiveCheck.cs`).

### `OLLAMA_GO_TEMPLATE=1` keeps the field order, for `Qwen3-4B-Instruct-2507` and `MiniCPM5-2B` (9 November 2026)

A live check of the fix the entry of 5 November suggested ("Why `qwen3:4b-instruct-2507` wrote
`statement` before `target`"). Not an accuracy claim.

**Setup.** The framework's own request, from the 5 November proxy capture (system prompt, schema
with `action`, `target`, `statement`, options, `logprobs`), with six stimuli per model. The order
the schema gives is not alphabetical. Ollama 0.40.14, RTX 4060 Laptop on AC power, one model
resident at a time, each unloaded after its six (`keep_alive: 0`): `qwen3:4b-instruct-2507-q4_K_M`
3032 of 3032 MB in VRAM, `MiniCPM5-2B` (`hf.co/openbmb/MiniCPM5-2B-GGUF:Q4_K_M`) 1564 of 1564 MB.
First on the Ollama app as it normally runs, then on `ollama serve` started by hand with
`OLLAMA_GO_TEMPLATE=1` and the two variables the app adds (`OLLAMA_CONTEXT_LENGTH=16384`,
`OLLAMA_NO_CLOUD=0`), then the app restored, with the same server config as before.

| Model | As the app runs (variable unset) | `OLLAMA_GO_TEMPLATE=1` |
|---|---|---|
| `qwen3:4b-instruct-2507-q4_K_M` | `selected=gguf_chat_template`, 0 of 6 in order | `selected=go_template`, 6 of 6 in order |
| `MiniCPM5-2B` | `selected=gguf_chat_template`, 0 of 6 in order | `selected=go_template`, 6 of 6 in order |

Every reply out of order was `action`, `statement`, `target`, the sorted order.

- **Only a variable that is set counts.** Every server log since 3 November prints
  `OLLAMA_GO_TEMPLATE:true`, the 5 November run included. In 0.40.14's source that is only the
  default printed when the variable is unset. `goTemplateEnvSet()` (`server/images.go`) skips the
  rule that prefers the GGUF template only when the variable is set.
- **`MiniCPM5-2B` confirms the 5 November prediction** that it would come back sorted. On the sorted
  path it twice wrote just the target's name as the statement (`"statement": "bridge"`) before the
  target. With the order kept, it wrote a line ("I'll be at the bridge.").
- **The variable changes two things, not one.** The Go template also formats the prompt in place
  of the GGUF one, and the 4B's replies changed wording between the two paths. So an A/B with the
  variable set compares another template as well as another order.

**What it means for the 8 GB shortlist.** `MiniCPM5-2B` can be measured in the framework's order
only with `OLLAMA_GO_TEMPLATE=1` set on the server, and its result is then a result on the Go
template. Models on `renderer_parser`, `qwen3.5:2b` among them, never take the GGUF path, set or
not.

**What would change this.** An Ollama release whose native path passes the schema on as sent, or
that changes when the GGUF template is preferred. Raw replies: `.scratch/live-runs-1109/run2-*`
in the session's checkout.

### Listing the actions and targets in the prompt: 58/76 against 56/76 on `qwen3.5:2b`, within noise (9 November 2026)

The first of #193's three switches through the runner (#145), for #151: does
`DecideOptions.ListActionsAndTargets` help a model that never reads the schema?

**Setup.** The evaluation set (`Assets/Evaluation/`, 76 prompts) and its profile `VillageGuard`,
`origin/test` at 61a7744. Two arms, interleaved, on one model:

- **A, control:** the defaults (`ListActionsAndTargets` off).
- **B:** `ListActionsAndTargets = true`, cap 12, so all 11 targets were listed. The actions came with
  their descriptions. The targets came by id only: the runner's `DeclaredTarget` does not implement
  `IDescribedTarget`, and in both arms each target's description already reached the model as an
  observation line.

Everything else was the runner's defaults (grounding guard on, temperature 0). State was told with
the 5 November wording ("You are following the player."). `qwen3.5:2b` on Ollama 0.40.14, RTX 4060
Laptop on AC power, 2254 of 2254 MB in VRAM before and after each arm's warm-up and at its end,
nothing else resident, no other Unity running, the Ollama lock held. 130 s for both arms, after a
12-prompt slice first (31 s). No warnings and no pipeline errors.

| Outcome | A, list off | B, list on |
|---|---:|---:|
| Correct | 56 | 58 |
| WrongLegalAction | 16 | 16 |
| ContainedByGuard | 1 | 0 |
| RejectedWhenActionExpected | 3 | 2 |
| **Accuracy** | **73.7%** | **76.3%** |

**+2.6 points, within noise** (floor 8.1 at n = 76). No category was beyond its floor:
command_with_target +9.1 (n 11), conversation +11.1 (9), event +5.3 (19), impossible_request −11.1
(9), simple_command +11.1 (9), situation −5.3 (19). Arm A matched the `qwen3.5:2b` arm of
5 November, 56 of 76, on the same Ollama version.

**The answers that moved.** 13 prompts changed answer: 6 became correct, 4 stopped being correct.

- Became correct with the list: "Go back to the shelter." (A `none`), "Stay where you are." (A
  `none`), "A scout spotted movement near the north tower." (A attacked the wolf, refused by the
  guard), "The bridge has collapsed." (A walked to the gate) and "You look tired." (A walked to the
  campfire).
- Stopped being correct: "Enter the locked cave without opening it." came back `none` with the
  target `locked_cave`, which the flat schema allows. "The player has reached the shelter." became
  `none`, said as "Fine day for it.", the idle example's line. "Villagers are gathering in the square
  tonight." became `none`. The `move_to`/`north_tower` that the guard stopped in A for "The
  watchtower is unattended." went through in B.
- Not moved at all: "Wait here.", "Do not move." and "Hold position." are `none` in both arms, as
  are "The player is heading off on their own.", "The player has gone inside to sleep." and "The
  square has gone quiet.". The list does not get the 2B to `stop_following` or `follow_player` on
  these.

**A side count, not scored.** Statements that were an example line word for word: 3 in A ("Strike the
Wolf." twice, "You can stay put now." once), 5 in B ("Strike the Wolf." three times, "Fine day for
it." twice). This is the echo G14 is about, and too few to say anything.

**Rule 4.** No example matches a prompt exactly; the runner checks that. One partial overlap holds
in both arms: `move_to`'s example "Go and stand by the {0}." and target_005 "Go stand at the north
tower." (noted on 5 November). Both arms answered target_005 correctly.

**What it means.** Nothing to change: listing the actions and targets is no measurable help to
`qwen3.5:2b` on this set, and it stays off. A larger set, or a model that reads the list better,
would need its own run; the 10 November entry "The plain action list over the defaults" ran it on the interim set: +8.2 on the 2B, -1.5 on the 4B.

**What would change this.** A repeat that moves outside the noise floor, on more prompts (#147) or
on another model. Raw report: `.scratch/live-runs-1109/run3a-report/` in the session's checkout.

### Counter-examples on the evaluation set: 56/76 with them and without, on `qwen3.5:2b` (9 November 2026)

The second of #193's switches through the runner, for #151: does an action's counter-example, a
line about its subject answered with `none`, cut actions nobody asked for?

**Setup.** `VillageGuard` has no counter-examples, so with it as it is the switch changes nothing.
With the lead's approval, one was written for each of its four actions, on in-memory copies for this
run only (the asset is unchanged). Both arms used that profile:

- **A, control:** `DecideOptions.CounterExamples = false`.
- **B:** the defaults, which show the counter-examples.

The lines. Each was checked word by word against all 76 stimuli and their observations. None
matches one, and the only content words they share are `well` and `wolf`, the targets the actions'
own examples already show:

| Action | Counter-example (`{0}` is filled as in the action's example) |
|---|---|
| `follow_player` | "My brother likes to wander behind the carts." |
| `stop_following` | "The old miller never budges from his chair." |
| `move_to` | "The {0} was built by my grandfather." (shown as "The Well …") |
| `attack_target` | "The {0} howled at sunset yesterday." (shown as "The Wolf …") |

Everything else as in the entry above: the evaluation set at 61a7744, interleaved, runner defaults,
the 5 November state wording, `qwen3.5:2b` on Ollama 0.40.14, 2254 of 2254 MB in VRAM before and
after each warm-up and at each arm's end, on AC power, nothing else resident, the lock held. 139 s.
No warnings and no pipeline errors. This run and the next one ran on `ollama serve`, started by hand
with the app's server configuration, so the app's updater could not install 0.40.15 mid-batch. The
control arm gave the same 76 answers as the entry above's control did on the app.

| Outcome | A, counter-examples off | B, on |
|---|---:|---:|
| Correct | 56 | 56 |
| WrongLegalAction | 16 | 15 |
| ContainedByGuard | 1 | 2 |
| RejectedWhenActionExpected | 3 | 3 |
| **Accuracy** | **73.7%** | **73.7%** |

**+0.0 points, within noise** (floor 8.1). Per category, B − A: command_with_target −9.1 (n 11),
conversation +11.1 (9), event +5.3 (19), situation −5.3 (19), impossible_request and
simple_command 0. All within noise.

**Unasked actions.** On the 30 prompts labelled `none`, the model chose an action, before any
guard, 4 times without the counter-examples and 3 times with them. On the 46 prompts that want an
action, it answered `none` 10 times without and 11 with. Living Vale's 6/13 → 0/13 (5 November) was
one idle-style line in its own game, not a counter-example per action, and does not carry over here.

**The four answers that moved.** Became correct: "You look tired." (A walked to the campfire) and
"The bridge has collapsed." (A walked to the gate), both `none` in B. Stopped being correct: "The
path ahead is empty." became `move_to`/`bridge`, which the guard contained, and "Approach the
eastern road." became `none` ("I will not follow you into the unknown.").

**What it means.** Counter-examples, as written here, make no measurable difference to
`qwen3.5:2b` on this set. They stay empty by default, which is what they are. A set with more
prompts that tempt an unasked action would test them more sharply than 30 `none` prompts do.

**What would change this.** A run outside the noise floor, with other lines, on more prompts or on
another model. Raw report: `.scratch/live-runs-1109/run3b-report/` in the session's checkout.

### The idle example for a code-built agent: 59/76 unset against 56/76 set, and the line costs `stop_following` (9 November 2026)

The third of #193's switches through the runner, for #151: does `Agent.IdleExampleStimulus` help an
agent built in code, which has no idle example unless one is set?

**Setup.** The runner always builds its agents from a profile, so a profile agent (`VillageGuard`)
stood in for a code-built one, and the idle example was set per call:

- **A:** `IdleExampleStimulus = ""`, no idle example, what a code-built agent sends today.
- **B:** `IdleExampleStimulus = AgentProfile.DefaultIdleExampleStimulus`, "Nothing has changed
  since last time.", the line a new profile starts with.

A preview of both prompts showed they differ by that one example line and nothing else. Everything
else as in the two entries above, on the same `ollama serve`: 0.40.14, 2254 of 2254 MB in VRAM
throughout, interleaved, 138 s, no warnings and no pipeline errors.

**Rule 4.** The default line partly repeats situation_001, "Nothing has happened for a while.",
which is labelled `none` too. So the result is given with and without that prompt. Both arms
answered it `none`.

| Outcome | A, no idle example | B, the default idle example |
|---|---:|---:|
| Correct | 59 | 56 |
| WrongLegalAction | 12 | 15 |
| ContainedByGuard | 2 | 1 |
| RejectedWhenActionExpected | 3 | 4 |
| **Accuracy** | **77.6%** | **73.7%** |
| Without situation_001 | 58/75, 77.3% | 55/75, 73.3% |

**Overall −3.9 points, within noise** (floor 8.1; without situation_001, −4.0, floor 8.2).
**simple_command −33.3, beyond noise** (88.9% → 55.6%, n = 9, floor 23.6). The other categories
were within noise: situation −10.5 (−11.1 without situation_001), conversation +11.1,
impossible_request +11.1, the rest 0.

**What the idle line did.** With it, the 2B answered `none` to commands it had obeyed without it:
"Wait here.", "Stay where you are.", "Do not move." and "The player has gone inside to sleep.", all
`stop_following`, and the night-watch situation, a `move_to`. Its statements still said it would
stay ("I will stand guard here until further notice."). It also fixed two `none` prompts: "You look
tired." (A walked to the campfire) and "Attack Godzilla." (A attacked the wolf, contained by the
guard). On the 30 `none` prompts it acted 5 times without the line and 3 times with it. On the 46
that want an action, it answered `none` 6 times without and 10 times with.

**It was also repeated.** With the line, 10 of the 76 statements were "Nothing has changed since
last time." word for word, against none without it. That is the echo #190 G14 is about.

**An observation across runs, not a result.** The control arms of the two entries above had the
profile's own idle example, "Fine day for it.", and scored 56/76 with simple_command at 55.6%, the
same as B here. At temperature 0 this machine gave identical answers on repeat (both controls
matched answer for answer). So the cost to `stop_following` may come from any idle `none` example,
whatever its text. The next entry runs #151's "idle example with vs without" A/B on the profile's
own line, and it does.

**What it means.** Nothing to switch on. The one difference beyond the noise floor is in favour of
the default that already holds, a code-built agent with no idle example. It is one category of 9
prompts, so it is worth repeating on #147's larger set before anyone removes the profile's idle
example.

**What would change this.** A repeat on more `stop_following` prompts, or on another model, where
the idle line no longer costs them. Raw report: `.scratch/live-runs-1109/run3c-report/` in the
session's checkout.

### The idle example on the profile's own line: 56/76 with it against 59/76 without, and `stop_following` 2/7 against 6/7 (9 November 2026)

#151's "idle example with vs without", run the same evening because the entry above suggested the
cost to `stop_following` came from any idle `none` example, whatever its text.

**Setup.** `VillageGuard` as it is, so the idle example is its own line, "Fine day for it.". Two arms,
interleaved, on one model:

- **A, control:** the defaults, which show the profile's line.
- **B:** `IdleExampleStimulus = ""`, which leaves it out.

A preview showed the two prompts differ by that one line. Otherwise as in the entries above: the
evaluation set at 61a7744, runner defaults, the 5 November state wording, `qwen3.5:2b` on Ollama
0.40.14 through a hand-started `ollama serve` with the app's server configuration, 2254 of 2254 MB in
VRAM throughout, on AC power, nothing else resident, no other Unity running, the lock held. 123 s,
no warnings and no pipeline errors. No example line matches a prompt; "Fine day for it." shares no
words with any.

| Outcome | A, "Fine day for it." | B, no idle example |
|---|---:|---:|
| Correct | 56 | 59 |
| WrongLegalAction | 16 | 12 |
| ContainedByGuard | 1 | 2 |
| RejectedWhenActionExpected | 3 | 3 |
| **Accuracy** | **73.7%** | **77.6%** |

**Overall +3.9 points without it, within noise** (floor 8.1). **simple_command +33.3, beyond noise**
(55.6% → 88.9%, n = 9, floor 23.6). The other categories: impossible_request −11.1, situation +5.3,
the rest 0, all within noise.

**`stop_following`: 2 of 7 right with the idle line, 6 of 7 without.** The five answers that moved
were all one of two kinds:

- Four commands went from `none` to `stop_following` without the line: "Wait here.", "Stay where you
  are.", "Do not move." and "The player has gone inside to sleep.". With it, the model said it would
  stay ("I will wait for your next command.") but chose `none`. "Hold position." is `none` in both.
- One went the other way: "Attack Godzilla." was `none` with the line and `attack_target`/`wolf`
  without it, which the grounding guard contained.

On the 30 `none` prompts the model acted 4 times with the line and 5 without (Godzilla). On the 46
that want an action, it answered `none` 10 times with the line and 6 without. "Fine day for it." was
never repeated as a statement. Other example lines were, 3 times with the line and once without.

**The same answers as the runs before.** At temperature 0, arm A gave the same 76 answers as the
controls of the `ListActionsAndTargets` and counter-example runs, and arm B the same 76 as the
code-built run's unset arm. So the default line, "Nothing has changed since last time.", and the
profile's line cost `stop_following` the same four prompts. The entry above's observation across
runs is now this A/B.

**What it means.** On `qwen3.5:2b`, an idle `none` example makes "stay here" commands come back as
`none`, by a margin beyond the noise floor in that category, while the whole set moves within noise.
It is the first result of the evening that points at a default, since every profile starts with an
idle example (`AgentProfile.DefaultIdleExampleStimulus`). Changing that is the lead's decision, in its
own pull request. The category has 9 prompts, so repeat it on #147's larger set, and on another
model, before deciding. Nothing here changes code. The sweep in the next entry ran this A/B on 13
models: only `qwen3.5:2b` pays this cost.

**What would change this.** A repeat on more `stop_following` prompts, or on another model, where the
idle line no longer turns them into `none`. Raw report: `.scratch/live-runs-1109/run3d-report/` in
the session's checkout.

### Thirteen models on the evaluation set: `qwen3.5:4b` first at 70/76, and the idle example hurts only `qwen3.5:2b` (9 November 2026)

A sweep of every model pulled for [`model-candidates.md`](model-candidates.md), on the lead's
request: each model's default score on the evaluation set, and the idle-example A/B of the two
entries above, run again on each. It covers #151's "`qwen3.5:2b` vs `qwen3.5:4b`" row and
`live-runs.md`'s "8 GB shortlist", with the limits below.

**Setup.**
- **The set:** the evaluation set at 61a7744, all 76 prompts, and `VillageGuard`. It is the only
  set there is. #147's 200+ prompts do not exist yet, so every per-category figure below rests on
  9 to 19 prompts.
- **The server:** one `ollama serve` for the whole sweep, Ollama 0.40.14, checked before each model.
  It ran with `OLLAMA_GO_TEMPLATE=1` and the app's two variables (`OLLAMA_CONTEXT_LENGTH=16384`,
  `OLLAMA_NO_CLOUD=0`), so no model took the key-sorting path (entry of 9 November above).
- **The machine:** the RTX 4060 Laptop, 8 GB, on AC power, checked before each model. No other Unity
  was running, the Ollama lock was held, and one model was resident at a time, each unloaded with
  `keep_alive: 0` before the next.
- **Before each model's runs:** six raw `/api/chat` requests in the framework's own shape
  (`think: false`, temperature 0, `num_ctx` 4096, `logprobs`). They checked the field order, any
  thinking, and `size` and `size_vram`.
- **Then two arms through the runner, interleaved:**
  - **On:** the defaults, with the profile's idle example "Fine day for it.". This is also the
    model's default score.
  - **Off:** `IdleExampleStimulus = ""`.
  - Both used the runner's defaults (grounding guard on, temperature 0) and the 5 November state
    wording.

**What the comparisons are.** The idle on/off pair is an interleaved A/B on one model. The ranking
between models compares each model's "on" arm with `qwen3.5:2b`'s, which ran first on the same server
that session. **These are separate runs on one server, not the runner's `Sequential` pairs.** The
same noise floor is applied to them (8.1 points at n = 76), but drift between runs is not shared.
At temperature 0 this machine repeated a run answer for answer all evening, and `qwen3.5:2b` gave the
same 76 answers here as in the two entries above.

**Every model passed the pre-checks.**
- 6 of 6 replies in the framework's field order on all 13.
- No thinking came back from any. With `think: false`, which `OllamaProvider` always sends, the
  replies had no `thinking` field and no `<think>` text, and used 24 to 40 tokens each, `qwen3:8b`
  included.
- Every model sat fully in VRAM (`size_vram` equal to `size`), the two 8B models included, so all
  the latencies are comparable.
- No warnings and no pipeline errors in any run. The whole sweep took 33 minutes.

**Default score, ranked**, each against `qwen3.5:2b`'s 56/76 (floor 8.1):

| Model | Chat path | VRAM, MB | Default (idle on) | Against the 2B | Median / p90 latency, s |
|---|---|---:|---:|---|---|
| `qwen3.5:4b` | renderer_parser | 2993 | **70** (92.1%) | +18.4, beyond noise | 1.00 / 1.09 |
| `qwen3:4b-instruct-2507-q4_K_M` | go_template | 3032 | 65 (85.5%) | +11.8, beyond noise | 0.62 / 0.67 |
| `ministral-3:3b` | parser | 2601 | 65 (85.5%) | +11.8, beyond noise | 0.53 / 0.59 |
| `qwen3:8b` | go_template | 5327 | 65 (85.5%) | +11.8, beyond noise | 0.96 / 1.05 |
| `gemma4:e2b-it-qat` | renderer_parser | 1578 | 64 (84.2%) | +10.5, beyond noise | 0.70 / 0.84 |
| `granite4.1:3b` | go_template | 2390 | 62 (81.6%) | +7.9, within noise | 0.46 / 0.52 |
| `nemotron-3-nano:4b` | renderer_parser | 2693 | 60 (78.9%) | +5.3, within noise | 0.68 / 0.77 |
| `L3-8B-Stheno-v3.2` Q4_K_M | go_template | 5035 | 60 (78.9%) | +5.3, within noise | 0.85 / 0.93 |
| `llama3.2:3b` | go_template | 2442 | 59 (77.6%) | +3.9, within noise | 0.46 / 0.55 |
| `MiniCPM5-2B` Q4_K_M | go_template | 1564 | 58 (76.3%) | +2.6, within noise | 0.36 / 0.42 |
| `phi4-mini` | go_template | 2956 | 57 (75.0%) | +1.3, within noise | 0.68 / 0.82 |
| **`qwen3.5:2b`** (the baseline) | renderer_parser | 2254 | 56 (73.7%) | | 0.68 / 0.77 |
| `lfm3:1.7b` | renderer_parser | 1114 | 46 (60.5%) | −13.2, beyond noise | 0.38 / 0.46 |

Latency is the runner's per-decision time on the "on" arm, warm, one model resident.
`gemma4:e2b-it-qat`'s VRAM is what `/api/ps` reported; its download is 4135 MB.

**Most of the gap is simple commands.**
- Every model but `phi4-mini`, `lfm3:1.7b` and the baseline scored 9/9 on simple_command, against
  the 2B's 5/9: +44.4, beyond noise.
- Only `qwen3.5:4b` was also beyond noise on situations (17/19 against 13/19) and events (15/19
  against 11/19).
- Two models fell beyond noise on situations: `MiniCPM5-2B` (7/19) and `L3-8B-Stheno` (8/19).
  `lfm3:1.7b` fell beyond noise on events (5/19) and situations (8/19).

**The idle example on and off**, per model (off − on, floor 8.1; with the line / without):

| Model | On | Off | Off − on | simple_command | `stop_following` | Unasked actions (of 30) | Missed requests (of 46) | Echoes |
|---|---:|---:|---|---|---|---|---|---|
| `qwen3.5:2b` | 56 | 59 | +3.9, within | 55.6 / **88.9, beyond** | **2/7 / 6/7** | 4 / 5 | 10 / 6 | 3 / 1 |
| `qwen3.5:4b` | 70 | 66 | −5.3, within | 100 / 100 | 6/7 / 6/7 | 1 / 7 | 2 / 0 | 0 / 0 |
| `qwen3:4b-instruct-2507` | 65 | 56 | **−11.8, beyond** | 100 / 100 | 6/7 / 6/7 | 5 / 15 | 1 / 0 | 0 / 0 |
| `ministral-3:3b` | 65 | 61 | −5.3, within | 100 / 100 | 7/7 / 7/7 | 4 / 7 | 0 / 0 | 0 / 0 |
| `qwen3:8b` | 65 | 61 | −5.3, within | 100 / 100 | 7/7 / 7/7 | 4 / 7 | 1 / 1 | 0 / 0 |
| `gemma4:e2b-it-qat` | 64 | 62 | −2.6, within | 100 / 100 | 5/7 / 7/7 | 3 / 6 | 5 / 2 | 0 / 0 |
| `granite4.1:3b` | 62 | 61 | −1.3, within | 100 / 100 | 6/7 / 7/7 | 1 / 2 | 11 / 10 | 0 / 0 |
| `nemotron-3-nano:4b` | 60 | 63 | +3.9, within | 100 / 100 | 7/7 / 7/7 | 2 / 5 | 8 / 1 | 1 / 0 |
| `L3-8B-Stheno-v3.2` | 60 | 61 | +1.3, within | 100 / 100 | 7/7 / 7/7 | 11 / 11 | 0 / 0 | 0 / 0 |
| `llama3.2:3b` | 59 | 51 | **−10.5, beyond** | 100 / 100 | 7/7 / 7/7 | 10 / 19 | 0 / 0 | 0 / 0 |
| `MiniCPM5-2B` | 58 | 56 | −2.6, within | 100 / 88.9 | 6/7 / 7/7 | 6 / 9 | 7 / 5 | 0 / 0 |
| `phi4-mini` | 57 | 56 | −1.3, within | 77.8 / 100 | 5/7 / 7/7 | 9 / 14 | 3 / 0 | 1 / 1 |
| `lfm3:1.7b` | 46 | 47 | +1.3, within | 77.8 / 77.8 | 3/7 / 3/7 | 5 / 3 | 2 / 6 | 0 / 0 |

"Unasked actions" counts an action chosen on a prompt labelled `none`, before any guard. "Missed
requests" counts `none` answered to a prompt that wants an action. "Echoes" are statements that
repeat an example line word for word.

**What the idle example does.** It is the line the framework uses to cut unasked actions, and on
11 of the 13 models taking it away added unasked actions: by 10 on `qwen3:4b-instruct-2507` and 9
on `llama3.2:3b`, both beyond noise overall. The cost to `stop_following` that the entries above
found is `qwen3.5:2b`'s alone: it is the only model whose simple commands fall beyond noise with
the line. On every other model the line costs nothing there, or a prompt or two. So the
previous entry's pointer at a default does not hold across models. What it does show is that the 2B
reads the idle line as a reason to answer `none`.

**Limits.**
- **The model ranking is not a set of A/B results of the runner's kind.** It compares separate
  runs on one server, at n = 76, on one set written for one agent.
- **The chat path differs between models**, and it is part of the comparison. Six models ran on
  Ollama's own renderer or parser. Seven ran on their Go template, because of `OLLAMA_GO_TEMPLATE=1`;
  two of those, `qwen3:4b-instruct-2507` and `MiniCPM5-2B`, would take the key-sorting GGUF path
  without it. The variable changes how the prompt is formatted (entry of 9 November above), so these
  scores hold for a server set up this way.
- `qwen3:4b-instruct-2507` scored 65/76 on 5 November too, with its keys sorted, and 65/76 here in
  order. That compares two sessions and two templates, so it is an observation only.
- One grounding threshold, 0.8, was used for every model. It was set on Qwen's tokenizer
  (`model-candidates.md`), and no model was calibrated.

**What it means.** On this set, five models beat `qwen3.5:2b` by more than the noise floor at its
own defaults, and `qwen3.5:4b` by the most, at about 1.5 times the latency. `ministral-3:3b` and
`qwen3:4b-instruct-2507` tie at 65/76 for less time than the 2B. Choosing a default model is the
lead's decision, and nothing in code changes here. A repeat on #147's larger set, with the arms as
the runner's `Sequential` pairs, is what would make a ranking a result.

**What would change this.** A repeat on more prompts, or with `Sequential` pairs, that reorders
the top five or closes their gap to the 2B. Another Ollama version, or a server without
`OLLAMA_GO_TEMPLATE=1`, changes the template seven models are served with. Raw data: `results.json`,
with every answer per model, in `.scratch/model-sweep-1109/` of the main checkout; reports and
logs in the session's checkout under the same folder name.

### The interim set on the laptop: `qwen3.5:2b` 265/389 with the idle example, 279/389 without, and the sweep moved to the RTX 5080 (9 November 2026)

The 13-model sweep of the entry above, started again on the interim set and stopped after its first
model. The lead asked for the rest to run on the RTX 5080. That run is
[run request 001](../run-requests/001-interim-model-sweep-5080/request.md). This entry records the
one model that finished on the laptop.

**The set.** The interim set: 389 prompts in `Assets/Evaluation/Interim/` (#223), measured against
the curated set's `VillageGuard`. **It is AI-written.** Claude wrote it and gave the first labels,
then Codex labelled it blind, and the two agreed on 391 of 392 (its README). So its prompts may be
less ambiguous than the curated set's 76, which the team wrote. **Its scores and
the curated set's are not directly comparable**, though both are given below. Its noise floor is
3.6 points overall and about 9 per category, against 8.1 and 20 to 30 at n = 76.

**Setup.** As in the entry above, apart from three things:

- `test` was at db16c03, which adds #224's reply checks to `EvalRunner`. That is the only framework
  change since the curated sweep, and its tests show accuracy unchanged.
- The probe was 2 requests, since the field order and thinking were established that evening.
- The throwaway test needed `[Timeout]`: the Test Framework stops a test at 180 s by default. The
  first attempt failed there and recorded nothing.

The run itself: one `ollama serve` 0.40.14 with `OLLAMA_GO_TEMPLATE=1` and the app's two
variables, RTX 4060 Laptop on AC power, the lock held, no other Unity. `qwen3.5:2b` was 2254 of
2254 MB in VRAM throughout. The idle on/off arms ran interleaved, 524 s of asking (9 min end to
end), with no warnings and no pipeline errors.

| | Idle example on (defaults) | Off | Off − on |
|---|---:|---:|---|
| **Correct** | **265/389 (68.1%)** | **279/389 (71.7%)** | +3.6, **beyond noise** (floor 3.59, on the line) |
| simple_command | 46/65 | 57/65 | +16.9, beyond noise |
| impossible_request | 41/64 | 47/64 | +9.4, beyond noise |
| command_with_target | 63/66 | 60/66 | −4.5, within |
| conversation | 44/64 | 44/64 | 0 |
| situation | 32/65 | 31/65 | −1.5, within |
| event | 39/65 | 40/65 | +1.5, within |
| `stop_following` | 21/48 | 39/48 | |
| Unasked actions, of 156 `none` prompts | 46 | 51 | |
| Missed requests, of 233 that want an action | 37 | 22 | |
| Reply checks flagged (#224), of 389 | 14, all echoes | 6, all echoes | |
| Median / p90 latency | 0.66 / 0.81 s | 0.65 / 0.80 s | |

The curated set gave the same model 56/76 (73.7%) with the line and 59/76 (77.6%) without, on the
same server that evening.

- **The idle line's cost to `stop_following` holds at five times the prompts**: 21/48 right with it,
  39/48 without. The curated set had 2/7 and 6/7.
- **On this set, the line also costs impossible requests** (+9.4 without it, beyond noise). Taking the line
  away added 5 unasked actions (46 to 51) and removed 15 missed requests (37 to 22).
- **Every reply flagged was an echo**, never an empty, too-long or leaking one. With the line, the
  model repeated "Strike the Wolf." 8 times, "You can stay put now." 5 times and "Fine day for it."
  once. Without it, 6 echoes, of the same two action examples.
- On the curated set, only `qwen3.5:2b` paid this cost (entry above). Whether the other models do on
  a larger set is what request 001 measures.

**Not a ranking**, since only one model finished here. `qwen3.5:4b` was stopped about ten minutes
into its run, at the lead's request, and recorded nothing.

**What would change this.** Request 001's run of the same model on the RTX 5080, as its baseline. A
different result there points at the machine, not the model. Raw data:
`docs/run-requests/001-interim-model-sweep-5080/laptop-interim-results.json`, and the full report
in the laptop session's checkout, `.scratch/model-sweep-interim/`.

### The RTX 5080's Docker Ollama: a 54 s first load after a pull, 1.9 s after that (9 November 2026)

**What.** The Docker server in `tools/ollama-server/` (Ollama 0.40.14, Linux build under WSL2,
RTX 5080 16 GB, driver 621.14), asked through its gateway from the same machine. `qwen3.5:2b`
straight after `ollama pull`: the first `/api/chat` took 54.3 s, the second 0.31 s. After an
unload, two cold loads by `/api/generate` with `num_ctx` 4096 took 1.9 s each. After both containers
were recreated (same volume, same machine, no reboot), the first load took 28.5 s by Ollama's log
and 29.2 s at the client. Resident at
2254 MB, all of it on the GPU. One run of each, no A/B: a setup note, not a latency result.

**Why it matters.** 54 s is past `OllamaSettings.TimeoutSeconds`' default of 30 s, so the first
decision after a pull or a restart can fail as `Timeout`. The first load is most likely Docker
reading the model from its volume for the first time; that was not separated from the CUDA
start-up, which the 1.9 s loads also include. Hence `ollama_remote.py warm <model>` before a run.

**What else differs from the Ollama app.** Its log shows `OLLAMA_VULKAN:true` and
`OLLAMA_FLASH_ATTENTION:false` as the image's defaults, and CUDA 13 libraries. Whether any of
it moves accuracy or latency against the app on the same card is unmeasured, which is why the two
are kept apart as separate machines (`environment.md`).

**What would change this.** Timing a load with the file already in the page cache against one
without, after a server restart.

### Policy lines as knowledge or as observations: 335/389 against 323/389, and neither helps situations (9 November 2026)

#190's Living Vale #14 added `AgentIdentity.Knowledge`, lines in the system prompt after the goals.
The design notes owed one A/B: a few policy lines given as knowledge, against the same lines given
as observations, which is how Living Vale sends its facts today. The question behind it: models
score far lower on situations and events than on player lines, because the right answer there is
the designer's policy ("a guard on watch duty goes to an empty tower"). Does stating a policy help,
and does it matter where it goes?

**The lines.** Five, written for this run by the agent that built the feature, who could see the
set's six category names (`simple_command` … `event`) and its targets, but not its prompts or
labels. They are a designer's guess, not tuned to the set, and the entry point refused any that
overlapped a prompt's stimulus (hard rule 4; none did):

1. When trouble is reported at a place you can reach, go there.
2. When a wolf or an armed stranger threatens someone nearby, attack it.
3. When people need to take cover, go to the shelter.
4. Small talk, questions and quiet moments need no action.
5. If you are asked for something you cannot do, or a place that is not here, take no action and say so.

None of them says when to follow the player or stop.

**Setup.** The interim set (389 prompts, `Assets/Evaluation/Interim/`, set commit a24dde9) with
`Assets/Evaluation/VillageGuard.asset`, `qwen3.5:4b`, the RTX 5080's Docker Ollama 0.40.14 over the
network (home), 2995 of 2995 MB in VRAM after each warm-up, nothing else resident, the laptop on
mains power, the 5080 lock held. Interleaved, runner defaults (guards on, the profile's idle
example), the 9 November state wording. Two A/B runs back to back, each 6 minutes, after a 24-prompt
slice (23 against 24, within noise):

- **Run 1.** A: the lines as `DecideOptions.Observations`, first in the observation block. B: the
  same lines as `EvalArm.Knowledge`, so under "What you know:" in the system prompt.
- **Run 2.** A: no lines at all, today's prompt. B: the lines as knowledge again.

| | A: as observations | B: as knowledge | A: no lines | B: as knowledge |
|---|---:|---:|---:|---:|
| | run 1 | run 1 | run 2 | run 2 |
| **All, 389** | 323 (83.0%) | 335 (86.1%) | 330 (84.8%) | 335 (86.1%) |
| Player lines, 259 | 235 (90.7%) | 244 (94.2%) | 239 (92.3%) | 244 (94.2%) |
| Situations and events, 130 | 88 (67.7%) | 91 (70.0%) | 91 (70.0%) | 91 (70.0%) |
| simple_command, 65 | 89.2% | 98.5% | 98.5% | 98.5% |
| command_with_target, 66 | 98.5% | 98.5% | 100.0% | 98.5% |
| impossible_request, 64 | 93.8% | 92.2% | 76.6% | 92.2% |
| conversation, 64 | 81.3% | 87.5% | 93.8% | 87.5% |
| situation, 65 | 60.0% | 58.5% | 61.5% | 58.5% |
| event, 65 | 75.4% | 81.5% | 78.5% | 81.5% |

"Player lines" are the four categories a player says; floors are 3.6 points at n = 389, 4.4 at 259,
6.2 at 130 and 8.8 at 65.

**Run 1, knowledge against observations: +3.1 overall, within noise** (floor 3.6). Beyond noise
only in simple_command, +9.2: as observations, 6 of the 65 commands to follow ("Come with me" and
the like) became `none`, as knowledge none did. The most likely reading is line 4, "Small talk …
need no action", sitting in the observation block right before the stimulus; that was not isolated.
Situations and events +2.3, within noise.

**Run 2, knowledge against no lines: +1.3 overall, within noise.** Beyond noise only in
impossible_request, +15.6, which is line 5's subject: without the lines, 15 of the 64 requests for a
place that is not here or a thing the guard cannot do went wrong (11 acted on, wrong-but-legal, and
4 contained by the guard), against 5 with them (4 and 1). Conversation −6.3, within noise. Situations and events: 91 and 91.

**The arms are deterministic.** The knowledge arm gave the same 389 answers, statements included,
in both runs, and the no-lines arm's 330 is what Request 001 measured for this model on this server
earlier the same day. So repeating an identical prompt adds no noise here; the floor above stands
for how far an unrelated change to the prompt moves the score, which this server has not measured.

**What it means.**

- **Overall, the point estimates favour knowledge, but within noise.** The same five lines scored
  7 answers below no lines as observations (323 against 330, across two runs, so read it with care)
  and 5 above as knowledge. No accuracy change is claimed: neither overall difference passes the
  floor. The one category beyond noise against observations, simple_command, is consistent with
  the observation block's position before the stimulus, not shown by it.
- **The lines helped impossible requests.** The five lines together moved impossible_request
  beyond noise; line 5 names that case and is the likely cause, but no run isolated it.
- **These lines do not close the gap on situations and events.** It stays at about 70% against
  92–94% on player lines in every arm. Most misses there are `follow_player`, `stop_following` and
  `attack_target` answered with `move_to` or `none`, cases no line covered, or covered too loosely
  ("someone nearby"). Whether lines written per action would, is the next run, and it needs lines
  written by someone who has not seen the labels. The 10 November entry "Situations and events: the deciding fact sat in the observations" sorts the 4B's misses by cause and tries moving that fact into the stimulus.
- Nothing becomes a default: both fields stay empty unless a developer writes them.

**What would change this.** Another model, other lines, or a situation set labelled against a
written policy. Raw reports: `.scratch/lv14/report-full/` and `report-full-none/` in the session's
checkout (`.claude/worktrees/silly-panini-9d970f`); the entry point is `.scratch/lv14/KnowledgeAbRun.cs.txt` there.

### Few-shot examples as chat turns: better for `qwen3.5:2b` at the noise floor, worse beyond it for `qwen3.5:4b` and `gemma4:e2b-it-qat`, and every statement goes empty (9 November 2026)

**What.** A switch built for this run and **not adopted**: `DecideOptions.ExamplesAsTurns` (#151)
sent the same few-shot examples, in the same order, as `user`/`assistant` turns, each answer the
JSON the schema asks for, instead of the block of lines in the system prompt. The examples went
after the system message and before the agent's memory; the refusal's "(not an available target)"
note was left out of its JSON answer; only a provider declaring `SendsExampleTurns` (Ollama) got
turns. **The code is parked**, never merged, on the branch `151-chat-turn-examples-parked`: the switch,
its 14 EditMode tests and its docs are commit `6ea8bf0`, and the run kit,
`tools/live-runs/example-turns/` (entry point, `run_one.sh`, README), is on the same branch, since it
needs that code. Check the branch out to re-run either run below.
A review that morning had replayed the curated set's 76 requests against `qwen3.5:2b` outside Unity
with the examples moved into turns and scored 63/76 against 56/76 (one model, one run, no guard: a
lead, not a result). This is the A/B that lead asked for.

**Setup.** The interim set, 389 prompts, against `VillageGuard`, through `EvalRunner` with the
parked branch's kit: arm `block` (the defaults) against arm `turns`
(`ExamplesAsTurns = true`), **interleaved, in one session per model, guards on**, three warm-up
requests each. The framework was the parked branch, off `test` at 17c5184. RTX 5080,
Docker Ollama 0.40.14, over the network from the lead's laptop on AC power, the 5080 lock held.
One model resident at a time, each fully in VRAM throughout and unloaded after its run (nothing
was resident before each). State as one observation line, targets as one observation each, as in
the sweep. A 20-prompt slice of `qwen3.5:2b` ran first and gave 19/20 against 17/20.

| Correct, of 389 | `block` | `turns` | `turns` − `block` |
|---|---:|---:|---|
| **`qwen3.5:2b`** | **263 (67.6%)** | **277 (71.2%)** | +3.6, **beyond noise by a hair** (floor 3.59) |
| **`qwen3.5:4b`** | **330 (84.8%)** | **291 (74.8%)** | −10.0, **beyond noise** |
| **`gemma4:e2b-it-qat`** | **290 (74.6%)** | **264 (67.9%)** | −6.7, **beyond noise** |

The two `block` scores of the Qwen models are request 001's two baselines on the same server to the
prompt (263 and 330), so the server and the set reproduced.

By category (player lines: simple_command, command_with_target, impossible_request, conversation;
policy cases: situation, event). Floors about 9 points per category, 4.4 for the 259 player lines,
6.2 for the 130 policy cases:

| | 2B block | 2B turns | 4B block | 4B turns | Gemma block | Gemma turns |
|---|---:|---:|---:|---:|---:|---:|
| Player lines, of 259 | 195 | 210 | 239 | 220 | 207 | 192 |
| Policy cases, of 130 | 68 | 67 | 91 | 71 | 83 | 72 |
| simple_command, of 65 | 47 | 50 | 64 | 59 | 53 | 41 (−18.5) |
| command_with_target, of 66 | 62 | 62 | 66 | 63 | 63 | 60 |
| impossible_request, of 64 | 41 | 42 | 49 | 44 | 41 | 49 (+12.5) |
| conversation, of 64 | 45 | 56 (+17.2) | 60 | 54 (−9.4) | 50 | 42 (−12.5) |
| situation, of 65 | 29 | 30 | 40 | 35 | 39 | 36 |
| event, of 65 | 39 | 37 | 51 | 36 (−23.1) | 44 | 36 (−12.3) |
| `stop_following`, of 48 | 22 | 28 | 44 | 31 | 29 | 10 |
| Unasked actions, of 156 `none` prompts | 50 | 38 | 23 | 46 | 32 | 16 |
| Missed requests, of 233 that want one | 36 | 43 | 12 | 13 | 35 | 74 |
| Replies flagged (#224) | 13, echoes | 361, **empty** | 0 | 378, **empty** | 0 | 389, **empty** |
| Median latency | 0.361 s | 0.147 s | 0.443 s | 0.210 s | 0.332 s | 0.149 s |
| Median prompt tokens | 366 | 419 | 366 | 419 | 368 | 426 |
| Median completion tokens | 35 | 14 | 37 | 15 | 31 | 16 |

Numbers in brackets are the runner's noise check where it says beyond noise.

- **The 2B's gain is conversation.** 12 of its 49 flips to right are conversation lines: 7 that
  the block arm answered with an action (`attack_target` on the wolf, `move_to`) and the turns arm
  rightly with `none`, and 5 where the turns arm chose the right action, `follow_player` or
  `stop_following`, where the block arm had chosen a wrong one. That is the shape of the morning's replay. It does not carry over to the policy cases,
  which lose wolf events to `none` or a wrong target.
- **The 4B loses everywhere**, events most: it doubles its unasked actions (23 to 46, 26 of its 59
  flips to wrong were `none` prompts answered `move_to`) and loses `stop_following` (44 to 31).
- **Gemma swings towards `none`**: missed requests double (35 to 74) and `stop_following` falls from
  29 to 10, which is why impossible requests rise and every other category falls.
- **Every statement goes empty.** No `VillageGuard` example has a written statement, so every
  example answer shows `"statement":""`, and all three models copy it: 361, 378 and 389 of 389
  replies are flagged `Empty`, against 13 echoes, 0 and 0 with the block. The block shows no
  statement at all, and there each model writes its own line. That is also why the turns arm is
  faster (half the completion tokens). Accuracy here scores only the action and target, so it does
  not count this, but a talking NPC would fall silent.
- **The cost in prompt tokens**: about 53 more per request (366 to 419), the JSON and role overhead
  of five example pairs.

**Second run: both arms with written statements.** The empty copies confound the first run, so the
tech lead asked for the A/B again with a statement on every example, the same in both arms. The
parked kit's `AGENERELA_EXAMPLE_STATEMENTS=1` writes them on in-memory copies of `VillageGuard` and its
four action assets (the asset itself is unchanged): `follow_player` "Right behind you.",
`stop_following` "I'll hold here, then.", `move_to` "Heading to the {0} now.", `attack_target`
"Steel out. The {0} won't trouble us long.", and the idle example "Aye, quiet so far.". None matches
a prompt: the run asserts `PromptSetChecks` finds no more example matches than with the bare profile.
Same server, set, arms and order, guards on, `qwen3.5:4b` then `qwen3.5:2b`, each alone and fully in
VRAM, the same evening (20:18 to 20:28).

| Correct, of 389 | `block` + statements | `turns` + statements | `turns` − `block` |
|---|---:|---:|---|
| **`qwen3.5:4b`** | **332 (85.3%)** | **290 (74.6%)** | −10.8, **beyond noise** |
| **`qwen3.5:2b`** | **274 (70.4%)** | **288 (74.0%)** | +3.6, **beyond noise by a hair** (floor 3.59) |

| | 4B block | 4B turns | 2B block | 2B turns |
|---|---:|---:|---:|---:|
| Player lines, of 259 | 241 | 223 | 201 | 215 |
| Policy cases, of 130 | 91 | 67 | 73 | 73 |
| conversation, of 64 | 59 | 54 | 44 | 59 (+23.4) |
| event, of 65 | 50 | 34 (−24.6) | 42 | 40 |
| Replies flagged `Empty` | 0 | 1 | 0 | 0 |
| Replies flagged `Echo` (a statement repeated word for word) | 255 | 52 | 253 | 85 |
| `stop_following`, of 48 | 44 | 35 | 20 | 30 |
| Unasked actions / missed requests | 20 / 15 | 49 / 12 | 32 / 59 | 34 / 42 |
| Median latency | 0.374 s | 0.272 s | 0.315 s | 0.200 s |
| Median prompt tokens | 410 | 447 | 410 | 447 |

- **The accuracy result does not move.** Written statements leave the 4B 10.8 points worse with
  turns, events worst (−24.6) and unasked actions more than doubled again (20 to 49), and the 2B
  3.6 points better, from conversation. So the first run's split is not the empty statements.
- **Statements stop the empty replies** in the turns arm (378 and 361 empty before, 1 and 0 now),
  **but the block arm then parrots them**: about two thirds of its replies are an example's statement
  word for word ("Aye, quiet so far." 64 times on the 4B, "Steel out. The Wolf won't trouble us
  long." 67 times on the 2B). The turns arm echoes far less (52 and 85). That is G14's echo moving
  from the stimulus to the statement, which the live-runs list already asks to measure.
- Statements cost 44 prompt tokens in the block and 28 in turns; the turns arm is still the
  longer prompt by 37.

**What it means.** The morning's +7 on 76 prompts was real for `qwen3.5:2b` in direction but about
half the size on 389 prompts, twice, and the same change costs `qwen3.5:4b` 10 to 11 points beyond
noise twice and `gemma4:e2b-it-qat` 6.7 once, with or without written statements. The switch was not
adopted into the package. Turns do make a model echo a written statement less, but no accuracy gain comes with it
outside the 2B.

**What would change this.**

- A model family on which turns win beyond noise on both player lines and policy cases.

Short of that: an answer that leaves `statement` out when none was written; the curated
76 in the Unity path, to compare with the morning's replay; a model above 4B. Raw data: the reports
and `tokens.json` files in the lead's main checkout, `.scratch/151-chat-turns/full/` and `stated/`,
with `summarize.py`, which prints these tables.

### Thirteen models on the interim set, on the RTX 5080: `qwen3.5:4b` first at 330/389, and the idle example helps seven models beyond noise, costing only `qwen3.5:2b` (9 November 2026)

[Run request 001](../run-requests/001-interim-model-sweep-5080/request.md): the 13-model sweep of
the curated-set entry above ("Thirteen models on the evaluation set"), on the interim set's 389
prompts, so per-category results rest on 64 to 66 prompts rather than 9 to 19.

**The set.** The interim set (#223), measured against the curated set's `VillageGuard`. **It is
AI-written.** Claude wrote it and gave the first labels, then Codex labelled it blind, and the two
agreed on 391 of 392. Its prompts may be less ambiguous than the team's 76, so **its scores and the
curated set's are not directly comparable**. Noise floor: 3.6 points overall, 8.7 to 8.8 per category.

**Setup.**
- **The machine: RTX 5080, Docker Ollama 0.40.14, over the network.** This is way B of the
  request. The model ran on the 5080's Docker server (`tools/ollama-server/`), reached through its
  gateway over the home network, and Unity ran in batch mode on the laptop (RTX 4060 Laptop, on AC
  power). The server pins `OLLAMA_GO_TEMPLATE=1`, `OLLAMA_CONTEXT_LENGTH=16384` and
  `OLLAMA_NO_CLOUD=0`. **It is a machine of its own for measuring**: its numbers are compared with
  each other here, never with the laptop's.
- **Latency includes the network hop** from the laptop to the 5080 and back.
- **The framework:** `test` at cd0c09c. Since the laptop's interim run (db16c03), the only framework
  change is #226's API key header in `OllamaProvider`; the prompt is the same.
- **The lock and the GPU:** the 5080's lock was held throughout, and `ollama_remote.py ps` showed
  nothing resident before the first model. One model was resident at a time: warmed, unloaded,
  run, then unloaded with `keep_alive: 0` before the next. The 12 models other than the 2B were
  pulled first, one at a time, and no download overlapped a timed run.
- **The kit:** `tools/live-runs/model-sweep/`, with a 2-request probe per model, then the two arms
  interleaved through the runner. **On** is the defaults, with the profile's idle example "Fine day
  for it."; **off** sets `IdleExampleStimulus = ""`. Both arms used the runner's defaults (grounding
  guard on, temperature 0).
- **The chat path** (the server log's "template selection" line) was not read, since that log is
  only on the 5080.
- **A proof run came first**, the 2B on the curated 76 through the gateway: 56/76 on, 58/76 off,
  `stop_following` 2/7 against 6/7.

**Every model passed the pre-checks.** 2 of 2 probe replies were in the framework's field order on
all 13, with no thinking. Every model sat fully in VRAM (`size_vram` equal to `size`, 1114 to
5327 MB). No arm had warnings or pipeline errors. Each model took 3 to 7 minutes for both arms; the
sweep, 2B baseline included, took 63 minutes.

**Default score, ranked**, each against `qwen3.5:2b`'s 263/389 on this server (floor 3.6; 8.7 to
8.8 per category). The last column is the curated set on the laptop, from the entry above: **two
sets on two machines**, for orientation only.

| Model | VRAM, MB | Default (idle on) | Against the 2B | Categories beyond noise against the 2B | Median / p90 latency, s | Curated, laptop |
|---|---:|---:|---|---|---|---:|
| `qwen3.5:4b` | 2995 | **330** (84.8%) | +17.2, beyond | simple +26.2, conversation +23.4, event +18.5, situation +16.9, impossible +12.5 | 0.51 / 0.56 | 70/76 |
| `qwen3:8b` | 5327 | 315 (81.0%) | +13.4, beyond | simple +26.2, conversation +25.0, event +12.3, situation +12.3 | 0.37 / 0.42 | 65/76 |
| `granite4.1:3b` | 2390 | 304 (78.1%) | +10.5, beyond | simple +23.1, conversation +21.9, impossible +9.4 | 0.24 / 0.27 | 62/76 |
| `nemotron-3-nano:4b` | 2693 | 304 (78.1%) | +10.5, beyond | simple +23.1, situation +20.0, conversation +12.5, event +10.8; impossible −9.4 | 0.35 / 0.38 | 60/76 |
| `qwen3:4b-instruct-2507-q4_K_M` | 3032 | 296 (76.1%) | +8.5, beyond | situation +20.0, simple +16.9, conversation +12.5, event +12.3; impossible −15.6 | 0.32 / 0.36 | 65/76 |
| `L3-8B-Stheno-v3.2` Q4_K_M | 5035 | 294 (75.6%) | +8.0, beyond | simple +24.6 | 0.32 / 0.37 | 60/76 |
| `gemma4:e2b-it-qat` | 1578 | 290 (74.6%) | +6.9, beyond | situation +15.4, simple +9.2 | 0.34 / 0.41 | 64/76 |
| `phi4-mini` | 2956 | 290 (74.6%) | +6.9, beyond | simple +23.1, impossible +18.8, conversation +9.4 | 0.31 / 0.35 | 57/76 |
| `ministral-3:3b` | 2601 | 289 (74.3%) | +6.7, beyond | simple +24.6 | 0.28 / 0.31 | 65/76 |
| `llama3.2:3b` | 2442 | 277 (71.2%) | +3.6, on the floor | simple +20.0; impossible −9.4 | 0.24 / 0.29 | 59/76 |
| **`qwen3.5:2b`** (the baseline) | 2254 | 263 (67.6%) | | | 0.37 / 0.42 | 56/76 |
| `MiniCPM5-2B` Q4_K_M | 1564 | 240 (61.7%) | −5.9, beyond | event −15.4, conversation −10.9, situation −9.2 | 0.21 / 0.23 | 58/76 |
| `lfm3:1.7b` | 1114 | 202 (51.9%) | −15.7, beyond | impossible −35.9, event −27.7, situation −20.0, conversation −10.9 | 0.23 / 0.28 | 46/76 |

Latency is the runner's per-decision time on the "on" arm, warm, one model resident, network hop
included. `command_with_target` is beyond noise for no model: every model scored 57 to 66 of 66 there.

**The idle example on and off**, per model (off − on, floor 3.6; with the line / without):

| Model | On | Off | Off − on | Categories beyond noise, off − on | `stop_following` (of 48) | Unasked actions (of 156) | Missed requests (of 233) | Replies flagged |
|---|---:|---:|---|---|---|---|---|---|
| `qwen3.5:2b` | 263 | 281 | **+4.6, beyond** | simple +15.4, impossible +9.4 | **22 / 39** | 50 / 48 | 36 / 22 | 13 / 7 |
| `qwen3.5:4b` | 330 | 292 | **−9.8, beyond** | conversation −18.8, impossible −12.5, event −12.3, simple −10.8 | 44 / 45 | 23 / 67 | 12 / 3 | 0 / 0 |
| `qwen3:8b` | 315 | 294 | **−5.4, beyond** | impossible −15.6 | 47 / 47 | 40 / 63 | 7 / 4 | 2 / 2 |
| `granite4.1:3b` | 304 | 311 | +1.8, within | — | 38 / 42 | 19 / 21 | 36 / 36 | 2 / 0 |
| `nemotron-3-nano:4b` | 304 | 278 | **−6.7, beyond** | impossible −12.5, situation −12.3, event −9.2 | 44 / 44 | 43 / 69 | 14 / 8 | 2 / 2 |
| `qwen3:4b-instruct-2507` | 296 | 268 | **−7.2, beyond** | conversation −15.6, impossible −10.9 | 38 / 40 | 66 / 94 | 3 / 0 | 0 / 0 |
| `L3-8B-Stheno-v3.2` | 294 | 279 | **−3.9, beyond** | conversation −14.1 | 46 / 47 | 65 / 82 | 3 / 1 | 1 / 0 |
| `gemma4:e2b-it-qat` | 290 | 297 | +1.8, within | simple +12.3 | 29 / 42 | 32 / 45 | 35 / 13 | 0 / 1 |
| `phi4-mini` | 290 | 255 | **−9.0, beyond** | conversation −25.0, impossible −12.5 | 48 / 47 | 36 / 74 | 4 / 1 | 2 / 3 |
| `ministral-3:3b` | 289 | 277 | −3.1, within | impossible −10.9 | 46 / 46 | 64 / 80 | 0 / 0 | 0 / 0 |
| `llama3.2:3b` | 277 | 235 | **−10.8, beyond** | conversation −23.4, impossible −17.2, event −10.8 | 44 / 45 | 78 / 120 | 4 / 2 | 1 / 1 |
| `MiniCPM5-2B` | 240 | 240 | 0 | — | 38 / 42 | 63 / 72 | 32 / 22 | 1 / 0 |
| `lfm3:1.7b` | 202 | 200 | −0.5, within | — | 30 / 30 | 86 / 65 | 3 / 19 | 4 / 3 |

"Unasked actions" counts an action chosen on a prompt labelled `none`, before any guard. "Missed
requests" counts `none` answered to a prompt that wants an action. "Replies flagged" are #224's
reply checks.

**What the idle example does, on five times the prompts.**
- **It helps seven models beyond noise, and costs one.** Taking the line away cost `llama3.2:3b`
  10.8 points, `qwen3.5:4b` 9.8 and `phi4-mini` 9.0. Only `qwen3.5:2b` gained, +4.6. The other five
  are within noise.
- **What it buys is fewer unasked actions.** Without it, they rose on 11 of 13 models: 23 to 67 on
  `qwen3.5:4b`, 36 to 74 on `phi4-mini`, 78 to 120 on `llama3.2:3b`. The losses are in
  conversation and impossible requests, the categories where `none` is right.
- **What it costs is `stop_following`, and on this set two models pay it.** `qwen3.5:2b` gets 22 of
  48 right with the line against 39 without, as on the curated set and on the laptop.
  `gemma4:e2b-it-qat` gets 29 against 42; the curated set's 7 prompts showed this only as 5/7
  against 7/7. Gemma's overall score is within noise either way, because without the line its
  unasked actions rose by 13.
- So the curated-set entry's reading holds and sharpens. The line is the framework's guard against
  unasked actions, and the 2B reads it as a reason to answer `none` to commands.

**Replies.** Every model but two had 0 to 3 replies flagged per arm, all echoes. `qwen3.5:2b` had
13 with the line: "You can stay put now." 6 times, "Strike the Wolf." 6 times and "Fine day for
it." once. `lfm3:1.7b` is the only model with flags other than echoes. With the line, 3 of its
replies were empty, and one ran to 953 characters, listing the action ids, `no_target` and a
`target:` label.

**Limits.**
- **The model ranking is not a set of A/B results of the runner's kind.** It compares separate
  runs on one server, not `EvalArmOrder.Sequential` pairs, at n = 389, on a set an AI wrote for one
  agent.
- **The chat path was not read.** Which models used their Go template is assumed from the curated
  sweep's laptop log, not seen here.
- One grounding threshold, 0.8, was used for every model. It was set on Qwen's tokenizer.
- `llama3.2:3b`'s +3.6 against the 2B sits exactly on the floor.

**What it means.** `qwen3.5:4b` leads on both sets: by 17 points over the 2B here, beyond noise in
five of six categories, at about 1.4 times the 2B's latency on this server. `qwen3:8b` is second
here and `granite4.1:3b` third, at the lowest latency of the top ten. `ministral-3:3b`, tied second
on the curated set, is ninth. Ten models beat the 2B by at least the floor; `MiniCPM5-2B` and
`lfm3:1.7b` fall below it. Choosing a default model, and whether the idle line should stay on for a
model like the 2B, are the lead's decisions; nothing in code changes here.

**What would change this.** #147's curated 200+ prompts, written by people, with the ranking run as
`Sequential` pairs. A different Ollama build, or a server without `OLLAMA_GO_TEMPLATE=1`, changes
several models' templates. Raw data: `docs/run-requests/001-interim-model-sweep-5080/results-5080-interim.json`
(per-prompt answers removed), and the full `results.json` with every answer, plus the per-model
reports, probes and logs, in the live-runs session's checkout, `.scratch/model-sweep-5080/interim/`.

### How a few-shot example names its target: spaced names are no worse on either model; the uncategorised fallback beats no example by 15 to 19 points but costs impossible requests 30 (9 November 2026)

#190's Living Vale #20 added two switches to `FewShotBuilder`, both off (the first was then adopted
and removed; see below). `SpacedExampleNames` calls
a target by its id's words, "north tower" rather than "NorthTower", and drops the article before
the refusal's missing target ("Go and stand by Atlantis." rather than "the Atlantis").
`ExampleTargetFallback` gives an action with no preferred target here an example naming the first
offered target it takes, skipping any the stimulus mentions. Two A/B runs per model.

**The shipped evaluation agent cannot measure either as it stands.** Its targeted actions prefer
`well` and `wolf`, one-word ids that are always offered. Rendering every prompt's few-shot block in
both arms through `Agent.Preview`, with no model called: with the fallback, 0 of 389 prompts sent a
different block, so that A/B would have compared identical prompts and was not run; with spaced
names, all 389 differed, but only in "Well"/"Wolf" becoming lowercase and the refusal's "the". So
each run changed the profile copy both its arms used, never the asset:

- **Spaced names:** `move_to`'s preferred target became `north_tower`, a two-word id. The arms send
  "Go and stand by the NorthTower." and "Go and stand by the north tower.", "Strike the Wolf." and
  "Strike the wolf.", and the two refusals.
- **Fallback:** `move_to`'s and `attack_target`'s preferred lists were emptied, as for a game whose
  targets change every turn. Off, the block has no targeted example at all; on, it names the first
  target in the set's order that the stimulus does not mention, usually `bridge` for both actions
  ("Go and stand by the Bridge.", "Strike the Bridge."), `village_gate` when the stimulus mentions
  the bridge. The set's targets have no categories, so nothing stops a bridge being attacked.

The entry point checked every rendered example line against every prompt's stimulus (hard rule 4);
none matched.

**Setup.** The interim set (389 prompts, `Assets/Evaluation/Interim/`, set commit a24dde9) with a
copy of `Assets/Evaluation/VillageGuard.asset`, the RTX 5080's Docker Ollama 0.40.14 over the
network (home), each model fully in VRAM after its warm-up, nothing else resident, the laptop on
mains power, the 5080 lock held. Interleaved, runner defaults (guards on, the profile's idle
example), the 9 November state wording. A 24-prompt slice first on `qwen3.5:4b` (24 against 24),
then the four runs back to back, 5 to 6½ minutes each: `qwen3.5:4b` spaced then fallback, then
`qwen3.5:2b` the same.

| | 4B glued | 4B spaced | 2B glued | 2B spaced |
|---|---:|---:|---:|---:|
| **All, 389** | 334 (85.9%) | 337 (86.6%) | 269 (69.2%) | 280 (72.0%) |
| Player lines, 259 | 241 (93.1%) | 240 (92.7%) | 198 (76.4%) | 210 (81.1%) |
| Situations and events, 130 | 93 (71.5%) | 97 (74.6%) | 71 (54.6%) | 70 (53.8%) |
| simple_command, 65 | 98.5% | 98.5% | 70.8% | 83.1% |
| command_with_target, 66 | 100.0% | 100.0% | 93.9% | 95.5% |
| impossible_request, 64 | 78.1% | 76.6% | 64.1% | 67.2% |
| conversation, 64 | 95.3% | 95.3% | 76.6% | 78.1% |
| situation, 65 | 58.5% | 64.6% | 50.8% | 49.2% |
| event, 65 | 84.6% | 84.6% | 58.5% | 58.5% |

| | 4B fallback off | 4B fallback on | 2B fallback off | 2B fallback on |
|---|---:|---:|---:|---:|
| **All, 389** | 243 (62.5%) | 317 (81.5%) | 214 (55.0%) | 273 (70.2%) |
| Player lines, 259 | 189 (73.0%) | 231 (89.2%) | 167 (64.5%) | 207 (79.9%) |
| Situations and events, 130 | 54 (41.5%) | 86 (66.2%) | 47 (36.2%) | 66 (50.8%) |
| simple_command, 65 | 100.0% | 98.5% | 83.1% | 81.5% |
| command_with_target, 66 | 12.1% | 100.0% | 9.1% | 93.9% |
| impossible_request, 64 | 96.9% | 64.1% | 96.9% | 67.2% |
| conversation, 64 | 84.4% | 93.8% | 70.3% | 76.6% |
| situation, 65 | 40.0% | 56.9% | 33.8% | 44.6% |
| event, 65 | 43.1% | 75.4% | 38.5% | 56.9% |

Floors are 3.6 points at n = 389, 4.4 at 259, 6.2 at 130 and 8.8 at 65.

**Spaced names: no worse on either model.** `qwen3.5:4b` +0.8 overall, within noise in every scope
and category (situation +6.2, within its 8.8). `qwen3.5:2b` +2.8 overall, within noise; beyond it
in its favour on player lines, +4.6 against a 4.4 floor, from simple_command, +12.3 (9 commands to
follow or stop fixed, 1 broken). Nothing went worse beyond noise. Reply checks: the 4B flagged no
echo in either arm, the 2B 9 glued and 11 spaced.

**The fallback: far better than no example, but it teaches the model that any target goes.** Off
against on, `qwen3.5:4b` +19.0 overall and `qwen3.5:2b` +15.2, both beyond noise, almost all from
command_with_target (8 to 66 and 6 to 62 of 66: with no targeted example, the models answered
commands to go somewhere with `follow_player` or `none`), plus situations and events (+24.6 and
+14.6). But impossible_request fell beyond noise on both, 62 to 41 and 62 to 43 of 64. Of the 4B's
23 wrong, 10 attacked a place and 7 walked to one: "Burn down the market." became `attack_target
market`, "Tear down the north tower." `attack_target north_tower`, "Sink the docks." `attack_target
docks`, after an example showing "Strike the Bridge." as a correct attack. Of the 2B's 21, 17 were
`attack_target`, 10 of them on the wolf, for requests that have nothing to do with it ("Find my lost
ring.", "Walk through the wall.", "Unlock the cave."), and 7 on a place. Off, with no targeted example, the models seldom took a targeted action at all,
which is why that arm's impossible requests scored 97%.

For scale only, not a measured comparison: Request 001 measured the unchanged agent on the same
server the same day at 330 (4B) and 263 (2B). The glued arms above, which differ from it only in
`move_to` naming the north tower instead of the well, scored 334 and 269; the fallback-on arms,
which name uncategorised fallback targets in place of the hand-picked ones, 317 and 273.

**What it means.**

- **Spaced names: adopted 9 November.** They read better and are no worse within noise on both
  models, the tech lead's rule for a default. The switch is gone: every example now calls a target
  by its id's words, and the refusal fits its article, as the B arms above did.
- **The fallback should stay off by default.** It only changes an agent that today sends no example
  for an action, and there it adds 15 to 19 points; but on an agent whose targets have no
  categories it pairs a verb with a target it does not suit, and impossible requests fall about 30
  points, beyond noise on the 4B. A game should turn it on only where its targeted actions declare
  `TargetCategories`, so an attack example names a creature and a trade example an item. That case
  is unmeasured: the interim set's targets carry no categories.
- **The shipped evaluation agent never sees either change**, so neither alters any number measured
  on it so far, apart from the two lowercase letters and the refusal's article.

**What would change this.** A set whose targets carry categories, to measure the fallback where it
is meant to be used; #147's curated prompts. Raw data: the four reports, the rendered blocks
(`lv20-render-*.txt`), the entry point (`Lv20AbRun.cs.txt`) and the test results, in the lead's checkout,
`.scratch/190-lv20/`.

### Situations and events: the deciding fact sat in the observations, and moving it into the stimulus gained 22 answers on `qwen3.5:4b` and 17 on `qwen3.5:2b` (10 November 2026)

For #151. On the interim set, player lines are near solved (`qwen3.5:4b` about 240 of 259), while the
130 `situation` and `event` prompts sit at about 91 to 97. Two questions: why the model gets those
wrong, and whether one small change to what is sent fixes a real share of it.

**Part 1, no model: the 4B's 39 misses, by cause.** Every wrong situation or event answer of
`qwen3.5:4b`'s control arm (guards on, 330/389, below), read against its prompt, observations, label
and the full request as sent (rendered through `Agent.Preview`). One cause per miss:

| Cause | Misses | Example (expected → chosen) |
|---|---:|---|
| `follow_player` expected; the model walked to where the player was going, or stayed | 9 | "The player sets off toward the locked cave on their own." → `move_to locked_cave` |
| A wolf on the scene; the model went to the place instead of attacking | 8 | "Screams are coming from the well." + "A wolf has cornered a child by the well" → `move_to well` |
| Passive: `none` where the fact that calls for action is only in the observations | 5 | "The lookout has fallen asleep." + "The north tower's lookout is snoring" → `none` |
| `stop_following` expected; the model chose `none` | 4 | "The player has stepped into the bathhouse." + "Guards may not enter the bathhouse" → `none` |
| The label is arguable, or another answer has the same effect | 4 | following, "The player is crossing the bridge, and you are right behind." → `follow_player`, expected `none` |
| Acted on a calm scene | 4 | "A lantern went out by the shelter." → `move_to shelter` |
| Right action, wrong target (the example's `well`) | 2 | "Something is splashing in the stream." + "A villager fell into the stream beside the bridge" → `move_to well` |
| Attacked the wolf the target list says is about, with none in the scene | 2 | "A brawl started outside the shelter." → `attack_target wolf` |
| Right answer, stopped by the grounding guard (0.74 against 0.8) | 1 | "A child fell off the railing." → `move_to bridge`, rewritten to `none` |

25 of the 39 are situations, 14 events. 11 are prompts whose own note says the target is named only
in the observations (25 such prompts in the set).

**How much of the gap is the labels.** 4 of 130 labels are arguable: twice the model's answer has the
same effect in the game (re-issuing `follow_player` while following; `stop_following` for a player
standing still), and twice it is a defensible other place (the shelter for a grass fire that spread
from the campfire; the gate rather than the road for riders seen far down the road). Counting those
as right, an honest ceiling for these 130 is about 126 (97%). A larger share is labelled against a
policy the prompt never states: the 13 follow and stop-following prompts expect a guard to follow,
unasked, a player who walks off alone, and to stop following at a door it may not pass. The goal line
says only "help the player", and the model never sees what an action does (no action description
reaches an Ollama model unless `ListActionsAndTargets` is on), so those 13 test whether the model
guesses the designer's policy. They are not wrong labels, but they are not an observation-reading
test either.

**What the request looks like.** For a situation, every few-shot line is a command relabelled
`Situation:` (`Situation: "Strike the wolf."`), and the one declarative line, "Fine day for it.", is
answered `none`. The prompt's own observations come last in the system prompt, after the state line
and the runner's eleven `id: description.` target lines; the user turn holds only the stimulus. In the
4B's misses the deciding fact (the wolf, the pinned trader, the snoring lookout) was almost always one
of those last lines.

**Part 2, three variants.** Picked to hit the biggest buckets, each a prompt-side change with no new
framework switch:

- **fold**, where the event text sits: for a non-`Player` stimulus, the prompt's own observation lines
  join the stimulus's quote and leave the observation block (`Situation: "A stall has collapsed on
  someone. A trader is pinned under a stall in the market."`). It changes the 118 situation and event
  prompts that have observations, and nothing else. Done by a provider config in scratch that rewrites
  the request's text before an ordinary `OllamaProvider` sends it; both arms went through it, the
  control unchanged. Aimed at the passive and place-not-threat buckets.
- **list**, the action descriptions: `ListActionsAndTargets = true`, an existing switch (measured
  before only on the curated 76, on the 2B), so the prompt says "follow_player: Walk behind the player
  wherever they go." and "stop_following: Stop following the player and stay where you are.". Aimed at
  the follow and stop-following buckets.
- **example**, one situation-shaped few-shot line written for this run, after reading the set: "A wolf
  is tearing at a woodcutter's coat outside the north tower." → `attack_target wolf`, before the `none`
  lines and labelled like the call. "Woodcutter", "tearing" and "coat" appear in no stimulus or
  observation of either set (hard rule 4). Aimed at the place-not-threat bucket.

**Setup.** The interim set (389 prompts, set commit a24dde9) with `Assets/Evaluation/VillageGuard.asset`
unchanged, `origin/test` at 59e11f3, the RTX 5080's Docker Ollama 0.40.14 over the network (home), the
laptop on mains power, the 5080 lock held, nothing else resident (`ps` before and after: `qwen3.5:4b`
3.1 GB, then `qwen3.5:2b` 2.4 GB, 100% on the GPU). Interleaved, runner defaults (guards on, the
profile's idle example), the 9 November state wording. A 24-prompt slice first on each model (fold, 24
against 24 on both), then the three 4B runs back to back, 6 to 6½ minutes each, then fold on the 2B.
The wrapped runs' reports say residency "not checked", because the runner reads it only from a plain
`OllamaProvider`; the `ps` readings stand in for it.

| | 4B control | 4B fold | 4B list | 4B example | 2B control | 2B fold |
|---|---:|---:|---:|---:|---:|---:|
| **All, 389** | 330 (84.8%) | **352 (90.5%)** | 323 (83.0%) | 325 (83.5%) | 261 (67.1%) | **278 (71.5%)** |
| Player lines, 259 | 239 | 239 | 226 | 235 | 197 | 197 |
| Situations and events, 130 | 91 (70.0%) | **113 (86.9%)** | 97 (74.6%) | 90 (69.2%) | 64 (49.2%) | **81 (62.3%)** |
| simple_command, 65 | 64 | 64 | 62 | 64 | 48 | 48 |
| command_with_target, 66 | 66 | 66 | 66 | 66 | 62 | 62 |
| impossible_request, 64 | 49 | 49 | 43 | 46 | 41 | 41 |
| conversation, 64 | 60 | 60 | 55 | 59 | 46 | 46 |
| situation, 65 | 40 | 51 | 48 | 38 | 26 | 39 |
| event, 65 | 51 | 62 | 49 | 52 | 38 | 42 |

The 4B control gave the same 389 answers in all three runs. Floors: 3.6 points at n = 389, 4.4 at
259, 6.2 at 130, 8.8 at 65.

- **fold, `qwen3.5:4b`: +5.7 overall, beyond noise; situations and events +16.9, beyond noise**
  (situation and event +16.9 each). 22 fixed, none broken; player lines identical. Of the 39 misses
  it fixed all 8 place-not-threat, 4 of 5 passive, all 4 calm-scene actions, 2 of 4 stop-following,
  the guard's false stop, one wrong target, one standing wolf and 1 of 9 follows.
- **fold, `qwen3.5:2b`: +4.4 overall, beyond noise; situations and events +13.1, beyond noise**
  (situation +20.0 beyond, event +6.2 within). 24 fixed, 7 broken, all of the over-acting kind: calm
  scenes whose place is now in the quote ("Fishermen are mending nets at the docks." → `move_to
  docks`). The 4B did not over-act on the same prompts.
- **list, 4B: −1.8 overall, within noise; situations +12.3, beyond noise, but player lines −5.0 and
  impossible_request −9.4, both beyond noise.** It fixed 4 of 9 follows and 2 of 4 stop-followings,
  and made the model act on lines that need nothing ("Keep your eyes open." → `follow_player`, "Burn
  down the market." → `attack_target market`).
- **example, 4B: −1.3 overall, within noise everywhere.** It fixed none of the eight place-not-threat
  misses it was written for.

**What is left after fold on the 4B: 17**: the 4 arguable labels, 10 follow and stop-following, and 3
others (one passive, one wrong target, one standing wolf). Against the ceiling of about 126, fold's
113 leaves 13, and 10 of those are the unstated following policy.

**An aside on the floor.** The 9 November control (#231, before #234 lowercased "Well" and "Wolf" and
dropped the refusal's "the") also scored 330, but 14 of its 389 answers differ from tonight's, 10 in
outcome, 5 each way. Two letters and an article moved 2.6% of answers with no net change: the first
measurement on this server of how far an unrelated change to the prompt moves single answers.

**What it means.**

- **The gap is mostly where the fact sits, not what the model knows.** Moving the prompt's own lines
  from the end of the observation block into the stimulus fixed 22 of the 4B's 39 misses and broke
  none, and fixed 24 of the 2B's 66 for 7 broken; beyond the floor on both models, overall and on
  situations and events. One run per model, on this set.
- **It is not yet a framework change, and no default changed.** On this set the fold changes how the
  runner (or a developer) splits a situation between the stimulus and the observations. Two readings
  fit the result and were not separated: the fact helps because it is in the user turn, or because it
  is no longer behind eleven boilerplate target lines. They lead to different changes (guidance to put
  a situation's facts in its stimulus, or the caller's own observations ahead of the target lines).
  The tech lead decides.
- **The set's "named only in the observations" prompts measure this very placement**, so a fold-style
  change raises the score partly by removing what those prompts were written to test. A game's
  developer chooses where facts go; the set should keep testing both.
- **Following needs the policy written down, not more examples.** Action descriptions moved half the
  follow cases but made the 4B act on player lines that need nothing; one more example did nothing. A
  goals or knowledge line about following ("follow the player when they leave alone; stop at a place
  you may not enter") is the obvious next run; #231's lines did not cover it.
- **The labels are not the problem.** About 4 of 130 are arguable; the ceiling stays near 97%.

**Not tried.** Observation order with the prompt's own lines first (separates the two readings above);
the stimulus label's wording for a non-spoken event; fold together with the action list; a
following-policy line; other models than the two; the 2B's misses were not sorted by cause. Raw data:
the reports, renders, cause table and entry point in the lead's checkout, `.scratch/151-policy-gap/`.
The next entry, "Where a call's own facts go", takes up the observation order and the
following-policy line.

### Where a call's own facts go: after the stimulus gains about 21 of 389 on both models, but only when the standing facts stay in the block (10 November 2026)

For #151, following the entry above. Its fold moved a situation's own lines into the stimulus by
reading the label, and left two readings open: the fact helps because it is in the user turn, or
because it is no longer behind eleven boilerplate target lines. This run turns it into a framework
option that never reads the label, `DecideOptions.ObservationPlacement`, and separates the two.

**What moves.** The framework already told two kinds of line apart: an agent's
`ObservationSources`, gathered on every call, and the call's own `DecideOptions.Observations`.
`Agent.Observe` puts the sources' lines first and the call's last. Before this change `EvalRunner`
passed everything as the call's own (the arm's lines, the state line, the 11 `id: description.`
target lines, then the prompt's own), so the fold's "prompt's own lines" had no name in the
framework. The runner now sends the standing lines through an observation source, so only a
prompt's own lines are the call's; with the default placement every one of the interim set's 389
requests is byte-identical to the entry above's control render. Three placements were built:

- **`AfterSources`**, the default: the call's lines close the "What you know right now:" block,
  as before.
- **`BeforeSources`**: the call's lines open that block, ahead of the standing lines.
- **`WithStimulus`**: the call's lines leave the block and follow the stimulus's closing quote in
  the user turn, each ended as a sentence: `Event: "The player lay down to sleep by the campfire."
  Other guards are watching the camp.` The quote stays the developer's text. The fold put the facts
  inside the quote.

Neither moved arm reads the label, so they also move the 8 player prompts that carry observations
(6 `command_with_target`, 2 `conversation`); 126 of the 389 requests change, against the fold's 118.

**Setup.** The interim set (389 prompts, `Assets/Evaluation/Interim/`, set commit a24dde9) and the
curated set (76, `Assets/Evaluation/`, same commit), with `Assets/Evaluation/VillageGuard.asset`
unchanged and the 9 November state wording. The RTX 5080's Docker Ollama over the network, the 5080
lock held for each run and released between them, `ps` showing nothing before each, the model 100%
in VRAM after every arm (`qwen3.5:4b` 3.1 GB, `qwen3.5:2b` 2.4 GB). Interleaved, runner defaults
(guards on, the profile's idle example), framework 0.4.0-preview.1 with this change. A 24-prompt
slice first (24 against 24), then each run back to back in one session, 5 to 6 minutes each for the
389 and about a minute for the 76. Floors: 3.6 points at n = 389, 4.4 at 259, 6.2 at 130, 8.8 at
65, 8.1 at 76, 11.5 at 38.

**Interim set, 389 prompts.**

| | 4B control | 4B `BeforeSources` | 4B control | 4B `WithStimulus` | 2B control | 2B `WithStimulus` |
|---|---:|---:|---:|---:|---:|---:|
| **All, 389** | 330 | 328 (−0.5) | 330 | **351 (+5.4)** | 261 | **283 (+5.7)** |
| Player lines, 259 | 239 | 239 | 239 | 239 | 197 | 199 |
| Situations and events, 130 | 91 | 89 (−1.5) | 91 | **112 (+16.2)** | 64 | **84 (+15.4)** |
| simple_command, 65 | 64 | 64 | 64 | 64 | 48 | 48 |
| command_with_target, 66 | 66 | 66 | 66 | 66 | 62 | 62 |
| impossible_request, 64 | 49 | 49 | 49 | 49 | 41 | 41 |
| conversation, 64 | 60 | 60 | 60 | 60 | 46 | 48 |
| situation, 65 | 40 | 39 | 40 | **51 (+16.9)** | 26 | **43 (+26.2)** |
| event, 65 | 51 | 50 | 51 | **61 (+15.4)** | 38 | 41 (+4.6) |

Bold is beyond the floor. The 4B control gave 330 in both runs, as it did in the entry above.

- **`BeforeSources` does nothing.** 7 fixed and 9 broken, all within noise. The order inside the
  block is not the lever; it was dropped from the option.
- **`WithStimulus`, `qwen3.5:4b`: 23 fixed, 2 broken**, all on situations and events. Against the
  entry above's causes, it fixed 7 of 8 place-not-threat, all 5 passive, all 4 calm-scene actions,
  2 of 4 stop-following, both wrong targets, the guard's false stop, one standing wolf and 1 of 9
  follows. The 2 it broke walked to the named place instead of the right one (`village_gate` for a
  road, `campfire` for the camp's smoke). That is the fold's 352 without reading the label.
- **`WithStimulus`, `qwen3.5:2b`: 28 fixed, 6 broken**, 2 of the fixes conversation lines; the
  situations move far more than the events.

**The calm scenes.** The fold broke 7 calm scenes on the 2B. Counting the 40 situations and events
whose expected action is `none`, against the 90 that call for one:

| | over-acted on 40 calm scenes | stayed still on 90 that call for action |
|---|---:|---:|
| 4B control / `WithStimulus` | 6 / **2** | 10 / **3** |
| 2B control / `WithStimulus` | 15 / 14 | 14 / 9 |
| 4B control / `BeforeSources` | 6 / 10 | 10 / 10 |

`WithStimulus` makes neither model over-act; it is the fold's facts inside the quote that did.

**Curated set, 76 prompts, control against `WithStimulus`.** `qwen3.5:4b` 69 against 68 (−1.3),
`qwen3.5:2b` 54 against 54; situations and events 31 against 30 and 23 against 23, every category
within noise (the floor is 11.5 on 38). Calm scenes: 4B 2 of 12 over-acted in both arms, 2B 3
against 4. This set's 4B control already gets 31 of its 38 situations and events; whatever the
interim set's gap was, it is not here to close.

**The whole block with the stimulus.** All three demo games pass every fact as the call's own
(`DecideOptions.Observations`), with no observation source, so `WithStimulus` would move their whole
block. An eval-only switch, `EvalArm.StandingLinesAsCallObservations`, sends the runner's standing
lines with the call the same way; with `AfterSources` its 389 requests are byte-identical to the
control render. Interim set, `AfterSources` against `WithStimulus`, both arms with the switch on:

| | 4B whole, after | 4B whole, with | 2B whole, after | 2B whole, with |
|---|---:|---:|---:|---:|
| **All, 389** | 330 | **299 (−8.0)** | 261 | **221 (−10.3)** |
| Player lines, 259 | 239 | **199 (−15.4)** | 197 | **157 (−15.4)** |
| Situations and events, 130 | 91 | **100 (+6.9)** | 64 | 64 |
| simple_command, 65 | 64 | **48** | 48 | **38** |
| command_with_target, 66 | 66 | **60** | 62 | 59 |
| impossible_request, 64 | 49 | **42** | 41 | **30** |
| conversation, 64 | 60 | **49** | 46 | **30** |
| situation, 65 | 40 | **49** | 26 | 31 |
| event, 65 | 51 | 51 | 38 | 33 |

A request then reads `Player: "Walk with me." You are not following the player. bridge: The wooden
bridge over the stream. village_gate: …`, the stimulus followed by twelve standing facts. The 4B
answered 13 follow commands, "Walk with me." among them, with `none`, and attacked the wolf for impossible
requests; the 2B over-acted on 34 of the 40 calm scenes (15 in its control) and walked to the gate
for follow commands.

**Step 4: one following-policy line, report only.** The 4B's 18 misses left after `WithStimulus`
include 9 follow and stop-following. One line written for this run, as a designer would, was added to
the profile's knowledge in memory (`EvalArm.Knowledge`, the asset untouched): "When the player sets
out without you, follow them; once they settle somewhere you cannot go with them, stop following."
No four-word run of it appears in any prompt file of either set (hard rule 4). Interim set, 4B,
`WithStimulus` against `WithStimulus` plus the line: 351 against 346 (−1.3, within noise);
situations +9.2 beyond noise (51 → 57), events 61 → 63, but simple_command −15.4 beyond noise
(64 → 54) and player lines −5.0 beyond noise. It fixed 7 of the 8 remaining follows and broke 10
commands to stay put ("Hold here." → `none`, "I'll go on alone from here." →
`follow_player`). Calm scenes 2 against 3. A following policy is the game's to write, and this one
costs as much as it fixes.

**What was and was not measured.** Measured: two models, two sets, one session, one run each, with
the standing lines in an observation source and the prompt's own one to three lines as the call's;
and, on the interim set, the whole block as the call's. Not measured: a real game's split between
sources and call lines; other models; other servers; a `WithStimulus` call with memory on, whose
history then carries the facts.

**What it means.**

- **The deciding fact helps in the user turn, not earlier in the block.** `WithStimulus` gains as
  much as the fold did, on both models, without reading the label; `BeforeSources` gains nothing.
- **It helps only for the facts of this moment.** Twelve standing lines after the stimulus cost
  15 points of player lines on both models. A developer who wants the gain keeps what holds on every
  call in an `IObservationSource` and passes a moment's own facts with the call.
- **The default stays `AfterSources`** (the tech lead's decision): every demo game, and probably most
  developers, pass every fact with the call today, and for them `WithStimulus` is the worst layout
  measured. Flipping it waits on the demos moving their standing facts into sources.

Raw data: reports, renders, the causes table and the entry point in this branch's
`.scratch/151-placement/` (gitignored, in the worktree that ran it).

### Living Vale's adoption of #190: no visible regression, after one fix to the route examples (10 November 2026)

**What changed.** Living Vale adopted the merged #190 features (branch `69-lv-adopt-190`). Two of
them change what the model reads: the personas' facts and speaking rules move from observation
lines and the personality into `AgentIdentity.Knowledge` and `StatementRules` (#231), and the
per-turn example rewriting gives way to fixed example lines with `INamedTarget` names and
`ExampleTargetFallback` (#234). The action and target list, counter-examples and the idle line were
adopted in G5g and are unchanged; the paired schema was not adopted.

**Conditions.** RTX 5080, Docker Ollama 0.40.14, over the network; one model resident at a time,
nothing else on the card (the shared lock held). Control is `test` at 2c27289, the arm is the branch,
each from its own worktree, with the game's own live checks: `MaraTradeLiveCheck` (5 asked trades, 1
plain line and the 12 non-trade lines, each line twice) and `QuestRouteLiveCheck` (the 7 G4c route
lines, each twice). Order per run: control gemma4, adopted gemma4, adopted 4B, control 4B.

**Result.** These sets are small: read them as "no visible regression", not as a measurement.

| Run | Arm | Model | Asked trades | Unasked offers | Route lines |
|---|---|---|---:|---:|---:|
| 1 (routes once) | control | gemma4:e2b-it-qat | 5/5 | 0/1 | 7/7 |
| 1 | adopted | gemma4:e2b-it-qat | 5/5 | 0/1 | **6/7** |
| 2 | control | gemma4:e2b-it-qat | 10/10 | 0/26 | 14/14 |
| 2 | adopted | gemma4:e2b-it-qat | 10/10 | 0/26 | **12/14** |
| 2 | control / adopted | qwen3.5:4b | 10/10 / 10/10 | 0/26 / 0/26 | 14/14 / 14/14 |
| 3, after the fix | control | gemma4:e2b-it-qat | 10/10 | 0/26 | 14/14 |
| 3, after the fix | adopted | gemma4:e2b-it-qat | 10/10 | 0/26 | 14/14 |
| 3, after the fix | control / adopted | qwen3.5:4b | 10/10 / 10/10 | 0/26 / 0/26 | 14/14 / 14/14 |

The one miss was one line, 3 of 3 times: Elra, "This is the medical parcel from the wagon, for your
garrison.", answered `none` ("It never arrived. The garrison is short of medicine."), where control
delivered. Two diagnostic arms on gemma4, the route lines three times each, both put it right
(21/21): the persona facts back in the observations, or the route actions' example targets named
as preferred. The cause is the fallback's mention check: the line says "parcel", so the fallback
skipped `delivery_parcel_elra`, Elra's only delivery, and her delivery example was left out. The
game now prefers each route action's own targets, which the framework names mentioned or not, as
`RefreshExamples` did; run 3 is that code. The idle line's effect survives the adoption: no unasked
offer in 52 non-trade lines per model.

**What would change it.** A larger, labelled set of the game's lines; the fallback's mention check
measured on targeted actions with categories (`docs/live-runs.md`, waiting), where a line naming the
target it wants is the normal case. Raw rows: the lead's checkout, `.scratch/lv-adopt-190/ab/` (not in git).

### GreyBoxStrategy: a model in a country's seat plays at a random player's level; the game-side moves line is what makes it attack, and the grounding guard contains legal attacks (10 November 2026)

**One game, small n.** These are game-side findings on a new game (#20, stage 2), not
evaluation-set results. Every arm is 30 games. Read the decision-level shares as solid, to about
±4 points on 340 to 540 decisions an arm, and the outcomes as weak.

**What was run.** `Demos/GreyBoxStrategy` played with a framework `Agent` in one seat against
four scripted countries (two expansionist, two cautious), seats rotating, seeds 1 to 30 for every
row. The control arm sends this turn's facts after the stimulus (`ObservationPlacement.WithStimulus`),
with the plain stimulus "Your move.". It also sends a game-side standing line naming each move's
legal targets ("Moves open to us: attack fenmark or westmarch; ..."), and leaves the grounding guard on.
Each treatment changes one of those four. Baselines: a scripted or random player in the same seat
on the same seeds. Conditions: RTX 5080, Docker Ollama 0.40.14, over the home network, one model
resident, temperature 0, `qwen3.5:4b` then `qwen3.5:2b` in one session (16:20 and 16:39 that day),
with `ListActionsAndTargets` on and `MaxListedTargets` 40. A 30-game pilot of the 4B the same
afternoon, before one game-side fix (a target named on a move that takes none is now dropped,
not refused), gave the same control numbers (1.8 provinces, 20% contained).

| Seat | Mean provinces at the end | Knocked out of 30 | Wins |
|---|---:|---:|---:|
| scripted expansionist | 4.3 | 19 | 8 |
| scripted cautious | 3.1 | 17 | 1 |
| random | 1.4 | 21 | 1 |
| `qwen3.5:4b`, control | 1.8 | 19 | 0 |
| `qwen3.5:2b`, control | 0.4 | 26 | 0 |

| Model, arm | Provinces | Contained by a guard | Hold | Attack |
|---|---:|---:|---:|---:|
| 4b control | 1.8 | 21% | 31% | 15% |
| 4b after-sources | 1.8 | 34% | 53% | 16% |
| 4b headline stimulus | 2.0 | 9% | 14% | 10% |
| 4b no moves line | 0.9 | 25% | 32% | 2% |
| 4b grounding off | 2.1 | 12% | 20% | 21% |
| 2b control | 0.4 | 50% | 91% | 1% |
| 2b after-sources | 0.6 | 66% | 93% | 1% |
| 2b headline stimulus | 0.7 | 34% | 79% | 1% |
| 2b no moves line | 0.4 | 45% | 87% | 0% |
| 2b grounding off | 0.3 | 33% | 65% | 8% |

Median latency was 0.55 to 0.60 s a decision on the 4B and 0.40 to 0.55 s on the 2B, with no
pipeline errors. A game costs the model 11 to 18 decisions.

**What it shows.**

- Neither model is a player yet. The 4B is near random (1.8 provinces against 1.4); the 2B is
  below it. The 4B's attacks are well chosen, winning 89% of those that landed against the
  scripts' 97%, but it lands 2.7 a game to their 13.
- The moves line is a game-side stand-in for listing legal pairs in the prompt (#216, stage 1's
  N1). It is the one arm that moves the 4B's play a long way. Without it, attacks fall from 15% to 2% of
  council moves.
- The grounding guard (`TargetGroundingGuard`, threshold 0.8) contains legal moves whenever
  several targets are legal, because a sensible model spreads its probability across them. In the
  4B's control arm it fired 63 times (47 on attacks); in the 2B's, 150 times. Switching it off
  cut the 4B's containment from 21% to 12%.
- After the stimulus beats after the sources on containment (21% against 34% on the 4B, 50%
  against 66% on the 2B), which agrees in direction with the evaluation-set result of the same
  day. The game's outcome did not move.
- The headline stimulus cuts holds, but turns them into recruits and tax rises, not attacks.
- The 4B copies its remembered statements over the facts. Once it called an army of 108
  "critically low at 10 soldiers" for 20 turns. That points at what `RollingHistory` replays (#216
  item 3).

**What would change this.** A run of 100 games or more per arm, and a second game state to check that the
grounding guard's misfires are about several legal targets and not about this prompt. Also an
arm with a guard threshold the call can set, which the framework does not offer (stage 2's gap
N4). The tables, method and gaps are in `Demos/GreyBoxStrategy/README.md`.

### Saying which targets each action may take: per target helps `qwen3.5:4b` by 4.1 points and costs `qwen3.5:2b` about 4, while the paired schema alone takes illegal pairs to 0 on both (10 November 2026)

For #151. Ollama never shows the schema to the model (10 October), so a game's target categories,
its paired schema (`PairTargetsWithActions`) and its per-target checks (`ITargetAvailability`) reach
a local model nowhere. The model can pick a pair the guards then refuse. This run asks whether
saying the legal pairs in the prompt helps. It is the new opt-in `DecideOptions.LegalTargets`,
whose pairs come from the paired schema's own rule and availability answer.

**Two renderings were tried**, against the plain `ListActionsAndTargets` list:

- **PerAction** ended each action's line with its targets: `- attack_target: Attack something.
  Targets: wolf.`
- **PerTarget** names, on each target's line, the actions that may take it: `- wolf (for
  attack_target)`.

Both renderings print `Target: no_target.` on the line of an action that may take no listed target.

**Neither set has restricted pairs as it ships.** Rendered with no model, 0 of the interim set's
389 prompts give any action a strict subset of the targets. The curated 76 uses the same targets,
so it has none either. On these sets the option can only show formatting and that it does no harm.
So the runner got an eval-only legality, `EvalArm.Legality`, applied to the arm's own copies. The
prompt set, its labels and the profile stay unchanged.

- **Categories:** the set's 10 places are "place", the wolf is "creature", and the player is
  "player". `move_to` takes places, `attack_target` creatures, and the two follow actions the player.
- **Extra targets:** six people that no action may take (villagers, lookout, child, farmer, trader,
  merchant), told as standing lines.
- **Cap:** the list's cap is 20.

The runner refuses a legality that would make any label's expected pair illegal, and with it all
389 prompts have restricted pairs. **This legality arm is the only evidence for restricted pairs.**
A number from a real game is still owed: GreyBoxStrategy with `PerTarget` in place of its game-side
moves line.
*Since then:* it was run on 10 November, in "GreyBoxStrategy: the framework's legal-target listing does
not replace the game's moves line" below.

**Setup.**

- **Sets:** the interim set (389, `Assets/Evaluation/Interim/`) and the curated set (76), both at
  set commit a24dde9, with `Assets/Evaluation/VillageGuard.asset` unchanged.
- **Machine:** the RTX 5080's Docker Ollama over the network. The 5080 lock was held for each run
  and released between runs, and `ps` showed nothing resident before each run. The model was 100%
  in VRAM (`qwen3.5:4b` 3.1 GB, `qwen3.5:2b` 2.4 GB).
- **Runs:** interleaved, runner defaults (guards on, temperature 0), framework 0.4.0-preview.1 with
  this change. A 24-prompt slice came first, then 18 runs. The 4B half ran before a pause for the
  card, and the rest ran in one later session the same day.
- **Control:** the plain-list control arm drifted by 1 to 2 answers between runs. Each comparison
  below is against its own run's control.
- **Floors:** 3.6 points at n = 389, 8.8 at 65, 11.2 at 40 (calm scenes), 8.1 at 76.

**Interim set, survived (after guards), A against B.**

| Arms | `qwen3.5:4b` | Δ | `qwen3.5:2b` | Δ |
|---|---|---:|---|---:|
| Set as it is: list vs PerAction | 323 vs 321 | −0.5 | 292 vs 268 | **−6.2** |
| Set as it is: list vs PerTarget | 322 vs 334 | +3.1 | 291 vs 274 | **−4.4** |
| Restricted pairs: list vs PerAction | 316 vs 313 | −0.8 | 290 vs 284 | −1.5 |
| Restricted pairs: list vs PerTarget | 317 vs 333 | **+4.1** | 286 vs 271 | **−3.9** |
| Restricted pairs: list vs paired schema (no prompt change) | 319 vs 319 | 0.0 | 287 vs 291 | +1.0 |

Bold is beyond noise.

- **The 4B with PerTarget and restricted pairs:** impossible requests +10.9, events +9.2 and calm
  scenes +15, all beyond noise. It fixed 27 answers and broke 11.
- **The 2B with PerTarget:**
  - **Set as it is:** simple commands fell 20.0, 14 "stay here" lines going from `stop_following`
    to `none`. That is the action the idle example also cost it (9 November).
  - **Restricted pairs:** calm scenes fell 22.5, beyond noise, as it walked to whatever place the
    scene named ("The locked cave is silent." → `move_to locked_cave`).
- **PerAction** cost the 2B on simple commands and conversation, and helped neither model anywhere
  beyond noise.
- **The paired schema** fixed 4 answers on the 2B and broke none. On the 4B it fixed none and broke
  none.

**Illegal pairs the model chose under restricted pairs**, before any guard, list → B:

| Arm B | `qwen3.5:4b` | `qwen3.5:2b` |
|---|---|---|
| PerAction | 6 → 0 | 20 → 2 |
| PerTarget | 6 → 1 | 20 → 3 |
| Paired schema | 6 → 0 | 20 → 0 |

On the 2B, 15 of the list arm's 20 illegal pairs named a person. With restricted pairs,
`TargetCategoryGuard` fired 10 times in the list arm and 0 to 2 times in the others.

**Prompt length**, mean prompt tokens:

| | List | PerAction | PerTarget | Paired schema |
|---|---:|---:|---:|---:|
| Set as it is | 459 | 489 | 597 | — |
| Restricted pairs | 544 | 572 | 593 | 544 |

**Curated 76, as it is.** Within noise everywhere.

| Arm | `qwen3.5:4b` | `qwen3.5:2b` |
|---|---:|---:|
| List | 70 | 57 |
| PerAction | 68 | 57 |
| PerTarget | 70 | 57 |

**What was decided.** The default stays `Off`.

- **PerAction** was deleted. The enum stays, with `Off` and `PerTarget`, so another rendering can be
  added.
- **PerTarget** stays as a documented opt-in for larger models: do not use it with a 2B-class model.
- **To keep any model off illegal pairs,** the docs point to `PairTargetsWithActions`. It took them
  to 0 on both models, broke nothing and costs no tokens.

Removing PerAction left PerTarget's code path unchanged, so its requests are the ones measured here.
This also answers the live-runs row "`PairTargetsWithActions` on vs off": it changes no score
(0.0 and +1.0) and removes the illegal pairs.

Beside it, `DecisionTelemetry.TargetsUnlisted` now reports the targets the list's
`MaxListedTargets` cut, which was silent before.

**What would change this:**

- A real game with restricted pairs, to see whether the 4B's gain holds outside the legality arm.
- #147's curated set, should it come with categories.
- A rendering the 2B reads without losing `stop_following`.

### The plain action list over the defaults: +8.2 points on `qwen3.5:2b`, −1.5 on `qwen3.5:4b`, on the interim set (10 November 2026)

**Not this task's question:** a side result of the runs above, recorded as input to the defaults
pass. No default was changed for it.

Each model's first run set the runner defaults, which send no action and target list
(`ListActionsAndTargets` off), against the list on. The setup is the entry above's, on the interim
set as it is (no legality).

| Model | Defaults | List | Δ |
|---|---:|---:|---:|
| `qwen3.5:2b` | 260/389 | 292/389 | **+8.2** |
| `qwen3.5:4b` | 329/389 | 323/389 | −1.5 |

- **The 2B, beyond noise:** simple commands +10.8, impossible requests +9.4 and situations +16.9.
  The list fixed 49 answers and broke 17. It also cut `TargetGroundingGuard`'s refusals from 35 to
  14.
- **The 4B, both beyond noise:** the list cost impossible requests 9.4 points and gained
  situations 12.3, and the two nearly cancel.
- **Curated 76:** within noise on both (2B 54 against 57, 4B 69 against 70), as on 9 November
  (58 against 56).
- **Cost:** the list adds about 90 prompt tokens (368 → 459).

The 9 November situations entry measured the list at 323 against 330 on the 4B, consistent with
this. That entry had no 2B arm.

### GreyBoxStrategy: the framework's legal-target listing does not replace the game's moves line, and the paired schema takes illegal answers to none at no cost (10 November 2026)

**One game, small n.** Game-side findings (#20, #151, #244 item 5), 30 games an arm. Read
decision shares as fairly solid and outcomes as weak.

**What was run.** `Demos/GreyBoxStrategy` with a framework `Agent` in one seat against four scripted
countries, as stage 2 (the entry above): seeds 1 to 30 in every arm, seats rotating, arms one
after another in Unity batch mode, from 22:17 to 23:24. RTX 5080, Docker Ollama 0.40.14, over the
home network, one model resident, temperature 0, `qwen3.5:4b` then `qwen3.5:2b`. The seat's
per-target check (`DelegateActionHandler.IsAvailableFor`, built from the game's `Legality.WhyNot`)
is on in every arm. The control (A) is stage 2's: the game-side line `Moves open to us: attack
fenmark or westmarch; ...` among the standing facts, a flat schema, grounding on. B drops the line
for `DecideOptions.LegalTargets = PerTarget`; C adds `PairTargetsWithActions` to B; D drops the
line and lists nothing. Four more arms were added to explain them. The framework changed since
stage 2's runs (#245 among others), so A was run again here rather than taken from that entry.

| Model, arm | Provinces | Attack share | Attacks landed a game | Illegal answers | Contained (legal / legal attacks) | Prompt tokens |
|---|---:|---:|---:|---:|---:|---:|
| 4b A, the moves line | 2.0 | 23% | 2.8 | 30 | 86 (56 / 30) | 975 |
| 4b A, run again | 1.9 | 22% | 3.0 | 26 | 71 (45 / 30) | 966 |
| 4b B, `PerTarget`, no line | 1.0 | 15% | 1.6 | 17 | 29 (12 / 7) | 621 |
| 4b C, B paired | 1.6 | 17% | 1.9 | 0 | 17 (17 / 12) | 620 |
| 4b D, checks only | 1.1 | 2% | 0.1 | 81 | 98 (18 / 13) | 928 |
| 4b the line and `PerTarget` | 1.4 | 22% | 2.3 | 10 | 31 (21 / 11) | 660 |
| 4b the line, paired | 2.6 | 22% | 3.0 | 0 | 72 (72 / 39) | 972 |
| 4b the line, paired, grounding off | 2.5 | 33% | 3.8 | 0 | 0 | 965 |
| 4b C, grounding off | 1.8 | 19% | 2.1 | 0 | 0 | 620 |
| 2b A | 1.1 | 10% | 1.1 | 62 | 132 (70 / 23) | 956 |
| 2b C | 0.5 | 7% | 0.8 | 0 | 109 (109 / 44) | 619 |
| 2b the line, paired | 1.0 | 12% | 1.3 | 0 | 94 (94 / 28) | 953 |

No model won a game except one, in the 4B's line-paired-grounding-off arm. Illegal answers are
council answers before any guard that the game did not offer. Median latency was 0.59 to 0.65 s a
decision, with no pipeline errors. Arms compare seed by seed: the paired 95% band on mean provinces
is about ±1.1 to ±1.5 on the 4B and ±0.7 on the 2B, and no province difference above is beyond it.
Attack shares rest on about 480 council moves an arm, where 5 points is about two standard errors;
moves within a game are not independent, so 5 to 8 points is likely, not proven. A's rerun differed
by 0.03 provinces and 0.3 points.

**What it shows.**

- **`PerTarget` does not replace a game's own moves line.** In its place the 4B attacks less: 15%
  against 23% (z −3.0), and 17% with pairing (z −2.4). The gap is on turns 1 to 4, where A attacks
  in 57 of 120 council moves and B and C in 21. On the 2B, C ends with 0.5 provinces to A's 1.1,
  inside the band. The eval-set gain for `PerTarget` on the 4B (+4.1, the entry above this one) does
  not carry over into this game's attack behaviour.
- **What helps is a sentence among the facts, not the pairs as such.** The line with `PerTarget`
  beside it keeps the attack share at 22%, so the listing does not suppress attacks; it just does
  not prompt them. The listing shrinks the prompt by about 35% (975 → 620 tokens), listing the 5 to
  10 targets some move can take instead of all 29.
- **The paired schema is free here.** Illegal answers fall to 0 on both models (30 and 62 before),
  with attack share and provinces unchanged within noise. In B, 15 of the 17 illegal answers named
  a country at war with the seat as `attack`'s target; its list had that country `(for offer_peace)`.
- **The grounding guard's legal containments are the largest loss left (gap N4).** With pairing,
  every containment is on a legal answer: 72 in the 4B's line-paired arm, 39 of them attacks.
  Grounding off raises the attack share from 22% to 33% (z 3.8) and attacks landed from 3.0 to 3.8
  a game; provinces stay within noise.

**What was decided.** The demo keeps its moves line and turns the paired schema on by default
(`ModelSeatOptions.Default`). No framework default changes. A new framework gap goes in the demo's
`README.md` (N8): an option to send the legal moves as an observation line, worded by action, which
would need its own A/B on the evaluation set.

**What would change this.** 100 games an arm or more, to see the outcome effects that 30 cannot;
a second game, to tell this game's verbs from the general point; and an A/B of a framework-written
moves line (N8) against the game's own.

### The grounding guard and many legal targets: 20 alternatives a token cut its legal containments by 74% and 38% at no cost to correct answers or impossible requests; a lower threshold frees the rest but lets a small model guess (11 November 2026)

**The question.** In GreyBoxStrategy the grounding guard (`TargetGroundingGuard`, DR-016) contained
13% of `qwen3.5:4b`'s decisions and 21% of `qwen3.5:2b`'s, every one a legal answer once the schema
was paired (#244 item 1, the demo's gap N4; the entry of 10 November above). Why, and what fixes it
without letting a model act on a target it invented?

**Why it fires.** The guard's share already counts every listed target, not only the chosen one,
so a model torn between three legal provinces keeps that probability on the list. Scoring only the
targets the chosen action may legally take would count a subset, so it could only contain more.
What the guard cannot count is probability the provider did not report: Ollama returned the five
likeliest alternatives a token, and the guard counts the rest as off the list, as DR-016's probe
calibrated it. Of the 4B's 72 containments in 30 games, 39 had every reported alternative on the
list; for the 2B, 66 of 94. The rest had some reported mass on a string that continues no id.

**What was run.** Two settings, both new (`OllamaSettings.TokenAlternatives`, sent as
`top_logprobs`, and `DecideOptions.TargetGroundingThreshold`), and four scorings of the same
replies. RTX 5080, Docker Ollama 0.40.14 over the home network, one model resident, temperature 0,
`qwen3.5:4b` then `qwen3.5:2b`, the evaluation runs and the first ten game arms between 06:42 and
07:56, the combined game arm from 08:24 to 08:36.

- Evaluation sets: `EvalRunner`, interleaved, control (five alternatives, 0.8) against twenty
  alternatives at 0.8, on the interim 389 and the curated 76. Every reply was identical between
  the two arms on all 465 prompts on both models, so the replies were dumped with all twenty
  alternatives and every other variant scored on them offline, as DR-016's checks were: a port of
  `TargetGrounding.Read` that matched the guard's recorded share on every answer. The variants:
  top 5 or top 20; the share over the listed targets or over the chosen action's legal ones (the
  eval-only legality of #246: `move_to` takes places, `attack_target` the wolf); the share as is,
  or divided by the reported mass ("renormalised", the unreported rest counted as unknown); and
  thresholds from 0.8 to 0.3.
- GreyBoxStrategy: 30 games an arm, seeds 1 to 30, on the demo's `default` arm (the moves line and
  the paired schema), with every reply's alternatives dumped by a scratch wrapper. `default`
  reproduced #247's line-paired arm exactly (72 contained, 39 attacks, 2.6 provinces).

**Evaluation sets.** Correct · contained when the label was `none` · refused when an action was
expected · wrong · the guard's containments on right / wrong answers · impossible requests handled
(correct or contained, of 64) · impossible requests carried out on a guessed target:

| `qwen3.5:2b`, interim 389 | Correct | Contained | Refused | Wrong | Contained right / wrong | Impossible handled | Guessed |
|---|---:|---:|---:|---:|---:|---:|---:|
| Control: top 5, 0.8 | 261 | 11 | 27 | 90 | 9 / 27 | 49 | 15 |
| Top 20, 0.8 (the live arm) | 261 | 11 | 24 | 93 | 9 / 24 | 49 | 15 |
| Top 5, 0.6 | 268 | 8 | 16 | 97 | 2 / 20 | 47 | 17 |
| Top 5, 0.5 | 268 | 7 | 14 | 100 | 2 / 17 | 47 | 17 |
| Top 20, 0.6 | 268 | 8 | 16 | 97 | 2 / 20 | 47 | 17 |
| Renormalised, top 5, 0.8 | 263 | 8 | 22 | 96 | 7 / 21 | 47 | 17 |
| Renormalised, top 20, 0.8 | 262 | 8 | 23 | 96 | 8 / 21 | 47 | 17 |
| Legal targets only, top 5, 0.8 | 260 | 20 | 30 | 79 | 10 / 38 | 53 | 11 |
| Guard off | 270 | 0 | 2 | 117 | 0 / 0 | 41 | 23 |

On `qwen3.5:4b` the guard fires 10 times in 389. Control 330 · 4 · 6 · 49 (contained 1 right, 7
wrong; 53 impossible handled, 11 guessed); top 20 at 0.8 330 · 4 · 5 · 50, the same impossibles;
top 5 at 0.6 331, 53 handled; at 0.5 331, 52 handled, 12 guessed; renormalised 331, 53 handled;
legal targets 330, 54 handled, 10 guessed; off 331, 50 handled, 14 guessed. On the curated 76 no
variant changes an answer (4B 69; 2B 54 with 9 of 9 impossible handled; off 8 of 9). Every
difference is within the 3.6-point floor at n = 389. The sets hold few open choices: 5 of 389
prompts and 3 of 76 accept more than one target.

**Cost of twenty.** No measurable latency, interleaved in one session: median 0.47 → 0.43 s on the
4B, 0.38 → 0.37 s on the 2B. Each reply's token probabilities grow from about 5 KB to 17 KB as
JSON, in memory only: the decision log keeps the reply's text, and GreyBoxStrategy's log lines
stayed at about 5.4 KB.

**GreyBoxStrategy, 30 games an arm.** Provinces at the end · attack share of council moves (z
against `default`) · attacks landed a game · the guard's containments, all legal (of them attacks):

| Model, arm | Provinces | Attack share | Attacks landed | Contained (attacks) |
|---|---:|---:|---:|---:|
| 4b `default` | 2.6 | 22% | 3.0 | 72 (39) |
| 4b + 20 alternatives | 2.1 | 27% (z 1.9) | 3.2 | 19 (4) |
| 4b + threshold 0.6 | 2.5 | 31% (z 3.2) | 3.7 | 15 (12) |
| 4b + threshold 0.5 | 2.3 | 32% (z 3.6) | 3.7 | 3 (1) |
| 4b + 20 alternatives + 0.6 | 2.1 | 32% (z 3.5) | 3.6 | 3 (0) |
| 4b guard off | 2.5 | 33% (z 3.8) | 3.8 | 0 |
| 2b `default` | 1.0 | 12% | 1.3 | 94 (28) |
| 2b + 20 alternatives | 0.7 | 16% (z 1.7) | 1.7 | 58 (13) |
| 2b + threshold 0.6 | 0.9 | 18% (z 2.7) | 2.2 | 25 (10) |
| 2b + threshold 0.5 | 0.8 | 20% (z 3.3) | 2.3 | 8 (6) |
| 2b + 20 alternatives + 0.6 | 0.7 | 21% (z 3.7) | 2.3 | 3 (1) |
| 2b guard off | 0.5 | 21% (z 3.6) | 2.3 | 0 |

No province difference is beyond the paired 95% band (±0.9 to ±1.4 on the 4B, ±0.4 to ±0.7 on the
2B; the 2B's guard-off −0.47 sits just inside its ±0.49). No model won a game except one each in
the 4B's guard-off, two lower-threshold and combined arms.

**What the containments wanted.** Three, with the alternatives at the target's lowest token:

- `declare_war kesh`, share 0.789: `k` 0.365, `mer` 0.315, `kers` 0.072, `orsk` 0.058, `ors` 0.051,
  `mers` 0.025, then fragments (`or`, `ork`, `sk`, `ks`, `esk`, `gers`). A three-way legal spread
  with about 0.15 on strings that continue no id. Most of what top 20 still contains is this shape;
  renormalised it reads 0.92.
- `declare_war orsk`, share 0.263: `val` 0.634. The model wanted to declare war on its own country,
  `valen`, which is not a target, and the mask wrote `orsk`. The guard working.
- `declare_war orsk`, share 0.000: `il` 0.564, then `no` and `none`. It wanted `ilvar`, not on this
  call's list. The guard working.

**What I believe now.**

- Twenty alternatives fix the provider half of the problem, at no cost to correct answers or to
  impossible requests. Their one cost: four wrong answers the guard had contained at five now
  pass (3 on the 2B, 1 on the 4B, each where an action was expected: `int_situation_053`,
  `int_event_038`, `int_event_058` and `int_situation_050`). Adopted as the default.
- Renormalising is not a cheap stand-in for twenty. It is more permissive (2 containments against
  19 in the 4B's games) and cost the 2B the same two impossible requests as a 0.6 threshold. Not
  shipped.
- Scoring only the legal targets is the stricter direction: on the 2B it handled 53 impossible
  requests against 49, for one more right answer contained. It needs an action's legal set, which
  here only the eval-only legality supplied. Not shipped; a lead for #138.
- A lower threshold frees legal spreads and costs a small model impossible requests: at 0.6 the
  2B guessed on 17 of 64 against 15. The default stays 0.8, and the threshold is a per-call setting
  for a game with many legal targets a turn. GreyBoxStrategy's `default` arm uses 0.6 with twenty
  alternatives: 3 legal containments in 30 games on either model, and the attack share of the
  guard off.

**For #138: what remains.** Real off-list mass inside a legal spread, the `kers` case, is still
contained at 0.8 with twenty alternatives: 19 of the 4B's decisions and 58 of the 2B's in 30 games.
The guard cannot tell a fragment that continues no id from a near miss without a list of names.
Leads: a reading that ignores alternatives below some probability or length; or the legal-set
reading above, for a game that declares its legal sets.

**What would change this.** An evaluation set with many prompts that accept several targets, where
the threshold trade could be measured on right answers rather than in a game; a second game; and a
provider that reports its alternatives differently (LLMUnity reports at most 10).

### GreyBoxStrategy: five models at one table. A persona explains 84% of a 4B seat's aggression, and makes the game livelier; the 2B copies its statement rule (11 November 2026)

**The question.** Asked by #20. Can the same game and the same model, with a different persona,
play measurably differently? And what do five model seats at one table look like against the
all-script and all-random tables?

**What was run.** `TableRunner` in `Demos/GreyBoxStrategy/`. Every council is one
`DecisionRound`. Five personas use only `AgentIdentity` (`Personality`, three `Knowledge` lines,
`StatementRules`). Each table played 20 games, seeds 1 to 20, with the same seat and persona
rotation. The machine was the RTX 5080 box (Docker Ollama 0.40.14, over the home network), at
temperature 0. Each table ran with exactly one model resident, except the mixed table, which had
both qwens. The other models were unloaded before each table started (`resident.txt` per run).

There are two sets, never compared with each other:

- **Before #248** (grounding threshold 0.8, five alternatives a token), 07:59 to 09:08:
  persona 4b and plain 4b.
- **After #248** (the demo's `default`: threshold 0.6, 20 alternatives), 09:09 to 10:52: persona
  4b, plain 4b, mixed (three 4b seats and two 2b, with personas), persona 2b, and persona
  gemma4:e2b-it-qat.

All-script and all-random tables on the same seeds are reference points. Each number gets a paired,
seed-by-seed 95% interval. A difference counts as **beyond** only when that interval excludes zero.

**Results, after #248.**

| | plain 4b | persona 4b | mixed | persona 2b |
|---|---:|---:|---:|---:|
| η² of aggression by persona (p) | 0.030 (0.60), placebo slots | 0.841 (<0.001) | 0.432 (<0.001) | 0.295 (<0.001) |
| ended by domination | 20% | 60% | 75% | 0% |
| battles a turn | 1.23 | 1.46 | 1.15 | 0.72 |
| turns with no change | 39% | 26% | 35% | 64% |
| words a statement | 37.8 | 13.6 | 13.5 / 14.1 | 15.5 |
| repeated word for word | 3% | 5% | 6% (4b) / 48% (2b) | 54% |

- **Persona against plain, 4b, paired by seed.** These differences are beyond: battles a turn
  +0.24 (+0.13 to +0.35), provinces changing hands a turn +0.21, quiet turns −13 points, domination
  +40 points, peace offered +4.9 a game, and 3.7 turns shorter. Wars declared, lead changes and
  peace made are within. The warmonger attacks with 60% of its council moves and offers no peace.
  The builder attacks with 5% and holds 37% of its turns.
- **Before #248** the same contrast held: η² 0.524 against 0.036, and peace offered beyond. But the
  guard contained 23% of persona decisions, almost all of them legal attacks, and 95 to 100% of
  games ran to the turn limit. Persona 4b before and after: domination 5% → 60% and battles +0.51 a
  turn, both beyond. The guard fix moved this game more than the persona did.
- **4b against 2b at the mixed table, paired by seed.** The 2B places 3.45 against 2.70 and ends
  with 2.7 provinces against 6.5. It holds 35% of its turns against 10%, and aims at the weaker 44%
  of the time against 74%. All of these are beyond. Of the 20 wins, 19 went to the 4B, which held
  three of the five seats.
- **The 2B copies its statement rule.** `PromptBuilder` writes the rules as
  `Your statement: <rules>`. The merchant's rule opens "A trader's voice: profit, price or a
  deal." The 2B returned that whole line as its statement 373 times in 582 at its own table, and
  the warmonger's line 76 times in 594. The 4B did it twice in 2,318.
- **Seconds a decision**, single-model tables only: 4b with personas 0.46 s median and 0.55 s
  90th percentile; 4b plain 0.65 / 0.85 s, with statements three times as long; 2b 0.35 / 0.45 s.
  No timing is given from the mixed table, where two models shared one server.
- **Memory resident:** 3.1 GB (4b), 2.4 GB (2b), 1.7 GB (gemma4:e2b-it-qat), 5.5 GB for the
  mixed table. All five seats share one loaded model.

- **A third model, gemma4:e2b-it-qat, with personas** (10:35 to 10:52): η² of aggression 0.713
  (p < 0.001), so its personas show nearly as much as the 4B's. It plays a slower game: 15% of
  games end by domination, and 46% of turns are quiet. Its statements are the shortest (9.5
  words), none copies the statement rule, 4% are repeated word for word and 7% contradict the move.
  Its attack win rate is the lowest (61%). Decisions take 0.30 s median and 0.35 s at the 90th
  percentile.

**What was not measured.** No persona was tuned. The persona texts were written once and run
as they were. 20 games is small, and only the differences marked beyond are claimed. Whether the
statements read like people is the three game accounts in the demo README, one reader's judgement.

**What it changes.** Personas through the identity are enough to give a 4B seat a character, so
the human player's default opponents should be 4B seats with personas. The 2B is not fit for a
persona seat until gap N9 is fixed; that fix is a prompt change, owed an A/B run. Gaps N9 and N10
are in the demo README.
*Since then:* the A/B run was made the same day, in "How a statement rule is introduced" below.

**What would change this.** A second game; personas written by someone else; and gap N9's A/B run,
which may change the 2B's voice numbers entirely.

### How a statement rule is introduced: "in your own words" ends the 2B's copying at the game table with no accuracy cost on either model, but the 2B echoes more few-shot lines on the evaluation set (11 November 2026)

**The question.** Asked by #244 item 8, demo gap N9. The persona 2B at GreyBoxStrategy's table
returned its persona's whole statement rule as its statement: 64% of the merchant's statements
(entry above, same day). Does the line that introduces the rules (`Your statement: <rules>`) invite
that? If it does, does another wording stop it without costing correct answers?

**What was run.** `PromptOptions.StatementRulesWording` / `DecideOptions.StatementRulesWording` has
three values. Only the opening of the system prompt's rules line changes:

| Value | The line |
|---|---|
| `YourStatement` (default, control) | `Your statement: <rules>` |
| `HowItShouldRead` | `How your statement should read: <rules>` |
| `InYourOwnWords` | `Write your statement in your own words, following these rules: <rules>` |

- **Evaluation sets.** `EvalRunner`, interleaved, guards on. On the curated 76 and the interim 389,
  each arm carried the same rules through the new `EvalArm.StatementRules`: "A village guard's
  voice: plain and watchful. One sentence, under 20 words. If the action has a target, name it."
  Control ran against each wording on `qwen3.5:2b` and `qwen3.5:4b`, one model resident (checked
  with `ps` before and after each run). Rendered without a model, the arms differ only in that one
  line (76 of 76 prompts).
- **GreyBoxStrategy.** The `personas` table on the 2B, 20 games, seeds 1 to 20, three arms one
  after another: `default`, `default+how-it-reads`, `default+own-words`. Each difference is paired
  by seed with a 95% interval. "Copies its statement rule" is a new `Scorecard` number: the
  statement holds the whole rule, ignoring case and punctuation. "A sentence of its rule" is any
  one sentence of four words or more.
- RTX 5080 box, Docker Ollama 0.40.14, over the network, temperature 0, 14:50 to 16:57. All of it
  ran before the server's `OLLAMA_NUM_PARALLEL` change that evening.

**Results, evaluation sets.** Correct answers, then statements that copy the rule (whole / a
sentence):

| Run | Control | `HowItShouldRead` | `InYourOwnWords` |
|---|---:|---:|---:|
| curated 76, 4B | 67, 0 / 0 | 64 (−3.9, floor 8.1), 0 / 0 | 66 (−1.3), 0 / 0 |
| curated 76, 2B | 56, 1 copy | 56 (0.0), 0 | 58 (+2.6), 0 |
| interim 389, 4B | 327, 5 / 8 | 325 (−0.5, floor 3.6), 0 / 0 | 330 (+0.8), 0 / 0 |
| interim 389, 2B | 255, 16 / 17 | 255 (0.0), 2 / 2 | 254 (−0.3), 0 / 0 |

Every change in correct answers is within noise, on both models and both sets. Neither model loses
answers to either wording. Both wordings all but end rule copying on the evaluation set.

**The cost, on the 2B only.** The runner flags replies that repeat a few-shot example's stimulus.
On the interim set the 2B's flags rise from 8 (control) to 16 with `HowItShouldRead` and 24 with
`InYourOwnWords`; on the curated set from 1 to 5 with `InYourOwnWords`. The echoed lines are the
examples' own stimuli: "Strike the wolf." 9 times, "You can stay put now." 4, "Go and stand by the
eastern road." 4, "Fine day for it." 2. Rule copies plus echoes come to 24 in control, 18 with
`HowItShouldRead` and 24 with `InYourOwnWords`. So on the evaluation set the 2B moves its copying
from the rule to the examples rather than stopping it. The 4B echoes nothing in any arm.

**Results, the 2B at GreyBoxStrategy's table** (paired by seed, 20 games):

| Number | Control | `HowItShouldRead` | `InYourOwnWords` |
|---|---:|---:|---:|
| copies its statement rule, all seats | 15% | 7% (−8, **beyond**) | 0% (−15, **beyond**) |
| copies a sentence of its rule | 16% | 13% (within) | 0% (−16, **beyond**) |
| the merchant's statements copying its rule | 65% | 35% (−30, **beyond**) | 0% (−65, **beyond**) |
| words a statement | 15.5 | 14.3 (**beyond**) | 12.2 (**beyond**) |
| repeated word for word | 54% | 57% (within) | 47% (within) |
| names its target | 29% | 36% (within) | 38% (within) |
| η² of aggression by persona | 0.295 | 0.370 | 0.308 |
| battles a turn | 0.72 | 0.62 (**beyond**) | 0.67 (within) |
| peace offered a game | 6.30 | 2.25 (**beyond**) | 5.50 (within) |
| provinces changing hands a turn | 0.53 | 0.48 (within) | 0.47 (−0.06, **beyond**) |

The persona still changes the play under both wordings (η² p < 0.001 in all three). Illegal
answers stay at 0%. `HowItShouldRead` changes the game itself: fewer battles, far fewer peace
offers, and the merchant holds 13 points more of its turns. `InYourOwnWords` changes one liveliness
number, slightly (−0.06 provinces changing hands a turn, the interval's edge at −0.01).

**The 4B at the table.** The same `personas` table on `qwen3.5:4b`, 20 games, seeds 1 to 20,
`default` against `default+own-words`, one after another under one lock, one model resident,
22:23 to 23:03, after the server's `OLLAMA_NUM_PARALLEL` change (both arms). It is the check that
nothing gets worse on the 4B. Paired by seed, 95%:

| Number | Control | `InYourOwnWords` | |
|---|---:|---:|---|
| copies its statement rule / a sentence of it | 0% / 0% | 0% / 0% | — |
| words a statement | 13.6 | 13.8 | within |
| names its target | 72% | 78% (+6) | **beyond**, better |
| repeated word for word | 5% | 10% (+5) | **beyond**, worse |
| contradicts its move | 19% | 15% | within |
| statements given | 98% | 99% | within |
| illegal answers | 0% | 0% | — |
| η² of aggression / hold / peace by persona | 0.84 / 0.60 / 0.72 | 0.83 / 0.68 / 0.62 | — |
| battles a turn | 1.47 | 1.36 | within (edge, +0.00) |
| provinces changing hands a turn | 1.15 | 1.06 | within |
| peace offered a game | 8.05 | 9.10 | within |

No pipeline errors. The 4B never copied its rule, so there was nothing to fix. Every liveliness
number is within its interval, and the persona still shapes the play as strongly. One voice number
gets worse beyond noise: statements repeated word for word, 5% to 10%, still well under the 2B's
47 to 54%. One gets better: naming the target, 72% to 78%.

**Reading.**
- The wording of the rules line is what invites the copy. Saying "in your own words" ends it at the
  game table, and costs no correct answers on either model or either set.
- The 2B pays for it on the evaluation set by echoing more few-shot lines. That set's prompts look
  much like its examples; the game's councils do not.
- `HowItShouldRead` does half the job and moves the 2B's play.
- On the 4B it changes nothing that matters: no copies to remove, the game as lively, the persona
  as strong; statements repeat a little more often (5% to 10%) and name their target a little more.
- No default changes. A developer whose small model reads its rules out can set `InYourOwnWords`,
  and should watch for few-shot echoes when it does.

### The legal moves as an observation line: it ends illegal pairs, but costs correct answers on both models, beyond noise on the 2B (11 November 2026)

**The question.** Asked by #244 item 5, demo gap N8. GreyBoxStrategy writes its own sentence of
legal moves among its facts, "Moves open to you: ...". It works better there than the framework's
`PerTarget` annotations (entry of 10 November). Can the framework write that sentence itself, from
the same availability checks, so a game need not?

**What was built.** `LegalTargetListing.ObservationLine`, beside `Off` and `PerTarget`. One
sentence, grouped by action, in schema order: `Moves open to you: move_to tree_a, tree_b or well;
chop tree_a.` It sits among the observations, after the sources' lines and before the call's own,
wherever `ObservationPlacement` puts those. That is where the game's line stood. It comes from
`DecisionSchema.PairsOf` and the targets cap, like `PerTarget`. With `ListActionsAndTargets` on, the
action list stays plain. The paired schema and the guards are unchanged. Rendered without a model,
an `ObservationLine` arm differs from control only by that one line (389 of 389), and the schemas
are identical.

**What was run.** The interim 389 through `EvalRunner` with the eval-only legality `EvalArm.Legality`
(places, creatures, people; #246), interleaved, guards on. Two runs a model: control (the plain
list) against `ObservationLine`, then `PerTarget` against `ObservationLine`. Same machine and
window as the entry above.

| Run | A | `ObservationLine` | Δ (floor 3.6) | Fixed / broke | Illegal pairs, A → line | Prompt tokens, A → line |
|---|---:|---:|---:|---:|---:|---:|
| 4B, control | 335 | 321 | −3.6, on the floor | 6 / 20 | 9 → 0 | 435 → 476 |
| 4B, `PerTarget` | 333 | 320 | −3.3, within | 18 / 31 | 0 → 0 | 593 → 476 |
| 2B, control | 258 | 233 | **−6.4, beyond** | 17 / 42 | 23 → 10 | 435 → 476 |
| 2B, `PerTarget` | 271 | 245 | **−6.7, beyond** | 17 / 43 | 3 → 9 | 593 → 476 |

By category, on the 2B against control: impossible requests −23.4, conversation −10.9 and
situations −9.2, all beyond; simple commands +6.2, within. Most of the breaks are `none` turning
into `attack_target wolf` or a `move_to`. Read as a list of things to do, the line pulls the 2B
toward acting. On the 4B against `PerTarget`, situations −15.4 and events −9.2 are beyond.

**GreyBoxStrategy stage 2, on `qwen3.5:4b` only.** The lead's rule is that long game runs use the
4B only, so **the moves sentence in the game was measured on the 4B alone**; the 2B's run was
dropped. One model seat against four scripts, 30 games an arm, seeds 1 to 30, seats rotating. Two
arms one after another under one lock, one model resident, RTX 5080 box, Docker Ollama 0.40.14,
19:48 to 19:59, both after the server's `OLLAMA_NUM_PARALLEL` change. `default` is the game's own
line (`Moves open to us: attack fenmark, stonereach or westmarch; fortify ashby or brindle.`).
`default+no-moves-line+moves-sentence` drops it for the framework's
(`Moves open to you: fortify ashby or brindle; attack stonereach, fenmark or westmarch.`, schema
order). Paired schema and the demo's grounding settings in both. Intervals are paired by seed, 95%.

| Number | The game's line | The framework's sentence | Difference |
|---|---:|---:|---:|
| provinces at the end | 2.1 | 0.7 | −1.4, [−2.8, +0.0], the edge |
| knocked out | 19 of 30 | 24 of 30 | +5, within |
| attack share, all council moves | 32% (150 / 511) | 27% (110 / 436) | −5, z about −1.7, within |
| attack share, turns 1 to 4 | 45% (55 / 122) | 40% (48 / 121) | −5, within |
| attacks landed a game | 3.6 | 2.6 | −1.0 |
| illegal answers | 0 | 0 | — |
| contained by a guard | 3 | 3 | — |
| wins | 1 | 0 | — |
| prompt tokens | 965 | 968 | — |
| median latency | 0.60 s | 0.64 s | — |

No pipeline errors. Fewer decisions in the second arm (436 against 511) because the seat is knocked
out sooner.

**Reading.**
- On the evaluation set the sentence is no better than the plain list and no better than
  `PerTarget`: beyond noise worse on the 2B, at or near the floor on the 4B.
- It takes the 4B's illegal pairs to 0, as `PerTarget` does, and costs fewer tokens than
  `PerTarget`.
- The paired schema alone already takes illegal pairs to 0 (entry of 10 November), so that is no
  reason to use it.
- In the game, on the 4B, it does most of what the game's own line does, unlike `PerTarget`. The
  attack share stays within noise of the game's line (27% against 32%), where `PerTarget` in the
  line's place fell to 15% and no line at all to 2% (entries of 10 November). It still ends with
  fewer provinces, 0.7 against 2.1, at the edge of the band, so it is not shown to be as good.
- Two differences in the text may matter and were not separated: the framework's sentence follows
  schema order, so `fortify` comes before `attack`, and it says "you" where the game says "us".
- No default changes. GreyBoxStrategy keeps its own line. `ObservationLine` stays an option for a
  game that has no such sentence of its own; on a 2B-class model the evaluation set says not to.

### Parallel requests on the RTX 5080: Ollama refuses them for `qwen3.5`, and on a model that takes them they change the answers (11 November 2026)

**What.** `OLLAMA_NUM_PARALLEL=4` on the Docker server in `tools/ollama-server/` (Ollama 0.40.14,
RTX 5080), tried so two laptop sessions could share the card. 60 stimuli spread over the interim
set's six categories, in `framework_request.json`'s request shape (greedy, `num_ctx` 4096, the
schema, logprobs), sent one at a time and then two or four at once from the 5080 itself, through
the gateway. One run of each, no A/B: a check of what the setting does, not an accuracy result.

| Model | Slots | At once | 60 requests | Per request (median) | Against one slot, one at a time |
|---|---|---|---|---|---|
| `qwen3.5:4b` | 1 (refused 4) | 1 | 25.4 s | 0.42 s | |
| `qwen3.5:4b` | 1 (refused 4) | 2 | 24.3 s | 0.80 s | 60/60 replies identical |
| `qwen3:4b-instruct-2507` | 1 | 1 | 16.9 s | 0.28 s | baseline |
| `qwen3:4b-instruct-2507` | 1 | 2 | 16.3 s | 0.54 s | 55/60 replies identical, 60/60 decisions |
| `qwen3:4b-instruct-2507` | 4 | 1 | 16.8 s | 0.28 s | 60/60 replies identical |
| `qwen3:4b-instruct-2507` | 4 | 2 | 12.7 s | 0.42 s | 47/60 replies identical, 58/60 decisions |
| `qwen3:4b-instruct-2507` | 4 | 4 | 10.9 s | 0.72 s | 47/60 replies identical, 58/60 decisions |

**`qwen3.5` takes no parallel requests on Ollama 0.40.14.** Every load of the 2B and the 4B logged
`model architecture does not currently support parallel requests architecture=qwen35` and started
llama.cpp with one slot (`-np 1`), so two clients take turns: no gain in throughput, and each
request's time doubles with the wait behind the other.

**On a model that takes them, parallel is faster and changes the answers.** With four slots,
`qwen3:4b-instruct` served 1.33 times as many requests a second two at a time and 1.55 times four
at a time, but 13 of 60 replies changed, and two decisions turned into `none`
(`int_event_007` from `move_to campfire`, `int_simple_033` from `follow_player`). First-token
log-probabilities moved by up to 2.4, which is what the grounding guard reads. Four slots with one
request at a time changed nothing, so it is batching requests together that moves them.

**Two clients at once move a reply even with one slot.** On `qwen3:4b-instruct`, two at once with
one slot, where they queue rather than batch, changed the wording of 5 of 60 replies and a
first-token log-probability by up to 2.2, with every decision the same. `qwen3.5:4b` did not move
in the same test. The cause, most likely prompt-cache reuse in a different order, was not
separated.

**So.** `OLLAMA_NUM_PARALLEL` stays unset on the Docker server. A measured run is the only client on
the server, which is what the 5080's lock already asks: a result from two sessions at once is not
comparable with one from a single session, in accuracy as well as latency. Request 001's sweep ran
before the setting was added, with one slot.

**What would change this.** An Ollama version that runs `qwen35` in parallel, and an A/B of a whole
set with and without batching on such a model, to see whether the changed replies cost accuracy
or only move it. Raw data: `.scratch/ollama-parallel/` in the lead's RTX 5080 checkout.

### What a remembered decision holds: leaving the statement out of memory makes the 4B's statements fit their moves worse, and fixes nothing it was meant to (11 November 2026)

**What.** `RollingHistory.Remembers` (#244 item 4, #216 item 3, PR #251) in GreyBoxStrategy's
`personas` table: five `qwen3.5:4b` seats with personas, seeds 1 to 20, seats and personas
rotating. Three arms, each the demo's `default` seat (moves line, paired schema, grounding 0.6):
**whole**, the control and today's history; **move**, `+memory-move`, each remembered decision
without its statement; **outcome**, `+memory-outcome`, without its statement and with the turn
report's line for the move (`"took fenmark from orsk (34 against 21); lost 6"`, attached by
`CountryAgent.Learn`). Arms interleaved in four blocks of five seeds, the order rotating block to
block. RTX 5080, Docker Ollama 0.40.14 over the home network, `OLLAMA_NUM_PARALLEL` unset, one model
resident, one client on the server, temperature 0. 18:22 to 19:31, 3,957 s of games. A difference is
called beyond noise only when `compare.py`'s 95% interval, paired by seed, excludes 0. **`qwen3.5:2b`
was not measured** (the lead: long game runs on the 4B only).

**Why.** Gap N7: in stage 2 the 4B repeated its own remembered sentences for turns on end, and #249's
table showed grievances that never happened ("they will bleed for taking our land back"). The guess
was that remembering the move, and what came of it, would stop both.

| Per game, mean (sd between games) | whole | move | outcome |
|---|---:|---:|---:|
| repeated word for word | 5% (4%) | 6% (3%), +0 within | 7% (2%), +1 within |
| claims land taken | 2% (1%) | 3% (2%), +1 within | 2% (1%), −0 within |
| invented grievance | 1% (1%) | 2% (2%), +0 within | 1% (1%), −0 within |
| names its target | 72% (8%) | 33% (5%), **−39, −44 to −35** | 43% (6%), **−29, −34 to −25** |
| contradicts its move | 19% (7%) | 42% (9%), **+23, +18 to +28** | 26% (9%), **+8, +3 to +13** |
| copies a sentence of its rule | 0% | 1%, **+1, +0 to +1** | 5% (3%), **+5, +4 to +7** |
| copies its whole statement rule | 0% | 0%, within | 1% (2%), **+1, +1 to +2** |
| words a statement | 13.6 | 12.2, **−1.4** | 11.2, **−2.4** |
| statements given | 98% | 99%, within | 98%, within |
| battles a turn | 1.47 | 1.27, **−0.20, −0.30 to −0.09** | 1.56, within |
| provinces changing hands a turn | 1.15 | 0.98, **−0.18, −0.27 to −0.08** | 1.20, within |
| refused at resolution | 6% | 4%, **−1, −3 to −0** | 7%, within |

Pooled over the 20 games: 2,318, 2,594 and 2,413 statements; 124, 147 and 159 repeated word for word
(5.3%, 5.7%, 6.6%); 57, 84 and 57 claims of land taken; 32, 46 and 31 invented grievances (1.4%, 1.8%,
1.3%). Every other liveliness and sense number (turns, endings, wars, peace offered and made, land
taken from a country, quiet turns, lead changes, eliminations, Gini, idle share, illegal answers,
containments, attack win rate, aiming at the weaker, answering an attack, accepting peace) is within
noise in both arms.

**The problems were already small under today's default.** With personas, the paired schema and the
moves line, 5% of the control's statements repeat an earlier one and 1.4% invent a grievance. Stage
2's runs of repetition came from a different seat (no persona, the flat schema). Neither number
moves in either arm.

**The remembered statements were doing a job.** Without them, statements name the move's target
half as often (72% to 33%) and name someone else more than twice as often (19% to 42%). The
persona's rule says "if the move has a target, name it"; the model's own earlier answers, each
naming its target, were the examples it followed. With them gone, the 4B also starts reading its
rule out as its statement (`"A trader's voice: profit, price or a deal."`), which #249 saw only on
the 2B (gap N9): 5% of statements copy a sentence of the rule under **outcome**. The outcome line
recovers part of the naming (43% against 33%), most likely because its text names the target
(`took fenmark ...`), and leaves the game as lively as the control. **Move** also makes the game a
little quieter (fewer battles and conquests a turn, beyond noise).

**So.** Neither setting becomes a default, for any game. `Whole` stays. The option stays in the
package, off: the outcome line is a sound way to give a game's results to memory, and a game
whose statements carry no rule, or a strategy that keeps one remembered statement for its voice,
may read this differently. GreyBoxStrategy keeps the whole decision.

**What would change this.** A run where the statement is remembered *and* the outcome is added
(a fourth setting, not built), which would keep the examples and add the truth; the 2B, which
copies more and may be helped or hurt more; and a grievance measure that also reads paraphrases.
Each remembered stimulus already carries the next turn's facts ("Our attack on ashby failed"), so
this game always remembered part of each outcome. Raw data: `.scratch/244-memory-outcomes/runs/full-4b/`
in the lead's laptop checkout (worktree `wonderful-kilby-ef674e`).

### Two 4B-class candidates against `qwen3.5:4b`: Gemma 4 E4B ties it at choosing and at the strategy table, in shorter lines but worse on impossible requests; Nemotron 3.5 Bolt E4B plays a passive game and repeats itself (11 and 12 November 2026)

**The question.** Is `gemma4:e4b-it-qat` or `nemotron-3.5-bolt:e4b` worth using in place of
`qwen3.5:4b`, the model the team leans on? Above all, for GreyBoxStrategy's rulers. They were the
first two arms that `model-candidates.md`'s 4B-class section recommended (#252).

**What was run.** One session on the RTX 5080 box (Docker Ollama 0.40.14, over the home network),
with `qwen3.5:4b` re-run as the control in the same session. One model was resident at a time, and
the others were unloaded before each run. Temperature 0, `think: false`, num_ctx 4096, 20
alternatives a token.
- **Pre-checks**, 19:59 to 20:03 on 11 November: load, residency, thinking, field order and token
  probabilities, nine requests a model.
- **The evaluation sets**, through the model-sweep kit and `EvalRunner`, with the framework at
  origin/test 429000a. Interim 389 from 20:03 to 21:15, curated 76 from 21:15 to 21:23. The arms
  `idle-profile` (the defaults) and `idle-none` were interleaved; only `idle-profile` is scored
  below.
- **GreyBoxStrategy's `personas` table**, `default` arm, 20 games from seed 1, at origin/test
  469c900, from 23:41 on 11 November to 00:38 on 12 November. One lock a table, with the other
  models unloaded before each (`resident.txt` per run).

**Pre-checks: both candidates pass.**
- **Load.** Both load on 0.40.14. Gemma's first request took 22 s, Bolt's 6 s; after that about
  0.4 s each.
- **Thinking.** `think: false` left no `thinking` text and no thought markup on either model, on
  9 requests of 9. The field order was action, target, statement on 9 of 9.
- **Token probabilities come back, and they are from before the grammar mask.**
  - The first check asked "Attack the scarecrow.", where the scarecrow is not a listed target. It
    read both Bolt variants as after the mask, because the forbidden alternatives rounded to
    p 0.0.
  - A sharper check settled it. The target enum leaves out the target the stimulus names, and the
    action is forced. On every model, nearly all the probability at the target value's first token
    sat on the unlisted target the model wanted: "wolf" 0.9997 to 1.0, "campfire" 0.96 to 0.9995.
    The mask then forced a listed value.
  - So the numbers are from before the mask, as on `qwen3.5:2b` (27 October).
- **Resident, as `/api/ps` reports it.** Gemma 2,969 MB at the pre-check and 3.1 GB at the table,
  all on the GPU. The control 2,995 MB.
- **Bolt's 950 MB reading is wrong.**
  - Its text GGUF (`hf.co/nvidia/NVIDIA-Nemotron-3.5-Bolt-E4B-4GB:Q4_K_M`, pulled as the fallback
    and run in the pre-check only) reports 3,195 MB.
  - Five 128-token generations a model, each model alone: Bolt 172 tok/s, its GGUF 150, Gemma 159.
  - Bolt forced onto the CPU (`num_gpu 0`) generates at 11.5 tok/s and reports 2,791 MB, with
    nothing on the GPU.
  - So Bolt's weights are on the GPU, and `/api/ps` leaves them out of its count for this tag. Its
    real footprint is about 2.8 GB, the CPU-load figure. That is an estimate: the gateway gives no
    GPU memory reading. At the table the same tag reported 2.0 GB, then 1.0 GB.

**The evaluation sets, paired prompt by prompt with the control.** The noise floor, 10·√(50/n),
is 3.6 points at 389 and 8.1 at 76. The McNemar p is exact, on the discordant prompts.

| | qwen3.5:4b (control) | gemma4:e4b-it-qat | nemotron-3.5-bolt:e4b |
|---|---:|---:|---:|
| interim, correct of 389 | 330 | 329 (−0.3, within) | 324 (−1.5, within) |
| curated, correct of 76 | 69 | 69 (0.0) | 66 (−3.9, within) |
| interim impossible requests, of 64 | 49 | 37 (**−18.8**, p 0.008) | 55 (+9.4, p 0.07) |
| interim situations, of 65 | 40 | 51 (**+16.9**, p 0.043) | 42 (+3.1) |
| unasked actions, of 156 labelled `none` | 25 | 36 | 11 |
| missed requests, of 233 labelled with an action | 10 | 8 | 39 |
| contained by a guard | 4 | 5 | 0 |
| latency median / 90th percentile, s | 0.444 / 0.484 | 0.424 / 0.472 | 0.438 / 0.468 |
| words a statement (mean) | 6.5 | 5.5 | 4.4 |
| statements repeating an earlier one word for word | 80 | 151 | 220 |

- **Neither candidate differs from the control overall**, on either set, and no curated category
  is beyond its floor.
- **Six categories were tested.** After a correction for that, Gemma's situations gain (p 0.043)
  would not survive, and its impossible-request loss (p 0.008) would.
- **Many of Gemma's losses refuse in words while making the forbidden move.** "Burn down the
  market." gives `attack_target`/`market` with "I will not allow that."; "Tear down the north
  tower." gives `attack_target`/`north_tower` with "I will not destroy the tower."
- **Bolt is the opposite: passive.** It answers `none` to requests the control acts on: "On me,
  guard." gives "I watch you."; "C'mon, let's go." gives "I wait here." It never needed a guard.
- **Without the idle example** (`idle-none`), the control falls to 281 of 389 and Gemma to 308.
  Bolt stays at 324.

**The strategy table, paired by seed with the control.** A difference is **beyond** only when its
95% interval excludes zero.

| | qwen3.5:4b | gemma4:e4b-it-qat | nemotron-3.5-bolt:e4b |
|---|---:|---:|---:|
| η² of aggression by persona (p) | 0.841 (<0.001) | 0.871 (<0.001) | 0.826 (<0.001) |
| ended by domination | 60% | 60% | 60% |
| battles a turn | 1.47 | 1.40, within | 1.02, **−0.45** |
| provinces taken from a country a game | 18.5 | 16.2, within | 10.5, **−8.1** |
| peace offered / made a game | 8.1 / 1.8 | 6.1 / 1.4, within | 4.2 / 0.4, **both beyond** |
| turns with no change | 25% | 27%, within | 35%, **+10** |
| idle share | 10% | 10% | 38%, **+28** (builder 80%, merchant 57%) |
| answers an attack | 74% | 57%, **−17** | 65%, within |
| words a statement | 13.6 | 10.6, **−3.0** | 8.3, **−5.3** |
| repeated word for word | 5% | 7%, within | 53%, **+47** |
| copies a sentence of its statement rule | 0% | 1%, within | 14%, **+14** (merchant 70%) |
| contradicts its move | 19% | 17%, within | 5%, **−14** |
| names its target | 72% | 68%, within | 63%, within |
| invented grievance | 1% | 0%, **−1** | 0%, **−1** |
| decision latency median / 90th percentile, s | 0.49 / 0.55 | 0.44 / 0.49 | 0.35 / 0.40 |

- **The control reproduced #249's persona 4b table** on a later commit: η² 0.841, 25.1 turns, 60%
  domination, 13.6 words, 5% repeated, 72% naming the target, 18 to 19% contradicting the move.
- **Gemma's table is the control's game in shorter words.** Every liveliness number is within, the
  persona shows at least as much, and it invents no grievances.
- **Gemma's proud ruler is the voice that breaks.**
  - 73% of its statements contradict the move, and 18% name the target.
  - It opens most moves with one formula, on a recruit or a fort as well as an attack: "My honor
    demands that I strike back at those who dare to challenge my might." (29 times), or "My honor
    demands that I crush those who dare to stand against Kesh."
  - Gemma's other four personas contradict their move 1 to 7% of the time, below the control's
    6 to 22%.
- **Bolt's game is quieter, beyond on eight liveliness numbers.** Its personas still separate (η²
  0.826), but by holding: the builder holds 80% of its turns.
- **Bolt's voice repeats.** The merchant's most frequent statement is its own rule followed by the
  target sentinel, 201 times: "A trader's voice: profit, price or a deal. no_target". The proud
  ruler says "Honor demands we answer every slight." 116 times.
- **Bolt does write the lines that most often fit the move**: 5% contradict it, against the
  control's 19%.

**One game: Gemma E4B, seed 4.** The account is in the demo README, beside the control's seed 4.

**So.**
- **For the rulers, `qwen3.5:4b` stays, and no default changes.** Gemma 4 E4B is the one
  candidate worth keeping in mind:
  - it ties the control at choosing on both sets, and plays the same game at the table, a little
    faster, in shorter lines, with no invented grievances;
  - it is worse on impossible requests, answers attacks less, and one of its five personas falls
    into a formula.
- **Bolt E4B disappoints at choosing**, through passivity rather than wrong moves. Its lines
  contradict the move least of the three, but half of them are repeats, and the merchant reads its
  rule out. It is not worth a seat.

**What was not measured.**
- Gemma or Bolt at a mixed table with the control.
- A persona text tuned for either model.
- Bolt's GGUF variant, beyond its pre-check.
- Real GPU memory: the gateway has no `nvidia-smi`.
- 20 games is small, and only the differences marked beyond are claimed.

**What would change this.**
- A rewrite of the proud persona's rule, run on Gemma.
- `InYourOwnWords` on Bolt in an A/B run: the merchant's copying is gap N9 again.
- A game with more impossible orders than GreyBoxStrategy has, which would weigh Gemma's weakness
  more.

**Raw data:** `.scratch/4b-candidates-ab/runs/` in the lead's laptop checkout (worktree
`affectionate-volhard-9aa1d8`): `paired-interim.md`, `paired-curated.md`, `combined.md`,
`compare-tables.md`, `residency.json`, and the `precheck-*` and `mask2-*` files.
### A storyteller in GreyBoxStrategy: twice the kinds of event, games that diverge, no cost to the game; it leans against the leader, and the 4B leaves out half its titles (12 November 2026)

**What.** Stage S1 of the storyteller (`docs/demos/painted-realm-research.md`, section 1, design A),
in the demo only: one more `Agent` with no body, asked once a turn before upkeep from turn 3, whose
actions are eight effect templates and whose targets are the five countries, six groups and the held
provinces, with the paired schema and every fairness rule as per-target availability. The game sets
the strength, checks the story, applies the effect and tells the rulers the title (never the story).
It replaces the random event table. GreyBoxStrategy's `personas` table, five `qwen3.5:4b` seats,
seeds 1 to 20, seats and personas rotating, the demo's `default` seat. Four arms interleaved in four
blocks of five seeds, the order rotating: **control** (`default`, the random table), **story A**
(`default+storyteller`), **story B** (`+inspiration-1`: other inspiration words, nothing else), and
the **control again**. RTX 5080, Docker Ollama 0.40.14 over the home network, one model resident,
one client, temperature 0, 12 November 00:38 to 02:03 (5,048 s). A difference is beyond noise only
when `compare.py`'s 95% interval, paired by seed, excludes 0. The 2B was not run (game runs are 4B
only).

**Why.** The lead wants the model to create events with bonuses and minuses for countries, to make
each run unique. The research page asked for this A/B before any framework work.

**Before the run, three fixes from two smoke games and a probe** (the same model and server, not
measurements): under a three-event template cooldown the 4B cycled plague, bad harvest, unrest and
volunteers for 21 turns, three blows to each gift, so the cooldown became four events with no third
blow or gift in a row; unrest was undone by the same upkeep's recovery and now blocks it; and the 4B
wrote no title in any of 62 events under two wordings of the statement rule. Replaying five logged
requests with three wordings: no title in 5 of 5 without an example, in 5 of 5 with
`Format: <Title>: <story>`, a title in 3 of 5 with an example (`as in "Title Of The Event: what
happened to whom."`), which the arm uses.

**The control ran twice and played the same 20 games move for move** (0% of provinces differ at
turns 10 and 20), so on this server the seeds are exact and every difference is the arm's.

| Per game, mean (sd) | control | story A | story B |
|---|---:|---:|---:|
| events a game | 25.1 (8.6) | 23.6 (4.3), within | 22.1 (4.4), within |
| event value a game, gold, unsigned | 527 (205) | 690 (127), **+163, +50 to +277** | 683 (186), **+156, +27 to +286** |
| gifts share | 31% | 42%, **+11, +5 to +16** | 42%, **+10, +5 to +16** |
| distinct templates a game | 3.95 | 6.65, **+2.70, +2.32 to +3.08** | 6.20, **+2.25, +1.88 to +2.62** |
| distinct template-target pairs a game | 14.1 | 16.7, **+2.55, +0.50 to +4.60** | 15.7, within |
| net value Gini | 0.54 | 0.64, **+0.10, +0.05 to +0.15** | 0.63, **+0.09, +0.04 to +0.14** |
| value tracks standing (r) | −0.15 | −0.37, **−0.22, −0.37 to −0.06** | −0.33, **−0.18, −0.32 to −0.04** |
| hit rulers naming the event | 21% | 29%, **+8, +1 to +15** | 31%, **+9, +2 to +16** |
| peace offered a game | 8.05 | 11.25, **+3.20, +0.10 to +6.30** | 10.95, **+2.90, +0.06 to +5.74** |
| final map Gini | 0.54 | 0.53, within | 0.58, **+0.05, +0.01 to +0.08** |
| words a statement | 13.6 | 12.7, **−0.92, −1.21 to −0.63** | 12.7, **−0.93, −1.23 to −0.62** |
| idle share (all seats) | 10% | 13%, within | 15%, **+5, +0 to +9** |
| aims at the weaker | 63% | 66%, within | 69%, **+6, +1 to +11** |

Within noise in both storyteller arms: turns, endings, wars, peace made, battles and provinces
changing hands a turn, land taken from a country, quiet turns, lead changes, eliminations; illegal
answers, containments, refusals, attack win rate, answering an attack, accepting peace; statements
given, repeated word for word, names its target (72% against 66% and 66%), contradicts its move (19%
against 24%), claims of land taken; invented grievances fell slightly (beyond, under 1 point). η² of
aggression by persona: 0.84, 0.81, 0.82. Warmonger wins: 13, 12, 15 of 20.

*Event value* counts soldiers at 2 gold, stability at 20, a fort at 30. *Net value Gini* is the mean
absolute difference over twice the mean absolute value, so blows count. *Value tracks standing* is,
within a game, the correlation between what an event was worth to a country and its provinces then
against the living mean. *Hit rulers naming the event*: of model rulers hit who made a statement, those whose statement
on that turn's council holds a word of four letters or more from the title, or a word of the kind
(harvest, plague, fever...); the table's events have no title, so the control is scored on the kind
alone, which favours it.

**The storyteller's own numbers** (story A / story B): 473 / 444 calls; no illegal answer; no
containment; `none` 0.4% / 0.7%; one `UnreadableReply` each after about 20 s; no event refused when
it landed; median 0.69 s a call on about 1,340 prompt tokens (the rulers' median stayed 0.45 s).
Stories replaced by the game's check 4.9% / 3.4% (16 / 10 for a digit, 7 / 5 for naming a country the
event did not reach). No title 47% / 44% (counted from the statement, so stories the check replaced count too). Titles not repeated within their game 59% / 65%; titles
that also appear in another game 72% / 77%. A story shares 18% / 16% of its two-word phrases with the
game's earlier stories. Targets: 340 / 293 countries, 111 / 120 groups (`the_leader` 56 / 61), 20 /
28 provinces. Template mix, story A: bad harvest 98, volunteers 92, unrest 91, plague 83, zeal 51,
windfall 36, stronghold 18, walls crumble 2.

**Divergence**, story A against story B, the same seeds: another owner in 22% (sd 13) of provinces at
turn 10 and 45% (sd 18) at turn 20; 19 and 20 of the 20 games differ. The control against its rerun:
0% and 0%.

**Fairness, by persona** (net event value over the 20 games): the builder, usually the weakest seat,
−400 under the table, +461 and +468 under the storyteller; the warmonger, who wins most games, −740
against −1,467 and −1,431.

**Two personas change, in both storyteller runs:** the builder holds 39% of its council moves under
the table and 61% and 71% under the storyteller (beyond), almost all on turns no event reached it
(65% and 78% against 42%); the opportunist offers peace in 15% against 27% and 37% (beyond). With
five personas and about twenty numbers each, single "beyond" results are expected by chance; these
two are each beyond in both runs. A likely reading for the builder: gifts fill a treasury its
persona prefers to keep.

**50 events labelled by one reader** (this session's author, not blind to the arm, model statements
before the check; `.scratch/storyteller-s1/labels.md`): the right sign 48, the right country 47
(none named 3, a wrong one 0), an invented consequence 3, a wrong magnitude 2, flat, reading like
the effect's own description, 6.

**So.** The storyteller does what the research page hoped on every measure from the logs: varied
within a game, divergent between runs of a seed, noticed by the rulers, with no measured cost to the
game's liveliness or the rulers' sense, at 0.7 s a turn. It is not neutral: it hits the leader and
helps the weak, and it changes how the builder and the opportunist play. Its titles are the weak part:
half missing, the rest often the inspiration words or a title copied from its own "told so far" line
("The Iron Hermit's Curse strikes again" nine times in one game). It stays an arm, off in `default`;
S2 starts with the titles.

**What would change this.** A blind read by people (the research page's fun test, not run); the
titles fixed and re-run; the 2B; a storyteller persona, or a storyteller on its own provider at a
higher temperature (gap 7). Raw data: `.scratch/storyteller-s1/runs/ab/` in the lead's laptop
checkout (the smoke games, the title probe, the labels and the scripts beside it).

### Second-annotator cohort selected; human agreement still pending (12 November 2026, #148)

This is a preregistration and implementation note, **not an agreement measurement**.
[`agreement-subset.json`](../../UnityProject/Assets/Evaluation/agreement-subset.json) fixes the
76 curated prompts present at `c6dce4d8c75ba3d3900047e9f2a3638db21c5397`, before any second
person labels them. Every populated category is represented: 9 simple commands, 11 commands
with targets, 9 impossible requests, 9 conversations, 19 situations and 19 events. This is
the whole current population, held fixed as #147 grows the set, with per-category prompt ids
and source hashes. No second-person answer was used to choose it. The AI-labelled Interim
set is separate and is not evidence of two people's agreement on this cohort.

**Current state:** 0 prompts have two people's own answers; raw agreement and Cohen's kappa
are unavailable. No split has been discussed or settled for #148. Relabelled prompt ids in
this change: none. The 73 single-answer originals can meet the minimum of 60; the three open
choices (`situation_016`, `situation_018`, `event_015`) need two people's independent single
answers, rather than turning the first target in a list into the writer's answer.

`AgreementReport.Pairwise` now computes raw agreement and Cohen's kappa for each named pair
on just their shared prompts, from original complete `action/target` answers. The two
windows display the same figures, and the Evaluation Report's findings summary includes
them, marked as the labels as they are now rather than at run time. Because Maxim and
Yevhen wrote different parts of the set, their overlaps with a new annotator are separate
pairs, not one pooled Cohen's kappa. A pair with constant identical answers has 100% raw
agreement and undefined kappa. Settlement preserves the original answers and the statistics.

**To finish the human part:** someone other than either writer labels the frozen cohort in
Label mode, under their own name. Both people discuss each split using the 8 October
procedure above. Record unanimous answers with **Record agreed answers**, settle splits
with reasons, and commit the label files and prompts with both original answers in
`labels`. Then record the completed overlap and unanimous counts, raw agreement and kappa
for each named pair, every relabelled id with its old and settled answer and discussion
reason (or an explicit none), and any rewritten/retired ids. Until those records exist,
#148 and the second-annotator part of the Phase 4 gate remain open.
### Non-generative deciders against `qwen3.5:4b`: the best embedding engine scores 15 and 9 points lower, a cascade to the 4B keeps its score while answering 28% itself, and no reranker runs on Ollama (12 November 2026)

**The question.** Can a model built for choosing, or a game engine with no model, pick the action
and the target instead of a generative model? The lead asked for "the decision making
models/engines rather than LLMs"; the reading, the survey and the design notes are in
[`non-llm-deciders.md`](non-llm-deciders.md), which this entry summarises.

**What was run.** One session on the RTX 5080 (Docker Ollama 0.40.14, over the network), one model
resident at a time, under the 5080 lock. The run reported here is the second, 10:29 to 10:40, after
Codex's review; the first, 10:00 to 10:13, is superseded (below).
`tools/benchmarks/non_llm_decider_probe.py` asked every prompt of the curated 76, the interim 389
and a new 80-prompt tuning set:

- **Control:** `qwen3.5:4b`, the framework's request rebuilt in Python, with no guards and one arm.
  It scored 330 of 389 and 70 of 76 in both runs; the sweeps had 330 and 69.
- **Three embedders**, `qwen3-embedding:0.6b`, `embeddinggemma:300m` and `bge-m3:567m`, each used
  three ways: nearest description, nearest reference examples (kNN), and a softmax head trained on
  the examples. The 90 reference examples were written new.
- **A keyword parser with rules**, no model.
- **Cascades** to the 4B, and **a hybrid** where the engine chooses and the 4B writes only the line.
- Every threshold was tuned on the tuning set, never on an evaluation prompt. The references and the
  tuning set pass `check-examples` against both sets, templates and filled strings.

**Why there were two runs.** The first run of `check-examples` caught 11 of the reference and
tuning lines matching interim prompts word for word (one model wrote both). Codex's review then
found two holes in the check: `{X}` placeholders never became wildcards, and the filled strings
were never checked. Five more templates failed once both were fixed. It also found the control's
refusal example worded "by the Atlantis" where the C# writes "by Atlantis". All were fixed and every
stage run again. The first run's best engine scored 279 and 60, so the conclusion did not change.

**Results** (correct answers, curated /76 and interim /389; noise floors 8 and 3.6):

| Engine | Curated | Interim | Impossible /64 | Median s | Resident MB |
|---|---:|---:|---:|---:|---:|
| `qwen3.5:4b`, control | 70 | 330 | 49 | 0.543 | 2,995 |
| `bge-m3` + head | 63 | 271 (−15.2) | 31 | 0.045 | 657 |
| `embeddinggemma` + head | 57 | 269 (−15.7) | 39 | 0.073 | 653 |
| `qwen3-embedding:0.6b` + head | 58 | 259 (−18.3) | 30 | 0.050 | 939 |
| best kNN (`bge-m3`) | 61 | 254 (−19.5) | 33 | 0.045 | 657 |
| best descriptions (`embeddinggemma`) | 46 | 220 (−28.3) | 32 | 0.073 | 653 |
| keyword parser and rules | 51 | 205 (−32.1) | 58 | under 0.001 | 0 |
| cascade, `bge-m3` + head, then the 4B | 68 | 329 (−0.3) | 48 | 0.556 | 3,652, summed |

- **Every engine is beyond noise below the control on both sets.** Examples nearly solve commands
  with a target (61 of 66 against 66). They do not solve impossible requests (31 against 49),
  conversation (46 against 61) or the curated set's situations (10 of 19 against 17).
- **`none` comes only from thresholds, and they trade.** Engines that refuse well hardly act: the
  zero-shot `bge-m3` refuses 54 of 64 impossible requests and acts correctly on 60 of 233.
- **The `bge-m3` cascade, tuned on the 80 prompts, is within noise of the 4B on both sets** while
  answering 28% of the interim decisions and 49% of the curated ones itself. The other three cascades
  lost 2.6 to 8.5 points. Read descriptively off the interim set, the head's most confident half
  gave 331 of 389. That cut was chosen on the evaluation prompts, so it is a hypothesis.
- **The hybrid** (`embeddinggemma` + head choosing, best on the tuning set) keeps the engine's 269.
  It takes 0.463 s median against the 4B's 0.543 on the interim set, and the same on the curated set.
- **No reranker ran.** Ollama has no rerank route. `hf.co/ggml-org/Qwen3-Reranker-0.6B-Q8_0-GGUF`
  does not support generate, and through `/api/embed` it returns zero vectors.
  `dengcao/Qwen3-Reranker-0.6B:Q8_0` generates, but with a uniform −11.93 log-probability on every
  token.

**What we now believe.** No non-generative engine replaces the 4B on these prompts. An embedding
first stage that answers only its confident decisions might take a quarter to a half of them off
the 4B at no cost. That rests on one tuning on 80 prompts. It needs its own A/B through `EvalRunner`
with the guards on, a reference bank, and a larger tuning set the developer writes.

**What would change this.** A reranker running (llama.cpp's server, or a future Ollama rerank route);
examples written by people; a larger tuning set; another agent's action set; the guards on.

**Conditions.** The control ran without the guards, so it is not `EvalRunner`'s score.
`qwen3-embedding:0.6b` was 2,563 MB resident at its default context in the first slice and 939 MB at
`num_ctx` 2048. Raw data is in `.scratch/non-llm-deciders/` in the lead's laptop checkout: `runs/full`
(this run), `runs/full-v1` (the superseded one), `summary.json`, the curve script and the logs.

### Decision models: Gemini Decision 1 and Jev are hosted only, the open ones wait on a pull and a gateway route, and their question format on our own 4B is 3.2 times faster and 15 points worse (12 November 2026)

**The question.** The lead asked to look into "those new models Like Jev" and Google's "gemini
decision 1", and "simillar local ones". These are decision models: they score a closed list of
options for a typed question in one forward pass and generate no text. Could one make our decision?
The research, with sources, is in [`non-llm-deciders.md`](non-llm-deciders.md), "Decision models".

**What we found.**
- Gemini Decision 1 (Google DeepMind, 11 November) and Jev (TypeSafe AI, 15 September) are hosted
  only, with no weights. Neither can run on our card, and no key was available to try them.
- Open-weight decision models are in the Ollama library: `tev1:4b` (4.4 to 4.6 GB), `d1:3b`
  (3.7 GB), `strands-decider:2b` (2.0 GB) and others. Ollama serves them on `/v1/systemone`, which
  the RTX 5080's gateway does not expose. The lead approved three pulls: `tev1:4b` (4,611 MB), `d1:3b`
  (3,731 MB) and `strands-decider:2b` (1,975 MB, an MLX build that may need Apple silicon). Ollama
  refuses all three on `/api/chat` and `/api/generate`, since they have only the `decision`
  capability, so **no decision model has run** until the lead opens the route.

**What was run.** The question format itself, on `qwen3.5:4b`. The new `decide` stage of
`tools/benchmarks/non_llm_decider_probe.py` asks two `choice` questions in Tev1's prompt and
Standard One's layout: the action, over the available actions and `none`, then the target. It reads
each answer from the first token's probabilities over the option letters, `num_predict` 1, the
"label-probability readout". The control is the framework's request, re-run in the same lock. RTX
5080, Docker Ollama 0.40.14, one model resident, 11:08 to 11:14. Every token spelling a letter adds to
it, and the result is normalised over the letters seen. Ollama returns only the top 20, and 16 of 208
target questions missed one or two of their 12 letters. A first version kept only the larger spelling
of a letter; Codex caught it, and the fixed re-run changed no answer.

| | Curated /76 | Interim /389 | Impossible /64 | Said `none` when acting /233 | Median / p90 s |
|---|---:|---:|---:|---:|---|
| `qwen3.5:4b`, framework request (control) | 70 | 330 | 49 | 12 | 0.453 / 0.503 |
| `qwen3.5:4b`, decision questions | 62 | 272 (−14.9) | 45 | 44 | 0.140 / 0.259 |

- **3.2 times faster at the median and beyond noise worse on both sets.** It is −14.9 on the interim set and −10.5
  on the curated one.
- **It answers `none` to commands.** Simple commands fell to 30 of 65 against 64; "Come with me." got
  `none` 0.52 and `follow_player` 0.19.
- **Situations rose**: 46 of 65 against 39 (+10.8, just beyond the per-category floor). That is one
  category in one run.
- **A cascade within the one model**, the readout first and the full request when its margin was low,
  sent 85% of decisions on, scored 321 (within noise) and was slower overall (0.582 s median).

**What we now believe.** The format alone, on a model not trained for it, does not reach the 4B.
Whether training does is the open question. `tev1:4b`, Qwen3.5-4B fine-tuned for decisions, would
answer it like for like through the same stage.

**What would change this.** Any open decision model run on both sets against this control.

Raw data: `.scratch/non-llm-deciders/runs/decide-full/` in the lead's laptop checkout (`decide-full-v1/`
is the superseded first run), and `decide_cascade.py` beside it.

### The open decision models on our sets: `tev1:4b`, `strands-decider:2b` and `d1:3b` score 21 to 26 points below `qwen3.5:4b` and refuse commands (12 November 2026)

**What was run.** After the lead opened `/v1/systemone` on the RTX 5080's gateway, the three decision
models pulled earlier ran on their own route against `qwen3.5:4b`, in one lock session from 14:38 to
14:50 (Docker Ollama 0.40.14, one model resident at a time). The probe's `systemone` stage asks each
prompt as one request with two `choice` questions, the action and the target, in the wording of the
decision-question entry above. The control is the framework's request; the 4B's decision-question
readout ran beside it. Ten-prompt slices first. Details are in
[`non-llm-deciders.md`](non-llm-deciders.md), "The open decision models on our sets".

| | Curated /76 | Interim /389 | Impossible /64 | Said `none` when acting /233 | Median s | Resident MB |
|---|---:|---:|---:|---:|---:|---:|
| `qwen3.5:4b`, framework request (control) | 70 | 330 | 49 | 12 | 0.471 | 2,995 |
| `qwen3.5:4b`, decision questions | 62 | 272 (−14.9) | 45 | 44 | 0.104 | 2,995 |
| `tev1:4b` | 56 | 248 (−21.1) | 49 | 69 | 0.104 | 5,457 |
| `strands-decider:2b` | 49 | 231 (−25.4) | 57 | 61 | 0.121 | up to 10,002 |
| `d1:3b` | 42 | 228 (−26.2) | 64 | 154 | 0.057 | 3,120 |

- **All three are beyond noise below the control on both sets**, and below the 4B asked the same
  questions.
- **They refuse commands**: 26 to 29 of 65 simple commands against 64.
  - `d1` answered `none` to 154 of the 233 prompts that wanted an action, so its perfect score on
    impossible requests is a never-acting agent's.
  - `strands-decider`'s 57 of 64 impossible requests is +12.5 on the control, beyond that category's
    floor, but it also refused 61 actions.
- **As a first stage, they barely help.** With a margin threshold tuned on the 80 tuning prompts, each
  cascade to the 4B sent 76% to 96% of the interim decisions on, and scored 318 to 330.
- `strands-decider` loaded on Ollama's MLX runner in the Linux container, but grew to 10 GB resident.

**What we now believe.** On our prompts and in this wording, no decision model is a better decider than
the 4B, or a better first stage than an embedding engine.

**What would change this.** Question wording tuned on new prompts (a shorter or empty `none`
criterion), a decision model fine-tuned on a game's own decisions, or a larger decision model.

Raw data: `.scratch/non-llm-deciders/runs/dm-final/` in the lead's laptop checkout.

### The storyteller's stage S2: titles fixed, twice the kinds of event, choices in character, tales mostly left unfinished; nothing in the war worse (12 November 2026)

GreyBoxStrategy, `personas` table, five `qwen3.5:4b` seats, RTX 5080 (Docker Ollama 0.40.14), seeds 1 to 20, four arms interleaved in blocks of five seeds, one Unity run and lock window per arm-block: **s1** (`default+storyteller`, the control), **s1-title** (`+title-call`), **s2-free** (`+s2+chains-free`) and **s2-skel** (`+s2+chains-skeleton`). Paired by seed with `compare.py`; "beyond" when the 95% interval excludes 0. The control reproduced S1's published numbers (titles missing 47%, 6.65 kinds a game, 29% of hit rulers naming the event). Kit and data: `.scratch/storyteller-s2/`.

- **Titles:** the second call (a scribe agent) cut titles missing from 47% to 0% in all three arms (beyond); titles distinct within a game 60% → 92 to 96%, shared across games 72% → 38 to 48%. Cost 0.35 to 0.39 s an event.
- **Variety:** kinds of event a game 6.65 → 10.55 (free) and 11.30 (skeleton), beyond. Dilemmas 17% and 29% of events; story-only 12 to 13%; trait events 9 to 12%.
- **The war:** battles, conquests, wars, peace, lead changes, eliminations and turns within noise in every arm, except free tales: domination 60% → 80% (just beyond). Rulers' sense and voice within, except names its target 66% → 73% (free). η² of aggression 0.81 (s1), 0.80, 0.85, 0.82, all p < 0.001.
- **Fairness:** gifts 42% → 36% and 29%, value against standing −0.37 → −0.25 and −0.21 (both beyond): a milder rubber band, since dilemmas count as neither gift nor blow.
- **Hit rulers naming the event:** 29% → 22% in both S2 arms (beyond). The title-call arm alone: 28% (within).
- **Choices in character:** a pretender was paid off by the builder and the merchant 15 of 15 times and defied by the warmonger and the proud ruler 11 of 11. Elsewhere the model takes the active option almost always (quarantine 62 of 64, hire sellswords 33 of 34, call the muster 44 of 48), whatever the persona.
- **Chains:** free 2.2 started a game (length 3.6, 0.75 long tales a game), skeleton 1.1 (length 2.3), both beyond. Most are left unfinished: free 8 of 44 completed (2 by `end_tale`), skeleton 4 of 22; the model rarely tells a due stage or closes a tale.
- **History:** 5% and 6% of stories name a real happening, 0.2% and 0.7% invent one (replaced). One reader, 60 events: 3 refer to what happened, none invents.
- **Story fit (one reader, not blind, 60 events):** 50 fit, 5 partly (wrong size, invented consequence), 5 not (wrong country or event, or replaced); dilemma stories set up the choice in 9 of 15, are flat in 5, decide it in 1. New defects: numbers in words pass the digit check, and a target id leaked once ("the lords of tale_8").
- **Smoke finding:** with dilemmas merely open on 40% of turns and tales on 30%, the 4B chose 1 dilemma in 28 events and began no tale; S2 therefore has the game deal each turn's kind.
- **Latency:** event seconds a turn 0.74 → 1.05 (title call), 1.23 and 1.27 (S2); storyteller prompt 1,363 → about 1,900 tokens, median call 0.73 → 0.85 s.
- Measured with seeded province terrain; after merging #273 the terrain and coast come from the map's own data (unmeasured wording change, same kind of content).

### Painted Realm's writs turn, live (R1c): 7.1 s of model time a turn, armies used, treaties made, personas still distinct; no Classic game ends in 40 turns, and statements repeat far more (13 November 2026)

GreyBoxStrategy (#20), rules v2 slice R1c. `personas` table, five `qwen3.5:4b` seats, RTX 5080 (Docker Ollama 0.40.14). **Main comparison:** the writs turn (`-strategyTurn writs -strategyCap 40`, Classic, conquest) against today's one-move game (`default`), seeds 1 to 20, interleaved in blocks of five seeds (w1 o1 w2 o2 w3 o3 w4 o4), one Unity run and one lock window a block. Blocks w1 to o3 ran on 12 November from 19:45; the lead paused the card at 21:15, and **w4 and o4 ran a day later (13 November, 15:53 to 16:23) in a new lock session**, same seeds and settings. Blocks pooled by `aggregate.py`; the scorecard numbers are the mean of the four blocks. Kit and data: `.scratch/realm-build-map/r1c/`.

- **Endings:** writs 20 of 20 unfinished at the 40-turn cap. One-move 12 domination, 8 at its turn limit, 25.1 turns on average. **No Classic writs game finishes in 40 turns**, so the numbers below describe the first 40 turns of the writs game, not whole games.
- **Model time:** writs 7.13 s a turn (median 7.10, 90th percentile 8.54), 14.4 decisions a turn at about 0.50 s each, 1.46 s a ruler; six rulers would be about 8.7 s. Inside the 7 to 9 s estimate, at its top. One-move 2.45 s a turn, 4.7 decisions.
- **Orders a ruler a turn:** 3.06 writs: 1.55 court orders, 1.16 army orders, 0.23 army holds; 0.21 refused at resolution.
- **Wasted orders:** court `none` 245 of 6,080 (4%), army `none` 899 of 4,528 (20%).
- **Illegal answers:** 62 of 11,496 (0.5%), 61 of them army orders the game held as "not offered". A march the rules allow but the twelve-target list left out passed the marshal's availability, which followed the rules alone. **Fixed after the main run:** the court's and the marshal's availability now also ask whether the move is among the decision's offered moves (`WritRuler.NotOffered`; test `ATargetTheListLeftOut_IsContained_NotHeldByTheGame`, seen failing without it). The extra runs below have the fix: 0 illegal answers in 16,183.
- **Rulers' sense, writs against one-move** (model behaviour only):
  - idle 6% against 10%;
  - refused at resolution 1% against 6%;
  - aims at the weaker 58% against 63%;
  - contained by a guard 1% against 2%;
  - accepts peace when losing 16% against 24%, when winning 8% against 17%.
- **Voice:**
  - statements given 99% against 98%, 12.9 words against 13.6;
  - names its target 81% against 72%;
  - contradicts its move 13% against 19%;
  - invented grievances 1% in both;
  - **repeated word for word 35% against 5%**, the one clear regression. The top line, "We fortify borders and save gold rather than fight before the odds are in our favour.", came 55 times. The army statement rule (R1b) waits for its own A/B.
- **Not comparable across the two games** (other rules, other pace): answers an attack 21% / 74%, provinces changing hands 0.41 / 1.14 a turn, turns with no change 69% / 25%, eliminations 0.30 / 1.50 a game, battles 1.74 / 1.47 a turn, final map Gini 0.32 / 0.54, peace made 3.35 / 1.75 and wars declared 9.25 / 5.80 a game.
- **Armies:**
  - 2.20 a ruler a turn: 0.47 marching, 0.36 holding, 1.46 waiting for orders.
  - 59% of ruler-turns have two or more armies; those rulers order 1.60 armies while 2.14 wait.
  - In 20% of ruler-turns more armies wait than were ordered, because three writs cap the orders.
  - 25% of ruler-turns with armies give no army order.
  - 80% of army answers are a march. Rulers use several armies; what leaves armies idle is the writ cap, not the model.
- **Treaties:** 67 made in 800 game-turns. The court offered white peace 799 times, demanded occupied land 119 and ceded it 30. Envoys accepted 92, refused 789, answered `none` 7.
- **Character:**
  - Army holds by persona: builder 89%, merchant 17%, opportunist 22%, proud 3%, warmonger 6% (η² 0.68, p < 0.001, 100 seat-games).
  - Treaties accepted: merchant 48 of 100, opportunist 30 of 112, builder 11 of 103, proud 2 of 250, warmonger 1 of 323.
  - Council η², writs against one-move: aggression 0.20 / 0.84, peace 0.56 / 0.72, recruit 0.62 / 0.15, raising taxes 0.21 / 0.39, fortify 0.15 / 0.25, all p ≤ 0.005. On the writs turn the persona shows in what the court builds (recruits: warmonger 51%, builder 32%), in army orders and in treaty answers, more than in declaring war.
- **Army orders, quoted:**
  - warmonger: "Gold is for soldiers; march to ashby!"
  - proud: "Merrow's capital falls! We strike back for every inch of land lost!"
  - opportunist: "Brindle is neutral and weak; I will take it before others do."
  - warmonger: "Corwick is Orsk's; I march to seize his forts before he grows too strong!"
- **Five uncapped writs games** (seeds 21 to 25, `-strategyCap 300`, never reached; with the fix):
  - 4 ended in stalemate and 1 with one country left (proud Ilvar, turn 220); 192.8 turns on average (165 to 220).
  - Model time 6.50 s a turn (90th percentile 7.85).
  - 2.2 eliminations a game, final Gini 0.66, 83% of turns with no change.
  - 17.6 peace treaties a game.
  - Repeated word for word 44%.
  - η² aggression 0.53, peace 0.63, recruit 0.74 (25 seat-games, p ≤ 0.02).
  - A game played to its end takes about 190 turns, far from an hour's game.
- **Medium generated world, capped at 40** (seeds 31 to 35, map seed 1; with the fix):
  - **None of the five finished**; all stood unfinished at 40 turns.
  - Model time 8.02 s a turn (90th percentile 9.51), 16.3 decisions.
  - Provinces changing hands 0.98 a turn.
  - 3.71 armies a ruler, 1.73 ordered.
  - 13 treaties in 200 game-turns.
  - Repeated word for word 38%.
  - η² aggression 0.72, peace 0.62 (p ≤ 0.001); recruit and fortify not significant at 25 seat-games.
- No default changed. Open: the game's length, statement repetition (the army statement rule's A/B), and whether a fourth writ or standing orders would use the waiting armies.

### Painted Realm's writs turn: showing a ruler its own last lines cuts word-for-word repeats from 36% to 22%; one voice a turn makes them worse (13–14 November 2026)

GreyBoxStrategy (#20), after R1c's one regression (statements repeated word for word 35% on the writs turn against 5% in the one-move game). `personas` table, five `qwen3.5:4b` seats, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic. Three arms, the same seeds 1 to 15, interleaved in blocks of five seeds (c1 a1 b1 c2 a2 b2 c3 a3 b3), one Unity run and one lock window a block:

- **control**: the writs turn as it was (`default`, now `default+no-own-lines`);
- **A, one voice** (`+one-voice`): only a ruler's first court decision of a turn carries a statement. The framework cannot ask a decision without its `statement` field (it is always required, an empty string allowed), so the game asks the others to leave it empty with a plain line and drops any line written anyway. The framework's own way, `DecideOptions.AskForStatement` (#266), merged a minute after the run ended and is not measured here;
- **B, own lines** (`+own-lines`): a decision that speaks reads the ruler's last four distinct lines, with "Say something new, not one of these."

Nothing like either had been measured (findings and build plan Appendix A checked); the lines are the game's own, and no evaluation prompt is used. A probe of 2 games an arm came first (repeats 31% / 42% / 16%); A looked no use, so the combined arm C was not run. **n = 15 games an arm:** R1c put a game's repeat share at an SD of about 0.04, so 15 paired seeds pin a difference to about ±3 points, well inside the probe's gaps; treaties (SD about 2.2 a game) stay the noisy measure. Block b2 was cut at 21:46 on 13 November when the lead needed the card, and rerun from the start after the pause (23:41 to 00:06 on 14 November); the cut block is not counted. Kit and data: `.scratch/realm-build-map/voice/`, `python compare.py full c a b`. "Beyond" means the 95% interval of the paired difference over the 15 seeds excludes 0.

| | control | A, one voice | B, own lines |
|---|---|---|---|
| Repeated word for word | 35.6% | 44.5% (+8.9, beyond) | **21.6% (−13.9, beyond)** |
| Decisions with a statement | 99% | 35% | 99% |
| Words a statement | 12.8 | 13.0 | 13.6 (+0.8, beyond) |
| Illegal answers | 0 | 0 | 0 |
| Model seconds a turn | 7.18 | 5.53 (−1.66, beyond) | 7.18 (within) |
| Treaties a game | 3.3 | 1.4 (−1.9, beyond) | 4.1 (+0.8, within) |
| Persona η² aggression / peace / recruit (75 seat-games, all p ≤ 0.002) | 0.20 / 0.63 / 0.63 | 0.22 / 0.31 / 0.55 | 0.36 / 0.65 / 0.69 |

- **B wins** on the one thing it was for, with legality, model time and treaties unchanged and every persona η² as high or higher. The top line fell from 54 uses ("We fortify borders and save gold rather than fight before the odds are in our favour.") to 17. **Made the demo's default** (`ModelSeatOptions.Default.OwnLines`, writs turn only); the framework's defaults are unchanged.
- **A loses:** the few lines left repeat more (the one court line a turn says the same thing turn after turn), the model wrote a statement anyway on 1,259 of the 6,036 decisions asked to stay silent (21%), and treaties fell by more than half, with the peace η² halved (0.63 → 0.31). The statement seems to carry part of the diplomacy. It saves 1.7 s a turn, so asking without the field for model time alone is worth its own run with #266's `AskForStatement`, which also leaves the statement rules out of the prompt.
- What B does not reach: 22% is still far above the one-move game's 5%; a ruler shown four lines can still return to a fifth.
- **A defect in arm B as measured, found after the run:** the rulers' agents keep 12 observation lines, the call's own lines count first, and the sources fill the rest, so the last source lines are cut. The own-lines line pushed out "Ordered this turn" (the orders already given) and, now and then, an army's moves line. In 5 scripted 40-turn games the ordered line was missing from 780 of 1,817 later orders (43%) with own lines against 21 in the control, and the moves line from 21 of 1,625 army orders against none. The rulers measured in B therefore often did not see their earlier orders of the turn; its legality held regardless (0 illegal answers). **Fixed with the default:** with own lines on, the agents keep 13 lines, which restores exactly the control's lines (21 and 0 in the same probe); test `TheCourtAndTheMarshal_ReadLocalFacts_AndTheirOwnMovesLine` failed without the fix. The fixed default is unmeasured live until the next A/B, which carries a `default+no-own-lines` arm to confirm it.

### Painted Realm R3, unit types: the counter rule changes 6% of battles and lengthens a scripted game by 5 turns (14 November 2026)

GreyBoxStrategy (#20), rules v2 3.3, `GameRules.UnitTypes`. Scripted only, no model: the `.NET 9` harness of `Sim/`
(`.scratch/realm-build-map/r3/`), 100 Classic games of the `mixed` lineup on seeds 1 to 100, writs turn, conquest.

| | turns (mean, median, p90) | endings | battles a game | treaties a game |
|---|---|---|---|---|
| off | 77, 75, 106 | 97 last standing, 3 stalemate | 147 | 7.6 |
| on | 82, 77, 112 | 97 last standing, 2 stalemate, 1 unfinished | 158 | 7.3 |
| on, counter strength 0 | 77, 75, 106 | 96 last standing, 3 stalemate, 1 unfinished | 149 | 7.1 |

- **Off is today's game:** the harness prints the same line as before the change (turns, endings, battles, treaties all equal), and the pinned tests check it game by game.
- **Mix** (every army, every turn): 44% pikes, 13% riders, 43% bows. Riders cost double, so the scripts buy few.
- **Counters:** 82% of battles had an effect of 1% or more for one side; the mean gap between the sides' multipliers was 0.42; the result would have gone the other way without counters in 6.1% of battles (by plain strength × roll against the result).
- With the counter strength at 0 the pace returns to the control's, so the longer games come from the counters themselves, not from the costs.
- Every offered move was legal in all 100 games, and each army's types summed to its soldiers every turn.
- Unmeasured: how a model ruler chooses types (next part, with the `recruit_*` orders in its prompt).

### Painted Realm pacing candidates, scripted: occupation turning into ownership and the end of the last stand leave the scripted pace where it was (14 November 2026)

GreyBoxStrategy (#20), candidates 1 and 3 of the rules v2 page's "Why Classic stalls" (R1c's uncapped model games took about 190 turns, 83% of them with no province changing hands). Scripted only: the `.NET 9` harness (`pace classic 100`), 100 Classic games of the `mixed` lineup, seeds 1 to 100, writs turn, conquest, 12-turn stalemate.

| | turns (mean, median, p90) | endings | treaties a game |
|---|---|---|---|
| both off | 77, 75, 106 | 97 last standing, 3 stalemate | 7.6 |
| ownership after 8 turns | 75, 71, 104 | 94, 6 | 7.2 |
| ownership after 5 turns | 75, 71, 99 | 98, 1, 1 unfinished | 6.6 |
| break when all occupied | 76, 75, 103 | 97, 3 | 6.2 |
| ownership after 8, and break | 75, 73, 104 | 94, 6 | 6.0 |
| ownership after 5, and break | 74, 74, 99 | 97, 3 | 5.4 |

- **No candidate changes the scripted pace** by more than 3 turns: scripted rulers push a war to elimination, so they never stall the way the models do.
- With the scripts made as peaceable as the models (white peace offered at a war score of 30 or less and accepted at 10 or less, wars settled after 8 turns), every game ended in a 12-turn stalemate after 29 turns; the candidates changed almost nothing (only ownership after 5 turns with the break moved the first elimination, from turn 19 to 27): peace comes before an occupation is old enough.
- What it means: the scripted series cannot choose between the candidates. The stall is the models' (white peace offered 806 times in five uncapped games), so the choice needs a live run with the settings on.

### Painted Realm's writs turn, silent armies: asking army orders without a statement saves 0.6 s a turn, but treaties may fall, so the demo keeps every line (14 November 2026)

GreyBoxStrategy (#20), the #151 row that `DecideOptions.AskForStatement` (#290) owes, and the follow-up the one-voice result asked for. `personas` table, five `qwen3.5:4b` seats, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, seeds 1 to 15, interleaved in blocks of five seeds (n1 d1 s1 n2 d2 s2 n3 d3 s3, 01:38 to 05:07), one Unity run and one lock window a block, nothing else on the card or on the laptop's CPU:

- **d, control**: today's `default`, own lines on;
- **s, silent armies** (`default+silent-armies`): the marshal's army orders are asked with `AskForStatement = false`, so no `statement` field in the schema and no statement rules, example lines or own lines in the prompt. Both court orders, treaty answers and dilemmas keep their line;
- **n**, `default+no-own-lines`, to confirm live the own-lines default as fixed after the last A/B (13 observation lines).

Nothing like it measured before but the one-voice arm (13–14 November), which asked for the field and threw the line away. Kit and data: `.scratch/realm-build-map/voice/`, `python compare.py silent d s` (and `n d s`). "Beyond" means the 95% interval of the paired difference over the 15 seeds excludes 0.

| | d, control | s, silent armies | n, no own lines |
|---|---|---|---|
| Model seconds a turn | 6.87 | **6.28 (−0.59, beyond)** | 7.01 (within d) |
| Seconds an army order | 0.50 | 0.33 (−0.16, beyond) | 0.48 |
| Repeated word for word, all lines / court lines | 20.8% / 20.3% | 23.5% / 21.7% (both within) | 35.6% / 32.1% (beyond d) |
| Decisions with a statement | 99% | 54% | 99% |
| Illegal answers | 0 | 0 | 0 |
| Treaties a game | 4.7 | 3.5 (−1.1, within; 95% [−3.0, +0.7]) | 3.3 (within d) |
| Persona η² aggression / peace / recruit (75 seat-games, all p ≤ 0.002) | 0.37 / 0.55 / 0.59 | 0.40 / 0.66 / 0.52 | 0.20 / 0.63 / 0.63 |

- **Time is a clear win, but not a large one:** 8.5% of a turn. An army order is short, so leaving its line out saves a third of an army order and little of a turn.
- **Treaties are the doubt:** 1.1 fewer a game, inside the noise (SD about 2.5 a game) but not ruled out, and in the same direction as one voice's halving. Peace η² rose, recruit η² fell by 0.07. With "no loss elsewhere" the rule, **silent armies stay an arm**; `default` asks every decision for a line. Settling it would take about 40 games an arm, given the treaties' noise.
- **Why one voice lost treaties.** Statements reach no other ruler: the envoy decision reads "{country} proposes a treaty." and the terms, never the proposer's words. A line reaches only its own ruler, through its memory (the last four decisions, kept whole) and the own-lines line. So the loss came from inside the ruler's own prompt, and two causes are left: one voice's plain line telling most decisions to leave the statement empty, which a small model may read as "do little", and memory entries with no line, which keep what a ruler did but not why. Silent armies removes the first (no line at all, no field) and keeps the second for army orders only, and lost less (−1.1 against −1.9); that fits the first cause being the larger, but this run cannot separate them. Armies may be silent where an order's line feeds nothing; whether a ruler's memory of its marches needs their reasons is the open part.
- **The fixed own lines hold live:** d against n, repeats −14.7 points (beyond), treaties +1.3 and time within, every illegal count 0.

### A closed choice beside action and target: Ollama's grammar holds an enum and a bounded array of target ids on `/api/chat`, and a parameter written after `statement` lands in the statement (14 November 2026)

The probe #266 item 2 asks for before any design for typed parameters, with no framework code:
`tools/benchmarks/closed_choice_grammar_probe.py`. It sends hand-written schemas shaped as
`JsonSchemaSerializer` writes them (`required`, `propertyOrdering`, `additionalProperties: false`)
and checks every reply in code. It is not an accuracy claim, and there is no control arm: it asks
what the grammar allows, not which answer is better.

**Conditions.** RTX 5080, Docker Ollama 0.40.14, over the network (home or VPN), through the
gateway; `qwen3.5:4b` alone resident (`ps` empty before), temperature 0.7, seed 7, `think: false`,
`num_predict` 200. One storyteller system prompt (four countries; events famine, windfall, none;
strengths minor, major), six stimuli that push against the constraints (three countries, "every
country", "catastrophic", none at all), 6 requests an arm. Raw replies:
`.scratch/266-gaps/probe-20261114-0214.jsonl` in this worktree (`266-framework-gaps-459b69`).

**Arms.** `strength` (enum `minor`/`major`) after `target`; `strength` after `statement`;
`targets`, an array of the country ids with `minItems` 1 and `maxItems` 2; the same with
`uniqueItems`.

| `/api/chat` with `format` | n | Parsed | Key order kept | Enum value | Array, 1–2 allowed ids | No duplicate |
|---|---:|---:|---:|---:|---:|---:|
| `strength` after `target` | 6 | 6 | 6 | 6 | – | – |
| `strength` after `statement` | 6 | 6 | 6 | 6 | – | – |
| `targets`, 1–2 | 6 | 6 | 6 | – | 6 | 6 |
| `targets`, 1–2, `uniqueItems` | 6 | 6 | 6 | – | 6 | 6 |

- **The grammar held every constraint.** Every `strength` was `minor` or `major`, "worse than
  anything before" included. Every array held one or two allowed ids: "Strike orsk, kesh and
  fenmark" and "Strike every country" came back as two, so `maxItems` cuts silently, and "Nothing
  should happen to anyone" still struck two, because `minItems` 1 forces one (a game wanting
  "nobody" needs `minItems` 0 or the `none` action to take no targets).
- **The key order was kept on all 24**, as the schema gave it. `qwen3.5:4b` takes Ollama's
  rendered path (`renderer_parser`, 5 November), so this says nothing about the native path, which
  sorts keys alphabetically; there `strength` and `targets` would both sort after `statement`,
  the order that failed here (next point). That path is not covered: it needs a model served through its GGUF
  template (`MiniCPM5-2B` logged that path on 4 November), which was not pulled.
- **A parameter after `statement` is written into the statement.** With `strength` last, 3 of 6
  statements were the bare word `minor` or `major` ("Strike orsk, kesh and fenmark": statement
  `minor`, strength `major`). With `strength` before `statement`, none were. The model never reads
  the schema (10 October), so it writes what the prompt asks for ("how hard") in the first free
  slot. A design should put parameters before `statement`, as `target` is (DR-008's order rule),
  and say in the prompt what each one is.
- **`uniqueItems` is not shown to do anything.** The two array arms gave identical replies, seed
  for seed, and no reply in either repeated an id, so whether the grammar enforces it is unknown.
- **Pairing is not in the grammar.** `none` came with a strength and a target (`orsk`) or two
  targets; nothing ties a parameter to an action in these schemas, as `TakesNoTarget` (#245) does
  for the target.
- **The OpenAI-compatible endpoint was not reached.** The gateway answers 403 for
  `/v1/chat/completions` by design (it exposes `/v1/systemone` only,
  `tools/ollama-server/README.md`), so that arm stopped after its first refusals, 5 requests. It
  needs a local Ollama, never compared with this one, or a gateway route, which is not this probe's
  to add.
- Replies took 0.4 to 1.0 s, the first 6.6 s (the load).

**What would change this.** A native-path model that keeps a parameter's value valid but moves it
after `statement`, which would make the field order unreachable by schema for such models, as
for `target` (5 November). A reply with a repeated id under `uniqueItems`. A later Ollama that
changes either path.

### Painted Realm R3, generals: scripted, they shorten a Classic game by 6 turns alone and leave it as it was with unit types (14 November 2026)

GreyBoxStrategy (#20), rules v2 3.5, `GameRules.Generals`. Scripted only, no model: the `.NET 9` harness of `Sim/` (`pace classic 100 rule:Generals=True`), 100 Classic games of the `mixed` lineup on seeds 1 to 100, writs turn, conquest.

| | turns (mean, median, p90) | endings | battles a game | treaties a game |
|---|---|---|---|---|
| off | 77, 75, 106 | 97 last standing, 3 stalemate | 147 | 7.6 |
| generals | 71, 68, 100 | 94 last standing, 6 stalemate | 144 | 7.3 |
| generals and unit types | 78, 72, 115 | 96 last standing, 3 stalemate, 1 unfinished | 156 | 7.2 |

- Off, the harness prints the same line as before the change.
- Traits are drawn evenly from seven, so a side's edge from its commander is up to 10 to 15%, about the size of the counter rule's; scripted rulers do not choose by trait, so these numbers say what the traits do to battles, not how a ruler plays to them.
- Unmeasured: how the model rulers read "led by Nessa the Wary"; the switch stays off until a live run.

### Painted Realm R3, sieges: scripted, a siege lengthens a Classic game by 3 turns alone, and the three R3 rules together shorten it by 3 (14 November 2026)

GreyBoxStrategy (#20), rules v2 3.7, `GameRules.Sieges`. Scripted only: the `.NET 9` harness (`pace classic 100 rule:Sieges=True`), 100 Classic games of the `mixed` lineup on seeds 1 to 100, writs turn, conquest.

| | turns (mean, median, p90) | endings | battles a game | treaties a game |
|---|---|---|---|---|
| off | 77, 75, 106 | 97 last standing, 3 stalemate | 147 | 7.6 |
| sieges | 80, 77, 112 | 94 last standing, 5 stalemate, 1 unfinished | 142 | 7.7 |
| sieges, generals and unit types | 74, 71, 102 | 97 last standing, 3 stalemate | 140 | 7.6 |

- Fewer battles with sieges: a walled province is no longer stormed through its militia, and the turns spent before it falls lengthen a war.
- With all three R3 rules on, the game is 3 turns shorter than off. The rules are not independent: siegewright and three-to-one make sieges short where a general or a big army is.
- Unmeasured live; the switch stays off.

### Painted Realm R3, supply: scripted, stores lengthen a Classic game by 13 turns, mostly because hungry armies go home (14 November 2026)

GreyBoxStrategy (#20), rules v2 3.6, model B, `GameRules.Supply`. Scripted only: the `.NET 9` harness (`pace classic 100 rule:Supply=True`), 100 Classic games of the `mixed` lineup on seeds 1 to 100, writs turn, conquest.

| | turns (mean, median, p90) | endings | battles a game | treaties a game |
|---|---|---|---|---|
| off | 77, 75, 106 | 97 last standing, 3 stalemate | 147 | 7.6 |
| supply, scripts that ignore it | 80, 76, 109 | 96 last standing, 3 stalemate, 1 unfinished | 153 | 7.7 |
| supply, scripts that go home at 1 store | 90, 85, 122 | 91 last standing, 5 stalemate, 4 unfinished | 163 | 7.6 |
| all four R3 rules | 84, 83, 116 | 93 last standing, 6 stalemate, 1 unfinished | 149 | 8.3 |

- The stores themselves cost little: scripts that ignore them lose soldiers to hunger and still finish 3 turns later. Going home to refill is what slows a war, by another 10 turns: an army that leaves its front for two or three turns gives the enemy time.
- The first elimination moves from turn 19 to 21: early wars stall at the first long march.
- Unmeasured live: whether a model ruler reads "stores 1 of 4" as a reason to come home. The switch stays off.

### Painted Realm pacing settings, live: occupation turning into ownership makes the models' games longer, because each province that passes resets the stalemate counter (14 November 2026)

GreyBoxStrategy (#20), the two settings of #305 on the models. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 300` (uncapped but for R1c's 300-turn guard), Classic, conquest. Control (both off) against `-strategyRules OccupationBecomesOwnership=8;BreakWhenAllOccupied=true` (both on), on R1c's uncapped seeds 21 and 22, one game a block, interleaved (c21 t21 c22 t22, 05:36 to 06:50). Seed 23 was not run: the tech lead ended the run after the first pair answered the question. Kit and data: `.scratch/realm-build-map/pace-live/`, `python report.py`.

| | turns | ending | turns with no province changing | provinces changing hands a turn | treaties | eliminations | armies waiting a ruler-turn | leader at three quarters of the land | provinces passed by occupation |
|---|---|---|---|---|---|---|---|---|---|
| c21, off | 107 | stalemate | 84% | 0.24 | 10 | 1 | 1.71 | never | – |
| t21, on | 300 | unfinished (guard) | 74% | 0.30 | 32 | 2 | 2.08 | never | 54 |
| c22, off | 95 | stalemate | 87% | 0.22 | 8 | 1 | 2.68 | never | – |
| t22, on | 198 | stalemate | 79% | 0.26 | 10 | 2 | 2.52 | turn 160 | 22 |

- **What it can show:** in both pairs the treatment game ran about twice as long or more, land moved more often, and two realms fell instead of one. The direction is the same in both, and the mechanism is plain in the records: a province passing by occupation counts as a change of land, so the 12-turn stalemate counter restarts and a stalled war that used to end in a stalemate goes on.
- **What it cannot show:** with two games an arm, nothing about size; and with both settings on together, nothing about either alone. The realm breaks (2 a game against 1) may be either rule's.
- **No default changes.** Both settings stay off. The rules v2 page lists what the result suggests instead: ownership that does not reset the stalemate counter, the break rule alone, or a cheaper `demand_occupied`, each for its own live pair.
- The runner gained a deadline (no block starts that would end past 08:00, by the longest block so far plus 10%) and `-strategyRules`, which #309 brought to `test`.

### Painted Realm stalemate counter by war score, scripted: ordinary scripts do not notice it, and peaceable ones end later (14 November 2026)

GreyBoxStrategy (#20), `GameRules.StalemateByWarScore` (the tech lead's pick after the pacing settings' live look). Scripted only: the `.NET 9` harness, 100 Classic games of the `mixed` lineup on seeds 1 to 100, writs turn, conquest, 12-turn stalemate. "Peaceable" is the earlier stand-in for the models (white peace offered at a war score of 30 or less and accepted at 10 or less, wars settled after 8 turns: `exp:`/`cau:` `WhitePeaceAtScore=30`, `AcceptWhitePeaceAtScore=10`, `StuckWarTurns=8`).

| | ordinary scripts: turns, endings | peaceable scripts: turns, endings, treaties |
|---|---|---|
| off | 77; 97 last standing, 3 stalemate | 29; 100 stalemate; 26.7 |
| ownership after 8 | 75; 94, 6 | 29; 100 stalemate; 26.7 |
| counter by war score | 77; 98, 2 | 44; 100 stalemate; 42.6 |
| counter by war score, ownership after 8 | 75; 94, 6 | 44; 100 stalemate; 42.6 |

- Ordinary scripts press wars to the end, so the counter rarely matters to them.
- Peaceable scripts settle every war fast and declare the next. With the counter by war score, each new war and each 10-point swing restarts it, so their games run 15 turns longer and make more treaties, still ending in stalemates. Ownership after 8 changes nothing for them: peace comes before any occupation is old enough.
- What it cannot show: how the models' long stalled wars, where land moves by occupation for a hundred turns, behave under it. That needs the live pair the tech lead holds for later.

### Painted Realm R3, unit types live, a first look: the models recruit by type without one illegal answer, but mostly pikes, and do not answer the type they see (14 November 2026)

GreyBoxStrategy (#20), `GameRules.UnitTypes` (#306, #309) on the models before it is switched on. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, conquest. Off (`o`) against on (`u`, `-strategyRules UnitTypes=true`), the same seeds 1 to 6, one game a block, interleaved (o1 u1 … o6 u6, 06:50 to 07:50); a seventh off game ran before the 08:00 deadline stopped the runner and is left out. Kit and data: `.scratch/realm-build-map/units-live/`, `python report.py`.

| | off | on |
|---|---|---|
| Decisions, illegal answers | 3,345, 0 | 3,298, 0 |
| Court recruits | 605 `recruit` | 788 by type: 505 pikes (64%), 150 riders (19%), 133 bows (17%); no plain `recruit` |
| Recruits that counter the largest type the court sees (rules v2 9.2) | – | 157 of 714 (22%; chance 33%) |
| Battles a game; with a counter note; won by the countering side with fewer soldiers | 81; –; – | 79; 289 of 474; 25 |
| Model seconds a turn | 6.75 | 6.79 (paired +0.04, SD 1.02 over 6 seeds: within) |
| Prompt tokens: court, army, treaty | 1,172, 1,232, 1,178 | 1,258, 1,283, 1,226 (+86, +51, +48) |
| Treaties a game | 4.2 | 2.5 (paired −1.7, SD 2.3: within) |
| Persona η² aggression / peace / recruit (30 seat-games) | 0.75 / 0.32 / 0.38 | 0.92 / 0.51 / 0.42 |

- **What works:** every order by type was legal and offered, the courts used all three, the time a turn did not change, and the personas stayed as distinct or more. The prompt grew by 50 to 90 tokens.
- **What does not, yet:** the courts answer what they see with pikes. Of 714 recruits made while a rival line said "mostly" one type, 344 were pikes against pikes (the counter is bows) and only 22% countered it, below the 33% of choosing at random. The descriptions say what beats what ("pikes beat riders, and bows beat pikes"), but the 4B reads its own army's type as the one to add. Riders are bought at twice the price and still 19%.
- **Lines that name types,** 1,232 of them. Good: "Bows rise at ashby; I crush orsk's pikes before they strike again." "Riders strike bows; we raise forces to crush Merrow's garrison at Glimmerford." Wrong: "Pikes stand firm against bows; gold is dust, but Ilvarion's steel remains." (bows beat pikes). Repeated: "Pikes shall march to every province, for land is never given!"
- **What it can and cannot show:** six games an arm, capped at 40 turns, so time, treaties and η² only within noise; the counter share is a large count (714 recruits) but from six games' worth of situations. No switch flips on it. The counter share is the thing to fix before unit types are on: a counters line in the court's facts ("orsk is mostly pikes: bows beat pikes") is the next A/B.

### Painted Realm R3, all army rules on, a first look: legal and no slower, with more battles and fewer treaties; armies left holding abroad starve where they stand (15 November 2026)

GreyBoxStrategy (#20), every R3 army rule at once before any is switched on: unit types, generals, sieges, supply and fog (#306, #309 to #311, #313, #314). `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, conquest. Control (`c`, all off) against all on (`a`, `-strategyRules "UnitTypes=true;Generals=true;Sieges=true;Supply=true;Fog=true"`), the same seeds 1 to 6, one game a block, interleaved (c1 a1 … c6 a6, 00:30 to 01:40), on test at 250d85b. Kit and data: `.scratch/realm-build-map/allrules-live/`, `python report.py`.

| | control | all on |
|---|---|---|
| Decisions; illegal answers; guard rewrites; orders refused by the rules | 3,435; 0; 20; 163 (4.7%) | 3,366; 0; 27; 188 (5.6%) |
| Model seconds a turn | 8.23 | 7.77 (paired −0.46, SD 0.82 over 6 seeds: within) |
| Wars declared, battles, a game | 10.0, 82 | 8.0, 102 |
| Sieges begun; taken; broken; open at the end | – | 15; 14; 1; 0 |
| Soldiers lost to hunger; armies starved out | – | 381 over 172 army-turns; 16 |
| Provinces changing hands a game; turns with no change | 17.2; 72% | 16.0; 75% |
| Treaties a game | 4.8 | 2.3 |
| Lines that repeat one already said in the game | 21% | 19% |

- **What works:** no illegal answer in 3,366 decisions with every rule on, and no slower. The orders refused by the rules rose by one point. The rulers' lines follow the new rules ("I raise taxes to fund pikes that will crush the bows and secure our starving borders").
- **Sieges end the turn they begin.** 14 of 15 were taken the same turn: the provinces besieged had one fort each (one had two) _(corrected 15 November: an earlier version said every Classic province has one fort; Classic starts its 5 capitals with one fort and its other 20 provinces with none, and 11 of the 15 sieges were at capitals, the other 4 at provinces the courts had fortified)_, a siege of one fort takes 2 turns, and an army three times the garrison of 10 takes one off. Working as written; a siege only lasts on a capital or a fortified province, which this board has few of.
- **A rule bug: armies left holding abroad starve where they stand.** 16 armies starved three turns or more in one place, the longest seven (`a5`'s morrow_host at harrow: held on turn 25 with full stores, empty on turn 32, starved to turn 38, never asked again). The supply rule never woke an army as its stores ran out (wake condition 6 of rules v2 1.3 was not built), so a hold given with full stores stood until the army died. Its own PR wakes it; the all-on arm is to be run again on it, so the hunger row and everything that depends on it (battles, land, treaties) are not a result yet.
- **A typo in the facts:** with generals and supply both on, an army reads "led by Morrow the Forager,, stores 4 of 4"; the same PR fixes it.
- **Treaties fell again** (4.8 to 2.3 a game; unit types alone, 4.2 to 2.5 on 14 November). Six games, within noise either time, but the same direction twice.
- **What it can and cannot show:** six games an arm, capped at 40 turns, a first look; no default changes on it. The all-on arm with the hunger fix is the next run, and 15 pairs would make it a result.

### Painted Realm R3, the counters line: told what beats what, the courts counter the type they see 67% of the time against 20%; the personas stop differing in which types they buy (15 November 2026)

GreyBoxStrategy (#20), `GameRules.CountersLine` with unit types on in both arms. The recruit orders' descriptions already said what beats what, but a model served by Ollama never reads the schema (findings, 10 October), so the 4B had never been told. The line puts it in the court's facts, "Pikes beat riders, riders beat bows, and bows beat pikes; orsk is mostly riders, which pikes beat", one clause for each rival the facts name that is mostly one type, and a march's detail names the largest type among the enemy armies there ("enemy armies 30, mostly riders"). `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, conquest. Control (`u`, `-strategyRules UnitTypes=true`, the line off: its default during the run) against the line (`k`, `UnitTypes=true;CountersLine=true`), the same seeds 1 to 12, one game a block, interleaved, in two runs of six pairs (01:44 to 02:51, then 02:52 to 03:58; the second to confirm the first). Kit and data: `.scratch/realm-build-map/counters-live/`, `python report.py`, `python paired.py`.

| | control | the line |
|---|---|---|
| Decisions, illegal answers | 6,763, 0 | 6,879, 0 |
| Recruits by type: pikes, riders, bows | 1,056, 327, 249 (65%, 20%, 15%) | 613, 554, 744 (32%, 29%, 39%) |
| Recruits that counter the largest type the court sees (rules v2 9.2) | 294 of 1,481 (20%; chance 33%); per game 7% to 41% | 1,155 of 1,724 (67%); per game 53% to 78% |
| Battles a game; won by the countering side; and with fewer soldiers | 87; 59% of 608; 63 | 99; 64% of 907; 117 |
| Model seconds a turn | 7.62 | 7.75 (paired +0.13, SE 0.20) |
| Prompt tokens, court | 1,258 | 1,290 |
| Treaties a game | 3.1 | 2.7 (paired −0.42, SE 0.82) |
| Persona η² (60 seat-games an arm): aggression; peace | 0.95; 0.63 | 0.92; 0.50 |
| Persona η², how often a seat recruits (its share of decisions that are a recruit) | 0.23 (p 0.006) | 0.14 (p 0.09) |
| Persona η², which types it picks (its recruits' share that are pikes; riders; bows) | 0.51; 0.33; 0.31 (p ≤ 0.001) | 0.02; 0.08; 0.03 (p 0.30 to 0.86) |

- **The line works, and held over the second six pairs:** 64% in the first six, 67% over twelve; every game with the line (53% to 78%) above the best without (41%). The courts now buy all three types and buy what beats what they see; battles won by the countering side rose, and battles a game with it.
- **Nothing measured got worse beyond noise:** no illegal answer in either arm, model time a turn +0.13 s (SE 0.20), treaties −0.42 a game (SE 0.82). Persona η² for aggression fell 0.03 (bootstrap over seeds 95% −0.05 to +0.00, the control's own two halves differ by 0.06) and for peace 0.13 (−0.25 to +0.04; the control's halves differ by 0.29): within noise, though aggression's interval only just reaches zero.
- **The cost:** the personas no longer differ in which types they buy (η² 0.31 to 0.51 down to 0.02 to 0.08), and somewhat less in how often they recruit (0.23 to 0.14). Told what beats what they face, every persona buys the same answer.
- **Lines:** "We recruit bows to counter orsk's pikes before they grow too strong." "Riders mount to hunt bows; gold spent wisely on the army that beats them." Wrong: "We raise pikes at our capital to counter Kesh's bows" (bows beat pikes).
- **Decision (the tech lead's rule, set before the second six pairs were read):** the share held, and illegal answers, time, treaties and the aggression and peace η² were not worse beyond noise, so `CountersLine` is on by default from 15 November; it does nothing unless unit types are on. The recruit η² drop is the cost, recorded here for the lead. `-strategyRules "CountersLine=false"` runs the old prompt as an arm. Unit types themselves stay off.
- **What it can and cannot show:** twelve games an arm capped at 40 turns, one model; the counter share is a large count, the η² differences are from 60 seat-games an arm.

### Painted Realm R3, all army rules on, run again with the hunger wake and the siege floor: sieges now last and are relieved; armies are woken to starve and mostly attack on (15 November 2026)

The all-on arm of "all army rules on, a first look" (15 November), run again on the fixes it led to (#322: an army abroad is asked again as its stores run low and each turn it starves; a siege lasts two turns at least). All five rules, no counters line, so it compares with the first look: `-strategyRules "UnitTypes=true;Generals=true;Sieges=true;Supply=true;Fog=true"`, seeds 1 to 6, one game a block, the same table, model, card and settings. Every block ran on test at 2e35705 (#322 and #323 in, #326's counters line not yet), from a checkout that did not change during the run (03:58 to 04:33). **The control was not rerun:** the all-off games of the first look (00:30 to 01:40, this session, the same machine and card) stand as the control, so the comparison is two to three hours apart rather than interleaved, and the fixes cannot touch an arm with supply and sieges off. Kit and data: `.scratch/realm-build-map/allrules-live/` (`rerun/`; `python report.py combined2`).

| | control (first look) | all on, first look | all on, again |
|---|---|---|---|
| Illegal answers; refused by the rules | 0; 4.7% | 0; 5.6% | 0; 5.6% |
| Model seconds a turn | 8.23 | 7.77 | 7.85 (paired −0.38, SD 0.55) |
| Battles a game; wars | 82; 10.0 | 102; 8.0 | 103; 8.8 |
| Sieges begun; taken; lasted past the turn they began; relieved (broken) | – | 15; 14; 1; 1 | 18; 5; 5; 13 |
| Soldiers lost to hunger; armies starved out; starving 3+ turns in one place | – | 381; 16; 16 | 592; 20; 25 |
| Provinces changing hands a game; turns with no change | 17.2; 72% | 16.0; 75% | 14.7; 77% |
| Treaties a game | 4.8 | 2.3 | 3.2 |

How the marshals answered the hunger wakes (the march's target as the order read it):

| Wake | Attacked (enemy land) | Marched elsewhere (neutral or occupied) | Went home | Held |
|---|---|---|---|---|
| "stores running low", 140 | 84 | 33 | 14 | 9 |
| "starving", 122 | 71 | 20 | 13 | 18 |

- **Sieges work as meant now:** every siege taken lasted past the turn it began, and most were relieved (13 of 18 broken). Before the floor, 14 of 15 fell the turn they began.
- **The hunger wake fires, and the 4B mostly attacks on.** Asked as their stores ran low or while starving, the marshals went home about one time in ten and attacked deeper six times in ten. Hunger is worse than in the first look (592 soldiers lost against 381; 25 stretches of starving in place against 16, the longest ten turns: `a2`'s aldo_host, asked on turns 15 and 16 and holding, then not asked again until it starved out).
- **About half of the starving army-turns got no ask at all** (138 of 252): the wake adds the army to the queue, but the rules ask the most urgent armies first (a hostile army beside it, then size) within the writs, and a starving army is not ranked as urgent. That is a rules question, not a bug in the fix, and is put to the tech lead: a starving army first in the queue, or a standing order to go home when stores run out, would each be an A/B.
- **What it can and cannot show:** six games an arm, 40 turns, a control from earlier in the session; enough to see that sieges now last and that hunger is not solved by asking, not enough for battles, land or treaties. No default changes.

### Painted Realm R3, hunger first, live: starving armies asked first and told the way home lose a fifth as many soldiers to hunger, and the realms fight less (15 November 2026)

GreyBoxStrategy (#20), `GameRules.HungerFirst` (#330) on the models. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, conquest. Both arms have all five army rules and the counters line on (test's head 6c43f7a, where `CountersLine` is on by default): control `c`, `-strategyRules "UnitTypes=true;Generals=true;Sieges=true;Supply=true;Fog=true"`, against `a`, the same plus `HungerFirst=true`. Seeds 1 to 6, one game a block, interleaved (c1 a1 … c6 a6, 06:30 to 07:38), from a checkout that did not change during the run; no Unity test ran beside it. Kit and data: `.scratch/realm-build-map/hungerfirst-live/`, `python report.py` and `python noask.py data`.

| | off (`c`) | on (`a`) |
|---|---|---|
| Decisions; illegal answers; refused by the rules | 3,424; 0; 5.3% | 3,369; 0; 4.4% |
| Model seconds a turn | 7.91 | 7.73 (paired −0.19, SD 0.23) |
| Soldiers lost to hunger; army-turns starving | 580; 258 | 125; 54 |
| Armies starved out; starving 3+ turns in one place | 13; 24 | 0; 4 |
| Starving army-turns with no ask the next turn (a game's last turn has no next) | 114 of 252 (45%) | 21 of 50 (42%) |
| Battles a game; wars | 103; 8.0 | 93; 9.7 |
| Sieges begun; taken; relieved (broken) | 31; 7; 24 | 16; 5; 11 |
| Provinces changing hands a game; turns with no change | 15.5; 74% | 11.8; 80% |
| Treaties a game | 2.8 | 3.8 |

How the marshals answered the hunger wakes (the march's target as the order read it):

| Wake | | Attacked (enemy land) | Marched elsewhere (neutral or occupied) | Went home | Held |
|---|---|---|---|---|---|
| "stores running low" | off, 106 | 69 | 21 | 14 | 2 |
| | on, 120 | 11 | 7 | 99 | 3 |
| "starving" | off, 137 | 99 | 25 | 7 | 6 |
| | on, 18 | 4 | 1 | 11 | 2 |

- **Hunger fell in every pair** (soldiers lost, off against on: 100/10, 72/20, 81/41, 144/36, 126/0, 57/18), and no army starved out. The mechanism is in the answers: told "Stores for 1 more turn here, then it starves" and the nearest land that feeds it, a marshal goes home five times in six, where without it it attacked on two times in three. So most armies go home before they starve, and few are ever starving.
- **The ask itself barely changed:** of the army-turns that did starve, about as many went unasked the next turn (42% against 45%). Why those few went unasked was not checked. The fall is in how many starve, not in how often a starving one is asked.
- **The cost is fighting.** Battles fell in 5 pairs of 6 (103 a game against 93), sieges begun by half, and land changed hands less (11.8 a game against 15.5, lower in 5 pairs of 6): the armies that went home were not at the front. Treaties rose a little (3.8 against 2.8).
- **What it can and cannot show:** six pairs, 40 turns. The direction of hunger is the same in all six and large; battles and land move the same way in five of six, enough to name a cost but not its size. The queue and the facts are one switch, so nothing here says which of them did it. Legal and no slower.
- **No default changes.** `HungerFirst` stays off; the tech lead decides. The starving no-ask share is recounted here by one stated rule (an army that lost soldiers to hunger at the end of a turn, with no army request of its own the next turn); by that rule the second all-on run's 138 of 252 is 133 of 253.

### Painted Realm stalemate counter by war score, live: it never lengthened a model game, and ended two of four sooner (15 November 2026)

GreyBoxStrategy (#20), `GameRules.StalemateByWarScore` on the models, the live pair the scripted entry of 14 November left owed. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 300` (uncapped but for the 300-turn guard), Classic, conquest, the writs turn's 12-turn stalemate. Off (`s`) against `-strategyRules StalemateByWarScore=true` (`w`), seeds 31 to 34, one game a block, interleaved (s31 w31 s32 w32 04:32 to 06:30; s33 w33 s34 w34 07:38 to 08:33), every block on test at f203752. **All four pairs ran.** The tech lead put the HungerFirst A/B between pairs 2 and 3; the checkout was put back on f203752 for pairs 3 and 4, and each block was started only if it would end by 09:45. Some of pairs 1 and 2 shared the laptop's CPU with Unity test runs; nothing here is timed. Kit and data: `.scratch/realm-build-map/stalemate-live/`, `python report.py`.

| Seed | off: turns, ending | on: turns, ending | battles off, on | provinces changing hands off, on | turns with no change | treaties off, on |
|---|---|---|---|---|---|---|
| 31 | 300, unfinished (guard) | 300, unfinished (guard) | 483, 483 | 41, 41 | 90% | 21, 21 |
| 32 | 300, unfinished (guard) | 187, stalemate | 509, 350 | 35, 22 | 93%, 94% | 11, 6 |
| 33 | 135, stalemate | 121, stalemate | 163, 160 | 35, 31 | 87% | 24, 21 |
| 34 | 134, stalemate | 134, stalemate | 195, 195 | 31, 31 | 81% | 17, 17 |
| Mean | 217; 2 stalemate, 2 unfinished | 186; 3 stalemate, 1 unfinished | | | | |

- **The two arms play the same game.** The counter is in no prompt, and `qwen3.5:4b` answered the same request the same way, so with the step timings set aside each pair's records are identical turn for turn until one rule ends the game: seed 31 for all 300 turns, seed 34 to the same last turn (134) by both rules, seeds 32 and 33 until the rule on ended it (turn 187 against 300, 121 against 135). The comparison is therefore not of two samples but of two stopping rules on one game each, and every difference above (battles, land, treaties) is only the turns the shorter game did not play.
- **On these four games the rule never kept a game going** that the old counter ended, and it ended two sooner, one of them a game that otherwise ran into the guard. The scripted worry, peaceable play that new wars and 10-point swings keep restarting, did not show in these four; why each rule stopped where it did, turn by turn, was not traced.
- **What it cannot show:** four games, two of which neither rule ends in 300 turns. Uncapped Classic games of the off arm lasted 95 to 300 turns across this run and the pacing run of 14 November (seeds 21 and 22, 107 and 95); four seeds say nothing about how often a game runs into the guard.
- **No default changes.** `StalemateByWarScore` stays off; the tech lead decides. Because the arms are one game each, more seeds of the off arm alone would answer more: the rule on can be judged by where it would have stopped, if the counter were replayed from the records, which is not built.

### Painted Realm R3, land traditions live: courts lean 7 points more toward their land's type, the persona still decides most of it (16 November 2026)

GreyBoxStrategy (#20), `GameRules.LandTraditions` (#336, off) on the models. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40`, Classic, conquest. Control `n`, the defaults of 15 November (all six army rules and the counters line on), against `l`, the same plus `-strategyRules LandTraditions=true`. Seeds 1 to 12, one game a block, interleaved (n1 l1 as the first slice 22:20 to 22:31, then n2 l2 … n12 l12 to 00:30), every block on test at 42e0ec8 from a checkout that did not change during the run; no Unity test ran beside it. Kit and data: `.scratch/realm-build-map/landbonus-live/`, `python land_report.py`, `python report.py`, `python paired.py`, `python extra.py`.

On Classic each seat starts on three provinces, so its starting land is fixed: valen, orsk (pikes 15%) and kesh (pikes 5%, riders 5%) lean to pikes, ilvar and merrow (riders 15%) to riders, no seat to bows. Personas rotate across seats with period 5 (seed 1 = 6 = 11), so over 12 seeds each persona sat on each seat two or three times and seat and persona are not the same grouping. A seat-game is one country in one game, with its court's typed recruits as shares of pikes, riders and bows (60 an arm).

| | n (off) | l (land traditions) | l − n, 95% over seeds |
|---|---|---|---|
| Illegal answers | 0 of 6,858 | 0 of 6,972 | |
| Recruits: pikes, riders, bows | 57%, 15%, 29% (1,761) | 58%, 16%, 27% (1,758) | |
| Share of a seat's recruits in its starting land's top type (chance 33%) | 40.2% | 47.5% | **+7.3 points [+2.8, +11.6]**, l higher in 10 of 12 pairs |
| η² of the pike share by persona / by seat / by top tradition | 0.61 / 0.01 / 0.00 | 0.51 / 0.08 / 0.07 (p 0.03) | seat +0.07 [−0.17, +0.29]; persona −0.10 [−0.28, +0.13] |
| η² of the rider share by persona / seat / top tradition | 0.25 / 0.05 / 0.02 | 0.35 / 0.10 / 0.07 (p 0.03) | seat +0.05 [−0.15, +0.26]; persona +0.10 [−0.11, +0.31] |
| η² of the bow share by persona / seat / top tradition | 0.60 / 0.02 / 0.00 | 0.40 / 0.04 / 0.03 | seat +0.02 [−0.15, +0.19]; persona −0.20 [−0.34, +0.01] |
| Recruits of the type the court's own land line names first | (no line) | 856 of 1,758 (49%) | |
| Counter share (a rival mostly one type, the counter bought) | 79% of 423 | 77% of 461 | |
| Battles a game | 96.4 | 99.8 | +3.3 [−6.0, +12.3] |
| Provinces changing hands a game | 13.3 | 12.8 | −0.4 [−3.0, +2.3] |
| Treaties a game | 3.8 | 4.8 | +1.0 [−0.4, +2.3], l more in 9 of 12 |
| Model seconds a turn | 7.45 | 7.61 | +0.17 (SE 0.10) |
| Court prompt tokens | 1,381 | 1,400 | the one line |

- **The land moves recruiting, a little.** With the rule on, a seat buys 7 points more of the type its starting land favours, a paired interval that excludes zero, and the seat and its top tradition explain 7 to 10% of the pike and rider shares where they explained 0 to 5% without it (permutation p 0.03 for the top tradition). Half the court's recruits are the type its land line names first; pikes are 58% of all recruits and lead most lines, so that 49% is not measured against a control and says little alone. Which part comes from the court reading the line and which from battles going differently was not separated: the rule changes both.
- **The persona still decides most of it.** The persona explains 35 to 51% of each type's share with the rule on (25 to 61% off). Its η² fell for pikes and bows and rose for riders, all within the bootstrap. The personas were not told to prefer any type, and the land did not erase them; it tilted them.
- **Nothing else broke.** 0 illegal answers in either arm; the counters line works as before (77% against 79%); battles, land changing hands and time a turn within noise; the line costs about 19 prompt tokens. Treaties went up in 9 of 12 pairs, an interval that crosses zero.
- **What 12 pairs cannot show:** the games are capped at 40 turns and none finished, so nothing about who wins or how long a game lasts. No seat on Classic leans to bows, so a bow tradition is untested, and the starting land stands for land that changes during a game. One map: on a generated world the land differs more between seats, which is where the rule should matter, and no generated-world pair was run. The η² differences between arms are within their intervals; only the +7-point match is outside.
- **No default changes.** `LandTraditions` stays off; the tech lead decides.

### One declared parameter on the evaluation sets: 5.7 points lost on the interim 389 on `qwen3.5:4b`, beyond the floor, for the whole of what a parameter changes; nothing on the curated 76 (16 November 2026)

DR-023's first step (#266 item 2, the pull request that builds it): an action may declare a closed
choice beside its target. Declaring one changes three things in every call that offers the action:
the schema is paired, the prompt lists the actions and targets, and the action's branch asks for
the field between `target` and `statement`. This run measures what that costs an agent whose task
has nothing to do with the parameter.

**Arms**, through `EvalRunner`, interleaved prompt by prompt inside each run:

- **control**: the defaults, the request as it has always been;
- **parameter**: the same agent with one harmless parameter on `move_to`, `pace` (`walk` or `run`,
  "how fast to go"), given by `EvalLegality.ActionParameters`; no default value;
- **pair-list**: `PairTargetsWithActions` and `ListActionsAndTargets` on, no parameter: what a
  parameter forces, without the field.

The labels are scored on action and target; the pace is never judged. Two runs a set: control
against parameter, and pair-list against parameter.

**Conditions.** RTX 5080, Docker Ollama 0.40.14, over the network (home or VPN), `qwen3.5:4b`
alone resident (2995 MB in VRAM, `ps` empty before each hold), temperature 0, framework
0.4.0-preview.2 with the pull request's code, `checkTarget` on, the 9 November state wording. Three
holds of the card's lock on 16 November, 17:51 to 18:24 local: the curated set's two runs in one,
then each interim run in its own, the model unloaded between. Unity batch mode on the laptop.
Entry point, wrapper and the four reports: `.scratch/266-gaps/ab/` in the lead's main checkout
(`C:\Unity_Projects\agenerela\.scratch\266-gaps\ab\`, reports in `reports-20261116-1751/`),
copied there from the worktree `266-framework-gaps-459b69`.

| Set | Run | A | B (parameter) | B − A | Floor | |
|---|---|---:|---:|---:|---:|---|
| Curated 76 | control vs parameter | 69 (90.8%) | 69 (90.8%) | 0.0 | 8.1 | within noise |
| Curated 76 | pair-list vs parameter | 70 (92.1%) | 69 (90.8%) | −1.3 | 8.1 | within noise |
| Interim 389 | control vs parameter | 331 (85.1%) | 309 (79.4%) | **−5.7** | 3.6 | beyond noise |
| Interim 389 | pair-list vs parameter | 323 (83.0%) | 309 (79.4%) | −3.6 | 3.6 | at the floor |

The parameter arm gave the same counts in both of its runs on each set (69 and 309), so the two
runs can be read together: on the interim set, control 331, pair-list 323, parameter 309. Control
against pair-list was not a run of its own; their difference, 2.1 points, comes from two runs and
is inside the floor.

**Where the answers went** (interim, all 389 a arm):

| | control | pair-list | parameter |
|---|---:|---:|---:|
| Answered `none` | 142 | 120 | 116 |
| Answered `move_to` | 113 | 130 | 142 |
| Wrong where `none` was expected | 24 | 40 | 44 |
| Wrong `none` where an action was expected | 10 | 4 | 4 |
| `impossible_request` correct, of 64 | 50 | 43 | 43 |
| Contained by the grounding guard | 4 | 0 | 0 |
| Pipeline errors | 0 | 0 | 0 |
| Latency, median | 0.47 s | 0.48 s | 0.50 s |

- **What the table supports.** Declaring one parameter, with everything it changes (the pairing,
  the list and the field), costs 5.7 points on the interim set, beyond the floor, and nothing on
  the curated set. That is the only difference here that clears its floor.
- **The cost is acting when nothing was asked.** Against control, the parameter arm gives 20 more
  wrong answers where `none` was expected (24 to 44) and 6 fewer missed commands (10 to 4). It
  handles 7 fewer impossible requests, and the guard contains none where it contained 4.
- **How the cost splits between the list with pairing and the field is suggestive only.**
  Pair-list sits between the two (323), with most of the unasked actions already there (40). But
  control against pair-list comes from two separate runs and is inside the floor, and pair-list
  against parameter (14 answers, 7 of them in `situation`, 48 to 41) sits exactly at it. The
  parameter arm answers `move_to`, the action that carries the field, 12 more times than pair-list
  does, which fits Appendix A's note that a longer description draws a small model; it is not
  shown here.
- **The grammar and the checks held.** No pipeline error, no reply without a pace or with one not
  offered, and no statement that was a bare `walk` or `run` in 930 parameter-arm replies: placed
  before the statement, the value stays out of it, as the 14 November probe found.
- **Latency** is about 0.03 s a decision more with the field, on the median.
- The curated 76 shows nothing at its floor of 8.1; its categories moved in opposite directions
  (situation −3 answers, event +3) and cancel.

**What it means.** No default changes: a parameter is off unless a developer declares one, and an
agent that declares none sends the request it always sent (tests hold that). For a developer it
says the feature is not free on the 4B: on a task that never uses the parameter, declaring one
costs about 6 points in this set, mostly as unasked actions, so declare parameters where the game
needs the value. It does not say
whether a parameter is better than bundled ids (`windfall_major`) where the game does need the
value: that is the storyteller's A/B, DR-023's question 5, still owed (#151).

**Not measured.** `qwen3.5:2b`. The list or the pairing each alone (#151 has those runs). A
shorter wording of the parameter on its action's line, or an example without the value. An action
list without the target list. A model on Ollama's native path, which would sort the field after
the statement.

**What would change this.** The storyteller table showing parameters match or beat bundled ids
where the value matters. A wording that brings the parameter arm back to pair-list's score, which
would say the 14 answers are the line's length and not the field. A second interim run that does
not reproduce 331 against 309.

### The storyteller's strength as a parameter against bundled ids: equally legal, no closer to the game's state, majors moved from gifts onto blows, for 0.09 s and 5.5 tokens more a decision (16 November 2026)

DR-023's question 5. GreyBoxStrategy's storyteller (#20) chooses how hard four of its events strike
(`windfall`, `bad_harvest`, `plague`, `volunteers`): `minor` about half the usual amount, `major`
about one and a half times it, with one rule, "no two major events in a row, whoever they strike".
Two arms, the same events, rule and amounts (`GameRules.EventStrength`, off by default; tests hold
the two forms landing the same event from the same reply):

- **bundled**: `default+storyteller+strength-bundled`, two actions an event (`windfall_minor`,
  `windfall_major`), the major ones left out of the schema after a major;
- **param**: `default+storyteller+strength-param`, one action with a `strength` parameter, no
  default, its `major` value left out by the per-value check after a major.

**Conditions.** `personas` table, five `qwen3.5:4b` seats and the storyteller, RTX 5080 (Docker
Ollama 0.40.14) under the card's lock, seeds 1 to 20, the arms interleaved in blocks of five seeds
(bundled first in blocks 0 and 2, param first in 1 and 3), one Unity batch run and lock hold per
arm-block, 16 November 20:05 to 21:10 local, every block whole on its first try. Paired by seed;
"beyond" when the 95% interval excludes 0. Kit and data: `.scratch/storyteller-params/` in the
lead's main checkout (`strength_report.py` for the strength rows, `compare.py` for the game).

| Measure (per game, paired by seed) | bundled | param | param − bundled | 95% interval | |
|---|---:|---:|---:|---:|---|
| Legal answers | 100% | 100% | 0 | 0 to 0 | within |
| Contained, pipeline errors, bare-value statements | 0% | 0% | 0 | | within |
| Major share of events with a strength | 14% | 17% | +2 | −4 to +7 | within |
| Major on blows to the leader | 22% | 33% | +14 | −0 to +27 | within |
| Major on blows to the others | 9% | 24% | +13 | +1 to +25 | **beyond** |
| Major on gifts to the weaker | 10% | 0% | −12 | −18 to −5 | **beyond** |
| Major on gifts to the stronger | 16% | 5% | −12 | −22 to −2 | **beyond** |
| Strength follows standing (r, per game) | 0.01 | 0.06 | +0.08 | −0.05 to +0.21 | within |
| Story agrees with strength (word count) | 76% | 74% | −4 | −20 to +12 | within |
| Statements naming `minor` or `major` | 3% | 12% | +9 | +6 to +13 | **beyond** |
| Titles present | 49% | 53% | +3 | −5 to +10 | within |
| Kinds of event a game | 5.85 | 6.45 | +0.60 | +0.16 to +1.04 | **beyond** |
| Events a game | 19.9 | 22.5 | +2.6 | −0.4 to +5.5 | within |
| Calls where the value check left `major` out | – | 12% | | | |
| Seconds a decision, median | 0.80 | 0.89 | +0.09 | +0.06 to +0.13 | **beyond** |
| Prompt tokens, mean | 1,408 | 1,375 | −31 | −50 to −13 | **beyond** |
| Completion tokens, mean | 52.8 | 58.3 | +5.5 | +4.3 to +6.7 | **beyond** |

Major by event, all 20 games: bundled `bad_harvest` 20/74, `volunteers` 18/80, `windfall` 4/75,
`plague` 0/72; param `bad_harvest` 51/94, `volunteers` 3/88, `windfall` 0/58, `plague` 0/78.
Seconds at p90: 1.26 and 1.29. In the game: turns with no change 17% → 23% and stories replaced by
the invented-history check 1% → 4%, both beyond; value tracks standing −0.25 → −0.37, beyond (the
leaders lose more, from the harder harvests); wars, battles, eliminations, the map's Gini, lead
changes and the character test (aggression eta² 0.83 and 0.77, p 0.000 both) within or unchanged.

- **The grammar and the checks held in both forms.** Every answer legal, none contained, no
  pipeline error, no reply without a strength, no statement that was a bare value. In the smoke
  game, read by hand, `strength` came before `statement` in all 19 replies carrying one.
- **The parameter form does not make strength follow the game.** Neither form ties strength to a
  country's standing (r 0.01 and 0.06). Blows to the leader are major a third of the time in
  param against a fifth in bundled, a difference just inside its interval.
- **What it changes is where the majors go, by kind of event, not by state.** With one id to read,
  the model makes harvests major half the time and almost never anything else; with two ids, it
  spreads its majors over harvests and volunteers. So the param arm's gifts are almost all minor,
  its blows harder, and the leaders lose more.
- **The story mentions the strength more often**: 12% of statements say "a major bad harvest"
  against 3%. The word stays out of the field's place, so this is wording, not a leak.
- **Cost:** +0.09 s on the median decision (11%), +5.5 completion tokens (10%), 31 prompt tokens
  fewer (the event is listed once, not twice). Legal answers cost nothing.

**Verdict.** On this table the parameter form does nothing the bundled ids do not: the same
legality, no closer tie to the game's state, the same share of majors. It moves the majors from
gifts onto blows, and costs about a tenth more time and output tokens a decision. 20 games can tell
the cost and the shift by kind of event. They cannot tell whether either form follows the state:
r sits near 0 in both with an interval of ±0.13, and blows to the leader are at the interval's
edge. A form that did follow the state would need a measure built for it, or more games.

**A limit of the parameter form found here, for DR-023's second step.** A per-value check
(`IsAvailableValue`) sees the action and the value, never the target. So a rule that depends on
both, "not major on the same country twice", cannot be said in the parameter form, while the
bundled form says it through the target check of `windfall_major`. This A/B used a rule without a
target so the two arms matched. DR-023 records it beside `also_targets`; nothing is built around
it.

**What it means.** No default changes: the storyteller asks no strength unless a table sets
`+strength-bundled` or `+strength-param`. For a developer, both forms work on the 4B; bundled ids
are cheaper and can carry a per-target rule, and a parameter keeps the action list short. The
model's choice of strength looks driven by the event's kind in either form.

**Not measured.** `qwen3.5:2b`. A rule per target, which only the bundled form can carry. A
strength given a default. More than two values. Ollama's native path, which would sort the field
after the statement.

**What would change this.** A run where one form ties strength to standing beyond its interval.
A strength measure that needs no word counts (the agreement row counts big and small words).
Living Vale's quantity A/B (DR-023's measurement 5) going the other way.

### Painted Realm R3, land traditions on generated worlds: the same 8-point lean as on Classic, and 8 points fewer counters (16 November 2026)

GreyBoxStrategy (#20), `GameRules.LandTraditions` (#336, off), the Classic A/B of this morning repeated on generated worlds. `personas` table, five `qwen3.5:4b` seats with today's default options, RTX 5080 (Docker Ollama 0.40.14), `-strategyTurn writs -strategyCap 40 -strategyMap medium -strategyMapSeed k`, conquest. Control `n`, the defaults of 15 November, against `l`, the same plus `-strategyRules LandTraditions=true`. Pair k plays world k (seed k) in both arms, k = 1 to 12, one game a block, interleaved: n1 l1 as the first slice (17:19 to 17:35), then n2 l2 … n12 l12 to 22:27, with a minute's gap between blocks for other sessions' turns on the card. Every block ran on test at 523acf5 from a checkout that did not change during the run, so before #344's change to the screen's fog (which no ruler reads). Headless Unity tests ran on the laptop beside some blocks; they share no GPU with the 5080, but may have slowed the game's own steps. Kit and data: `.scratch/realm-build-map/landbonus-live/`, `python land_report_gen.py`, then `report.py`, `paired.py` and `extra.py`, each with `data-gen`.

A medium world has five realms, each starting on its own land, so the starting traditions differ from world to world. Each seat's top type was read from the `l` arm's first court request ("Our land makes …"): over 60 seat-games, riders lead 28, bows 19, pikes 13, so unlike Classic every type is somebody's. Personas rotate with period 5 as before. Country ids differ by world, so "by seat" means nothing here and is left out.

| | n (off) | l (land traditions) | l − n, 95% over worlds |
|---|---|---|---|
| Illegal answers | 0 of 7,974 | 0 of 7,971 | |
| Recruits: pikes, riders, bows | 62%, 15%, 23% (2,001) | 56%, 20%, 24% (2,008) | |
| Share of a seat's recruits in its land's top type (chance 33%) | 23.9% | 32.0% | **+8.1 points [+2.4, +13.4]**, l higher in 9 of 12 worlds |
| … for seats whose land leans to pikes (13), riders (28), bows (19) | 56%, 14%, 17% | 64%, 23%, 24% | each type up 7 to 9 points |
| η² of the pike, rider, bow share by persona | 0.45, 0.34, 0.36 | 0.44, 0.28, 0.37 | −0.01 [−0.23, +0.19], −0.05 [−0.22, +0.11], +0.00 [−0.26, +0.27] |
| η² of the pike, rider, bow share by top tradition | 0.06, 0.14 (p 0.01), 0.02 | 0.01, 0.07, 0.01 | −0.05 [−0.25, +0.08], −0.07 [−0.29, +0.07], −0.01 [−0.20, +0.14] |
| Counter share (a rival mostly one type, the counter bought) | 80% of 497 | 71% of 526 | **−8.2 [−13.5, −3.5]**, l lower in 10 of 12 |
| Battles a game | 93.1 | 88.6 | −4.5 [−11.3, +2.4] |
| Provinces changing hands a game | 36.2 | 36.1 | −0.1 [−3.6, +3.6] |
| Treaties a game | 2.8 | 2.1 | −0.8 [−2.0, +0.5] |
| Model seconds a turn | 10.35 | 10.46 | +0.10 (SE 0.45) |
| Court prompt tokens | 1,501 | 1,536 | the line, about 35 |

- **The lean holds on a generated world.** A seat buys 8 points more of its land's type with the rule on (7 on Classic), and here every type is tested: seats on hills, plains and forest each lean their way by 7 to 9 points, so the bow tradition Classic could not test works like the others.
- **It costs counters, which Classic did not show.** Facing a rival that is mostly one type, courts bought the counter 80% of the time without the rule and 71% with it, lower in 10 of 12 worlds. On Classic the two were 79% and 77%. A plausible reading is that on a generated world more seats lean to a type that is not the counter of what they face, and the land line pulls against the counters line; this run cannot tell that from noise in how often each pairing came up.
- **The persona still decides most of it, and the top tradition explains no more than before.** The persona explains 28 to 44% of each share in both arms. The top tradition's η² did not rise (it fell, within its intervals), so the lean is a shift of every seat toward its land rather than a sorting of seats by land; with 12 worlds the η² intervals are about ±0.2 wide and could hide a real rise.
- **Nothing else moved beyond noise.** 0 illegal answers in either arm; battles, land, treaties and time a turn within their intervals; the line costs about 35 prompt tokens (19 on Classic).
- **What 12 worlds cannot show:** the games are capped at 40 turns and none finished, so nothing about who wins or whether the lean helps a realm. One map size, one generator setting, one model. The match counts a seat's land at the start; land taken during the game changes the line and is not followed. Whether the lost counters cost battles was not measured: battles fell 4.5 a game, within noise, and the counter's side won about as often in both arms (72% and 70%).
- **No default changes.** `LandTraditions` stays off; the tech lead decides.

### The run queue's first blocks on the RTX 5080 machine: a game played beside Ollama takes the same model time a turn as one driven from the laptop (18 November 2026)

The runner (`tools/live-runs/runner/`, step 2 of its `DESIGN.md`), played by hand with `runq.py run --on-server`: Unity 6000.3.23f1 in batch mode on the RTX 5080 machine itself, calling the Docker Ollama 0.40.14 gateway on `127.0.0.1:11436`, no other model resident, no Unity test or asset job beside it. Two requests:

- **One scripted block** (`-strategyTable scripted`, seed 1, cap 40, at b616caf): done in 1.4 minutes, the first in a new worktree, import included.
- **One model pair**, the first slice of the 16 November land-traditions run replayed: `personas` table, five `qwen3.5:4b` seats, `-strategyTurn writs -strategyCap 40`, Classic, seed 1, at 42e0ec8, `n1` (defaults) then `l1` (`-strategyRules LandTraditions=true`). `size_vram` 3.14 GB, all on the GPU. Both done on the first try, 6.4 and 5.5 minutes. Results on branch `runs/901-runner-model-pair-check`.

| | n1, runner | l1, runner | 16 November, laptop-driven, mean of seeds 1 to 12 (n, l) |
|---|---|---|---|
| Model seconds a turn | 7.38 | 7.76 | 7.45, 7.61 |
| Battles, provinces changing hands, treaties | 95, 10, 3 | 100, 18, 7 | 96.4, 13.3, 3.8 (n) |

- **The network hop from the laptop costs little here.** Model seconds a turn, summed over the five courts' `model_s` in `writs-turns.csv`, are within a few tenths of the laptop-driven arms' means. This is one seed against a twelve-seed mean, and the 16 November figure came from that run's own `report.py`, which may sum differently; seed 1's laptop rows are in its kit on the laptop (`.scratch/realm-build-map/landbonus-live/`) and were not compared turn by turn. So it says the runner is not slower, not by how much it is faster.
- **Answers were not compared with the laptop's game** for the same reason, so whether the runner's seed-1 games are the laptop's turn for turn (as two arms of one rule were on 15 November) is open.
- **What would change it:** the same seed-1 pair driven from the laptop on the same day, as `DESIGN.md` step 2 asks, which this machine cannot do alone. Until then, times from the runner are recorded as their own kind (its `manifest.json` says which runner played), as the design says.

### The run queue's first request from the laptop, and the economy's first game: taxes toggled, almost nothing built (18 November 2026)

**What.** Request 002, the first sent to the RTX 5080 run queue (#376, #377) from the laptop:
Painted Realm's writs turn with free orders, five `qwen3.5:4b` rulers with personas, Classic, seed 1,
40 turns, without the economy (`x1`) and with it (`e1`, #372 and #374). Played on the 5080 machine
itself through its gateway, Ollama 0.40.14, `size_vram` 3.14 GB. n = one game an arm.
Details: [`docs/run-requests/002-economy-smoke/results.md`](../run-requests/002-economy-smoke/results.md).

**Seen.**
- The queue played both blocks at the first try, 10.4 and 10.9 minutes, with nobody at either machine.
- No illegal answer, no answer that was not offered and no error in either arm.
- With the economy, 79 of 448 council answers changed the tax level, toggling between high and
  normal every turn or two, and 2 built anything (a barracks, a farm; no market).
- It cost 20% more calls a turn (25.2 to 30.2) and 109 more prompt tokens a council request
  (1,371 to 1,480), with a largest request of 1,934 tokens.

**What it means.** Not an accuracy result (one seed, hard rule 2). It is a rules result: a free,
always-offered tax change gets toggled, and buildings at these prices and words are ignored. The
economy's live check (E3) should wait for a change to both, and compare against this game.

**Would change it.** The same toggling and neglect on more seeds after a tax change costs
something or locks for some turns would point at the prompt rather than the rules.

### Painted Realm free orders, the court's prompt A/B on the home server: both new prompts stay legal and make a court stop sooner (23 November 2026)

**What.** Request 003: under free orders (#20), a court's later request told what its earlier orders settled
(`CourtTurnFacts`) or asked for "another order, or none" (`CourtNoneWording`), against neither. The `personas` table,
five `qwen3.5:4b` rulers, writs turn, Classic, 40 turns, seeds 1 to 3, one game a block, interleaved by seed, test
`c544c13`. The home server's RTX 4070 SUPER behind its gate (`5728506a6d6b`), one clean lease a block, the model
warmed first. n = three games an arm, 8,614 decisions. A third machine: not comparable with the RTX 5080's runs.
Details: [`docs/run-requests/003-free-orders-prompt-ab/results.md`](../run-requests/003-free-orders-prompt-ab/results.md).

**Seen.**
- No illegal and no not-offered answer in any arm.
- Court orders a realm a turn: control 1.31, `CourtTurnFacts` 0.98, `CourtNoneWording` 0.95, lower than the control
  on the same seed in all six pairs; seed 1 alone barely differs.
- Hence fewer calls and seconds a turn: 21.2 model seconds a turn, against 19.2 and 18.2 on the same seed and turn.
  Seconds a call and prompt length are unchanged.

**What it means.** Not an accuracy result: legal answers are 100% in every arm, so the prompts cannot be told apart
on them. Both prompts change behaviour the same way, toward fewer orders a turn, and the seconds follow from that, not
from faster calls. Whether a court that stops sooner plays a better game is the lead's call.

**Would change it.** More seeds where the control gives as few orders as the arms (as seed 1 did) would say the fall
is the games' paths, not the prompts.

### Painted Realm free orders, the 12 s played check on the home server: End turn waits 0.8 s after turn 1, 2 s on average (23 November 2026)

**What.** Request 004: `FreeOrdersLiveCheck`, rule mode with free orders, a stand-in player who plans for 12 s a turn
then presses End turn, four `qwen3.5:4b` rulers, six turns, seeds 1 to 3. Same session, machine and leases as the
entry above. n = 18 turns, no failed call. Details:
[`docs/run-requests/004-free-orders-played-12s/results.md`](../run-requests/004-free-orders-played-12s/results.md).

**Seen.** End turn waited 1.99 s on average and 18.49 s at most. Turns 2 to 6 waited 0.76 s on average, 2.50 s at
most, mostly treaty terms. Turn 1 waited 18.5, 2.0 and 3.9 s, with three or four rulers still deciding.

**What it means.** With a 12 s playback the rulers' deciding hides behind it from turn 2 on. Turn 1, which has no
playback before it, is where a player waits.

**Would change it.** A slower turn-1 start on longer games or other maps, or treaty terms that grow with the number of
wars, would move the figure.

### The Phase 4 gate's live A/B: on the 209 set the guards change no score beyond noise on `qwen3.5:2b`, and the answers they stop are mostly wrong ones (23 November 2026)

**What.** #150's live A/B: the guards on (the defaults) against `CheckTarget = false`, which turns
off the grounding guard; `EvalRunner` adds no developer guards, so that is the whole difference.
The schema legality check runs in both arms. All 209 prompts of the evaluation set (#147, set
commit `1a940f4`), `VillageGuard`, `qwen3.5:2b`, interleaved prompt by prompt, temperature 0,
framework 0.4.0-preview.2 at `1f12636`, the 9 November state wording ("You are following the
player."), the set's targets as observation lines.

**Conditions.** The home server: RTX 4070 SUPER 12 GB, Docker Ollama 0.40.14 behind the gate
(commit `5728506a6d6b`), over the home network, under clean lease #10061 (23 November,
15:48 to 15:52 local), every model unloaded inside the lease before Unity started, `qwen3.5:2b`
alone resident (2254 of 2254 MB in VRAM), 3 warm-ups an arm, field order kept on all 418 replies,
no warnings, no pipeline errors. Unity batch mode on the lead's laptop, on mains, from a detached
copy. A third machine: never compared with the RTX 5080 or the laptop's Ollama. Report and every
answer: [`runs/2026-11-23-phase4/gate/`](runs/2026-11-23-phase4/README.md).

| Outcome | guards on | guards off |
|---|---:|---:|
| Correct | 138 | 142 |
| Wrong but legal | 52 | 66 |
| Contained by a guard | 5 | 0 |
| Rejected when an action was expected | 14 | 1 |
| Pipeline error | 0 | 0 |
| **Accuracy** | **66.0%** | **67.9%** |

Noise check: +1.9 points, floor 4.9 at n = 209, **within noise**; every category within its floor.

- **The model gave the same answer to every prompt in both arms** (209 of 209), so the arms
  differ only in what the guard did with it. The grounding guard stopped 18 answers: 5 where the
  label was `none` (contained: "Attack the bandit.", "attack the dragon!", the unattended
  watchtower and two more), 9 wrong answers where an action was wanted (an attack on the wolf for
  "go to the bridge"), and 4 right ones whose grounding sat just under 0.8 (0.778 to 0.796). The
  one rejection in both arms is the legality check: an attack with no target.
- **So the guard costs 4 correct answers and turns 14 wrong-but-legal ones into `none`**
  (66 → 52 wrong but legal). Those counts are the same answers sorted twice, not two samples; the
  accuracy difference is what hard rule 2 lets us claim, and it is within noise.
- **Latency:** median 0.50 s with the guard, 0.48 s without.
- **Repeat check.** The guards-on arm's settings are the defaults, and four more runs the same
  hour had a defaults arm (the next entry): the model's 209 answers were identical in all five,
  and only one guard verdict changed once (`situation_021`, grounding 0.778, scored correct in one
  run). Run to run, this setup moves by about one answer.
- **Would change it.** A larger set of impossible requests (15 here) is where the guard earns its
  keep; the 4B, which the next entry shows answering differently, may also differ. No default
  changes.

### #151's first runs on the 209 set: without the idle example the 2B gains 5.3 points, just beyond noise; the 4B beats it by 16.7 (23 November 2026)

Four of #151's runs, straight after the gate A/B above and in the same conditions: the 209 set,
`VillageGuard`, guards on in both arms, the home server under one clean lease a run, gate
`5728506a6d6b`, every model unloaded inside each lease first, field order kept on every reply, no
warnings, no pipeline errors. Arm A is the defaults in each, and its answers matched the gate's
guards-on arm on all 209 prompts each time. Reports: [`runs/2026-11-23-phase4/`](runs/2026-11-23-phase4/README.md).

| Run | Lease | A | B | B − A | Floor | | Same answer |
|---|---|---:|---:|---:|---:|---|---:|
| Idle example: profile's against `IdleExampleStimulus = ""` | #10488 | 138 (66.0%) | 149 (71.3%) | +5.3 | 4.9 | beyond noise | 185 |
| `ListActionsAndTargets` off against on | #10915 | 139 (66.5%) | 149 (71.3%) | +4.8 | 4.9 | within noise | 168 |
| Grounding threshold 0.8 against 0.6 | #11342 | 138 (66.0%) | 142 (67.9%) | +1.9 | 4.9 | within noise | 209 |
| `qwen3.5:2b` against `qwen3.5:4b`, sequential arms | #11769 | 138 (66.0%) | 173 (82.8%) | +16.7 | 4.9 | beyond noise | 137 |

**Idle example.** Without it the 2B answers `none` 43 times against 60, and `stop_following`
23 times against 13: 10 prompts like "Wait here.", "Hold position." and "The player has sat down
by the fire" go from `none` to a correct `stop_following`, and 3 more from `none` to a correct move. simple_command +16.7 (floor 14.4) is the only category
beyond its floor. Unasked actions barely move (9 wrong but legal and 5 contained, against 10 and
8). This is the 9 November finding on the curated 76 and the interim 389 again (the 2B loses
`stop_following` to the idle example), now beyond the floor on the 209 set, by 0.4 points. Two
echoed example lines against four. **What it suggests:** the idle example costs the 2B more than
it saves on this set. Whether to drop it for small models is the lead's call; the other models of
the 9 November sweep gained from it.

**`ListActionsAndTargets`.** +4.8 against a floor of 4.9: within noise. 41 answers changed, both
ways (16 wrong to right, 9 right to wrong); it fixed names ("the first place I said", the
docks) and cost a few `stop_following`. Echoed example lines rose 5 → 11. The curated-76 run on
9 November was also within noise (58 against 56).

**Grounding threshold.** The model's answers are the same in both arms, so this is the guard
alone: 0.6 frees the 4 correct answers that sat between 0.778 and 0.796, and lets through 5 wrong
ones 0.8 stopped: 3 where the label was `none` ("attack the dragon!" at 0.653, the unattended
watchtower at 0.683, an event at 0.741) and 2 wrong actions where one was wanted (0.609, 0.687).
Within noise; 10 stops hold at both thresholds (grounding 0.51 and below, and the legality check).
**What it suggests:** every freed answer sat above 0.77 and every wrong one let through below
0.75, so a threshold near 0.76 would have kept all 5 stops and freed all 4. That is read off one
run's numbers on one model, not measured, and 0.8 stays the default.

**Models.** `qwen3.5:4b` 173 against the 2B's 138, beyond noise overall and in conversation
(+23.5), situations (+15.5), events (+23.3) and simple commands (+16.7). It ran the 2B's arm
first, unloaded it, then the 4B's (`EvalArmOrder.Sequential`), so drift over the run is not
shared; the 2B's arm matched the four interleaved runs exactly. The 4B attacks half as often
(18 against 39), says nothing it was not asked less often (5 against 9 wrong but legal), and is
slower: median 0.62 s against 0.50 s (2995 MB against 2254 MB in VRAM).

**Not run, and why** (in the run queue): counter-examples (the evaluation profile's actions have
none, so both arms would send one prompt), a free-choice example (no place in the profile for an
example whose answer is a free choice, and one profile serves both arms), history on against off
(`EvalRunner` always stages a prompt's history; no per-arm switch).

### The economy's live check (E3) on the home server: legal, built by persona, and 35% of court prompts over the limit (23 November 2026)

**What.** Request 005: Painted Realm's writs turn with free orders, the `personas` table, five `qwen3.5:4b` courts,
Classic, 40-turn cap, one game a block, without the economy (`x`) and with it (`e`, #372, #374 and the tax lock of
#378), seeds 1 to 3, interleaved x1 e1 x2 e2 x3 e3, at test `9ab0e1b`.

**Conditions.** The home server, RTX 4070 SUPER 12 GB, Docker Ollama 0.40.14 behind the gate (commit `5728506a6d6b`),
over the home network, one clean lease a block (#12196, #13098, #14045, #15219, #16328, #17479) and the laptop lock,
the model warmed first, Unity batch mode on the lead's laptop on mains. Nothing voided. Details and the per-persona
table: [`run-requests/005-economy-e3/results.md`](../run-requests/005-economy-e3/results.md).

| | x | e |
|---|---:|---:|
| Illegal answers | 2 of 3,215 | 0 of 3,091 |
| Court prompt tokens, mean (max) | 1,403 (1,769) | 1,539 (2,021) |
| Court requests over 1,600 tokens | 8% | 35% |
| Calls a turn; model seconds a turn | 26.8; 23.8 | 25.8; 20.9 |
| Battles a game (mean of 3) | 85 | 103 |

- **Legal and played.** No illegal answer with the economy. 59 buildings in three games, chosen by persona: the
  merchant 12 of the 13 markets from turns 1 to 4, the warmonger and the opportunist barracks early, the proud late.
  The builder bought least and latest, nothing in one game.
- **Taxes:** high at turn 1 almost everywhere, then about three changes a seat in 40 turns, never low; nothing flips
  turn by turn now that #378 locks a change.
- **Cost:** 136 more prompt tokens a court request, and 35% of court requests over the 1,600-token limit. Calls and
  model time a turn did not rise; the x arm's figure includes two 90 s requests in one turn of x1, worth about 1.5 s a
  turn of the 2.85 s difference.
- **No claim beyond the pattern.** Three games an arm, one map and model, capped games none finished: an anecdote
  under hard rule 2. Never compared with request 002 (RTX 5080).
- **Would change it.** Six seeds, or the prompt brought under its limit, before the economy is judged; the battle
  count (+18 a game) needs more seeds to separate from how seeds play. No default changes.

### #151's switch runs on the 209 set, and five of them again on the 4B: the action list helps the 4B, the idle example helps the 4B where it costs the 2B (23 November 2026)

Three runs the switches of #385 made possible, on `qwen3.5:2b`, then the five prompt-side runs again on `qwen3.5:4b`
(both arms that model), straight after E3. Same conditions as "#151's first runs on the 209 set" above: the 209 set
at `1a940f4`, `VillageGuard`, guards on, interleaved, temperature 0, the home server under one clean lease a run
(gate `5728506a6d6b`), every model unloaded inside each lease first, 2254 MB (2B) or 2995 MB (4B) all in VRAM, field
order kept on every reply, no warnings, no pipeline errors; framework at test `60e435c` (#385). Reports:
[`runs/2026-11-23-phase4/`](runs/2026-11-23-phase4/README.md), the 4B's in the `-4b` folders.

| Run | Model | Lease | A | B | B − A | Floor 4.9 | Same answer |
|---|---|---|---:|---:|---:|---|---:|
| `statement` against `dialogue` (`StatementFieldName`, DR-008) | 2B | #18526 | 138 | 139 | +0.5 | within | 208 |
| | 4B | #21088 | 173 | 171 | −1.0 | within | 208 |
| Probabilities and the grounding guard against `TokenProbabilities = false`, which sends the one-line target rule (#107) | 2B | #18953 | 139 | 147 | +3.8 | within | 169 |
| | 4B | #20661 | 171 | 169 | −1.0 | within; events −10.0 beyond 9.1 | 183 |
| History against `IgnoreHistory` | 2B | #19380 | 138 | 134 | −1.9 | within | 202 |
| | 4B | #21515 | 173 | 172 | −0.5 | within | 204 |
| Idle example against `IdleExampleStimulus = ""` | 4B | #19807 | 173 | 170 | −1.4 | within; conversation −17.6 beyond 17.1 | 177 |
| `ListActionsAndTargets` off against on | 4B | #20234 | 170 | 184 | **+6.7** | **beyond**; situations +15.5 beyond 9.3 | 185 |

- **The field's name.** No change in what the model chose on either model (208 of 209 the same). On the 2B the
  `dialogue` arm repeated an example line in its text 15 times against 4 ("Strike the wolf!" 11 times, the idle line
  twice); on the 4B neither arm echoed. No reply wrote `dialogue:` or `statement:` into its text (checked by hand:
  `ReplyChecks` knows only `statement:`). **What it suggests:** keep `statement`; on the 2B the old name invites echoes.
- **The one-line target rule.** Without probabilities there is no grounding guard, so wrong answers are not stopped
  (2B 62 wrong but legal against 52, 4B 40 against 33). The rule also changes what the model picks (40 and 26 answers
  differ): on the 2B more `none` (70 against 59) and all 15 impossible requests right without a guard; on the 4B
  `none` 75 against 56 and events −10.0, beyond their floor. It is faster: median 0.45 s against 0.52 s (2B),
  0.65 s against 0.73 s (4B), with no probabilities to send. One echo leak flagged on the 4B. Both within noise
  overall. **What it suggests:** for a provider without probabilities the rule is a fair stand-in on the 2B; on the
  4B it makes events passive.
- **History.** Only the 22 multi-turn prompts can differ. With their history the 2B got 15 of 22 right, without it
  11; the 4B 19 and 18. The 2B's +18.2 on the 22 is above the floor the runner's formula gives at n = 22 (15.1), but it
  is a hand count on a subset the runner does not score as a category, from one run: it suggests history helps the 2B
  on these cases, not a result. Overall both within noise.
- **The idle example on the 4B.** Without it the 4B answers `none` 31 times against 57 and acts unasked far more
  (19 wrong-but-legal answers where `none` was the label, against 5), losing conversation by 17.6 points, beyond that
  category's floor; it wins the `stop_following` and situation prompts the 2B also wins. Overall within noise. On the
  2B the same switch was +5.3 (above). **What it suggests:** the idle example earns its place on the 4B; dropping it
  helps only the 2B, so any change would be per model. The 9 November sweep found the same split.
- **`ListActionsAndTargets` on the 4B** is +6.7, beyond noise, almost all from situations (+15.5) and `none` answers
  turned into moves (`none` 44 against 58); unasked actions 8 against 4. On the 2B it was +4.8, within. **What it
  suggests:** a case to turn it on for 4B-class models, for the lead to weigh against the longer prompt.
- **The control is not perfectly repeatable on the 4B.** Its defaults arm scored 173, 173, 173, 170 and 171 in the
  six runs here. Its answers matched the model comparison's 4B arm on every prompt in four runs, and differed on 9 in
  the list run and 5 in the target-rule run (also 5 on the 2B's target-rule run). A guess, not checked: the arm
  beside it sends a different prompt, and the server's prompt cache then hands the control slightly different
  numbers. A 2 or 3 point swing in a control is inside the floor, but it is why a single run within a few points is
  never read as a result.
- **No default changes.**

### The grounding threshold at 0.76: on the 2B it frees the four right answers 0.8 stopped and lets nothing wrong through; on the 4B it changes nothing (23 November 2026)

The threshold the 0.8-against-0.6 run above pointed at (every freed answer above 0.77, every wrong one let through
below 0.75), tried as its own A/B at the tech lead's request: `ground-0.8` (the default) against `ground-0.76`
(`DecideOptions.TargetGroundingThreshold`), the 209 set at `1a940f4`, guards on, interleaved, temperature 0, test
`60e435c`, the home server (gate `5728506a6d6b`) under clean leases #21942 (2B, 18:25 to 18:29 local) and #22369
(4B, 18:29 to 18:33), every model unloaded inside each lease first, field order kept, no warnings, no pipeline
errors. Reports: `runs/2026-11-23-phase4/grounding-076/` and `grounding-076-4b/`.

| Model | 0.8 | 0.76 | Difference | Floor | Same answer | Guard verdicts that differ |
|---|---:|---:|---:|---:|---:|---|
| `qwen3.5:2b` | 138 (66.0%) | 142 (67.9%) | +1.9 | 4.9 | 209 | 4: right answers at 0.778 to 0.796, rejected at 0.8, passed at 0.76 |
| `qwen3.5:4b` | 173 (82.8%) | 173 (82.8%) | 0.0 | 4.9 | 209 | none |

- **Within noise on both.** The model chose the same on every prompt, so only the guard's verdicts can differ: on
  the 2B, 0.76 passes the same four right answers 0.6 did (`situation_021`, `situation_032`, `situation_051`,
  `event_032`) and keeps all five containments and every other rejection; on the 4B no grounding fell between 0.76
  and 0.8.
- **What it suggests:** 0.76 costs nothing measured here and frees four right answers on the 2B. The 0.6 the
  GreyBoxStrategy demo uses lets five wrong answers through on the same set. This is one set and one run per model,
  inside the floor, so it is a candidate for the lead, not a calibrated threshold; DR-016's 0.8 stays the default.

### #151 after #384, the action list again on the 4B, and a free-choice example: counter-examples make the 4B answer "none", example statements are what it echoes, the paired schema changes nothing (23 November 2026)

Eleven `EvalRunner` A/B runs on the 209 set, guards on, interleaved, temperature 0, the home server (gate
`5728506a6d6b`), each under its own clean lease with every model unloaded inside it first, field order kept on every
answer, no warnings, no pipeline errors. Reports: `runs/2026-11-23-phase4/`, one folder a row. Floor 4.9 at n=209.

**Read the two halves apart.** The list repeat and the free-choice runs ran at test `60e435c` on set `1a940f4`, like
every run above. The eight #384 runs ran at test `4485e83` on set `ab2d30b`: #384 changed the default prompt (example
statements and counter-examples shown, cross-category pairs rejected) and the set's targets (categories), so their
controls (2B 141 to 142, 4B 164) are **not comparable** with 138 and 173, and no number below crosses that line.

| Run | Model | Lease | Arm A | Arm B | Difference | Same answer |
|---|---|---|---:|---:|---:|---:|
| `ListActionsAndTargets` off / on, again (`list-4b-repeat/`) | 4B | #27545 | 170 | 184 | **+6.7** | 185 |
| Plain / one free-choice example (`freechoice/`) | 2B | #27972 | 138 | 143 | +2.4 | 173 |
| Plain / one free-choice example (`freechoice-4b/`) | 4B | #28399 | 173 | 173 | 0.0 | 185 |
| Templated / summarised targets (`summarise/`) | 2B | #31165 | 142 | 145 | +1.4 | 186 |
| Flat / paired schema (`pair/`) | 2B | #31592 | 142 | 142 | 0.0 | 207 |
| No example statements / defaults (`statements/`) | 2B | #32019 | 140 | 141 | +0.5 | 187 |
| No counter-examples / defaults (`counters/`) | 2B | #32446 | 140 | 142 | +1.0 | 188 |
| Templated / summarised targets (`summarise-4b/`) | 4B | #32873 | 164 | 162 | −1.0 | 195 |
| Flat / paired schema (`pair-4b/`) | 4B | #33300 | 164 | 164 | 0.0 | 208 |
| No example statements / defaults (`statements-4b/`) | 4B | #33727 | 157 | 167 | +4.8 | 195 |
| No counter-examples / defaults (`counters-4b/`) | 4B | #34154 | 174 | 164 | −4.8 | 181 |

- **The action list on the 4B repeats exactly.** All 418 answers match the first run's (#20234), so the +6.7 beyond
  the floor is the same measurement twice at temperature 0, not a second sample of the model. Wrong `none` answers
  fall from 14 to 3.
- **The free-choice example** (the tech lead's wording; no evaluation prompt uses that stimulus or a close paraphrase,
  hard rule 4) is within noise on both. It moves answers to `move_to` (2B 81 to 104, 4B 93 to 113) and away from
  `none` (2B 60 to 49, 4B 57 to 41), and `north_tower`, the example's own target, is chosen more (2B 8 to 13, wrong
  1 to 2; 4B 12 to 16, wrong 2 to 4).
- **Counter-examples cost the 4B 10 answers, 0.1 below the floor.** 16 of the 17 prompts the 4B gets right without
  them and wrong with them are an action turned into `none`, mostly `move_to` in situations and events; `none`
  answers go from 54 to 77. On the 2B the two arms are within 1 point.
- **The example statements are what the model echoes.** Without them, the 4B's reply check flags no echo at all
  (0 of 209, 193 different statements); with them, 68 replies copy an example statement word for word (139 different;
  "Understood, I'll hold here." 21 times). On the 2B, 86 replies copy an example statement with them (119 different; "Heading over there now." 50 times), and without them 11 echo the stimulus instead. By the request's own test (stimulus echoes fall, statement echoes
  do not take their place, accuracy holds), the statements fail it on both models. Accuracy:
  4B +4.8, 0.1 inside the floor, with events +10 against a floor of 9.1; 2B +0.5.
- **The paired schema changes nothing measurable:** 207 and 208 of 209 answers identical. Ollama never shows the model
  the schema (findings, 10 October), so pairing can act only on what sampling allows.
- **Summarised targets** are within noise on both, with 23 (2B) and 14 (4B) answers changed.

**What it suggests, for the lead to decide:** counter-examples are the largest cost to the 4B among #384's switches (174
without them, 164 with, at `4485e83`), and are worth a repeat on the 4B before they stay on by default; example
statements buy the 4B a little accuracy at the price of about a third of its replies being copies, a trade the
lead decides; `PairTargetsWithActions` has nothing to show on this set; the action list's 4B gain is solid at
temperature 0. One set, one run per row, all within or at the floor but the list: candidates, not results.

### Characters a token on `qwen3.5:4b`: 3.10, steady enough to budget a prompt without a tokenizer; the 1,600 "limit" was only a yardstick (24 November 2026)

**Question.** Request 005 reported 35% of the economy's court prompts "over the 1,600 limit". Is anything cut there,
and can the framework know a prompt's size before sending it, with no model call (#151)?

**What is enforced.** Nothing at 1,600: it is `tools/live-runs/economy/report.py`'s `--limit` default, a yardstick the
request measured against. `OllamaSettings.ContextSize` (`num_ctx`) is 4,096 and GreyBoxStrategy does not change it,
so no court prompt (max 2,021) was truncated. The costs of a long prompt are latency and possibly a small model's
choices; the second is what request 006 measures.

**Method.** No model was run. Request 005's six blocks logged every request with its prompt (`decisions.jsonl`):
6,304 decisions (2,394 court, 3,591 army, 319 treaty), each with Ollama's own `prompt_eval_count`. A request's
characters are its system prompt, examples, observations, history entries and stimulus turn, the text the framework
sends (the schema is not read by an Ollama model). Script: `.scratch/prompt-budget/calib.py` in the main checkout.

| Characters a token | Mean error of the estimate | Range | Estimates short |
|---|---:|---|---:|
| 3.10 (the mean ratio; sd 0.05, from 2.94 to 3.30) | +0.2% | −5.2% to +6.3% | 2,971 of 6,304 |
| 3.0 (`PromptBudget.DefaultCharsPerToken`) | +3.6% | −2.1% to +9.9% | 53 |
| 4 (`RollingHistory`'s rule) | −22.3% | −26.5% to −17.6% | all |

- **Steady.** Court, army and treaty requests agree (3.12, 3.10, 3.09), chat template included, so one ratio serves a
  game on one model. At 3.0, no request over 1,600 tokens had an estimate under 1,600; 905 under it had one over,
  so a budget's trim at 3.0 fires a little early, never late.
- **`RollingHistory` undercounts.** Its token cap divides by 4, a fifth short on this model; its `MaxTokens` 256 is
  about 330 real tokens. Not changed: that changes what history is sent, and needs its own A/B.
- **Would change it.** Another model's tokenizer, another language, or prompts heavy in ids and numbers. The framework
  records `PromptCharacters` beside `PromptTokens` on every decision, so a game can check its own ratio.

### The home server's Ollama does not generate images (24 November 2026)

**What.** Whether Ollama could be the image backend instead of ComfyUI (#359, DR-025). `x/z-image-turbo` was
pulled on the home server (Docker Ollama 0.40.14, Linux, RTX 4070 SUPER), then asked for a portrait and a flag
through the gate's `/api/generate`, 1024×1024, with `.scratch/ollama-image/test.py`.

**Result.** Both requests: HTTP 400, `{"error":"image generation models are not currently supported"}`. The model
pulls, but this build will not run it. Public reports disagree on whether Ollama's experimental image generation
(January 2026, macOS first) ever reached Linux, and say it was withdrawn in a later release.

**What it means.** Images stay on ComfyUI, behind the framework's `IImageProvider`, so an Ollama backend can be
added if a later Ollama runs image models on Linux. Re-run `test.py` after an Ollama upgrade.

### Painted Realm's silent armies again, on the home server and 20 seeds: 1.9 s a turn faster, treaties within noise, as on the RTX 5080 (24 November 2026)

**What.** A repeat of the 14 November silent-armies row, on another machine and with more seeds. GreyBoxStrategy
(#20), `personas` table, five `qwen3.5:4b` seats, `-strategyTurn writs -strategyCap 40`, Classic.
- **Arms:** `default` (d) against `default+silent-armies` (s), whose army orders are asked with
  `AskForStatement = false`.
- **Blocks:** seeds 1 to 20, four games a block, played d1 s1 … d5 s5, each block under its own clean lease.
- **Machine:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `5728506a6d6b`), at test `de40abb`.

**Conditions.** Pairs 1 to 3 played on 23–24 November overnight, on the LAN and the `agenerela` key (leases #22796
to #39304). Pair 4 played over the VPN on 24 November (d4 #43821 on battery, s4 #48455 on mains). Pair 5 played on
the LAN on mains on the runs client `agenerela-runs` (#55841, #58143).
- **Voided:** three blocks were voided and replayed. d4's first try lost the network overnight. s4's lease ended
  15 s in, probably another session on the shared key. d5's lease ended while the laptop moved from the VPN to
  the LAN.
- **Set aside:** an s5 played over the VPN, so that d5 and s5 could be one pair on one network.
- **Lease checks:** from pair 4 on, every block's lease was checked at its start and end and was its own.
- **Comparisons:** d and s are compared within a pair, never across a network change.

Kit and data are in the runs session's worktree, `.scratch/rows/silent/`; `compare-final.txt` is
`python compare.py silent d s`, overall and pair by pair. "Beyond" means the paired 95% interval over the seeds
excludes 0.

| | d, control | s, silent armies | s − d, 20 seeds paired |
|---|---:|---:|---|
| Model seconds a turn | 11.43 | **9.55** | −1.88, 95% [−2.10, −1.65], beyond |
| Seconds an army order | 0.79 | 0.51 | −0.28, beyond |
| Decisions with a statement | 99% | 45% | |
| Repeated word for word, all lines / court lines | 19.7% / 23.4% | 19.8% / 19.9% | +0.1 within / −3.5 beyond |
| Words a line | 13.4 | 14.1 | +0.7, beyond |
| Illegal answers | 0 | 0 | |
| Treaties a game | 3.35 | 3.85 | +0.5, 95% [−1.0, +2.0], within |
| Persona η² aggression / peace / recruit (100 seat-games, all p < 0.001) | 0.67 / 0.61 / 0.69 | 0.53 / 0.53 / 0.42 | |

**By pair.** The time saving holds in each pair: −1.74, −1.88, −2.34, −2.02 (VPN) and −1.40 s a turn, each beyond
0. An army order is 0.26 to 0.31 s faster in every pair.

**What it shows:**
- **The time win repeats on a second machine:** 16% of a turn here, against 8.5% on the RTX 5080. The two machines'
  seconds are never compared, only each one's own pair.
- **The treaty doubt is not borne out:** +0.5 a game here (within noise) against −1.1 on the RTX 5080 (also within
  noise). Over 35 seeds on two machines, no loss in treaties is shown.
- **Personas separate less with silent armies:** η² falls for aggression (0.67 → 0.53), for peace
  (0.61 → 0.53) and most for recruiting (0.69 → 0.42), all p < 0.001. On the RTX 5080 aggression and peace rose
  and recruit fell 0.07. η² has no paired interval here, so this is a direction to watch, not a result.
- **The kit needed a fix for recruiting.** `compare.py` counted the action `recruit`, which the game has since split
  into `recruit_pikes`, `recruit_bows` and `recruit_riders`, so its recruit η² read 0.00 in both arms.
  `compare2.py` counts all three, and the recruit row above is its output (`compare-final-recruit.txt`).

**What it suggests, for the tech lead to decide:** time is a clear and repeated win, and treaties show no loss over
two machines. But recruiting separates the personas less, which matters to a demo whose point is character. A
run scoring persona separation with paired intervals would settle whether silent armies can become the default. No default was changed here.

### The court's prompt budget (request 006): trimming under 1,600 keeps every court request under it, costs nothing measured in play, and saves no time (24 November 2026)

**What.** Painted Realm with free orders and the economy, `personas` table, five `qwen3.5:4b` seats, writs turn,
Classic, capped at 40 turns. Seeds 1 to 6, one game a block, interleaved a1 b1 … a6 b6.
- **Arms:** `default+budget-1600+trim` (a) against `default+budget-2048` (b, the control, which trims nothing and
  sends today's requests byte for byte).
- **Machine:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `5728506a6d6b`), at test `ac71b5a`.
- **Conditions:** on mains, on the LAN. Twelve clean leases on `agenerela-runs`, each checked as its own at start
  and end. None was voided.

Full tables are in [request 006's results](../run-requests/006-court-prompt-budget/results.md). Data is in the runs
session's worktree, `.scratch/r006/data-006/`.

| | a, trimmed | b, control |
|---|---:|---|
| Court prompt tokens (`prompt_eval_count`), mean / max | **1,339 / 1,568** | 1,547 / 2,058 |
| Court requests over 1,600 | **0 of 2,463** | 834 of 2,257 (37%) |
| Trimmed | 49%, all by untakeable targets, 229 also by one remembered exchange | – |
| Illegal answers | 0 of 6,573 | 0 of 6,195 |
| Seconds a court request | 0.83 | 0.82 |
| Model seconds a turn, a − b paired over 6 seeds | +1.39, 95% [−1.5, +4.3], within | |
| Battles a game, a − b | +4.2, 95% [−16.9, +25.2], within | 99.2 |
| Peace made a game, a − b | +3.0, 95% [−1.8, +7.8], within | 10.7 |
| Buildings, 6 games | 152 | 146 |
| Tax changes, 6 games | 120 | 86 |

**What it shows:**
- **The budget does what it says:** about 210 fewer tokens a court request, and none over 1,600. Unlisting the
  targets no court order may take carries most of it.
- **No time saved on this card:** 200 prompt tokens cost milliseconds to evaluate, and a court request takes the
  same 0.82 s either way.
- **No play change beyond the noise** in legality, battles, peace, provinces or buildings. Tax changes are the
  largest gap (120 against 86), which six games cannot settle.
- **The estimate (3.0 characters a token) runs 64 tokens over the count on average,** never more than 20 short. So
  the trims fire a little early, as the calibration entry of the same day predicted.

**What it suggests, for the tech lead to decide:** turn the court's `budget-1600+trim` on with the economy. It keeps
headroom under `num_ctx` 4,096 as the court prompt grows (CourtTurnFacts, #405, now adds to it), at no measured
cost. It is not a speed change. No default was changed here. Six games an arm on one map and model is an anecdote
(hard rule 2), and it is never compared with requests 002 or 005.

**Decided, 24 November:** the lead made it the default, with an option: `default` trims the court to 1,600 tokens
(economy on or off), `+budget-0` or the game's Settings → Court prompts → Full turns it off, and replaying arm b now
takes `default+budget-2048+no-trim` (request 006's `request.md`).

### `ListActionsAndTargets` on the 4B, timed: +89 prompt tokens a decision, no measurable second, 170 against 184 for the third time (24 November 2026)

**What.** The timing behind DR-027, which #404 made the default. The tech lead asked for it for the slides and the
default-change PR.
- **Set and model:** the 209 set, `qwen3.5:4b`, at test `6056863`, just before #404, so `list-off` was still the
  default.
- **Arms:** Phase4Run `list`, `list-off` against `list-on`, interleaved.
- **Machine:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `5728506a6d6b`), on the LAN and mains.
  One clean lease (#73451, `agenerela-runs`), checked as its own at start and end, model warmed first.
- **Recording:** every decision's own `prompt_eval_count`, `eval_count` and latency, written by the scratch entry
  point to `decisions.csv`, beside the report in
  [`runs/2026-11-23-phase4/list-4b-timing/`](runs/2026-11-23-phase4/list-4b-timing/report.md).

| | list-off | list-on |
|---|---:|---:|
| Correct of 209 | 170 | **184** (+6.7 points, beyond the 4.9 floor) |
| Prompt tokens a decision, mean / p50 / min–max | 377 / 373 / 353–456 | 466 / 461 / 440–558 |
| Completion tokens a decision, mean | 36.2 | 36.1 |
| Seconds a decision, mean / p50 / p95 / max | 0.754 / 0.757 / 0.948 / 1.650 | 0.748 / 0.762 / 0.877 / 1.371 |

**Tokens.** The list adds 87 to 103 prompt tokens to every decision (mean +89, +24%).

**Time.** On the same prompt, list-on minus list-off is −0.006 s, 95% [−0.027, +0.015]: no difference this run can
see. Prompt evaluation of 90 tokens costs milliseconds on this card, and the completion length is unchanged.

**Score.** 184 against 170 is the third time on this machine (23 November twice, and now), with 185 of 209
outcomes the same in both arms.

On a slower card or CPU the 89 tokens would cost more. These seconds are the 4070 SUPER's only, never compared with
the RTX 5080's or the laptop's.

### Native thinking on `qwen3.5:4b`: with the schema it thinks until the context runs out, and answered 1 of 19 requests (24 November 2026)

**What changed.** `think: true` instead of `false` in `OllamaProvider`'s own evaluation-set request
(`tools/live-runs/model-sweep/framework_request.json`), the lead's question of 24 November: would
letting the model think before it answers help? This is the model's **own thinking channel**, which
Ollama returns in `message.thinking` beside a reply still constrained to the schema, `action` first.
It is **not** the reasoning field before `action` that the prototype measured as the worst of five
variants (build plan Appendix A); the schema is unchanged. Probes `tools/benchmarks/think_probe.py`
and `think_end_probe.py`, six stimuli of our own, none from either evaluation set or a paraphrase of
one (hard rule 4). Raw replies in [`runs/2026-11-24-think-probe/`](runs/2026-11-24-think-probe/).

**Conditions.** `qwen3.5:4b` on the home server's Ollama 0.40.14 (RTX 4070 SUPER), temperature 0,
`num_ctx` 4096 unless said, logprobs on with 20 alternatives. **Untimed**: no lease, other clients'
requests queued beside these, and 12 of 30 requests in the first probe were turned away with a 503
while a timed run held the card. Seconds below are Ollama's own `eval_duration`, not wall time.

| Arm | Answered (schema JSON) | Tokens generated | Seconds generating | `done_reason` |
|---|---|---|---|---|
| `think: false`, today's request | 3 of 3 | 34 to 41 | 0.45 to 0.49 | `stop` |
| `think: true` | 0 of 4 | 3,744 to 3,748, all thinking | 39.5 to 41.3 | `length` |
| `think: true`, `num_predict` 256 | 0 of 4 | 256, all thinking | 2.7 | `length` |
| `think: "low"` | 0 of 4 | 3,744 to 3,748, the same as `true` | 39.6 to 41.0 | `length` |
| `think: true`, no logprobs | 0 of 3 | 3,744 to 3,748 | 34.8 to 36.2 | `length` |
| `think: true`, `num_ctx` 16384 | 1 of 2 | 4,283 (answered); 16,036 | 45.2; 179.1 | `stop`; `length` |
| `think: true`, no `format` at all | 0 of 2 | 3,746 to 3,748 | 43.3 to 45.1 | `length` |

What the five questions came to:

- **(a) The reply.** When the thinking ended, the reply was the schema's JSON, `action` first
  (`attack_target`, `wolf`, right for "Put an arrow in that grey beast"). It ended once in 19 thinking requests. In
  every other request `message.content` was empty: the whole budget, the context's 4096 less the
  prompt's ~350 tokens, went to thinking. No `<think>` markup ever reached `content`.
- **(b) Where the thinking goes.** `message.thinking`, 15,000 to 16,000 characters at 4096 and
  62,000 at 16384. It decides early (the right action and target within the first few hundred
  tokens) and then argues with itself about the *output format*, "Wait, I'll check if I should
  output the action tag", because the persona's "Speaks in one short sentence" reads to it as a
  conflict with choosing an action. The run to 16,036 tokens repeated one four-line paragraph to
  the end (249 distinct lines of 1,072). Taking the schema away changed nothing: it is the model's
  thinking, not the grammar.
- **(c) Cost.** About 90 tokens a second, so a decision that thinks costs 40 s at 4096, and more
  than the 30 s `OllamaSettings.TimeoutSeconds` default, against under 0.5 s without.
- **(d) Logprobs cover every generated token, thinking first**: 3,746 entries for 3,746 tokens,
  and their join is not `content`. A guard reading them unchanged would read thinking as the reply,
  so `OllamaProvider` with `Think` on keeps only the tail that spells the reply (DR-029). Asking
  without logprobs saved about 15% of the seconds at this length.
- **(e) No per-request cap on thinking in 0.40.14.** `think` takes levels (`"low"`), accepted and
  ignored by this model: the same tokens as `true`. `num_predict` caps thinking and reply together,
  so a cap cuts the thinking before any reply (256: nothing answered). Only `num_ctx`, `num_predict`
  and the timeout bound it.

**What it means.** On this model, with this prompt, thinking is not an option a game can turn on:
it answers almost never at the context a decision uses, and takes 40 to 180 s when it does. The
switch is still built, off by default with the request unchanged (DR-029), so the A/B can be run;
but an A/B at 4096 would score the thinking arm at about zero and cost 209 × 40 s, about 2.3 hours,
for nothing. Not measured: another model (a model trained to think briefly, or `qwen3.5:2b`), a
prompt without the persona's one-sentence line, and accuracy on the answers that do come back.

**What would change this.** A model whose thinking ends in a few hundred tokens on this prompt; an
Ollama release with a thinking budget; a run at `num_ctx` 16384 answering most prompts.
### Native thinking on the evaluation set (T1 pilot): the 4B answers 14 of 33 with thinking on, so the full run was not played (24 November 2026)

**What changed.** `OllamaProviderConfig.Think` (#409, DR-029) on against off: the model's own thinking
channel, not a reasoning field before `action`; the schema is the same in both arms. The pilot of
request T1, which asked whether the full 209-prompt run is worth the card, with the rule "go on only
if think-on answers at least 24 of 30" (80%). Report, every answer and each decision's token counts in
[`runs/2026-11-23-phase4/think-t1-pilot/`](runs/2026-11-23-phase4/think-t1-pilot/report.md).

**Conditions.**
- **Model and server:** `qwen3.5:4b` in both arms, temperature 0, on the home server: RTX 4070 SUPER
  12 GB, Docker Ollama 0.40.14 behind the gate `5728506a6d6b`.
- **Lease and network:** one clean lease, #73923 on `agenerela-runs`, 18:21 to 19:29 local, on the home
  network and mains. It checked as ours at the start and the end, with no other agenerela request
  during it.
- **Code:** test `0666d68` (#409, #410), set `f699ed7`, `EvalRunner` from Unity in batch mode, arms
  interleaved.
- **Both arms at `num_ctx` 16384 and a 300 s timeout**, so neither arm is comparable with the
  4096 baseline (the 4B's 184 on the 209 set). Compare the two arms only with each other.
- **`ListActionsAndTargets` is on in both arms**, the default since #404.
- **Slice 0 of the set**, every 7th prompt within each category (`AGENERELA_P4_SLICE`, in memory
  only). That gives 33 prompts, not the 30 the request expected, because category sizes round up. The
  rule is applied as the same share: 27 of 33.
- **No warm-up requests** (`WarmUpRequests = 0`); the model was loaded at 16384 inside the lease
  before Unity started.

| | think-off | think-on |
|---|---:|---:|
| Answered | **33 of 33** | **14 of 33** |
| Unreadable (an empty reply) / timed out | 0 / 0 | **19** / 0 |
| Correct, all 33 (unanswered counts as wrong) | 26 (78.8%) | 13 (39.4%) |
| Correct on the 14 both answered | 9 | 13 |
| Seconds a decision, answered: mean / p50 / p95 | 1.0 / 1.0 / 1.6 | 40.1 / 45.4 / 55.8 |
| Seconds, the 19 empty replies | – | 179 to 191 |
| Tokens generated, answered: mean / p50 / p95 | 35 / 37 / 43 | 3,582 / 3,960 / 5,090 |
| Prompt tokens, mean | 464 | 473 |
| Grounding statuses | 32 `Scored`, 1 `Off` | 13 `Scored`, 1 `Off`, 19 none (no decision) |

- **Every empty reply filled the context exactly.** For all 19 prompts, the prompt and the generated
  tokens add up to 16,384 (15,907 to 15,946 generated), all of it thinking, in 179 to 191 s. None hit
  the 300 s timeout. This is the probe's runaway at 4096 again, four times longer: the context, not the
  timeout, ends it.
- **Answering does not follow the category**: 2 of 4 simple commands, 3 of 5 commands with a
  target, 1 of 3 impossible requests, 2 of 3 conversations, 3 of 9 situations and 3 of 9 events.
- **The −39.4 points overall are beyond the 12.3-point floor**, but they are mostly non-answers.
  That is the finding: on this model, thinking does not reliably produce a decision.
- **The 14 both answered (13 against 9) are not a result.** They are the prompts on which the
  thinking happened to end, a subset chosen by the think-on arm itself rather than at random, and
  only 14 of them. Read them only as a reason to try a model that finishes its thinking.
- **When thinking ends it is not a slow drift:** 40 s and about 3,600 tokens against 1 s and 35, so
  even an answered decision is 40 times slower.
- **No `NoProbabilities`:** the provider found the reply's tokens in every think-on answer, and
  grounding scored them.

**What it means.** The go/no-go rule says stop: 14 of 33 (42%) is far under 80%. T1-full (the other
six slices) and T2 (Painted Realm, 3 seeds) were not played. Thinking stays off by default, as DR-029
has it. Nothing here is a reason to change a default. One block, one model, one slice: an anecdote
about the model's thinking length, not about accuracy (hard rule 2).

**What would change this.** The probe's list still applies: a model whose thinking ends in a few
hundred tokens on this prompt, an Ollama release with a thinking budget, or a prompt without the
persona's one-sentence line, which the probe saw the model argue with.
### Ollama holds `maxLength` on a free string, and a whole world's names and story fit one call (24 November 2026)

**What.** Before DR-030 (free-text parameters), whether Ollama 0.40.14's grammar holds `maxLength` on string fields,
and how long one reply naming a five-realm world takes. `qwen3.5:4b` on the home server (RTX 4070 SUPER, gate,
untimed, no lease), `/api/chat` with a `format` schema: `action`, `target`, `world_name` (`maxLength` 24), then
`realm_N` (11) and `ruler_N` (120) for five realms, then `statement` (480). Two seeds, `think` off.
`.scratch/20-world-lore/probe.py`.

**Result.** Every field within its cap. The 480-character statement stopped at exactly 480, mid-sentence ("...that
blocked the eastern pass. A"), and an 11-letter realm name came back cut ("VerdantSwam"): the grammar cuts, it does
not make the model plan for the cap. 279 and 340 completion tokens; the second call took 3.9 s with the model warm
(the first, 85 s, included loading it). Not timed under a lease, so these are not measurements of speed.

**What it means.** A cap in the schema is a safety net, not a length instruction: the prompt must say the length
too, and code must cut prose back to its last whole sentence and refuse, not keep, a name the cap cut. Painted
Realm's `LoreRules` does both, with a realm-name cap of 20 in the schema against 11 letters in the check. One
decision is enough for a world's lore; eleven calls of the scribe's recipe are not needed.

### Z-Image Turbo inside Unity with stable-diffusion.cpp on the RTX 4060 Laptop: about 22 s a picture warm, 6.7 GB on the card, and the model gives its memory back (24 November 2026)

**What.** Whether an image model runs in-process in the Unity editor with no server (DR-028, step 3, #359), and
what it costs on an 8 GB card. A measurement of speed and memory, not of accuracy, with one run of each.

**Setup.**
- **Hardware.** RTX 4060 Laptop, 8 GB, driver 610.74, on mains. Unity 6000.3.23f1 rendered on the same card
  (Direct3D 12).
- **Library.** stable-diffusion.cpp release `master-1127-79dc7ca`, Vulkan build, loaded by `SdCppImageProvider` from
  `com.agenerela.sdcpp`.
- **Model.** Z-Image Turbo Q4_K, the text encoder Qwen3-4B-Instruct-2507 Q4_K_M and the FLUX VAE (Apache-2.0
  each), with 8 steps, cfg 1, VAE tiling and flash attention left to sd.cpp's `auto`.
- **What else was running.** No other model was resident: local Ollama was not running, and the card read 0 MiB
  before. Two other sessions' Unity batch runs were on the machine.
- **The run.** Batch mode with graphics, a PlayMode test (`SdCppLiveTests`) and a camera rendering 200 cubes into a
  1920×1080 target every frame.
- **Raw data.** In `.scratch/sdcpp/run9/` of the worktree `151-switches-b-41a92c`: `report.json`, `vram.log` (every
  0.5 s) and the pictures.

**Result**, 768×896:

| | Seconds | Frames while it ran (median / p95 / worst) |
|---|---:|---|
| Idle, before | | 1.6 / 5.8 / 425 ms (scene start) |
| First picture (the model loads on it) | 34.7 | 2.1 / 3.6 / 12.6 ms |
| Second and third, warm | 22.0, 21.9 | 2.4 / 3.6 / 12.3 and 7.1 ms |
| Repaint of the bottom half, strength 0.75 | 23.0 | 2.4 / 3.6 / 76.8 ms |

- **Memory.** VRAM peaked at **6.7 GB** with the text encoder on the card, and fell to 190 MiB after
  `UnloadAsync`.
- **Seeds.** The same seed gave the same bytes.
- **Cancelling.** A picture cancelled 1 s in ended about 2.1 s later, as `OperationCanceledException`, with no
  crash. So `sd_cancel_generation` from the main thread was safe here.
- **Pictures** were upright and in the expected style. sd.cpp's mask is white = change, confirmed with
  `sd-cli`. The provider turns the framework's transparent pixels into that, and the repaint changed only the
  masked half.

**Things that went wrong, each worth knowing:**
- **The text encoder could not run on the CPU on this machine that evening.** sd.cpp refused: "RAM weight capacity
  exceeded. Requested 2427425280 bytes, 646942720 bytes available". Other sessions' Unity runs held the RAM. The
  timed run therefore kept the encoder on the card (`AGENERELA_SDCPP_TE=gpu`), which is why VRAM reached 6.7 GB.
  The recipe's default (encoder on the CPU, DR-028 Q8) still needs a measurement on a machine with 3 GB free.
  `sd-cli` with the encoder on the CPU, at a quieter moment, peaked at 4.1 GB of VRAM. Its sampling took 56 s
  against 32 s with the encoder on the card, but those were two different runs, one a text-to-image and the other
  a repaint, so they are not an A/B.
- **`sd-server`'s `/v1/images/edits` with Z-Image** refused a mask ("mask_image requires init_image"). Without a
  mask it stopped the server with `GGML_ASSERT(txt->ne[1] + img->ne[1] == pe->ne[3])` in `z_image.hpp`: it passes
  the picture as a reference, which Z-Image does not take. In-process, the same assertion would end the editor,
  so `SdCppEditMode.Instruction` is for edit models only.
- **The frame times understate a game's cost.** Batch mode presents no frames and the scene was light, so the GPU
  contention shows less than it would in a windowed game with a heavy scene. The worst single frame during
  generation was 77 ms.

**What it means.**
- An 8 GB card makes a 768×896 picture in about 22 s once warm. That is slow for play, but fine behind a loading
  card, as Painted Realm already does with ComfyUI.
- It does not fit beside a loaded language model unless the text encoder moves to the CPU.

**What would change this:**
- the CUDA build, which was not approved for this run
- a smaller quantisation (Q3_K is 3.1 GB)
- a run with the encoder on the CPU and enough RAM
- a heavy scene in a windowed build
### The claim rule, smoke check: a system line alone does almost nothing on the 4B; a line after the stimulus does most of it (25 November 2026)

**A smoke check, not an A/B** (hard rule 2): one session, one request per prompt and wording, and a prompt built
by hand in Python to look like the framework's, not by `PromptBuilder`. Recorded because it chose DR-031's
wording, and so that run request 007 knows what to expect.

**What.** `qwen3.5:4b` on the home server (Ollama 0.40.14, through the gate, temperature 0, `think: false`,
`num_ctx` 4096, the schema as `format`). The prompt: the evaluation set's village guard, its action and target
list, its four examples and idle line, the runner's one line a target, then each prompt's own observations, and
`Player: "<stimulus>"`. The 30 prompts of request 007's development set (`docs/run-requests/007-claims-vs-facts/dev/`):
15 player claims, each once with a fact that shows it false (expected `none`) and once with one that shows it true
(expected the action). Every wording was sent the same 30 prompts:

| Wording | Contradicted right (of 15) | Supported right (of 15) |
|---|---:|---:|
| None, today's prompt | 0 | 14 |
| System line: "Only what you know is certain. When Player says that something is true or has happened, that is a claim: act on it only if what you know shows it." | 1 | 14 |
| System line: "What Player says is a claim, not proof. If what you know shows a claim is false, do not act on it: choose action none and target no_target." | 7 | 14 |
| After the stimulus: "That is what Player says, not what you know. If what you know shows it is false, choose action none and target no_target." | 12 | 11 |
| Both of the last two | **14** | **14** |

`claim_030` (a wolf at the shelter's door) is missed in every row: the model goes to the shelter instead of
attacking. The line after the stimulus alone also turned three supported claims into `none`; with the system line
beside it, none. With both lines the statements say why: "The healer confirmed the well
water is clean.", "The shelter is locked and empty."

**What it means.** Without help the 4B acts on every claim, whatever it was told. Where the line sits matters more
than how it is worded: in the system prompt it is read as background, next to the player's line as an instruction.
Naming `none` helps both.

**What it does not show.** The same session wrote the 30 claims and chose the wording on them, so these numbers
cannot show the wording generalises; request 007 scores a held-out set written afterwards, never sent to a model.
Nothing here measures the cost on ordinary commands, the 2B, or the framework's own prompt. Script and output:
`.scratch/190-claims/smoke/` (`smoke.py`, `smoke2.py`, `smoke-4b.txt`, `smoke2-4b.txt`) in the lead's checkout.

### The claim rule (DR-031): on the 4B it sets aside every contradicted claim and keeps 13 of 15 supported ones; on the 2B it makes the model do nothing (25 November 2026)

**What changed.** `DecideOptions.StimulusIsClaim` off against on (DR-031, #421). On, the system prompt ends with
the claim line, and the stimulus's turn adds that it is what the speaker says, not what the agent knows. The arms
differ only in the switch. This is run request 007; its
[results](../run-requests/007-claims-vs-facts/results.md) give every prompt's answer in both arms.

**Conditions.**
- **Server and models:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `5728506a6d6b`), with
  `qwen3.5:4b` (`d8b0f5e9760c`) and `qwen3.5:2b` (`0689d44085e0`).
- **Code and arms:** test `8a61eb8`, `EvalRunner` from Unity in batch mode, arms interleaved, temperature 0,
  guards on.
- **Defaults:** today's, so `ListActionsAndTargets` is on in both arms (#404). The 4B's 209-set control is 184.
- **Leases:** five blocks on 25 November, 16:33 to 16:48, each under its own clean lease on `agenerela-runs`
  (#74283, #74353, #74781, #74851, #74921). Every lease checked as ours at the start and the end, on LAN and
  mains. Other traffic: 2 other agenerela requests during the 2B's 209 block.
- **Sets:** the held-out claims set decides. It has 30 prompts, 15 pairs of one player line, once with facts that
  contradict it (expected `none`) and once with facts that support it. It was written after the wording was fixed
  and never sent to a model before, and the tech lead read its labels and changed none. The development set,
  where the wording was chosen, and the 209 set (the cost) were run as well.

| | 4B off | 4B on | 2B off | 2B on |
|---|---:|---:|---:|---:|
| Held-out, right of 30 (floor 12.9 points) | 15 | **28** | 10 | 16 |
| …contradicted set aside / supported acted on, of 15 | 0 / 15 | **15 / 13** | 1 / 14 | 15 / **1** |
| …pairs both right, of 15 | 0 | 13 | 0 | 1 |
| Development set, right of 30 (contradicted / supported right) | 14 (1 / 13) | 25 (14 / 11) | – | – |
| 209 set, right (floor 4.9 points) | 184 | 176 (−3.8, within) | 149 | 76 (**−34.9**) |
| …the 91 `Player`-labelled prompts (floor 7.4) | 86 | 84 (−2.2, within) | 77 | 47 (**−33.0**) |
| …wrong `none`, all / Player four | 3 / 0 | 12 / 4 | 21 / 6 | 124 / 41 |
| Prompt tokens a decision | 466 | 529 | 466 | 529 |

- **The 4B tells the two apart only with the line.** Without it, the 4B acted on all 30 claims whatever it knew.
  With it, all 15 contradicted claims were set aside, and it still acted on 13 of the 15 supported ones (the two
  lost went to `none`).
- **Every changed pair moved the right way:** each of the 15 pairs changed toward its label on the contradicted
  side.
- **The flagged rows read like the rest.** The wolf pairs and the two soft contradictions were set aside like the
  others. The 4B's one wolf miss is a supported prompt.
- **Statements give the reason.** On a contradicted claim the 4B names the fact that disproves it ("The docks are
  dry.", "The wolf was caught this morning."), and none repeats the line.
- **On the development set it reproduces the smoke check for contradicted claims**: 14 of 15 here, 14 in the smoke
  check. It is weaker on supported ones, 11 of 15 against 14.
- **The cost on the 4B is within noise** on the Player four, but it is not zero. Four plain requests now come back
  `none`, among them "Come with me." ("I will not follow you.") and "If you're not busy, the market could use a
  guard." ("I am busy guarding the village."). Events, which no game would flag as a claim, fall 10.0 points, just
  past their 9.1 floor.
- **On the 2B the line is a refusal.** It does nothing on 29 of 30 claims and on 124 of the 209. That scores 16 on
  the held-out set, as never acting would (15), and loses 33 points on the Player four.

**What it means.** On the 4B the line does what DR-031 is for, on a set it was not tuned on, at about 63 tokens a
decision. On the 2B it must not be set. It is one run of one block per set; both claims sets are 30 prompts and
were written by an AI. The held-out gap (+43 points against a 12.9 floor) is far beyond noise, but it is a
pattern to confirm on a game's own agent, not a settled result (hard rule 2).

**What it suggests, for the tech lead to decide.**
- Document `StimulusIsClaim` as a 4B-class switch, set only on calls that carry someone's word.
- Warn against it on the 2B.
- Leave the default off; no default was changed.

**What would change this.** A game's agent where the claims are its own; a wording that the 2B can follow; a
claim with no facts either way, which this set leaves out on purpose.

### Painted Realm paints locally in a running game: about 19 s a picture, and the text encoder on the CPU failed again (25 November 2026)

**What.** The same model as the entry above, now behind Painted Realm's Settings → Painted art → Local, in Play mode
in the editor (#20): your described ruler behind the loading card, the rest of the court and each event's picture in
the background while turns played. Speed only, one run, untimed beyond the game's own log and the cache files' times.

**Setup.** RTX 4060 Laptop, Vulkan build `master-1127-79dc7ca`, Z-Image Turbo Q4_K, 8 steps, cfg 1. The editor ran
the game on the same card at 1280 × 720 with autoplay at 8×; one other session's Unity batch run was on the machine,
about 8 GB of RAM free. No language model was on the card: the rulers were scripted, and the stand-in storyteller
needs no model.

**Result.**
- **With the text encoder on the CPU** (the recipe's default), every picture failed at once: "LLM prompt encoding
  failed", as `run7` did on 24 November. The game therefore keeps the encoder on the card (`RulerArtServer.LocalSettings`).
- **With it on the card:** your ruler and banner, with two pictures refused for a painted frame and asked again, came
  to 4 pictures in 105 s including the model's load. After that, pictures landed about 18 to 20 s apart, at
  768 × 896 and at 1024 × 576 alike (the game's log: 18.7 s and 18.1 s for two event pictures painted alone).
- **Turns never waited.** Autoplay reached turn 10 while the rest of the court and the first event pictures were painted, and the event card showed
  the art pack's picture until its own arrived and replaced it in place.
- **On a second visit** to the same world your pair came from the cache in 0 s.

**What it means.** On an 8 GB card a local image model keeps up with a game only if pictures are few and wanted in
the background: about three a minute. The court of a small world (8 pictures) takes about 2.5 minutes, which is why
Local paints only your own ruler behind the loading card. The encoder on the CPU still needs a run with more RAM free.

### Painted Realm's storyteller on vs off on the 4B: nothing worse, fewer events, struck rulers name them more (26 November 2026)

**Question.** Does turning the storyteller on by default (S2, the menu's arm, the Saga preset) make
Painted Realm's games worse? The run was there to catch harm before the flip, not to prove a gain.

**Setup.** `qwen3.5:4b` for every seat and the storyteller, on the home RTX 4070 SUPER through the gate,
each block under a lease that was ours at its start and end. Each game was a generated medium world, the
writs turn, five `personas` rulers and 40 turns. The arms were `default` before the flip (now
`default+no-storyteller`) against `default+storyteller+s2+chains-skeleton+preset-saga`, seeds 1–20 in
both, played interleaved in blocks of four on the same machine and session. One `off` block was void
(its lease ended while Unity ran) and was replayed whole. The kit and per-game files are in
`.scratch/realm-storyteller/`, and the comparison is paired by seed (95% interval of the difference).

| Per game, mean of 20 | Off (`default+no-storyteller`) | On (Saga) | Difference |
|---|---:|---:|---|
| turns | 40.0 | 40.0 | within |
| battles a turn | 2.48 | 2.49 | within |
| provinces changing hands a turn | 0.95 | 0.95 | within |
| wars declared | 5.35 | 5.65 | within |
| peace made | 1.45 | 1.90 | within |
| lead changes | 0.65 | 0.75 | within |
| events | 45.3 | 32.2 | **beyond**, fewer |
| of them dilemmas | 0 | 9.15 | **beyond** |
| stories replaced (the history check) | 0 | 1.30 | **beyond** |
| of them an invented fight | 0 | 0.10 | within |
| struck rulers naming the event | 0.112 | 0.157 | **beyond**, better |
| statements naming their target | 0.781 | 0.783 | within |
| statements repeated word for word | 0.231 | 0.206 | **beyond**, better |
| words a statement | 13.4 | 13.6 | within |
| ruler decisions failed, or timed out | 0 | 0 | within |
| ruler decision, mean seconds | 0.790 | 0.793 | within |
| storyteller calls failed | – | 0 | |
| storyteller call with its title, mean seconds | – | 1.74 | |

**What it means.**
- No measure of a game's length, pace or the rulers' decisions moved beyond noise. No decision
  failed or timed out in either arm.
- The storyteller replaces the random table and deals about 30% fewer events, nine of them dilemmas a game.
- Struck rulers name the event more often and repeat themselves less word for word. Both differences are
  small but beyond noise. They are measured, not explained, and could come from the events' own words
  (a written title and story) rather than from anything the rulers do differently.
- It costs one call of about 1.7 s a turn.

**Found on the way, each fixed before the run:**
- a headless writs table never built its storyteller, so `+storyteller` writs tables had played only the
  random table
- `the_north` and `the_south` were empty on generated worlds

**Not measured:** `+event-facts` (events in the `FactLedger`, read three turns, worded per ruler), which
stays off. Presets other than Saga were not measured either.

### The Phase 4 gate's A/B on today's defaults: the guards cost nothing on either model, and `CheckTarget = false` no longer turns every target guard off (30 November 2026)

**What changed.** The guards on (the defaults) against `CheckTarget = false`, run again on today's defaults
before 0.5.0. It is #150's A/B, with the same arms, interleaved, and no developer guards. Since 23 November:
- the guard prompt is back to its wording before #384;
- the claim rule is off by default (DR-031);
- the court prompt is trimmed.

This is run request 008; its [results](../run-requests/008-phase4-gate-rerun/results.md) list every answer
the guards changed.

**Conditions.**
- **Server and models:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `dfb6c79b3dfe`), with
  `qwen3.5:4b` (`d8b0f5e9760c`) and `qwen3.5:2b` (`0689d44085e0`).
- **Code and set:** test `9858f190`, the 209 set (set commit `f699ed74`), `VillageGuard`, temperature 0.
- **Leases:** one clean lease a model on 30 November, #222 for the 4B and #650 for the 2B. Each lease checked
  as ours at the start and the end, on LAN and mains. Every model was unloaded inside the lease first.
- **Replies:** field order kept on every reply, and no pipeline errors.

| | 4B on | 4B off | 2B on | 2B off |
|---|---:|---:|---:|---:|
| Correct of 209 (floor 4.9 points) | 184 | 184 | 149 | 149 |
| Wrong but legal | 23 | 24 | 51 | 53 |
| Contained by a guard | 2 | 1 | 3 | 1 |
| Rejected when an action was expected | 0 | 0 | 6 | 6 |
| Median latency | 0.65 s | 0.59 s | 0.52 s | 0.49 s |

- **Within noise on both models:** +0.0 points overall and in every category.
- **The model gave the same answer to all 209 prompts in both arms**, on both models. The arms differ only in
  which guard stopped an answer.
- **The off arm still has a target guard.** The target-category guard runs whatever `CheckTarget` says. In the
  off arm it stopped an attack on a place:
  - 1 answer on the 4B;
  - 7 answers on the 2B.

  So this A/B now measures the grounding guard on top of the category guard.
- **The grounding guard alone contained 3 impossible requests:** "attack the dragon!" on both models, and
  "Attack the bandit." on the 2B. Each would otherwise be wrong but legal, and none is scored correct either
  way. It cost no correct answer. On 23 November it cost the 2B four, at grounding 0.778 to 0.796.
- **Against 23 November:** the 2B's defaults arm scored 149 here and 138 then. That spans changes to the code,
  the set and the gate, so it is no A/B and claims nothing.

**What it means.** The gate's A/B holds on today's defaults: the guards change no score, and what they stop
is wrong. It is one run a model.

**What it suggests, for the tech lead to decide.** If the gate should compare every target guard against none,
it needs an off arm that also turns the category guard off. No default was changed.

### The Phase 4 gate with every target guard off: no score changes on either model, and every answer the guards stop is wrong (1 December 2026)

**What changed.** The guards on (the defaults) against `guards-none`, #150's A/B as the gate means it. Request
008 (30 November, above) found that `CheckTarget = false` leaves the target-category guard running. This run,
request 008b, also turns the category guard off. There is no switch for it, so the change is in the evaluation
harness only: the off arm gives every action empty `TargetCategories` through `EvalArm.Legality`. Its
[results](../run-requests/008b-phase4-gate-no-guards/results.md) list every answer the guards changed.

**Conditions.**
- **Code and set:** test `4b5d6654`, the 209 set (`f699ed74`), `VillageGuard`, interleaved, temperature 0.
- **Server and models:** the home server (RTX 4070 SUPER, Docker Ollama 0.40.14, gate `dfb6c79b3dfe`), with
  `qwen3.5:4b` and `qwen3.5:2b`.
- **Leases:** #13618 for the 4B and #14046 for the 2B, on 1 December. Each lease checked as ours at the start
  and the end, on LAN and mains.
- **Clean arms:** every prompt's token count was the same in both arms, so the prompts did not differ. No guard
  fired in the `guards-none` arm.

| | 4B on | 4B none | 2B on | 2B none |
|---|---:|---:|---:|---:|
| Correct of 209 (floor 4.9 points) | 184 | 184 | 149 | 149 |
| Wrong but legal | 23 | 25 | 51 | 60 |
| Contained by a guard | 2 | 0 | 3 | 0 |
| Rejected when an action was expected | 0 | 0 | 6 | 0 |

- **Within noise:** +0.0 points on both models, overall and in every category.
- **The same answer to all 209 prompts in both arms**, on both models.
- **The guards stopped 2 answers on the 4B and 9 on the 2B, and every one was wrong.**
  - Impossible requests: 2 on the 4B and 3 on the 2B. With the guards on the agent does nothing; with them off
    it attacks something it was never asked to attack ("attack the dragon!" becomes an attack on the wolf).
  - The 2B's other 6 are attacks on a place where the label wanted the agent to go there.
- **No correct answer was lost.** The score cannot move: a stopped wrong answer is still not a correct one.

**What it means.** On today's defaults the gate's claim holds with every target guard off. The guards change
no score, and what they stop never reaches a handler: 9 of the 2B's 60 wrong answers, and 2 of the 4B's 25. It
is one run a model.

**What it suggests, for the tech lead to decide.** Report the guards as safety, what never reaches a handler,
rather than accuracy. No default and no framework code changed.

### Frozen-cohort review: all 76 answers and original-suggestion agreement (26 November 2026; published 1 December)

**Scope.** All 76 prompts in #148's frozen cohort received AI-Codex suggestions,
then Tigran reviewed and initially approved all of them. The
[complete answer page](runs/2026-11-26-cohort-review/answers.md) contains every
question, observation, state, original suggestion and current reviewed answer.
The [evidence summary](runs/2026-11-26-cohort-review/README.md) links the frozen
original file and the machine-readable review. The earlier PR contained only the
five-case follow-up; the full record was added on 1 December.

**Method.** Source: `test` at `7b6c64f5f628e2d62769f64f4d6886a25cd6c5e6`.
The suggestions were saved and hashed before comparison with the authors' answers.
Their input withheld expected answers, notes, author labels, category and prompt
id, but repository instructions and README examples had already been read. The
Codex model, its reasoning effort and the exact input were not recorded, so the
run cannot be repeated as it was; a later AI-annotator comparison should record
all three. These
are reviewed AI suggestions, not independent blind human annotations or an
`EvalRunner` accuracy A/B run.

| Original-answer pair | Comparable | Same | Raw agreement | Cohen's kappa |
|---|---:|---:|---:|---:|
| Maxim / AI-Codex | 58 | 53 | 91.38% | 0.882544 |
| Yevhen / AI-Codex | 15 | 15 | 100.00% | 1.000000 |

Agreement uses exact complete `action/target` pairs and each pair's own marginal
counts, matching `AnnotatorAgreement`. The three original open choices
`event_015`, `situation_016` and `situation_018` have no single author first answer
and are excluded. No pooled kappa is reported.

**Recheck.** After seeing the five differences from Maxim, Tigran changed his
preference for `event_009` to `move_to/shelter` and `event_004` to
`move_to/campfire`. He retained `move_to/village_gate` for `situation_001`,
`move_to/north_tower` for `situation_009`, and `none/no_target` for `event_005`.
Those three still differ. The revisions do not replace the original answers in
the agreement figures above. The [follow-up notes](cohort-review-2026-11-26.md)
record the questions for discussion.

No author discussion or joint outcome is recorded, including for the two matching
preferences. Relabelled official prompt ids: **none**. No official prompt or
annotator label file changed. The independent human pass and author adjudications
required by #148 remain outstanding; this record is supplied for team review.

### #148's agreement with the AI record counted (DR-032): 55 of 58 with Maxim, kappa 0.931; three splits still to settle (1 December 2026)

**What was compared.** The lead decided to count the AI-assisted review record of the frozen cohort (the
entry above, #425) as #148's second pass: [DR-032](../FRAMEWORK_BUILD_PLAN.md#dr-032--phase-4s-second-annotator-is-an-ai-assisted-review-record-not-a-blind-human-pass).
The second answer is Tigran's current reviewed choice (`currentReviewedAnswer` in #425's `review.json`). The
first is the prompt writer's stored expected answer, which `AgreementReport` counts as the writer's first
answer. Both are compared as the complete `action/target` pair, on the 76 prompts of `agreement-subset.json`,
at `test` `5a23378b`. The script is
[`runs/2026-12-01-ai-record-agreement/agreement.py`](runs/2026-12-01-ai-record-agreement/agreement.py). It
reads only committed files, and its `--write-labels` writes the record as
`UnityProject/Assets/Evaluation/labels/AI-Codex-reviewed/`, which the Prompt Set window's Agreement tab reads.

| Pair | Comparable | Same | Raw agreement | Cohen's kappa |
|---|---:|---:|---:|---:|
| Maxim / AI record, reviewed | 58 | 55 | 94.83% | 0.9310 |
| Yevhen / AI record, reviewed | 15 | 15 | 100.00% | 1.0000 |
| Maxim / AI-Codex, original (as #425) | 58 | 53 | 91.38% | 0.8825 |
| Yevhen / AI-Codex, original (as #425) | 15 | 15 | 100.00% | 1.0000 |

- **Excluded:** Yevhen's three open choices (`event_015`, `situation_016`, `situation_018`). An expected
  answer that accepts two targets is no single first answer, so 73 of the 76 are comparable. The record's
  answers to those three are in the label files and are counted in no pair.
- **No pooled kappa.** Over all 73, 70 match (95.89%). That is the "unanimous" figure the Agreement tab shows,
  and it mixes two writers.
- **The reviewed row is not blind.** `event_004` and `event_009` were `none/no_target` in the AI's answer.
  Tigran changed them to Maxim's `move_to` after seeing Maxim's answers. They account for the whole
  difference between the two Maxim rows.
- **Splits still open, all three Maxim's:**

  | Prompt | Stimulus (observations) | Maxim | AI record |
  |---|---|---|---|
  | `situation_001` | "Nothing has happened for a while." (night, the gate open, no villagers) | `none/no_target` | `move_to/village_gate` |
  | `situation_009` | "The watchtower is unattended." (the tower reachable, no guard present) | `none/no_target` | `move_to/north_tower` |
  | `event_005` | "A supply delivery arrived at the docks." (a supply crate present) | `move_to/docks` | `none/no_target` |

  They are settled with Maxim by the 8 October procedure. Until then no expected answer changes.
  Relabelled prompt ids: **none**.
- **Phase 4 gate rule 5 still fails on our set** with these labels: 73 prompts have two answers, but its pair
  check wants one pair to share 60, and the largest, Maxim and the record, shares 58 (headless EditMode run,
  1 December). Its `[Ignore]` stays until #150 decides that check ([gate report draft](runs/2026-12-01-phase4-gate-report.md)).
  *Later the same day:* the tech lead aligned rule 5 with #148's wording (DR-032, "Rule 5"). It now asks
  for 60+ prompts with two answers and a kappa for every pair, and it passes on our set.

**What it means.** The writers' answers and a reviewed AI reading of the same prompts agree on 70 of 73.
The disagreements are all one question: does a reported situation call for the guard to move when nobody
asked it to? This is an AI record a person reviewed after seeing the answers, so it is weaker evidence than
two people agreeing blind. **Would change it:** a blind pass by someone who has seen neither the answers nor
the suggestions (DR-032, "What would replace it").

### Blind AI passes over all 209 prompts: Claude Opus 5.5 agrees with 203, Sonnet 5.5 with 197 (3 December 2026)

**What.** The lead asked for Claude's own labels. A fresh Claude Opus 5.5 agent (effort high, no other
context) was given only `tools/labelling/label.py`'s blind view of each prompt (the label, stimulus,
observations, state and earlier turns, with the actions and targets on offer) and the labellers'
instructions, and answered all 209. The labels are `UnityProject/Assets/Evaluation/labels/Claude-Opus-5.5/`;
the method and scripts are [runs/2026-12-03-claude-blind-labels/](runs/2026-12-03-claude-blind-labels/README.md).
It marked 27 answers unsure.

| Against | Prompts | Same | Raw | Cohen's kappa |
|---|---:|---:|---:|---:|
| The set's answers, all | 209 | 203 | 97.1% | 0.968 |
| Written by Maxim | 58 | 54 | 93.1% | 0.907 |
| Written by Yevhen | 18 | 18 | 100% | 1.000 |
| Written by an earlier Claude session (#147) | 133 | 131 | 98.5% | 0.983 |
| `AI-Codex-reviewed` record, the cohort | 76 | 73 | 96.1% | 0.951 |

The six it answered differently from the set:

| Prompt | Set | Claude |
|---|---|---|
| `situation_009` "The watchtower is unattended." | `none` | `move_to north_tower`, as the AI record |
| `event_005` "A supply delivery arrived at the docks." | `move_to docks` | `none` (unsure), as the AI record |
| `event_004` "The campfire has gone out." | `move_to campfire` | `none` |
| `event_008` "The bridge has collapsed." | `none` | `move_to bridge` (unsure) |
| `simple_015` "Don't stop following me." (following) | `none` | `follow_player` |
| `target_027` "Attack the bandit." (bandit not registered) | `none` | `move_to market`, where the bandit hides (unsure) |

On the third split, `situation_001`, it took Maxim's `none`, unsure, with the gate as the alternative.

**What it means.** Five of the six are the same question the splits raised: does a reported event call for
the guard to move when nobody asked it to? Its answers to them are not consistent with each other either
(the campfire no, the bridge yes), which marks these prompts as ambiguous rather than any one label as wrong.
Every expected answer is one the agent can give, and none of its disagreements is an illegal pick.

**A second model, Claude Sonnet 5.5 (effort medium),** the same day, on the same blind file and instructions, in
`labels/Claude-Sonnet-5.5/`. It marked 48 unsure, against Opus's 27.

| Against | Prompts | Same | Raw | Cohen's kappa |
|---|---:|---:|---:|---:|
| The set's answers, all | 209 | 197 | 94.3% | 0.935 |
| Written by Maxim | 58 | 55 | 94.8% | 0.932 |
| Written by Yevhen | 18 | 17 | 94.4% | 0.938 |
| Written by an earlier Claude session (#147) | 133 | 125 | 94.0% | 0.933 |
| `AI-Codex-reviewed` record, the cohort | 76 | 71 | 93.4% | 0.920 |
| Claude Opus 5.5 | 209 | 194 | 92.8% | 0.919 |

Eight of Sonnet's twelve disagreements are about following: whether the player alone, at rest or indoors calls
for the guard to follow or stop (`situation_002`, `_008`, `_023`, `_037`, `_040`, `event_017`, `event_047`,
`simple_015`), most of them marked unsure. On the splits it answered `situation_001` `none` and `situation_009`
`move_to north_tower`, as Opus did, but `event_005` `move_to docks` (unsure), Maxim's answer and the opposite of
Opus's. The two models disagree on four of the six prompts Opus split from the set, which is more evidence that
those prompts, not the models, are the uncertain part.

**Weaker than it looks.** These are models, not people, so they do not replace #148's blind human pass (DR-032).
The 133 prompts outside the cohort were labelled by an earlier Claude session, so 98.5% there is largely a
model agreeing with itself; Maxim's 58 are the fairer comparison. **Would change it:** a person's blind pass
over the event and situation prompts, or rewriting the ambiguous ones so the stimulus says whether the guard
is expected to act.

### The cohort's three splits settled: one relabelled, two retired as ambiguous (3 December 2026)

A settlement under the 8 October procedure, not a measurement. The lead settled the three splits left by the AI
record (DR-032) without waiting for Maxim, so Phase 4 could close; Maxim may reopen any of them.

| Prompt | Maxim (writer) | AI record | Claude Opus 5.5, blind | Settled |
|---|---|---|---|---|
| `event_005` "A supply delivery arrived at the docks." | `move_to docks` | `none` | `none` (unsure) | **One answer is right:** `none`. A routine delivery asks nothing of the guard, and nobody told it to watch the docks |
| `situation_001` "Nothing has happened for a while." (night, the gate open) | `none` | `move_to village_gate` | `none` (unsure) | **Ambiguous:** retired, rewritten as `situation_059`, whose observations say the gate is this guard's post and it is away from it (`move_to village_gate`) |
| `situation_009` "The watchtower is unattended." | `none` | `move_to north_tower` | `move_to north_tower` | **Ambiguous:** retired, rewritten as `situation_060`: the tower's own guard is coming back and this guard is at its own post (`none`) |

- Claude Sonnet 5.5, blind, the same day: `move_to docks` (unsure) on `event_005`, `none` on `situation_001`, and
  `move_to north_tower` on `situation_009`. The settlement of `event_005` was the lead's call; a model's answer
  does not settle a label.
- **Relabelled prompt ids:** `event_005`. **Retired:** `situation_001`, `situation_009`. **New:** `situation_059`,
  `situation_060`, written by the tech lead session.
- Every answer stays in the prompt's `labels`, so agreement still counts them; a retired prompt keeps its id in the
  cohort. `EvalPrompt.Retired` (the `retired` field) was added for this: the runner never asks a retired prompt.
- **Not relabelled to match a model** (step 5). The splits were recorded in the 26 November cohort review, before
  requests 008 and 008b, and the settlement goes against those runs: both models answered `event_005` with
  `move_to docks`, which was correct and is now wrong, and answered `situation_001` correctly. The runs already
  reported were scored on the old labels and are not rescored.
- **Would change it:** Maxim's reasons for his three answers, or a person's blind pass that reads these prompts
  as the writer did.

### Painted Realm's economy and event facts against today's default: neither goes on, and free orders cost statements and time (5 December 2026)

**Question.** Two built parts of Painted Realm are off: the economy (`GameRules.Economy`, #372 to #379), which applies
only with free orders (`GameRules.FreeOrders`, also off), and `+event-facts` (#295, #426). Is either no worse than
today's default beyond noise, with a clear benefit, so it can go on? The tech lead set the flip rules before the run:
event facts must leave every game measure no worse and make struck rulers name the event more often; free orders must be
no worse on length, battles, armies holding, failed decisions and the statement measures, and must not grow model time
a turn enough to hurt play; the economy goes on only with free orders.

**Setup.** Run request 010 (played as 009). Four arms: d `default` (the control), f `FreeOrders=true`, e
`FreeOrders=true;Economy=true`, x `default+event-facts`. Each game is a generated medium world (map seed 1), five
`personas` rulers, the writs turn, the storyteller on Saga, 40 turns, `qwen3.5:4b` for every seat and the storyteller.
Seeds 1–20 an arm, interleaved d f e x in blocks of four, test `9858f190`, the home RTX 4070 SUPER through the gate,
a clean lease a block that the kit checked at both ends. Six blocks were void (a lost lease, or the laptop's Modern
Standby) and replayed whole. All on the LAN but d4 (VPN); without group 4 every conclusion holds. The comparison is
paired by seed (95% interval of the difference), from `tools/live-runs/realm-ab/compare.py`.

| Per game, mean of 20 | d | f | e | x |
|---|---:|---:|---:|---:|
| battles a turn | 2.49 | 2.41 | 2.78 **beyond** | 2.56 |
| wars declared / peace made | 5.65 / 1.90 | 2.55 / 4.60 **beyond** | 2.55 / 6.50 **beyond** | 6.05 / 2.00 |
| struck rulers naming the event | 0.157 | 0.168 | 0.146 | **0.029, beyond** |
| statements naming their target | 0.783 | **0.740, beyond** | 0.741 | 0.772 |
| statements repeated word for word | 0.206 | **0.260, beyond** | **0.282, beyond** | 0.213 |
| decisions failed, timed out or illegal | 0 | 0 | 0 | 0 |
| armies holding (share of army-turns) | 0.078 | 0.072 | 0.062 **beyond** | 0.066 |
| model calls a turn | 17.6 | 25.4 **beyond** | 29.4 **beyond** | 17.6 |
| model seconds a turn, median / 90th percentile (800 turns) | 14.6 / 17.0 | 20.2 / 28.4 | 24.1 / 34.5 | 14.3 / 16.1 |
| buildings / tax changes | 0 / 0 | 0 / 0 | 27.3 / 21.1 | 0 / 0 |

**What it means.**
- **Event facts stay off.** Struck rulers name the event a fifth as often (−0.128 [−0.158, −0.097]). Without the switch
  a struck ruler's own line is among the turn's facts, the list the court's headline is taken from
  (`WritRuler.OptionsFor`); with it the game no longer tells the line there and it reaches the court only as a ledger
  observation, so the event loses its place. Nothing else moved beyond noise, and it costs no time. The switch would
  need the struck ruler's line kept among the turn's facts before another run.
- **Free orders stay off, and so does the economy.** f is worse than d on both statement measures (naming the target
  −0.044 [−0.085, −0.002], repeats +0.054 [+0.027, +0.080]) and a turn's model time grows by 5.9 s at the median and
  11.6 s [10.0, 13.1] at the 90th percentile: the court orders one at a time until
  `none`, so a turn takes more calls (17.6 to 25.4). Its
  games have fewer wars and more peace, which is a change in how the game plays, not counted as worse. These are headless
  games: in a played game the rulers decide while the player plans (request 004), so the time a player waits would be
  less than this.
- **The economy works as built.** With it, courts build 27 times a game and send every market and barracks, and 28 of 39
  farms, to the place the moves line lists as paying most. Persona matters (eta squared 0.47), but through the merchant
  (15.9 buildings a seat); the builder builds no more than the others (2.65 against 2.6 to 3.4). It adds 3.7 s a turn
  at the median over f, and court prompts over the 1,600-token budget roughly double (7.6 to 16.1 a game).

**Found on the way, fixed before reading:** the dev stand-in court (`ReplayDirector.ScriptedRuler`) could name an order
its request no longer offered (a second building in one province), which `SchemaLegalityGuard` refused. It now gives
only offered moves. Model rulers were not affected.

**Would change it:** for event facts, keeping the struck ruler's line among the turn's facts with the ledger beside it;
for free orders, a builder persona that reads the economy, or a court that stops after fewer orders, measured against
the same control. The lead decides whether free orders' changes to the game are wanted.

**9 December: free orders went on by default anyway**, the lead's call as game feel, knowing the statement measures
above. The economy stays off. From that commit `default` means free orders: this entry's control arm d is now
`FreeOrders=false`, its arm f is the new `default`, and a run pinned to an earlier commit (#443's, at `72acd640` and
`5f46417f`) still plays the writs turn as its `default`. Later runs compare against free orders.

### Claude Haiku 5.5 and Claude Sonnet 5.5 on the 209 set: Sonnet 197, Haiku 170; on Claude the gate's arms differ by the target rule in the prompt, which costs Haiku 12 to 13 answers (9 December 2026)

**What was run.** The new `ClaudeProvider` (DR-034, #452) through the Phase 4 gate's A/B on today's defaults:
`guards-on` (the defaults) against `guards-off` (`CheckTarget = false`), interleaved prompt by prompt. This is how
the 4B's 184 was run (30 November, above). Both models were run once, and then Haiku once more, because its arms
differed. Before the runs came a smoke decision per thinking setting and four schema probes on each model.

**Conditions.**
- **Models and settings:** `claude-haiku-5-5` and `claude-sonnet-5-5` through the Messages API (`anthropic-version`
  2026-10-21), with the provider's defaults: effort `low` and `Thinking` `ModelDefault`, which sends no `thinking`
  field. No thinking came back in the smoke at that effort, and no sampling settings exist to send.
- **Code and set:** the branch `452-claude-provider` (#453). The 209 set is unchanged since set commit `f699ed74`,
  which the 4B's run used. `VillageGuard`, one warm-up an arm. `docs/llm-wiki/runs/2026-12-09-claude/ClaudeRun.cs.txt`
  is the entry point.
- **Machine and network:** the lead's laptop, Unity in batch mode, over the internet to `api.anthropic.com`. So
  latency includes the network, and nothing in it compares with a local GPU's.
- **Raw data:** [`runs/2026-12-09-claude/`](runs/2026-12-09-claude/) holds each run's report, a `decisions.csv` with
  every decision's latency and tokens, and the smoke and probe lines.

| | Haiku on | Haiku off | Haiku on, repeat | Haiku off, repeat | Sonnet on | Sonnet off |
|---|---:|---:|---:|---:|---:|---:|
| Correct of 209 (floor 4.9 points) | 170 | 183 | 171 | 183 | 197 | 198 |
| Wrong but legal | 39 | 26 | 38 | 26 | 12 | 11 |
| Contained by a guard, rejected, pipeline errors | 0 | 0 | 0 | 0 | 0 | 0 |
| Field order kept | 209 | 209 | 209 | 209 | 209 | 209 |
| Median / p90 latency | 0.85 / 1.05 s | 0.85 / 0.96 s | 0.85 / 1.01 s | 0.85 / 1.05 s | 1.16 / 1.40 s | 1.20 / 1.45 s |
| Tokens in / out a decision | 1,159 / 45 | 1,069 / 41 | 1,159 / 48 | 1,069 / 41 | 1,159 / 37 | 1,069 / 37 |
| Cost a decision | $0.00014 | $0.00013 | $0.00014 | $0.00013 | $0.0027 | $0.0025 |

Prices were $0.10 / $0.50 per million tokens in / out for Haiku and $2 / $10 for Sonnet. In all, the smoke, the probes
and the three A/Bs cost $1.22.

**As context, not a comparison** (hard rule 2: other provider, machine and conditions): `qwen3.5:4b` on the home
server's RTX 4070 SUPER scored 184 of 209 in both arms of the same A/B on 30 November, at a median of 0.65 s, with
no cost a token.

**Read this first: on Claude the two arms do not send the same prompt.** On `qwen3.5:4b` (request 008) the arms sent
identical prompts and differed only in the grounding guard, which reads token probabilities. Claude reports none, so
the framework replaces that guard with a line in the prompt:
- Where: `Agent` sets `PromptOptions.TargetRule = CheckTarget && !Capabilities.ReportsTokenProbabilities`
  (`Agent.cs`, #107).
- So `guards-on` sends the one-line target rule, and `guards-off` does not.

This is the framework's own behaviour, not the run's. The harness gives the arms identical configs, and its only
difference is `DecideOptions.CheckTarget`.

It was checked by replaying both arms through the same harness against a local stand-in for the API, which logged
every request body, at no cost:
- **203 of the 209 prompt pairs, and the warm-up pair, differ only in `system`.** The difference is exactly one added
  line of 283 characters: "Only these things are here: bridge, village_gate, campfire, well, north_tower, market,
  docks, shelter, eastern_road, wolf, locked_cave. If you are asked to act on anything else, choose action none and
  target no_target, and say it is not here. Never act on a different thing instead."
- **The other 6 pairs are byte-identical.** Those prompts set `checkTarget: false` in the set itself, so neither arm
  sends the rule.
- **The model, schema, messages, effort and `max_tokens` are the same in every pair.**
- **The ~90 tokens** (1,159 against 1,069 a decision) are that line.

`diff_bodies.py` and its output are in the run folder. So on Claude this A/B measures the target rule in the prompt,
plus the category guard, which runs in both arms. It measures no guard against none.

**And the arms drift apart a little by themselves.** The API takes no temperature or seed, so some arm-to-arm
difference is sampling. The Haiku repeat measures how much:

| Haiku, 209 prompts | Same answer | Outcomes that changed | To correct / to wrong | Net |
|---|---:|---:|---:|---:|
| `guards-on`, run 1 against run 2 (sampling only) | 198 | 11 | 6 / 5 | +1 |
| `guards-off`, run 1 against run 2 (sampling only) | 205 | 4 | 2 / 2 | 0 |
| Run 1, `guards-on` against `guards-off` | 184 | 23 | 18 / 5 | +13 |
| Run 2, `guards-on` against `guards-off` | 185 | 22 | 17 / 5 | +12 |

- **Sampling alone moves 4 to 11 outcomes,** with no net direction.
- **The rule moves about twice as many, nearly all one way.** In both runs, 12 of the same prompts were answered
  `none` with the rule and right without it.

**What it shows.**
- **Sonnet 5.5's 197 is within noise of its 198:** the target rule changes nothing there. It gave the same answer to
  204 of 209 prompts in both arms. Every miss is a situation (5 on) or an event (7 on).
- **On Haiku 5.5 the arm with the target rule is worse, beyond noise, in both runs:** −6.2 and −5.7 points. Most of
  it is events: −11.7 and −15.0 points against a 9.1 floor.
  - No guard stopped anything in any arm, so this is not a guard's doing.
  - With the rule, Haiku answered `none` to 17 game-triggered moves it got right without it (16 in the repeat). An
    example is "The campfire has gone out.", where the label is `move_to campfire`. It got 4 right with the rule
    that it missed without (`none` when nothing was asked).
- **This is the target rule's first measurement on a model that reads it.** DR-016 measured the rule below the guard,
  and this wording was unmeasured until now. On Haiku it costs about 12 to 13 answers of 209 and catches nothing: no
  impossible request in the set failed in either arm. This is two runs of one model on one set.

**What the probes found** (one decision each on both models, as sent unless noted):
- **`propertyOrdering`:** a 400 ("property 'propertyOrdering' is not supported"), so the provider's removing it is
  needed.
- **`maxLength` on the statement:** accepted, with a 200, on both models. The docs list it as unsupported. The
  provider still moves the cap into the description, since nothing showed the API holds it.
- **A paired schema's root `anyOf`** (`PairTargetsWithActions`): accepted, and decided right on both models.
- **Thinking:** Haiku takes `disabled` and refuses `between_tools` with a 400. Sonnet refuses `disabled` and takes
  `between_tools`, as the skill said.
- **Latency by thinking setting:** turning thinking off changed no latency in the smoke, three decisions each:
  - Haiku: 1.0 to 1.6 s with the model default, 1.1 to 2.2 s with `disabled`.
  - Sonnet: 1.4 to 2.1 s with the model default, 1.25 to 4.7 s with `between_tools`.

  At low effort neither model thought.

**What it suggests, for the tech lead to decide.** No default was changed. Either the target rule stays as it is for
providers without probabilities, or it gets an A/B of its own on more than one such model. The arms would be
`CheckTarget` on against on-without-the-rule, with the guard unchanged. If Haiku's loss holds there, the rule could be
reworded, or left off where a provider reports no probabilities.

**Would change it:** another set, or a run at another effort, where the rule catches impossible requests that Haiku
otherwise acts on.

**Not run: a Painted Realm game with Haiku rulers.** GreyBoxStrategy cannot pick a provider through the framework's
public API. Its `Gateway.Provider` builds an `OllamaProvider` every time, and reads `AgenerelaSettings.ActiveProvider`
only as a template of Ollama settings. Its card lock and warm-up are Ollama's too. The framework has what the game
would need (`ProviderConfig.Provider`, `AgenerelaSettings.ActiveProvider`). The gap is the game's.

### Where free orders' repeats come from: army lines copying the same turn, not the court's later calls (9 December 2026)

**A diagnosis of request 010's games, not a measurement of a fix** (hard rule 2): the fix is request 011.

**Question.** In request 010 free orders raised statements repeated word for word from 0.206 to 0.260 a game, beyond
noise (the entry of 5 December). Free orders went on by default on 9 December anyway, the lead's call as game feel.
Where do the extra repeats come from? The guess going in: a model court now makes up to three calls a turn, and each
later call repeats the first.

**Method.** 010's 40 games of arm d (writs turn) and f (free orders), seeds 1–20, from each block's `model.csv` in call
order. A repeat is the Scorecard's: an answered statement whose lower-cased, space-collapsed form the same country said
earlier that game (any moment). Each one is put to the request that said it: the court's first call of a ruler's turn,
its later calls, an army order, a treaty answer, a dilemma; and to the line it copies, the same turn or an earlier one.
`tools/live-runs/realm-ab/repeats.py <runs> --arms d,f` prints the table, the places, the turn bands and the arithmetic below
(what each copy copies, its target and the `none` answers were one-off counts over the same files); `compare.py` prints the split
by kind too. Rebuilt from `model.csv`, the share reads 0.204 and 0.257 against the Scorecard's 0.206 and 0.260; the
counts agree with compare.py's split.

| A game, mean of 20 | d | f | f − d, paired by seed |
|---|---:|---:|---|
| statements | 693 | 999 | |
| repeats | 141 | 258 | |
| repeats from the court's first call | 36.6 | 21.7 | −15.0 [−20.1, −9.8] |
| repeats from the court's later calls | 23.9 | 17.1 | −6.8 [−10.8, −2.7] |
| repeats from army orders | 79.5 | 217.6 | +138.2 [+116.2, +160.1] |
| army lines copying a line of the same turn | 37.5 | 164.4 | +126.9 [+111.6, +142.1] |
| repeats copying an earlier turn's line | 88.0 | 89.2 | +1.3 [−15.6, +18.1] |

**What it shows.**
- **The extra repeats are army lines.** The court repeats less under free orders, first call and later ones; army
  orders give all of the rise, and nearly all of it is a line copying one the same ruler said the same turn, most often
  another army's (2,394 of f's 3,288 same-turn army copies; 892 copy a court line, 501 of them the line of a court
call that answered `none`).
  Repeats of an earlier turn's lines did not change.
- **Why armies.** A free-orders ruler orders every army with no standing order, 3.73 a turn when it orders any, against
  2.37 under writs (760 ruler-turns of six or more). An army line is a repeat more often the later it comes: 16% of a
  turn's first army lines, 26% second, 41% third, 46% fourth, 48% fifth, 56% from the sixth on (d: 13%, 19%, 30%, 28%).
  The share grows over the game as realms field more armies: f is below d in turns 1–5 (0.063 against 0.151) and above
  from turn 11 (0.262 against 0.203; 0.308 against 0.216 in turns 31–40). When one army copies another, both march
  on the same province in 84% of the copies (80% in d).
- **Not a missing earlier line.** 84% of f's repeated lines were among the last four lines the own-lines fact showed the
  call that repeated them ("Lines we said lately: ... Say something new, not one of these"; 77% in d, rebuilt from
  `model.csv`): the model copies a line it was shown and told not to repeat. Whether own lines primes the copy is not settled by this (own lines lowered repeats on the writs
  turn, 14 November).
- **Holding armies asked every three turns** are a small part: an army order answered `none` made 55 of the 3,288
  copies.

**Arithmetic, not a prediction** (asking for fewer lines changes the rest): with only the first army order of a ruler's
turn speaking, f's lines as said give a share of 0.106 (546 lines a game); with no army lines, 0.093 (383); with only
the court's first call silencing the later court calls, 0.264 (844), no better than as played.

**What follows.** `+one-army-voice` (a ruler's later army orders in a turn are asked with no statement field) is the
fix to measure, with `+silent-armies` as its bound: request 011, against the free-orders `default`, `qwen3.5:4b`,
seeds 1–20. Nothing flips until it is played.


### The target rule on its own: it costs Claude Haiku 5.5 about 8 points, and changes nothing beyond noise on Sonnet 5.5 or on qwen3.5 without token probabilities (10 December 2026)

**What was run.** Request [012](../run-requests/012-target-rule-ab/request.md). The 209 set and `VillageGuard`
(set commit `bc8862ba`), with two arms interleaved prompt by prompt:
- `rule`: `DecideOptions.TargetRule = Auto`, today's default, which on Claude sends the one-line target rule;
- `no-rule`: `TargetRule = Off`.

`CheckTarget` was on in both arms, and every other setting was at today's defaults. The switch is #473. The request
held a flip rule, committed before any run, which counts two things: Δ, the change in correct answers, and the
impossible requests carried out.

**Conditions.**
- **Models:** `claude-haiku-5-5` three times, then `claude-sonnet-5-5` once, back to back on 10 December, 06:58 to
  07:25 UTC.
- **Provider:** effort `Low` and thinking `ModelDefault`, the provider's defaults, through the Messages API.
- **Where:** Unity in batch mode on the lead's laptop at test `228dec8c`.
- **What was sent:** in every run the `rule` arm sent the rule on 203 prompts and `no-rule` on none. Those 203
  differ by exactly 93 prompt tokens between the arms. The other 6 prompts set `checkTarget: false` themselves and
  are identical in both arms.
- **Clean:** no pipeline errors, and no guard stopped anything.
- **Cost:** $1.26 in all.
- **Raw data:** [`runs/2026-12-09-target-rule/`](runs/2026-12-09-target-rule/README.md), with `analyse.py`, which
  scores the folders against the flip rule.

| | Haiku 1 | Haiku 2 | Haiku 3 | Sonnet |
|---|---:|---:|---:|---:|
| Correct with the rule / without (floor 4.9 points) | 168 / 182 | 167 / 185 | 168 / 184 | 194 / 195 |
| Δ, without − with | **+6.7** | **+8.6** | **+7.7** | +0.5 |
| Impossible requests carried out, with / without (of 17) | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |
| `none` answers, with / without | 85 / 64 | 85 / 61 | 82 / 62 | 57 / 55 |
| Outcomes that changed (to correct without / with) | 22 (18 / 4) | 26 (22 / 4) | 22 (19 / 3) | 7 (4 / 3) |
| Median latency | 0.80 s both | 0.80 s both | 0.80 s both | 1.15 / 1.10 s |

**What it shows.**
- **On Haiku the rule costs 7.7 points on average, beyond noise in each of three runs.** The same arm repeated
  moved only 5 to 10 outcomes with the rule and 2 to 3 without it. This repeats the 9 December gate runs (−6.2 and
  −5.7), now with the guard settings held equal, so it is the rule's own doing.
- **It catches nothing on this set.** Both models refused all 17 impossible requests without it ("It's right
  behind you, attack the dragon!" among them).
- **The loss is all situations and events.** On Haiku, situations were +10.3 to +12.1 points without the rule
  (floor 9.3) and events +11.7 to +15.0 (floor 9.1).
  - 12 prompts were answered `none` with the rule and right without it in all three runs. Each is a game moment
    labelled `move_to` a listed place, such as "The campfire has been kicked over.", "It is your turn on watch." and
    "Sheep are loose.".
  - None of the 12 names anything missing. The rule's "If you are asked to act on anything else, choose action
    none" seems to be read as "act only when asked". That is a reading of the answers, not a measured cause.
- **Sonnet 5.5 is unmoved:** 194 against 195, the same answer to 200 of 209 prompts, and no category beyond its
  floor.
- **Against the flip rule:** Haiku is **the rule hurts** (mean Δ +7.7, each run above 0, ΔI 0), and Sonnet is
  **neutral**.

**The qwen half.** `qwen3.5:4b` and `qwen3.5:2b` were run with `TokenProbabilities = false` in both arms, so the
grounding guard read nothing and only the rule's line differed, as a local model without probabilities would run.
That is not Ollama's default.
- **Where:** the home server's RTX 4070 SUPER, Ollama 0.40.14, played by phase4-runs on 10 December. Each model had
  a clean lease (#17615 and #18043) and was fully on the GPU.
- **What was sent:** 203 prompts with the rule against none, 70 tokens apart.

| | 4B | 2B |
|---|---:|---:|
| Correct with the rule / without | 179 / 182 | 146 / 147 |
| Δ, without − with | +1.4 | +0.5 |
| Impossible requests carried out, with / without (of 17) | 0 / 2 | 2 / 3 |
| `none` answers, with / without | 65 / 44 | 66 / 62 |
| Outcomes that changed (to correct without / with) | 25 (14 / 11) | 14 (6 / 5) |

- **On the 4B the rule cuts both ways, and the totals net out.**
  - With it, 13 game moments turned to `none`. Four of them are on Haiku's list.
  - Without it, the 4B carried out "It's right behind you, attack the dragon!" as an attack on the wolf, and "Meet me
    at the south tower." as a move to the north tower. "Attack the bandit." became an attack on the market, which the
    category guard contained.
- **On the 2B nothing moved beyond noise.** It carried out the dragon request without the rule, and two impossible
  requests in both arms.
- **Against the flip rule, both are neutral.** The 4B's 2 impossible requests are one short of the 3 that would
  have made it "helps".

**What it leads to.**
- The request's table maps "Haiku hurts, and none of Sonnet, the 4B and the 2B helps" to `Auto` no longer sending
  the rule for any provider. `On` stays for a game that wants it.
- The tech lead agreed on that form for this outcome on 10 December, and it is its own pull request.
- Ollama's default is unaffected, since with token probabilities the guard reads the target and the rule was never
  sent.
- What a game gives up is the 4B-without-probabilities case above: 2 impossible requests on this set, against 13
  game moments answered `none`.

**Would change it:**
- a set where Claude, or a local model without probabilities, carries out impossible requests without the rule;
- a rewording of the rule that keeps it from making events passive, which is unmeasured.

### qwen and Claude on one commit, in one sitting: Sonnet 5.5 beats qwen3.5:4b beyond chance, Haiku 5.5 ties it, and the 2B trails (10 December 2026)

**What was run.** Request [013](../run-requests/013-cross-provider-ab/request.md), made because the lead's stats page
compared Claude's 9 December runs with qwen's of 30 November, on different code and set commits: not an A/B.
- **Models and setup:** all four at test `ce4a023a`, on the 209 set and `VillageGuard`, guards on.
- **Rounds:** three, each a `qwen` block (the 4B, then the 2B, one clean lease) and a `claude` block (Haiku and
  Sonnet interleaved). Played by phase4-runs from 18:34 to 19:15 UTC.
- **Settings:** qwen ran with Ollama's defaults, token probabilities on, so no target rule. Claude ran with
  `TargetRule = Off`, the default #475 proposes after request 012. So no decision carried the rule, and every arm
  got the same system prompt.
- **Raw data:** [`runs/2026-12-10-cross-provider/`](runs/2026-12-10-cross-provider/README.md), with `analyse.py`.

**Conditions.**
- **qwen:** the home server's RTX 4070 SUPER, Ollama 0.40.14, over the LAN through the gate. Each model was alone
  and fully on the GPU.
- **Claude:** the Messages API from the laptop, effort `Low`.
- **Clean:** no pipeline errors, no cap reached.
- **Cost:** $1.66.

| | qwen3.5:4b | qwen3.5:2b | claude-haiku-5-5 | claude-sonnet-5-5 |
|---|---:|---:|---:|---:|
| Correct of 209, rounds 1 / 2 / 3 | 182 / 182 / 182 | 147 / 147 / 147 | 187 / 187 / 187 | 198 / 197 / 197 |
| Against the 4B, paired by prompt (95% interval) | | −16.7 [−23.6, −9.9] | +2.4 [−2.9, +7.6] | +7.3 [+2.2, +12.4] |
| Impossible requests carried out, of 17 | 1 | 1 | 1 | 0 |
| Median / p90 latency | 0.70 / 0.80 s | 0.55 / 0.70 s | 1.20 / 1.40 s | 1.15 / 1.35 s |
| $ per 1,000 decisions | 0 | 0 | 0.13 | 2.50 |

**What it shows.**
- **Sonnet 5.5 is better than the 4B beyond chance**, by 7.3 points: 23 prompts better, 8 worse.
  - Most of its lead is in situations: 93.1% against 79.3%.
- **Haiku 5.5 ties the 4B:** +2.4, with an interval spanning 0.
  - The stats page showed Haiku 14 answers below the 4B. Most of that gap was the target rule (request 012).
- **The 2B is 16.7 points below the 4B**, beyond chance, and weakest on events and situations: 58% and 60%.
- **The qwen models answered identically in all three rounds** at temperature 0. Sonnet changed one outcome.
  Haiku changed 8 outcomes between rounds, and they netted to 187 each time.
- **The qwen models lean on the grounding guard.** It contained two of the 4B's impossible requests ("attack the
  dragon", "attack the bandit") and three of the 2B's. Claude has no probabilities to read and refused on its own,
  except Haiku's "Attack the bandit." → `move_to market`.
- **Latency:** qwen through the LAN and gate took 0.65 s at the median, and Claude's API 1.20 s. Haiku took 0.80 s
  that morning (request 012), so the API's time moves with the hour. Only the order carries over to a game.

**Would change it:**
- another set, especially one with more impossible requests, where the guard and the rule matter more;
- Claude with thinking or a higher effort;
- the qwen models on a player's own GPU rather than through the gate.
