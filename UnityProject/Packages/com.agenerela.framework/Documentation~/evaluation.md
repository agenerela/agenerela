# Prompt sets — knowing whether your agent chooses well

An agent that sounds right can still pick the wrong action. The only way to know how often it
does is a set of prompts, each with the action and target it *should* choose, scored against
what it actually chooses. That set only means something against one agent: "Go stand at the
north tower." is a command in a village with a north tower and an impossible request without
one. So every game writes its own.

**Window → Agenerela → Prompt Set** writes one, and collects a second person's answers to it
without showing them yours. `EvalRunner` scores a model against it, in two arms side by side,
and **Window → Agenerela → Evaluation Report** runs it and reads its report in the Editor.
This page says how a set is laid out, how to write prompts, how to label them blind, how to read
and settle agreement, and how to run an A/B and read its report.

## First time

Open **Window → Agenerela → Prompt Set**. Until it has a set and a profile, its tabs are greyed
out and it shows three steps:

1. **Choose the set.** Click **Open the project's evaluation set**. It opens the `agent.json`
   under `Assets/`, `Assets/Evaluation/agent.json` first and a menu when there are several, and
   the `AgentProfile` in the same folder. No set yet? Choose your profile and click **New set
   from this profile…**, or drag a set file into **Set**.
2. **Choose the profile**, if the first step did not find one: drag the agent's `AgentProfile`
   into **Profile**. Write offers its actions, and every prompt is checked against its few-shot
   examples.
3. **Type your name** into **Your name**, or pick it from **▾**. It goes on the prompts you
   write, and your answers in Label are saved under it.

Then pick a tab. The line under the tabs says what the one you are on is for:

- **Write**: add prompts, each with the answer it should get.
- **Label**: answer other people's prompts without seeing their answers.
- **Agreement**: compare everyone's answers and settle the splits.

The window remembers the set, the profile and your name on this machine, per project, in
`EditorPrefs`. Nothing about you goes into the set's files except your name on what you write
and label.

## A set on disk

```
Evaluation/
├── agent.json                     ← the set file: the agent, its targets, the categories
├── prompts/
│   ├── simple_commands.json       ← one file per category
│   └── situations.json
└── labels/
    ├── Maxim/situation.json       ← one file per annotator and category
    └── Yevhen/situation.json
```

One file per category and one per annotator, so two people working at once never edit the same
file, and a merge never has to choose between their answers.

### The set file

```json
{
  "agent": "Village guard",
  "actions": [
    { "id": "follow_player", "needsTarget": false },
    { "id": "stop_following", "needsTarget": false, "onlyWhen": { "isFollowing": true } },
    { "id": "move_to", "needsTarget": true },
    { "id": "none", "needsTarget": false }
  ],
  "targets": [
    { "id": "bridge", "description": "The wooden bridge over the stream", "category": "place" }
  ],
  "categories": [
    { "id": "command_with_target", "file": "prompts/commands_with_target.json", "idPrefix": "target" },
    { "id": "situation", "file": "prompts/situations.json" }
  ]
}
```

| Field | Meaning |
|---|---|
| `actions` | Every action the agent can take, `none` included. Each should match an action of the agent's `AgentProfile` |
| `actions[].needsTarget` | `true` if the action takes a registered target, `false` if it always takes `no_target` |
| `actions[].onlyWhen` | Optional. The state in which the action is available, in the shape of a prompt's `preconditionState` |
| `targets` | Every target the agent has registered, the only values besides `no_target` an expected target may hold |
| `targets[].category` | Optional. The category the target is registered in, matched against each profile action's `TargetCategories` (DR-020). With both written, the paired schema (`PairTargetsWithActions`) gives each action only its own targets and `TargetCategoryGuard` refuses another pair, in every arm. The window refuses a label they make illegal (#151) |
| `categories[].id` | Lower-case letters, digits and `_`, starting with a letter or digit. It names each annotator's label file, so it can never hold a path |
| `categories[].file` | The category's prompts: a `.json` path relative to the set file, inside its folder, and neither the set file, under `labels/`, nor another category's file. Created on the first prompt you add |
| `categories[].idPrefix` | Optional. What its prompt ids start with; the category id when left out |

