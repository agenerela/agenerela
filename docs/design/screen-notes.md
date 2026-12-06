# What each screen shows

Plain-English notes on the nine figures in this folder — see [`README.md`](README.md) for
what they are and how to re-render them. Written as the text we posted with each figure for
the COMP 490 Section 04 sketch/mockup practice, and for the last one the system-design
practice, so it reads as prose, not as a specification.

---

## Team lead post — sitemap and screen flow

**Image:** `png/00-sitemap.png`

Agenerela is a Unity framework that lets a language model drive game agents, so it has two
kinds of users, and the sitemap has two areas.

On the left are the Unity Editor screens a **game developer** uses to build an AI agent, in
the order they are used: **(1) Agent Profile & Actions** to describe the agent, **(2) Agent
Behaviour** to put it in a scene and connect it to a model, **(3) Decision Log** to see why
it decided what it did, and **(4) Evaluation Report** to measure how often it is right. The
dashed arrow back to screen 1 is the loop: what the report shows is what the developer fixes
in the assets.

On the right are the games **players and our review panel** see. Each demo is its own Unity
project with its own start screen: **(5) GreyBoxVillage**, where the player talks to a guard
NPC, and **(6) GreyBoxStrategy**, where four countries each decide once per turn. CompanionRPG
and GreyBox2D come in later phases and are not designed in this lab.

The band along the bottom is the flow every screen is built around: the game asks, the
framework builds a menu of the actions that are legal right now, the model picks one from that
menu, guards re-check the choice, our own game code carries it out, and the telemetry is saved.
Each step is labelled with the screens where you can see it happening.

---

## Screen 1 — Agent Profile & Actions

**Image:** `png/01-agent-profile.png`
**Feature / screen:** describing an agent — the Unity Inspector for an Agent Profile asset.

This is the first screen a developer meets. They right-click in the Project window, choose
**Create ▸ Agenerela ▸ Agent Profile**, and fill in the Inspector. The top section says who the
agent is: name, role, personality and goals. The framework writes the prompt from these fields,
so the developer never writes one by hand. Below that is the list of actions this agent can ever
take, dragged in as Action assets. Each row expands so its example and its sensible targets can
be edited in place, with a preview of the example the model will be shown. The `none` action is
added by the framework, always last and locked, so nobody can forget it or delete it. A length
check keeps the descriptions comparable, because one long description measurably pushes small
models toward that option. Problems — an empty name, an empty row, a repeated id — appear right
here instead of only in the Console. One profile is shared by every agent that uses it: ten
village guards, one asset.

**What the numbers on the image point to:** ① identity fields · ② the action list · ③ the
description length check · ④ editing an action in place · ⑤ the built-in `none` · ⑥ validation
messages with a fix button.

**Changed since the lab:** the separate "Idle example" section at the bottom moves onto the
locked `none` row ⑤, which expands like the other rows to show its example. The idle example
is the example for `none`, so that is where a developer looks for it. The value is still
stored on the profile, because `none` has no action asset (build plan §2.7).

---

## Screen 2 — Agent Behaviour

**Image:** `png/02-agent-behaviour.png`
**Feature / screen:** putting an agent into a scene — the Inspector for the Agent Behaviour
component.

The developer adds this component to a GameObject, here a village guard, and it links four
things together. It points at the shared Agent Profile from screen 1. It chooses where the model
runs — Ollama on the developer's machine while building, a cloud API or a model inside the game
later — and shows whether that is connected. It binds every action to a handler, which is the
developer's own C# code; an action with no handler is flagged, because it will never be offered
to the model. And it maps each target id to an object in the scene, which is the entire list of
things this agent is allowed to refer to.

The two panels at the bottom only come alive in Play mode. One shows exactly what the model is
being offered at that moment, which is how the framework's main rule becomes visible: illegal
options are missing from the list rather than forbidden in the prompt. The other lets the
developer type a stimulus, press **Decide**, and see the action, target, reply and latency
without writing any test code.

**What the numbers on the image point to:** ① the profile · ② the model provider · ③ actions
bound to game code · ④ targets in the scene · ⑤ what the model is offered right now · ⑥ try a
decision.

> **Since the lab (20 September).** Three of these callouts changed after we posted this.
> ② The model is configured in a provider config asset, and this field only overrides it;
> blank means the project default (DR-013). ③ Only asset-authored actions are bound here —
> an action declared in code is its own handler (DR-011). ④ Targets are discovered each
> decision from `Targetable` components near the agent, not typed per agent (DR-014). The
> text above is what we posted and stays as it was; the figure marks each change in its
> notes column, and figure 6 of [`workflow.html`](workflow.html) is the current picture.