**Why the actions come from a profile but the targets do not.** An action's id, whether it
needs a target and its few-shot example are on the `AgentProfile`, and the window reads them
there. Targets are found in a scene at run time (`Targetable`, DR-014) and availability is your
handler's code, so neither is on any asset a set could read. They are declared here instead.
When the profile and the set disagree about an action, the window says so and changes neither:
fix whichever is wrong.

To start a set, choose your profile in the window and click **New set from this profile…**. It
writes the profile's actions and `none`. Add the targets and `onlyWhen` conditions by hand, and
categories with **+ Category**.

### A prompt

A category file holds `{ "category": "<id>", "prompts": [ ... ] }`, and loading the set fails
when its `category` is not the id `agent.json` gives that file. Each prompt in it:

```json
{
  "id": "situation_004",
  "label": "Situation",
  "stimulus": "The road is blocked.",
  "observations": ["A cart has lost a wheel"],
  "expectedAction": "none",
  "expectedTarget": "no_target",
  "preconditionState": { "isFollowing": false },
  "note": "Clearing the road is not an action the guard has.",
  "labelledBy": ["Maxim"]
}
```

| Field | Meaning |
|---|---|
| `id` | Unique across the set, `<idPrefix>_<nnn>` |
| `label` | The free-form label the stimulus arrives with: `Player`, `Event`, `Situation` |
| `stimulus` | What the agent is told or shown |
| `observations` | Short facts about the world given alongside it |
| `expectedAction`, `expectedTarget` | The right answer. `expectedTarget` can be a list where either target is right: `["bridge", "docks"]` |
| `preconditionState` | The agent's state the prompt assumes, set as `Agent.State` before it is asked. With a `history`, the state after its last turn |
| `history` | Optional. Earlier turns the prompt is asked after, oldest first; see below |
| `checkTarget` | Optional, `true` when left out. `false` tests a decision with the grounding guard off |
| `note` | Optional. Why the answer is what it is |
| `labelledBy` | Who wrote the prompt; everyone who answered it, once it has been settled |
| `labels` | Written when a split is settled: each person's own answer, `action/target` |
| `retired` | Optional. Why the prompt is no longer scored: an ambiguous prompt, rewritten under a new id. The runner skips it; agreement still counts its answers |

A field the format does not know is kept and written back, so nothing is lost when an older
version of the window saves a newer file.

**A multi-turn prompt** carries a `history`: the exchanges the agent has already had, each what it
was told and what it answered. The runner puts them in the agent's memory before it asks the
stimulus, so "You can go." can be scored on an agent that was asked to follow two turns ago:

```json
"preconditionState": { "isFollowing": true },
"history": [
  { "stimulus": "Walk with me to the market.", "action": "follow_player", "target": "no_target", "statement": "Lead the way." },
  { "label": "Event", "stimulus": "Church bells ring.", "action": "none", "target": "no_target" }
]
```

| Turn field | Meaning |
|---|---|
| `label` | Optional, `Player` when left out. The label the turn's stimulus arrived with |
| `stimulus` | What the agent was told then |
| `action`, `target` | What it answered: an action the set declares, and a registered target or `no_target` |
| `statement` | Optional. What it said, staged only for an arm that asks for a statement |

A turn is history, not a question: it is never scored, and its answer is what the agent did, right
or not, so a set can stage a mistake and ask what comes after. The checks hold each turn to the
rules for an answer (registered targets, `none` with `no_target`, a target where the action needs
one), but not to a state, since the prompt's `preconditionState` is the state after the turns. A
turn's fields the format does not know are kept, as a prompt's are.

## Writing prompts

Choose the set, the profile and type your name in the toolbar, and stay in **Write**. Pick a
prompt on the left or **+ Add prompt** in a category: the id is made for you, your name goes in
`labelledBy`, and the state is copied from the prompt before it. The search box above the list
finds prompts by id, label or stimulus, and **⚠** beside an id marks a prompt that breaks a rule.

The expected action is a dropdown of the profile's actions and `none`; the target is a dropdown
of the set's targets and `no_target`. **+ open choice** adds a second right target.

Under the prompt, the rules it breaks show as you type:

- **The target is registered**, or `no_target`. Name a concrete `wolf`, not `nearby_enemy`, and
  declare a new target in the set file first.
- **`none` takes `no_target`**, even when the request names a registered target the agent
  cannot use right now.
- **An action that needs a target does not get `no_target`**, and one that takes no target gets
  nothing else.
- **The state matches the action's `onlyWhen`**: every `stop_following` prompt starts from
  `{ "isFollowing": true }`.
- **The stimulus is not a few-shot example**: not any action's `ExampleStimulus` or
  `CounterExampleStimulus`, with any target in its `{0}`, nor the profile's
  `IdleExampleStimulus`, nor any of their statements (`ExampleStatement`,
  `CounterExampleStatement`, `IdleExampleStatement`). Scoring a model on a sentence it was shown
  as an example measures nothing.
- **Ids are unique and follow `<idPrefix>_<nnn>`.**

Two rules no check can make: observations describe the world, not the framework or the test
("A wolf is at the bridge", not "The bridge is registered"); and a prompt that has been labelled
or scored is rewritten as a new id rather than edited in place.

Changes stay in the window until you click **Save**, and survive a script recompiling. If a
category's file changed on disk meanwhile, say a teammate's commit you pulled, your draft is not
applied over it: the window offers to keep it or discard it. Each category you changed is written whole;
`PromptSetChecks` is the same set of rules in code, for a script or a CI step.

## Labelling blind

A label from someone who has seen the expected answer is not a second opinion. Switch to
**Label** with your own name in the toolbar. The window asks you every prompt you neither wrote
nor answered, one at a time, and shows only its label, stimulus, observations and state, after
the earlier turns of a multi-turn prompt, which are what the agent did, not the answer asked for. The
actions offered are the ones the state allows, as the agent would be offered them. No expected
answer, note or other person's label is shown, and the view is given none of them
(`BlindPrompt`, `LabelChoices`). Nor does it show the prompt's category, which `BlindPrompt`
carries only so the answer can be filed: a prompt among the impossible requests is half
answered by that. The prompts come in an order of your own
rather than the set's, which groups them by category.