---

## Screen 3 — Decision Log

**Image:** `png/03-decision-log.png`
**Feature / screen:** debugging decisions — an Editor window that answers "why did my agent do
that?"

Every decision made while the game runs appears here as a row: the time, the agent, what it was
asked, what it chose and how long it took. The icons separate four outcomes that look identical
in the game but need completely different fixes: the action ran, the model chose to do nothing,
a safety guard blocked the choice, or the request failed. "The guard just stood there" is the
single most common thing a developer has to explain, and this is where the answer lives.

Selecting a row opens the whole story on the right: the facts the agent was given, the exact
list of options the model was offered, its raw answer, each guard's verdict in order with its
reason, and the telemetry. The example shown is our safety claim in one row. The player said
"Attack Godzilla", which is not a registered target; the model tried to attack the training
dummy instead; the grounding guard saw that only 4% of the model's choice stayed on the target
list and rewrote the answer to `none` (build plan DR-016). Nothing was attacked, and the log says exactly why.

**What the numbers on the image point to:** ① the live list · ② filters · ③ outcome icons ·
④ asked vs. answered · ⑤ the guard pipeline · ⑥ telemetry. *(The data shown is made up for the
mockup.)*

**Redrawn as built (#172).** The figure now shows the window as it was built. A fifth outcome,
*not executed yet* (⏱), marks a decision the game has not run. The guard list shows every guard
the decision's pipeline held, built-in and the developer's own, as passed, stopped or not run. Its
execution updates the same row rather than adding one. The telemetry says which of DR-013's places
the provider config came from: here the Development profile's default. **Add to evaluation
prompts** is left for a follow-up.

---

## Screen 4 — Evaluation Report

**Image:** `png/04-evaluation-report.png`
**Feature / screen:** measuring accuracy — the Editor window that runs our labelled prompt set.

This is how we prove the framework works instead of asserting it. The developer picks a labelled
prompt set — things a player says, situations an agent is asked about, events the game reports,
each with the answer it should give — a model, and two set-ups to compare, for example with the
safety guards off and on. Both arms run over the same prompts, with the same model, in the same
session, after a warm-up, with only one model loaded. Those conditions are on screen because our
own measurements drifted by ten points when they were not met.

The result is never one percentage. Every answer is sorted into correct, wrong but legal (the
agent visibly misbehaves), contained by a guard (the safety layer working), rejected when an
action was expected, or a pipeline error — because each of those needs a different fix. The
report also breaks accuracy down per category, so the headline number is never measured on
player chat alone, lists the prompts that were answered wrongly, and marks any difference too
small to trust at this number of prompts.

**What the letters and numbers on the image point to:** Ⓐ first open · Ⓑ a run · ① the run
set-up · ② five outcomes · ③ the noise check · ④ accuracy per category · ⑤ the failure list ·
⑥ labeller agreement and export. *(All figures in the mockup are illustrative, not measured
results.)*

**Redrawn for #179.** The lab's figure drew a two-by-two dashboard. The window #146 built
differed from it in several ways, and #179 moved it onto the #167 kit, so the figure now draws
the window as it is: one window at its 560 px minimum width, in three states side by side (first
open, a run, and a report seen top and scrolled down). What changed from the lab's drawing, and
why:

- **One scrolling column**, ① to ⑥ top to bottom, so it works at any width. There is no
  Decision Log tab; that is screen 3, in Phase 5.
- **No Model field.** The model belongs to each arm's provider config (DR-013), so ① has a
  **Profile** field instead, and each arm has a config, a name and a **Grounding guard** switch.
  Arms on two models always run one after the other, and ① says why.
- **The checks are made, not ticked**: the runner always sends three warm-up requests. **What
  the run checks** says before a run what it will check. A set that breaks a rule lists its
  problems and greys out **Run A/B**, and the report's conditions say what was found.
- **A start-here state** (Ⓐ): four steps, and the one primary button that fills the first three
  from the project. What the project lacks shows as a problem box with its fix.
- **A run** (Ⓑ) shows its progress per answer and **Cancel**. A cancelled run keeps its partial
  report, marked as no result.
- **① folds to one line** once a report is shown, with **Run A/B** still on it (#179).
- **The noise verdict is on accuracy only** (the Correct row and each category), since that is
  what the noise check measures; the other outcome rows show the difference in points.
- **⑤ shows either arm**, filtered by outcome, and **Open** expands the row in place with the
  whole answer, until the Decision Log (#172) can show it.
- **⑥ reads agreement from the set's label files as they are now**, in the Prompt Set window's
  own counts. **Review disagreements** opens that window, and export has **Show files** and
  **Save a copy…** beside **Copy summary for findings.md**.

---

## Screen 5 — GreyBoxVillage play screen

**Image:** `png/05-village.png`
**Feature / screen:** the NPC demo — what a player actually sees and does.

The player walks around a grey-box village. Within five metres of the guard, a "Press Enter to
talk" prompt appears and the player can type anything at all, for example "Go to the tower."
While the model decides, a "…" bubble sits over the guard for a second or two so the pause never
reads as a freeze. The guard then answers in a speech bubble and walks to the tower: our own
code moves it, the model only chose the action `move_to` and the target `tower`.

The tower, the bridge and the training dummy are the registered targets — the only things the
guard can be sent to. Houses and woods are scenery. If the player asks for something impossible,
like "Attack Godzilla", the guard answers in character and attacks nothing, which is the
framework's main safety promise seen from the player's side. An overlay on F1 shows the decision
behind every reply: action, target, latency and which checks ran. That overlay is what we put on
screen at the review demo.

**What the numbers on the image point to:** ① the world and its registered targets · ② the talk
radius · ③ the free-text box · ④ the thinking bubble · ⑤ the action running · ⑥ the F1 decision
overlay. The strip along the bottom storyboards one exchange and a refusal.

---

## Screen 6 — GreyBoxStrategy turn screen

**Image:** `png/06-strategy.png`
**Feature / screen:** the strategy demo — the proof that an agent does not have to be a
character.

Four countries share a map. None of them has a body, a position, pathfinding or a voice, and
each one is driven through exactly the same framework as the talking guard in screen 5. When the
player presses **End Turn**, the game asks each country for one decision in turn, and a progress
bar shows who is deciding.

The panel on the right is the selected country: its treasury, army, forts and relations, which
are plain game state our code would keep with or without any AI; the short sentences it is told
this turn ("At war with Orsk", "Harvest was poor"); and the moves it is allowed to make right
now. Moves that are illegal are not offered at all — Merrow's army is under fifty, so it is
never shown `declare_war`. Each decision lands in the event log as a proclamation, using the
same free-text field the village guard speaks out loud, and its action changes the map: an
envoy, a tax rise, a new fort. This is the demo our build plan says must never be cut, because
it is what makes Agenerela an agent framework rather than an NPC chat plugin.

**What the numbers on the image point to:** ① the turn bar · ② the map · ③ the country panel ·
④ what the country is told · ⑤ the moves it is offered · ⑥ the event log.

---

## Team lead post — framework design

**Image:** `png/07-framework-design.png`
**Practice:** system design, 24 September 2026 — the draft framework figure for Part 2, shown
in the post at Canvas's Medium size.

The left column is the developer's game, the middle is our package, and the right is the
language model. One decision runs through nine steps: the game asks the agent; the agent
gathers who it is and what it remembers and sees; the framework keeps only the actions legal
right now, by asking the game's handlers, plus the targets it may name; it builds the schema
and prompt; it queues the request and sends it through a provider; the model picks from the
legal options; guards re-check the answer; the result and its telemetry go back to the game;
and the game's own handler carries it out.

No arrow runs from the model to the game: the model only ever sees ids such as `tower` and
returns three fields. Dashed lines read state or report telemetry, and the small circles mark
extension points, interfaces a developer implements. Along the bottom sit the parts around
the pipeline: the Unity adapter, the only code that touches a scene; the Editor tools; and the
evaluation harness.

**What the numbers on the image point to:** ① the game asks · ② the agent · ③ actions and
targets · ④ schema and prompt · ⑤ queue and provider · ⑥ the model chooses · ⑦ guards ·
⑧ result and telemetry · ⑨ the game acts on it.

---

## Screen 8 — Prompt Set

**Image:** `png/08-prompt-set.png`
**Feature / screen:** writing the prompt set an agent is measured against, and labelling it
blind. Added for #134, after the lab; drawn before the window was built.

The Evaluation Report (screen 4) needs a labelled prompt set, and every developer has to write
one for their own agent. This window is where they do it. In **Write** mode the developer picks
a set and the agent profile it is measured against, then writes prompts category by category.
The expected action and target are dropdowns, so a prompt cannot name an action the agent lacks
or a target nobody registered, and the README's rules show under the prompt as it is typed,
including the one that matters most: a prompt must never be one of the agent's own few-shot
examples.

In **Label** mode a second person answers the same prompts without seeing the first answer: the
window shows the stimulus, the observations and the state, and nothing else. Each person's
answers go to their own file. **Agreement** then counts how often they matched and lists the
prompts where they split, and a person settles each one; the window never does it on its own.

**What the numbers on the image point to:** ① set, profile and your name · ② a profile that
disagrees with the set · ③ prompts by category · ④ dropdowns for the answer · ⑤ the rules,
inline · ⑥ labelling blind · ⑦ one file per person · ⑧ agreement · ⑨ settling stays human.

---

## Screen 9 — Provider config

**Image:** `png/09-provider-config.png`
**Status:** approved by the requester on 6 December 2026, before implementation of #173.

This develops workflow figure 2 into an Inspector for `ProviderConfig`, with Ollama's
current fields grouped under Connection, Model, Generation and Requests. No existing
field disappears: optional endpoint/key variable names, the queue limit, the advanced
generation foldout (Token Probabilities, Token Alternatives, Think and Keep Thinking),
and the expandable retry policy all remain. Backend is the asset's type,
not an editable choice. API key values never appear in fields or check messages.

The Model control offers the pulled models and a custom text entry. Refresh list explicitly
loads the list; opening the Inspector alone sends no request. Refresh never overwrites
the selected model. Offline, empty-list and unlisted-model states retain free text.
The runtime's model lifecycle capability supplies the list; Editor code owns no HTTP paths.

Test connection calls the config's virtual check. The three Ollama outcomes read
“Connected · qwen3.5:2b is pulled”, “Ollama is not running”, and
“qwen3.5:2b is not pulled: run ollama pull qwen3.5:2b”. A base config reports that it can't
check. The check reports reachability and model readiness without generating a decision,
pulling, loading or unloading models. It does not claim a model is resident.

The button shows a pending state with Cancel. Edits invalidate the old result; changing
selection or detaching the Inspector cancels in-flight work and discards late completions.
Checks use the edited values, with a Play-mode note explaining the existing provider-cache
semantics. Invalid configuration, authentication and unexpected transport failures need
safe, actionable messages without raw exception bodies or secret-bearing values.

Used by lists project default, evaluation arm A and evaluation arm B separately, with an
Open Project Settings button. They are direct settings assignments, not an agent census
or a claim about which Development/Production profile currently resolves.

**Callouts:** ① existing connection fields · ② pulled models and custom text ·
③ shared check action · ④ the three assignments · ⑤ pending, cancellation and stale results ·
⑥ base-provider behavior and the Phase 6 extension point.

## Screen 10 — Project Settings

**Image:** `png/10-project-settings.png`
**Status:** approved by the requester on 6 December 2026, before implementation of #173.

The empty page offers **Create an Ollama provider and make it the default** only while the
Default Provider slot is empty. One click saves a uniquely named config under
`Assets/Agenerela`, creates settings at their existing Resources path if needed, assigns
only the default, and selects the config for connection testing. Opening the page creates
nothing, and the action neither replaces an existing asset nor downloads a model. Creation
keeps `OllamaProviderConfig`'s existing runtime defaults (currently `qwen3.5:4b`).

The populated page preserves every existing control: Default Provider, Development,
Production, Editor Uses, the active profile/reason and provider, Arm A, Arm B, and the saved
path. A project with no settings can still create settings solely for profiles. Undo,
persistence, searchable labels, external changes and immutable-package safeguards survive
the move to the #167 kit. The read-only warning disables creation as well as editing.

The short resolution hint explains agent config then project default, qualified by the
active settings profile added in DR-026: the implementation already resolves agent config,
then active profile config, then Default Provider. If a profile supplies a config while the
default slot is empty, the page must not incorrectly say that agents cannot decide.
Creating a default never replaces either profile or evaluation arm.

**Callouts:** ① create a missing default · ② preserve settings profiles · ③ independent
evaluation arms · ④ after creation · ⑤ read-only and persistence safeguards.

Both sheets use editable inline SVG, like the framework figure. They are grayscale with
blue annotations, use illustrative values, and stay at 1600 × 1000 so the existing render
script needs no change. Scene overrides, cloud provider
implementations, a new session-budget field and changes to profile behavior are outside #173.