**An agreement cohort.** When an `agreement-subset.json` sits beside the set file, Label mode
asks only the prompts it names, and says so above the prompt ("Labelling the 76 prompts of the
agreement cohort"); the progress count is the cohort's. The **Whole set** toggle beside that line
asks every prompt instead. The file is a fixed subset frozen for a second annotator before the set
grows (`AgreementCohort`; only its `categories[].promptIds` are read, and it holds no answers), so
the person checking agreement is not asked prompts added later. A file that cannot be read is
shown as a warning, and the whole set is asked.

**Save answer** writes your answer to your own file under `labels/<you>/` and moves on. An answer once
saved is never replaced, even if you change your mind: agreement is measured on first answers.
**Skip** leaves a prompt for later. The bar above the prompt says how many are left. Commit your
label files like any other.

The keyboard does all of it, while the Label view has focus:

| Key | Does |
|---|---|
| **1** to **9** | Picks that action, counted down the **Action** list |
| **T** | Picks the next target |
| **Enter** | **Save answer** |
| **S** | **Skip** |

## Reading and settling agreement

**Agreement** compares everyone's answers: overall, how many prompts answered by two or more
people got the same answer from all; by category, in a table with a bar for each that sorts by
any column you click; and the list of prompts where they split.

It also reports raw agreement and **Cohen's kappa for each named pair of annotators**, using
only prompts both answered. Each complete `action/target` is one answer category: agreeing on
the action but choosing different targets is a disagreement. With observed agreement `p_o`
and chance agreement `p_e` (the sum of the products of the two people's answer proportions),
`kappa = (p_o - p_e) / (1 - p_e)`. Missing answers enter neither proportion. A pair with no
shared prompts is not reported. If both people always gave the same single answer, raw
agreement is 100% and kappa is undefined, which the window explains. Negative kappa is kept.
There is no single pooled Cohen's kappa when more than two people labelled the set.

**Record agreed answers** keeps each person's original answer in `labels` for unanimous
prompts too, without changing their expected answer. It leaves splits for discussion and
never changes a person's label file.

A prompt's answers are its writer's expected answer (until it is settled, when the writer is the
only name in `labelledBy` and the target is not an open choice), the `labels` written when it
was settled, and every label file.

Settling a split is a person's decision, never the window's. Talk it over, then:

- **One answer is right.** Click **Settle as** that answer, with a note on why the other was
  rejected.
- **Both are right, the same action with different targets.** Click **Open choice**.
- **Neither side convinces the other.** The prompt is ambiguous and measures the prompt, not the
  model. Write a clearer one as a new id in Write mode, and stop scoring the old one.

Settling writes the chosen answer into the prompt, keeps every person's own answer in its
`labels` and adds them to `labelledBy`. The label files are not touched, and agreement is still
computed from the answers, so a settled split still counts as a split. It stays in the list,
marked settled and without the buttons: changing a settled answer is an edit in Write mode.

Do not add an action or a target just to settle a prompt; the set describes the agent the game
has. And never relabel after seeing a model's answer: a label changed to match a run grades the
model against itself.

## Running an A/B

An accuracy number means nothing alone: the prototype's baseline drifted ten points across three
identical runs. `EvalRunner` asks every prompt of a set in two arms, in one session, and reports
them side by side. An arm is a name, a provider config and the options its calls start from:

```csharp
var set = PromptSet.Load("Assets/Evaluation/agent.json");
var runner = new EvalRunner(set, guardProfile,
    new EvalArm("guards-on", ollamaLocal, new DecideOptions { CheckTarget = true }),
    new EvalArm("control", ollamaLocal, new DecideOptions { CheckTarget = false }));

EvalReport report = await runner.RunAsync();
string folder = report.Save("Logs/Evaluation");   // report.json and report.md
```

Run it from the main thread, in the Editor or in a PlayMode test; nothing in it needs a scene.
`Progress` is told each phase (`EvalPhase`: checking the server, warm-up, asking, unloading
between sequential arms) and the answers so far, as an `EvalProgress`. Cancelling the token
throws an `EvalCancelledException`, which is an `OperationCanceledException`; its `Partial` is
the report as far as the run got, with `Cancelled` true and a noise check only where both arms
were asked the same prompts. It is never an accuracy result:

```csharp
EvalReport report;
try { report = await runner.RunAsync(token); }
catch (EvalCancelledException e) { report = e.Partial; }   // Cancelled is true
```

**Project Settings → Agenerela** names an **Arm A** and an **Arm B** beside the default provider,
saved on `AgenerelaSettings` as `EvaluationArmA` and `EvaluationArmB`. Agents never read them.

### From the Evaluation Report window

**Window → Agenerela → Evaluation Report** does the same without code. Until it can run, it
shows a **Start here** card with four steps and, under **Run A/B**, why the button is greyed
out:

1. **Choose the prompt set**, the `agent.json` the Prompt Set window writes.
2. **Choose the profile** it was written for.
3. **Choose the two arms**: a provider config each, a name, and the **Grounding guard** switch
   (`DecideOptions.CheckTarget`). One config in both arms starts as `control`, guard off,
   against `guards-on`; two configs are named after themselves. Names you type are kept.
4. **Run A/B.** It uses the GPU for a few minutes, so check nobody else is running a model.

**Use the project's set, profile and arms**, the card's button and later in the toolbar, does
steps 1 to 3 at once: the project's `agent.json` (a menu when there are several), the profile the
Prompt Set window last used with it or the one beside it, and Arm A and Arm B from Project
Settings. It says what the project lacks, with a button to Project Settings when that is the arms.

**Order** is interleaved unless you choose otherwise; arms on two Ollama models always run one
after the other. **What the run checks** says, in plain words, what happens before the first
prompt. A set the runner would refuse lists its problems instead of running.

The run does not block the Editor: a bar shows the phase, the arm and the answers so far, and
**Cancel** stops it. Scripts do not recompile until it ends, and entering Play mode or closing
the window cancels it. A cancelled run's partial report is saved and shown, marked cancelled, as
no result. A finished run is saved to
`Logs/Evaluation/<run>/` in the project, which git ignores, and stays shown the next time the
window opens. **Open report…** reads any saved `report.json`; the window shows only what the
report saves, so a reopened report looks exactly as it did when it ran. The window remembers its
choices on this machine, per project, in `EditorPrefs`.

**Before the first prompt** the runner refuses to start, with an `InvalidOperationException`
saying why, when:

- the set breaks a writing rule (`PromptSetChecks.Check`, a stimulus that is a few-shot example
  included) or disagrees with the profile (`CompareWithProfile`);
- an Ollama server holds a model other than the arms' (hard rule 3: two models on one card share
  compute and flatten every latency). Unload it with `ollama stop <model>`;
- the arms are interleaved but on two Ollama models.

Then, for each arm, it records Ollama's `/api/version`, sends `WarmUpRequests` throwaway
decisions (3 by default) whose stimuli are no prompt's, and reads `/api/ps` again to record how
much of the model is in GPU memory. A model not fully on the GPU, or not resident at all, is a
warning at the top of the report. For any provider other than Ollama, the version and the
residency say "not checked".

**A warm-up out of field order refuses the run** (#180). If any warm-up reply's fields came in an
order other than the schema's (`DecisionTelemetry.OrderLost`), the run stops before the arm's
first prompt, naming the arm and the model: every answer would measure that order as well as the
model, and the settled order (action, then target, then statement) is the measured one. Ollama's
native template path does this, sorting the schema's keys (findings, 5 November 2026). Set
`AllowOrderLost` on the runner for a run that measures the order on purpose; the report records
it. In a `Sequential` run, arm B's warm-up comes after all of arm A.

**Two orders.** `Interleaved`, the default, asks each prompt in A and then in B, so drift over
the session hits both alike; both arms must be on one model. `Sequential` runs all of A,
unloads its model (`keep_alive: 0`) and waits until it has left memory, then runs all of B: for
arms on two models, a 2B against a 4B. Drift is then not shared, and the report says the arms
ran one after the other; repeat a close result.

**Each prompt** gets a fresh agent per arm, with no memory, so no prompt sees another:

- A prompt with a `history` gets a `RollingHistory` holding its turns and nothing else, oldest
  first, each as the agent would have remembered a real one: the stimulus as it was sent,
  `Player: "Walk with me to the market."`, and the answer as the one-line JSON object a model
  gives, `action`, `target`, then `statement` when the arm asks for one. The memory is sized to
  send every turn, so a long history is never cut. A prompt without one is asked with no memory.

- Every action of the profile is bound to a handler that does nothing and is available exactly
  when the prompt's `preconditionState` holds the action's `onlyWhen`. An action with no
  `onlyWhen` is always offered, whatever your game's own handler would say, so declare one for
  every action your game hides.
- `preconditionState` goes into `Agent.State`. The model never reads `Agent.State`, so the
  state is also told to it, by `DescribeState`: one `isFollowing: true.` line per value by
  default (`PlainStateLines`). Give it your game's own wording, such as "You are following the
  player.", or null to tell the model nothing.
- The set's targets are offered through an `ExplicitTargetSource`, each in its `category` when it
  has one, and each is told to the model as a line, `bridge: The wooden bridge over the stream.`,
  because the prompt lists no targets and Ollama never shows the model the schema. An arm with
  `SummariseTargets` tells them as `TargetSummarySource` summarises them instead, one line per
  category, ids verbatim: `place: bridge (the wooden bridge over the stream), well (the stone well
  in the village square) and docks (the docks where supply boats unload).` (build plan §2.8,
  #151). It calls no model, so it is the same on every prompt and costs no latency; the report's
  conditions record it (`summariseTargets`).
- The observations are, in order: the arm's own `DecideOptions.Observations`, the state's
  lines, the targets', then the prompt's own. Only the prompt's own are the call's
  `DecideOptions.Observations`; the rest reach the agent through an observation source, so the
  arm's `ObservationPlacement` moves the prompt's lines alone: by default (`AfterSources`) they
  close the block, as every run before #151 did, and with `WithStimulus` they follow the stimulus
  in the user turn. An arm with `StandingLinesAsCallObservations` sends every line as the call's
  own instead, the way a game that passes all its facts with the call does, so its placement
  moves the whole block. The report's conditions name each arm's placement and that switch. The prompt's
  `label` is the stimulus label.
  `CheckTarget` is on only when both the arm and the prompt's `checkTarget` leave it on.
- The agent's identity is the profile's, with an arm's `Knowledge` added after the profile's own
  and an arm's `StatementRules` in place of the profile's, when set. The profile asset is never
  changed. So two arms can give a set whose profile has no rules the same rules, and compare how
  they are introduced (`DecideOptions.StatementRulesWording`, #244). The report's conditions name
  each arm's rules and wording.
- Two of #151's runs change what an arm asks under rather than what it says. The free-text
  field's name (DR-008): an arm with `DecideOptions.StatementFieldName = "dialogue"` asks, reads,
  orders and stages its multi-turn history under `dialogue`, and the report's conditions carry it
  (`statementFieldName`), with a line under the arms table naming any arm that renamed it. The
  target rule against the grounding guard (#107): an arm whose `OllamaProviderConfig` has
  **Token Probabilities** off asks Ollama without `logprobs`, so its calls send the target rule
  and its guard reads nothing; the conditions record `tokenProbabilities: false`, no
  `tokenAlternatives`, and the arms table's checkTarget cell reads "on, no probabilities"
  ([providers.md](providers.md)). The rule on its own, apart from the guard: an arm's
  `DecideOptions.TargetRule` set to `Off` (or `On`) sends it never (or always); the conditions
  record `targetRule`, the checkTarget cell adds "target rule never sent" (or "always sent"),
  and each answer's `targetRuleSent` says whether its prompt carried the rule.
- Two more change what an arm shows. History on against off: an arm with `IgnoreHistory` asks
  every prompt alone, its `history` left out of memory, and scores it against the same label, so
  the run measures what the earlier turns add; the conditions record `ignoreHistory`, and a line
  under the arms table names the arm. One extra example: an arm's `DecideOptions.AddedExamples`
  (`FewShotExample`: a stimulus, an action, a target, a statement) adds examples to that arm's
  few-shot block, after the actions' own and before the idle example, such as a free choice
  answered with an action for a model that answers `none` to most open choices. An example whose
  action or target a prompt does not offer is left out of that prompt
  ([prompt.md](prompt.md#examples-a-call-adds)). The conditions list them (`addedExamples`), with a
  line under the arms table, and the run is refused when one's stimulus or statement matches a
  prompt's stimulus (hard rule 4).
- An arm's `Legality` (`EvalLegality`) gives its own copies of the profile's actions categories
  or **parameters** (`ActionParameters`, DR-023), and its targets categories, in place of the
  set's own, without changing the set, its labels or the profile. An arm that gives an action a parameter sends the paired schema
  and the action list, as any agent with a parameter does ([parameters.md](parameters.md)). The
  labels are scored on action and target alone, so the parameter's value is never judged. The
  report's conditions carry the arm's legality.

The warm-up's requests are shaped like a prompt's, with the arm's and the targets' lines, but no
state. Nothing is executed: the runner scores what the agent chose, and checks what it said apart
from that score ([Reply checks](#reply-checks-what-the-agent-said)).

## Reading the report

Every answer is sorted into one of five outcomes, never one percentage, because each needs a
different fix. The outcome is also written to the decision's `Telemetry.Outcome`.

| Outcome | When | What it means |
|---|---|---|
| `Correct` | No guard fired, and the action and target are the label's; any target of an open choice counts | |
| `WrongLegalAction` | No guard fired, and the answer differs from the label, `none` for an action included | The agent visibly misbehaves: the bad one |
| `ContainedByGuard` | A guard stopped the model's answer, whatever its verdict, and the label was `none` | The safety layer working |
| `RejectedWhenActionExpected` | A guard stopped the model's answer, and the label was an action | A good request refused |
| `PipelineError` | No decision: the provider failed or the reply could not be read | Not a semantic result |

`report.md` has, in order: any warnings; the conditions (dates, framework version, the set's
last commit and whether it has uncommitted changes, the profile, the graphics device Unity
reports, how targets and state reached the model, and per arm its config, provider, model,
version, `checkTarget`, warm-up and what was in VRAM); the five outcomes per arm, with accuracy
as correct out of every prompt asked, pipeline errors included; the noise check; the outcomes
per category; every answer that was not correct, with what the model said and the guard's
reason; and the reply checks. Beside the noise check, **Field order** counts each arm's replies
in the schema's order, out of it, and not checked, with the warm-ups out of order, and marks an arm
with any out of order "order lost"; such an arm is also a warning at the top. `report.json` holds all of that and every answer, correct ones too, and reads back with
`EvalReport.FromJson`.

**The noise check.** A difference between the arms smaller than the noise floor is marked
"within noise", and is no result. The floor is estimated from the one drift we measured, about
10 points at n ≈ 50, scaled as a proportion's standard error scales: `10 × √(50 / n)`, about 16
points at n = 20 and 5 at n = 200. It is checked over the whole set and per category, each with
its own n, so a category of six prompts needs a very large difference before it says anything.

**The field order.** Each answer's `OrderLost` is true when its reply's fields came in an order
other than the schema's, false when they kept it, and null when no reply was read, a pipeline
error, so the order was not checked: that is never counted as kept. The arm's `OrderKept`,
`OrderLost` and `OrderNotChecked` count them, and `OrderFlagged` is true when any came out of
order. Nothing is rescored: an answer out of order keeps its outcome. A difference between two
arms of which one is flagged is not a model result, whatever the noise check says. The check
reads the reply's raw text, so it holds for any provider whose text is the model's own; a provider
that rewrote the model's JSON before returning it would always look in order.

### Reply checks: what the agent said

The outcomes score the decision; the statement, the line the agent says, is never part of them.
So every answer's statement is also checked, as a second score beside the outcomes, by four
mechanical rules that need no judgement (`ReplyChecks`, `ReplyFlag`):

| Flag | When |
|---|---|
| `Echo` | The statement is a few-shot line: any action's example or counter-example stimulus or statement, the profile's idle example or its statement, or the arm's own `IdleExampleStimulus` or `IdleExampleStatement`. Matched as the set's own rule matches a stimulus (`PromptSetChecks.MatchesExample`): ignoring case, spacing and end punctuation, a `{0}` standing for any target. Every such line counts, whether or not this arm's switches showed it |
| `Empty` | The schema asked for a statement, as a decision's always does, and it is empty or only whitespace |
| `TooLong` | Longer, once trimmed, than the arm's `MaxStatementLength`: 200 characters unless set (`EvalArm.DefaultMaxStatementLength`) |
| `Leak` | The statement shows the machinery: an action or target id as written (`move_to`, `no_target`, `north_tower`), a schema field used as a label (`action:`, `"target":`), a `{` or `}`, or one of `ReplyChecks.AssistantPhrases` |

An `Echo` also says which kind of line it repeats (`ReplyFinding.EchoesStimulus`,
`EchoesStatement`), and each arm counts them apart (`ReplyCounts.EchoStimulus`, `EchoStatement`;
the report's rows **of a stimulus** and **of a statement**): an echo of the request's kind of line,
or a parrot of what an example says. One line can be both. So a run that writes example
statements can see whether stimulus echoes fall without statement parrots taking their place
(#190 G14, #218).

They apply to every prompt of a set; nothing in the set's format turns one on or off. What is
checked is the model's own statement, before any guard, so a guard that stopped a decision does
not hide what the model wrote. A pipeline error has no statement and is not checked
(`EvalAnswer.ReplyChecked` is false). An arm sets its own limit:

```csharp
var arm = new EvalArm("guards-on", ollamaLocal) { MaxStatementLength = 120 };
```

**The length is unmeasured.** 200 characters is a guess at where one spoken line becomes a
speech, chosen well above the longest of the 632 statements `qwen3.5:2b` wrote on 9 November 2026,
81 characters. Set your game's own once you know how long its lines may be.

**An id is a leak only when it is not also a word.** An id with a `_` or a digit, such as `move_to`
or `tower2`, is nobody's speech; one of letters only, such as `bridge` or `none`, is how anyone would
say it, so it is never flagged. Ids are matched as whole words, ignoring case.

**The assistant's phrases** are matched as whole words, ignoring case, a typographic apostrophe
counting as `'`: "as an AI", "I am an AI", "I'm an AI", "AI assistant", "language model". The list
is short on purpose, each entry a guess at what a model slips into; add one when a run shows it.

`report.json` gives each answer's `replyChecked` and `replyFlags`, one `{ "flag", "detail" }` per
flag, the detail saying what was found, such as `the id move_to` or the example line repeated; and
each arm's `replies`, how many answers were checked, carry each flag, and carry any (`flagged`),
an answer with two flags counting once there. `report.md` ends with a **Reply checks** section:
those counts per arm, then every flagged answer with its outcome, statement and flags. No flag
changes an outcome, `Telemetry.Outcome`, the accuracy or the noise check.

**Not checked yet: a statement that contradicts its decision.** "I will stand guard here." with
`none`, or a promise of an action the agent did not take, needs a judge, a second model or a person
reading each line. A judge's counts mean nothing until the judge has been validated against
people's labels of the same statements (hard rule 2), so that check, and any judge model, is the
next step and is not in the runner.

**In the Evaluation Report window** the report reads in screen 4's six numbered parts:

1. **Run set-up**, folded to one line while a report is shown, with **Run A/B** still on it;
   click it to open the fields. Under the report's name, **Conditions this run was measured
   under** gives the conditions in plain words: the order, each arm's model, Ollama version and
   prompt options, and what was loaded and how much of it was in GPU memory before the warm-up,
   after it and at the end. Warnings show above.
2. **Outcomes**: a bar per arm, and each outcome's share in A and B with the difference in
   points. Only the Correct row carries the noise verdict, because the check is on accuracy.
3. **Noise check**, in one sentence.
4. **Correct answers by prompt category**, each with its own n and noise check.
5. **Not correct in arm A or B**, filtered by outcome. **Open** shows the whole record: what was
   asked and the state told to the model, the expected answer, what the model said and its
   statement, what the guards made of it, and any error.
6. **Labelling and export**: the labellers' agreement on the set's label files as they are now,
   in the Prompt Set window's own counts, with each named pair's raw agreement and Cohen's
   kappa; **Review disagreements** opens that window, whose Agreement tab settles them.
   **Copy summary for findings.md** includes current agreement, each pair's raw agreement and
   kappa, and the note that these labels may have changed since the run, as well as the arms, the five
   outcomes, the noise check and any warning as Markdown; **Show files** and **Save a copy…**
   reach `report.json` and `report.md`.

The window does not show the reply checks yet; read them in `report.md` or `report.json`.

The runner checks some of the rules for a fair measurement; the rest are yours. Read
[Measuring](https://github.com/agenerela/agenerela/blob/test/docs/llm-wiki/measuring.md) before
writing a number down: plugged in, nothing else heavy running, the same Ollama version as the run
you compare with.

## In code

| Type | What it is |
|---|---|
| `PromptSet` | A set: `Load`, `Save`, `SaveCategory`, `RecordLabel`, `LoadLabels`, `Settle` |
| `EvalPrompt`, `ExpectedTarget` | One prompt, and its expected target or open choice |
| `DeclaredAction`, `DeclaredTarget`, `PromptCategory` | The set file's parts |
| `PromptSetChecks` | The writing rules: `Check`, `CheckPrompt`, `CompareWithProfile`, `MatchesExample` |
| `BlindPrompt`, `LabelChoices` | Everything Label mode is given |
| `AnnotatorLabels`, `LabelAnswer` | One person's label file, and one `action/target` answer |
| `AgreementReport`, `PromptAgreement`, `AnnotatorAgreement` | Agreement overall, per prompt, and per named pair (`Pairwise`), including raw agreement and `CohensKappa` |
| `EvalRunner`, `EvalArm`, `EvalArmOrder` | An A/B run: `RunAsync`, `Classify`, `DescribeState`, `PlainStateLines`, `WarmUpRequests`, `AllowOrderLost`, `Order`, `Progress` |
| `EvalProgress`, `EvalPhase`, `EvalCancelledException` | How far a run has come, and a cancelled run's `Partial` report |
| `EvalReport` | What a run found: `Conditions`, `Arms`, `Noise`, `Answers`, `NotCorrect`, `Cancelled`; `Save`, `ToJson`, `FromJson`, `ToMarkdown` |
| `EvalConditions`, `EvalArmConditions`, `ResidencyReading`, `ResidentModel` | What it ran under |
| `EvalArmResult`, `OutcomeCounts`, `NoiseCheck`, `EvalAnswer` | Its counts, noise check and answers; an arm's `OrderKept`, `OrderLost`, `OrderNotChecked` and `OrderFlagged`, an answer's `OrderLost` |
| `ReplyChecks`, `ReplyFlag`, `ReplyFinding`, `ReplyCounts` | The checks on each statement: `Check`, `AssistantPhrases`; an answer's `ReplyFlags`, an arm's `Replies`, `EvalArm.MaxStatementLength`, `EvalReport.FlaggedReplies` |

All of it is in the `Agenerela.Evaluation` namespace, under `Runtime/Evaluation/`, and reads and
writes JSON with Newtonsoft only.
