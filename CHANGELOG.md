# Changelog

What changed in this repository, newest first. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and each section is named after the
framework release it shipped beside.

There are two changelogs, and nothing is written in both:

- **The framework's public API** is in the package's own
  [`CHANGELOG.md`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md). It ships with
  the package and becomes each release's notes, so it is written for the developers who
  install it.
- **Everything else** is here: the evaluation set, the demo games, CI and tools, the docs, and
  what each phase closed. Each section below starts with one line on the framework, linking
  its package section, so this file alone shows the whole history.

A pull request adds its own entry under `[Unreleased]`, in whichever file it belongs. One that
merged without one gets it in the next docs commit. What is still to do is in the build plan's
phase table and the open issues, not here.

## [Unreleased]

### Added

- **`Demos/TheHunted/`, a first-person horror game** (#428), grey box begun: its own Universal 3D project loading the framework by relative path. One containment room with a shattered specimen tank, lab benches, a research note, a hiding locker and a vent, a corridor to a sealed door, near-black fog and failing lights, built by **TheHunted → Build Lab Room**. A first-person player walks, runs (Shift), crouches (Ctrl) and toggles a flashlight (F). No monster yet; that is the next step.
- **`tools/ci/check.py`, the `Checks` workflow and a Claude Code Stop hook**: one command, `python3 tools/ci/check.py`, runs hygiene and then the tests that need no Unity (so far the run queue's 26, about 30 s in all), listed in `tools/ci/config.json`. CI's new `Checks` job runs it on pull requests, and Claude Code runs it before it finishes, so it cannot call a change done while they fail. `.claude/settings.json` drops its read-only allow list, denies the git commands that lose work for good (force push, `reset --hard`, `clean`, `checkout --`, `restore`, `stash drop` and `clear`), and asks before an edit to the settings, `tools/ci/` or the workflows. `AGENTS.md` loses its "Current state" and "Repo layout" sections, which went stale; phase status is the build plan's phase table, and a short "Where things go" replaces the layout.
- **Claude Haiku 5.5 and Claude Sonnet 5.5 on the 209 set** (#452; findings, 9 December). Through the new `ClaudeProvider`, the Phase 4 gate's A/B on today's defaults: Sonnet 197 and 198, within noise; Haiku 170 and 183, then 171 and 183, beyond noise twice. On a provider with no token probabilities, `guards-on` puts the #107 target rule in the prompt, and on Haiku the rule turns game-triggered moves into `none`. No default changed. Cost a decision: $0.00014 Haiku, $0.0027 Sonnet; $1.22 in all. Raw data in `docs/llm-wiki/runs/2026-12-09-claude/`.
- **`tools/live-runs/with_env.py`** (#452): starts Unity or a test run with the root `.env` in that one process's environment, printing only whether each required variable is set. It is how `AGENERELA_ANTHROPIC_API_KEY` reaches Unity; `.env.example` has the line.
- **Painted Realm: where free orders' repeats come from, and `+one-army-voice` to measure** (#20; findings, 9 December). Read from request 010's games: free orders' extra word-for-word repeats are army lines copying one said the same turn (164 a game against 38), as a ruler now orders 3.7 armies a turn; the court's later calls repeat less, not more. `+one-army-voice` (`ModelSeatOptions.OneArmyVoice`, off) asks a ruler's later army orders of a turn for no statement. Run request 011 measures it and `+silent-armies` against the free-orders `default`, for the card owner. The `realm-ab` kit's `go.sh` takes `REQUEST=011` (010's writs arms now pass `FreeOrders=false`, so they replay on a later commit), `compare.py` splits repeats by request, and `repeats.py` reads where they come from.
- **Run request 010: Painted Realm's economy and `+event-facts` against today's default** (#20; findings, 5 December). 80 games on the home server, `qwen3.5:4b`, seeds 1–20 interleaved, four arms. Nothing flips: event facts make struck rulers name the event a fifth as often; free orders make statements name their target less and repeat more, and add 5.9 s a turn at the median and 11.6 s at the 90th percentile; the economy needs free orders. The kit is `tools/live-runs/realm-ab/` (`go.sh`, `run.sh`, `block.sh`, and `compare.py`, which pairs games by seed and reads R6's economy measures).
- **Painted Realm: stand-in courts give only what their request offers** (`ReplayDirector.Offered`). With free orders and the economy, a scripted court's later request leaves out what its earlier orders took, so it named a second building in a province already given one and `SchemaLegalityGuard` turned it away. Found in the in-game check of request 010; `FreeOrderSessionTests` plays eight turns of the economy on a generated world and expects no rejection.
- **GreyBoxStrategy: switches for #443's last A/B runs**, each off in `default`: `+storyteller-temperature-<t>` (the storyteller's own calls only, seeded from the game's dice; run 2), `+history-<n>` (every ruler's `RollingHistory` window; run 4), and `+examples` with `+example-situations` (a few-shot example per one-move ruler move, `RulerExamples`, and its situation, `DecideOptions.ExampleObservations`; run 3). The evaluation set's `VillageGuard` actions gain a two-line situation each (`ExampleObservations`), shown only in run 3's arm, so the 209 set's default prompt is unchanged. The runs themselves go through the card owner on degenerator.
- **Word documents go through Git LFS** (`*.docx` in `.gitattributes`, beside `*.pdf` and `*.pptx`), so the COMP 490 group report's Word copy (`docs/course/2026-12-08-group-report/`) passes the `lfs` hygiene check.

### Changed

- **Painted Realm: free orders are on by default** (`GameRules.FreeOrders`; #20), the lead's call on 9 December as game feel, against request 010's flip rules, which measured them worse on statements (naming the target 0.740 against 0.783, repeats 0.260 against 0.206) and 5.9 s a turn slower at the median. On in `GameRules.Standard`, New game (rule mode; a game watched keeps the writs turn) and `ReplayDirector.NextFreeOrders`, so the headless tables' `default` and `-strategyRules` start from it; the one-move game carries it off, and the economy stays off. **`default` means free orders from this commit:** runs pinned before it, #443's at `72acd640` and `5f46417f`, are unaffected, and `-strategyRules FreeOrders=false` plays the writs turn exactly as before. A replay now takes free orders from its recording alone, so recordings made before, and the demo timelines', replay as the writs turn they were; live and scripted writs games record the field too.

### Fixed

- **Painted Realm: a siege ends with its army** (`GameRules.SiegesEndWithTheirArmies`, on; #20). A besieging army that starved, was lost to the soldier count or went with its eliminated realm after the turn's siege check left its siege standing to the next turn, so a turn could end besieged with no besieger there; free orders made it common. The turn now checks its sieges again at its end. Recordings say whether they were played with the fix (`siegesEndWithTheirArmies`), and a replay follows the recording, so games recorded before replay exactly. `SiegesSupplyScreenTests` plays the default turn again, free orders included.

## [0.5.0] - 2026-12-03

### Framework

- **Released as 0.5.0**, which covers Phases 3 and 4: 0.4.0 went out only as previews (29 October and 16 November), so no full 0.4.0 exists (#445). Notes for a developer are in `docs/releases/v0.5.0.md`; the package's section of the same name has the API.

- **Phase 4 (Evaluation harness) closed** on 3 December when its gate (#150) passed: 209 scored prompts,
  118 of them game-triggered, each declaring its state (#147); the A/B runner and its classified report (#145),
  run live on the whole set, guards on against none, on both models (requests 008 and 008b: 184/184 on
  `qwen3.5:4b`, 149/149 on `qwen3.5:2b`, and every answer a guard stopped was wrong); agreement with a second
  pass, the AI-assisted record DR-032 counts (55 of 58 with Maxim, kappa 0.931; 15 of 15 with Yevhen); and the
  methodology checklist, `docs/llm-wiki/measuring.md`. `Phase4GateTests` checks all six rules with no model.
  The gate report is `docs/llm-wiki/runs/2026-12-01-phase4-gate-report.md`.
- **The cohort's three splits settled** (#148, the lead, 3 December; findings): `event_005` "A supply delivery
  arrived at the docks." now expects `none`, and `situation_001` and `situation_009` are retired as ambiguous and
  rewritten as `situation_059` and `situation_060`, which say where the guard's post is. Each keeps every
  annotator's answer in `labels`. The runs already reported were scored on the old labels and are not rescored.
  `tools/benchmarks/prompt_set_balance.py` counts retired prompts apart.
- **DR-024, accepted 17 November:** speech and images as two more provider kinds beside the language model (`ISpeechProvider`, `IImageProvider`), reached only through an agent's statement and through actions. Nothing is built; GreyBoxStrategy builds both in its own code first. Issues #358 and #359.

### Tools

- **Blind labelling in the browser** (`tools/labelling/`): the Prompt Set window's Label mode as a local page, for teammates labelling without opening Unity. `label.py` (standard library only) serves the page on 127.0.0.1, sends it only what the agent is told, offers only the actions and targets the agent would be offered, never replaces a saved answer, and writes `labels/<name>/<category>.json` with `.meta` files, plus `unsure` and `notes`. `assignments.json` gives Hunter, Hero and Tim the 76-prompt cohort (#148) and splits the 133 AI-labelled prompts between Maxim and Tigran (#147).
- **CI's scene check covers audio:** `AudioSource`, `AudioClip` and `AudioListener` may appear only under the framework's `Runtime/Unity/`, as DR-024 keeps providers to plain audio data. #358 leaned on this check for that rule, but it never listed the audio types; the #436 review found it.
- **The run queue's tray app** (`tools/live-runs/runner/tray.cmd`): runs the runner on the RTX 5080 machine only while it is open, with a coloured dot for its state, a menu to pause after the block, stop now (the GPU free within seconds; the block replays later), resume and quit, a queue window, and game mode, which stops the block in hand while a game runs and resumes after. The runner gains Stop now, stops when the tray closes (`--parent-pid`), reads a local queue for trials (`--local`), and unloads only its own model.
- **A run queue on the RTX 5080 machine** (`tools/live-runs/runner/`, designed in its `DESIGN.md`): live runs played on that machine beside Ollama, resumable block by block, with a queue on `test` (`docs/run-requests/QUEUE.json`) that can be paused, reordered and switched. `runq.py` serves the queue, plays one request anywhere, checks a request's `run.json`, and reports status; results come back on branches `runs/<request id>`, the only branches it pushes. A block still running at twice its estimate is killed, the model unloaded, and tried once more. `check` refuses a flag given twice, since the game reads only its first copy. Standard-library tests prove resume after a hard kill, the timeout, pause and switch.

### Added

- **Claude Sonnet 5.5's blind labels of the evaluation set** (#148): `labels/Claude-Sonnet-5.5/`, effort medium, from the same blind view as Opus's. It agrees with the set on 197 of 209 (kappa 0.935) and with Opus on 194 (kappa 0.919); most of its disagreements are about when the guard should follow or stop (findings, 3 December).
- **Claude Opus 5.5's blind labels of the evaluation set** (#148, #150): `UnityProject/Assets/Evaluation/labels/Claude-Opus-5.5/`, all 209 prompts answered by a fresh agent given only `label.py`'s blind view, as an AI annotator beside the people's labels. It agrees with the set's answers on 203 (kappa 0.968) and with the AI record on 73 of the cohort's 76; its six disagreements are mostly events nobody asked the guard to act on (findings, 3 December). The scripts are in `docs/llm-wiki/runs/2026-12-03-claude-blind-labels/`.
- **Painted Realm: the final presentation's demo video** (#20, slide 12). `Screen/Demo/Timelines/realm.demo.txt` plays a kept rule game on a generated world (seed 7, five `qwen3.5:4b` rulers, the storyteller on Saga, Vaelthorin ruled by its advisor with a described ruler), its first 32 turns in `Screen/Replays/seed-0007-vaelthorin-rule-4b.json`, with full prompts kept only for the decisions the video opens. A demo now loads a generated world's game (the scene reloads and the timeline resumes), a `note` step points at one element with one short line, a title takes a foot line, and in a take event windows close by themselves. The inspector shows a reply a field a line and lists the memory sent word for word, where the court's report is known; nothing a model reads changes. The rule log no longer rolls over at 16 MiB, which had cut a long game's replay short. The war chapter opens on the whole map, and the video closes on one line, "All of this is powered by Agenerela." The MP4s are not in the repository.
- **Painted Realm's Classic map is painted at 4K** (#20): the 4096 × 2304 sea-chart had only the 1672 px original's detail, upscaled. `ArtSource/repaint_4k.py` paints real detail over it in fifteen img2img tiles on the asset server and keeps the coasts where the province map has them (checked, IoU 0.963 against the upscale's 0.966). Generated worlds are unchanged.
- **`com.agenerela.sdcpp` 0.1.0-preview.1, local image models inside Unity** (DR-028, #414). A second package whose `SdCppImageProvider` calls stable-diffusion.cpp in-process to make and repaint pictures with no server, with a model picker, checked downloads of the native build and the model files, and the "Paint a portrait" sample. Z-Image Turbo at 768×896 took about 22 s a picture on an RTX 4060 Laptop (Vulkan). `tools/ci/release.py prepare` now moves its framework dependency with the framework's version, and the hygiene check fails when they disagree.
- **Painted Realm paints on this machine, as you describe your ruler, and a picture for every event** (#20). Settings → Game → Painted art chooses Server (the image server, as before), Local or Off. Local runs Z-Image Turbo inside the game through `com.agenerela.sdcpp` (DR-028), loaded by a relative `file:` path like the framework, through the same cache and frame check as the server; it paints your own ruler behind the loading card and the rest of the court in the background, about 19 s a picture on the RTX 4060 Laptop, while the rulers' model stays on its server. New game → Rule's Describe your ruler takes a persona line and a banner, painted for your realm and given to your advisor as its persona. Each storyteller event, and each random table event on your realm, gets a picture of its own story in the background, cached by its words, which the event card hangs when it arrives in place of the art pack's; a table event's chronicle line now opens the same card. Frames and timings in the PR; `findings.md`, 25 November.
- **Painted Realm: a model names each generated world** (#20, #415). At New game, one decision through the framework (DR-030) names the world, its realms and their rulers and writes its backstory, shown on the loading card and at the head of the chronicle, and fed to each ruler's portrait. Code checks every name; anything refused keeps the seeded name, so a world always starts, with no server too. Cached per world seed.
- **The evaluation set's second annotator, for Phase 4's gate** (#148, #150). DR-032 records the lead's decision to count the AI-assisted review of the 76-prompt cohort (#425) as the second pass, with what that costs: not blind, and the AI's model and settings never recorded. The record is the label files `UnityProject/Assets/Evaluation/labels/AI-Codex-reviewed/`, written by `docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py`, which also computes the agreement: 55 of 58 with Maxim (kappa 0.931), 15 of 15 with Yevhen; the three splits wait for Maxim (findings, 1 December). Gate rule 5 now reads as #148 does: 60+ prompts with two answers and a Cohen's kappa for every pair, with no single pair needing 60, since the writers split the cohort 58/18. It runs on our set again and passes. A draft gate report is `docs/llm-wiki/runs/2026-12-01-phase4-gate-report.md`.
- **The Phase 4 gate's checks** (#150, #416). `Phase4GateTests`, six EditMode checks with no model: the set's size and declared states, game-triggered share, the runner's five outcomes in both arms, the report's conditions read back from disk, two-annotator agreement, and the methodology page. The agreement check runs on our set since DR-032's labels landed.
- **Painted Realm: a thinking switch for runs** (#20, #410). `AGENERELA_OLLAMA_THINK=1` turns on the framework's native thinking (DR-029) for every model seat, with a 16384 context and 300 s tries, and `AGENERELA_OLLAMA_CTX` sets the context for both arms of the A/B.
- **Painted Realm: turn 1 without the long wait** (#20, #401): the model is warmed at New game, and a generated world's rulers start behind the loading card once its court is painted, so the first End turn no longer waits for a cold model (qwen3.5:4b, 3 seeds an arm: 5.71 s to 2.73 s).
- **Painted Realm paints its court (DR-025)** (#20, #402): at New game, each ruler's portrait and banner come from the image server behind the loading card, cached per world seed. On any failure they fall back to the art pack.
- **Painted Realm: a demo director for the presentation video** (#20, #398). A timeline of cursor moves, clicks, callouts, dims and titles played over a replay, with elements found by selector; its 56-second sample on the live seed-123 game; and an MP4 capture that runs with the editor in the background.
- **Painted Realm: free orders' prompt arms and the live-run reports** (#20, #380). Two A/B arms, both off:
  `CourtTurnFacts` (a court's later request reads what its earlier orders settled) and `CourtNoneWording` (it is asked for
  "the next order, or none"); a live-check harness; and `tools/live-runs/free-orders/report.py` and
  `tools/live-runs/economy/report.py`.

- **Painted Realm: the economy on screen** (#20, #379). When `GameRules.Economy` is on: manpower and the tax level on the
  top bar, a province's yield and buildings, tax levels and buildings as council orders with their cost, gain and the
  rules' reason when shut (a building picks its province from a list), and buildings and tax changes in the turn strip
  and chronicle. Off, the screen is unchanged.

- **Painted Realm: the economy's rules after its first game** (#20, #378). With `GameRules.Economy`, a tax change locks the
  tax orders for `TaxLockTurns` (5) turns, and the court's moves line names each building with its price, places and gain:
  run request 002's courts toggled taxes 79 times and built twice in 40 turns.

- **Painted Realm: the economy, part 2** (#20). Under `GameRules.Economy`: a market (+5 gold, +8 on a coast), a
  barracks (+3 manpower a turn, +10 to the cap) and a farm (+3 gold, +5 on plains; three farms steady the realm),
  each bought at once with gold by a court order on one of our held provinces, one of each a province and one building
  order a province a turn. The fort stays the fortify order. A court reads its provinces' land, gold and buildings.

- **Painted Realm: the economy, part 1** (#20, the turn rework's second slice). `GameRules.Economy` (off; with free
  orders only): manpower limits recruiting (2 a turn a province, starting full), provinces yield by terrain (plains,
  hills and mountains, coast), and taxes are a standing level (low, normal, high) set by a court order in place of
  `raise_taxes`. A model court is offered the same. Off, nothing a model reads changes.


- **Painted Realm: the turn strip** (#20). After each turn, one row a realm above the chronicle: what it did as icons with
  counts, its persona, and a shield where a guard of the framework stopped one of its decisions; a click opens a card
  of its decisions with Why? for the inspector and the guard's line in plain words. Fog counts a rival's army orders out
  of sight without telling them. From the recorded events only. `TurnSummary`, `TurnSummaryTests`.
- **Painted Realm: the advisor's advice into the free court list, and the first first-turn hint** (#20). With free
  orders, Take and Take the advice add the advisor's court orders to the court list (each once; one no longer offered
  is named). The council opens with a one-line hint on what free orders change, closed once for good (`HintsSeen` in
  the settings). `CourtListTests`.
- **Painted Realm: Merge and Split on the screen** (#20). With two or more of your armies chosen, the group view
  offers Merge (and M); with one, Split… (and S) opens a slider at half its soldiers. Each is disabled with the rules'
  reason when they say no, and the merged or new army is chosen after. A ruler's words no longer fall under the map's
  mode row and legend.

- **Painted Realm: the council for free orders** (#20), behind `GameRules.FreeOrders`, off by default, with a New game
  switch (Rules, "Free orders (new turn, in testing)") so the lead can play it. No writs: the court is a list you build,
  as many orders as gold allows, with each order's cost, gold committed and left, and the reason a button is shut;
  every army may be ordered; End turn shows the rulers still deciding and waits for them visibly. The top bar drops
  its writs stat. Two rule queries the screen needed, `WritLegality.CourtOrderCost` and `CourtMovesAfter`, are
  extracted from the free turn's own code, which now calls them. `CourtList`, `CourtListTests`.
- **Painted Realm: the first sounds** (#20). A small audio layer: `SoundManager.Play("<cue>")` plays a cue from one
  table, `SoundCues`, on one of four buses (music, effects, interface, voice). Each bus has its volume in Settings,
  saved with the rest (Interface is new). Nothing plays while the window has no focus, and headless runs and tests make
  no sound. Six cues were made on the asset server and picked from three candidates each: click, hover, panel open and
  close, end turn and turn resolves. They play in the menus, the side panels, End turn and a ruled turn's playback. The
  rest of the list (battle, siege, treaties, events, victory, the ambient loops and more) is named in the table and
  silent until its sounds come. Settings has a sound test that plays each cue.
- **Painted Realm: a start menu** (#20). The game opens on a title screen in its own look: the title and large
  buttons for the keyboard and the mouse (New game, Watch a game, Load a replay, Settings, Credits, Quit) over the
  Classic painting, which drifts and changes hands behind a veil. A line at the foot says which model the game will
  use and whether its server answers, asked through the framework's `IModelLifecycle` without holding the menu up;
  while another session holds the RTX 5080's lock the server is not asked. New game is a framed window with four
  groups behind tabs (World, Rivals, Rules, Model). A game played or watched to its end is kept for Load a replay,
  newest first with the date, the turns and who won. New game has a "Your face" picker from the art pack's four
  neutral faces, and Settings a Voices section for what is coming. The pause menu gained Quit and asks before a game
  under way is left. Continue shows only when a saved game exists; nothing writes one yet.
- **Painted Realm: box selection, right-click orders, edge scrolling** (#20). A left-drag on the map chooses every
  army of yours inside the box, Shift-click adds or removes one, and the left panel shows the group. A right click on
  a province orders every chosen army there and names those that cannot go; a left click only selects (it used to
  order the march, and a left-drag used to pan). The map pans at the window's edges, a setting on by default.

- **Painted Realm: free orders in rule mode, the rulers deciding while you plan** (#20, the turn rework's first
  slice, second part). With `FreeOrders` on, the model rulers decide from the moment the council opens, and End turn
  waits only for what is left. Your court gives as many orders as gold allows. `Game.Answer` takes one ruler's
  answer at a time; `RuleSession.RulersDeciding`, `RulersStillDeciding` and `EndTurnWaitSeconds` are for the screen.
  Recordings say `freeOrders` and replay so.

- **Painted Realm: free orders, the rules** (#20, the turn rework's first slice). `GameRules.FreeOrders` (off) plays the
  writs turn without writs: a court gives orders until it answers none (three at most, a realm's own number by
  override), its gold held back as it goes; an army is asked when woken or after holding three turns unasked. Off, the game and what
  every model reads are unchanged. The rulers deciding while you plan, and the screen's side, follow.

- **Painted Realm: the first art pack** (#20). Every ruler, general and storyteller event has a picture, made ahead of
  time on the team's asset server in one style, like an illuminated chronicle, and shipped with the game: 19 ruler
  portraits (three a persona, four neutral faces you click through for your own realm), 12 generals and 27 event
  pictures. A realm keeps its face for the whole game and in its replay, and no two realms of one game share a
  face; the portraits hang in the top bar, the realm and army panels, the inspector, the envoy's card and the end
  screen. `ArtCatalogue` chooses them, and the event window can ask it for its picture. Flags stay the crests drawn
  in code: a generated emblem did not read at the top bar's 14 px.

### Changed

- **Painted Realm: the storyteller is on by default** (#20), S2 on the Saga preset, in New game and in `ModelSeatOptions.Default`. Measured on the 4B, 20 games an arm: nothing worse, 30% fewer events (nine dilemmas a game), struck rulers name the event more often. `default+no-storyteller` is the old default. On the way: a headless writs table now builds its storyteller, `the_north`/`the_south` and the storyteller's prompt come from a generated world instead of Classic's countries, and the choice card is parchment again. New, off: `+event-facts` puts each event in the rulers' `FactLedger` for three turns, worded per ruler, and `writs-rule-world` in the dev menu takes a storyteller preset.
- **Painted Realm trims each model court's prompt to 1,600 tokens by default** (#20, #413), request 006's arm. `+budget-0` or Settings → Game → Court prompts → Full turns it off, and `+no-trim` leaves the budget measuring only.
- **Painted Realm: a court's later order in a turn reads what its earlier orders settled** (#20, #405), on by default (`GameRules.CourtTurnFacts`); `-strategyRules CourtTurnFacts=false` plays the old prompt, and `FreeOrdersLiveCheck` now takes `-strategyRules`.
- **The evaluation set's guard has no example statements or counter-examples again** (#151). #384 wrote them on `VillageGuard.asset`; on `qwen3.5:4b` the counter-examples cost 10 answers and with the statements 68 of 209 replies copied one, so the default prompt on the set is the one from before #384. The targets' categories stay.
- **The evaluation set's targets carry categories** (`place`, `creature`), and `VillageGuard.asset`'s `move_to` and `attack_target` take them. Its actions and idle example have example statements, and its actions counter-examples, so the default prompt on the set now shows them (#151, #384).
- **Painted Realm: the chronicle keeps the fog, and the strip and the watch bar read** (#20). A rival's army order beyond
  your sight is no longer printed in the chronicle or spoken on the map (it was a leak); the strip counts it. The watch
  mode's top bar no longer overlaps: its chips keep their width and measured steps drop the lesser stats, then the
  names. The turn strip's icons are larger and name themselves, the shield gives the guard's reason, the header folds
  (kept in settings), and opening a card plays the panel cue. `TurnSummaryTests`.
- **Painted Realm: the advisor advises a free turn as a model court plays one** (#20). With free orders, the advisor
  gives court orders one at a time on the moves left after the earlier ones, until none or the model seats' pacing
  cap (`MaxCourtOrders`), then an order for every army a model realm would be asked about. `Advice.Courts` lists them
  all, and "Take the advice" takes every one. On the writs turn the advisor is unchanged.

- **Painted Realm: the top bar never overlaps, and an opened feed entry shows whole** (#20). At 1707 × 1067 the
  stats' sub-labels ran into the next stat's icon. Stats no longer shrink into each other; between the full and the
  compact form the bar takes measured steps (sub-labels go, then smaller numbers and icons, then the icons), decided by
  the stats' width against the bar's, never by a breakpoint. An entry opened at the feed's foot now scrolls into view
  whole. `LayoutTests`.
- **Painted Realm: the storyteller's events and tales are impossible to miss** (#20). Every event now opens a window in
  the middle of the screen, in the style of a grand strategy game's: the art pack's picture, the title, the story, each
  realm struck with its effect as icons, and So be it. Every event, tales too, stops the turn until dismissed, ruling or
  watching. A rival's event under fog shows the news, not its cost. The feed marks the storyteller's entries in gilt. A
  new setting, Event windows: all (each stops the turn), mine only, off. Slots for choice buttons and a speaker button
  are marked, not built. `StoryCards`, `StoryCardsTests`.
- **Painted Realm: nothing is cut off at the bottom** (#20). An audit at six game-view sizes, 1280 × 720 to 2560 × 1440,
  found windows opening over the top bar, the tales panel over the outliner, the diplomacy table running off small
  screens and lists ending on half a row with nothing to say more lay below. Windows now open under the top bar, fit
  the room below them and scroll inside; every scrolling list fades at its foot while more lies below; every panel
  keeps its bottom padding; the tales take the outliner's place; the advisor's counsel folds after three lines behind
  **more**. `ScreenUI.Layout.cs`, `LayoutTests`.
- **Painted Realm: the mouse wheel zooms in clear steps** (#20). A notch zoomed 0.15%: the code read the wheel in
  Windows' units (120 a notch) while the Input System reports 1 a notch by default. A notch is now a 20% step toward
  the cursor, eased over about a tenth of a second, and either unit reads as the same notch; a trackpad's small
  readings are fractions of one.

- **Painted Realm: the senior general leads a merged army, and a split-off army gets a general** (#20). A merge now
  keeps the army of the general longest in command (`General.CommandSince`; ties to the larger army, then the lower
  id), not the largest, so splitting off the majority and merging back never rerolls a general. A split-off army is
  given a general at once, as a newly raised army is. Human orders only; nothing a model reads changes.

- **Painted Realm: the inspector window and the council's foot** (#20). With the decision inspector open, a click
  on the map outside it only closes it, as Esc does, so dismissing it never also orders a march. End turn stays
  inside the council's frame at every size: the council's foot no longer shrinks when the panel reaches its height.
  A ruler's words never fall under the chronicle, the council or a side panel, nor off the bottom of the screen.
  The Model tab's timing bar is full height, and the advisor's buttons clear the council's scrollbar.

- **Painted Realm: an army sees the forts where it stands** (#20). Under the screen's fog, a province beyond your
  borders showed its garrison and forts as "not known" even with your army besieging it or passing through.
  `Fog.KnowsProvince` now knows a province where one of your armies stands. The rulers' facts never hid forts.

### Added

- **Painted Realm: merging and splitting armies, the rules** (#20). The human player's council can merge two or more
  armies standing together into the largest (types add up, stores the soldier-weighted average, the largest's
  general leads and the others are dismissed) and split an army in two (types in proportion, the same stores, no
  general for the new one), each at once and for no writ. `RuleSession.CanMerge`, `Merge`, `CanSplit` and `Split`
  are the screen's calls; the buttons follow. Recorded and replayed; older recordings replay as before. No model is
  offered either, and a test pins that every request a model reads is byte for byte as before.
- **Painted Realm: research on how a turn is played** (#20). `docs/demos/painted-realm-turn-flow.md` describes a Rule
  mode turn step by step from the code, a real model game's log and games played for it, with timings (about 5 s of
  waiting after End turn, about 37 s of playback at 1×, of which about 5 s is your own realm); ranks what is likely
  to feel strange; and proposes three options with timelines, from the same turn told in order to a clock with
  pause. No game code changed.

- **Land traditions measured on generated worlds** (#20). Twelve paired games on `qwen3.5:4b`: a court buys 8 points
  more of its land's type with the rule on ([+2.4, +13.4]), as on Classic, and the counter 8 points less often
  ([−13.5, −3.5]), which Classic did not show (findings, 16 November). `LandTraditions` stays off.

- **GreyBoxStrategy's storyteller can choose an event's strength, in two forms, for DR-023's A/B** (#20).
  `GameRules.EventStrength` (off by default; the default game is unchanged) lets four events strike `minor`
  (about half) or `major` (about one and a half times), never two majors in a row. `+strength-bundled` registers
  two actions an event (`windfall_major`); `+strength-param` one action with a `strength` parameter and a
  per-value check, through the framework's public API. Measured on `qwen3.5:4b`, 20 games an arm: both forms
  equally legal, neither ties strength to the game's state, the parameter form puts its majors on blows rather
  than gifts and costs 0.09 s and 5.5 completion tokens more a decision (findings, 16 November). Arms only;
  DR-023 records that a per-value check cannot see the target.

- **Painted Realm UI, variant B: the inspector and the council** (#20). The decision inspector is a framed window in
  the middle of the screen with five tabs: Answer, Offered, Told, Guards, Model. A click on a ruler's words opens
  their decision there, and the words keep clear of the window. The council's writs are seals, and End turn is
  larger.

- **Painted Realm UI, variant B: the panels** (#20). The province, army and realm views on the left share one kit: a
  header band with crest and portrait frame, tabs with icons, and rows of icon, bar or pips, and value, with the
  explaining sentence as a tooltip. Fog decides what a rival's rows show. An icon's own tint now wins over the
  stylesheet's colour.

- **Painted Realm UI, variant B: the layout** (#20), the lead's choice of 16 November. The top bar is taller, with
  the realm's banner hanging below it, an empty portrait frame, and each number with a large icon and a breakdown in
  its tooltip. An outliner top right lists your armies (stores as loaves), sieges and wars, and opens the ledgers. The
  left side stays empty until a province, an army, a rival or a ledger opens there. The chronicle is a one-line feed
  bottom left, with All, Me, War and Land, each entry opening in place. Panels are framed; a click orders a chosen
  army's march, I opens the decisions. Diplomacy no longer fails to open during a rule game's council.

- **Painted Realm: one fog rounding for the court and the screen** (#20). `ArmySight.Short` gives a rival army's
  short label, "~40", and "<5" under 5 soldiers, so an army that exists never reads "~0"; it rounds halves up, as
  the rulers' facts (`ArmySight.About`) always have. The map piece still uses its own rounding until the screen
  calls it.

### Fixed

- **GreyBoxVillage: two stale scene tests check the profiles now.** Since d1aeb85e (DR-026's Development and
  Production profiles), the village's agents take their provider from the settings profile and the scene holds
  none, so `SceneWiringAndLauncherRegistrationAreComplete` and `BothGuardsInTheSceneAskTheSameProviderConfig`
  failed on `test`, checking the old wiring. #437 skipped them; they run again. The first checks that no agent
  names a provider and that both profiles name one; the second, renamed
  `EveryAgentInTheSavedSceneAsksTheActiveProfile`, that every agent in the saved scene leaves its provider empty,
  so all of them share the profile's one queue.

- **Painted Realm: a court is never offered an order it already gave this turn** (#20). With free orders, a court's
  later request still listed `raise_taxes` among its actions after taxes were raised, though the rules no longer
  offered it, and `qwen3.5:4b` took it: 72 of 1,190 answers in the first live check were held as not offered. A court
  action is now offered only when the request offers it. On the writs turn the two lists always agree, so nothing a
  model reads there changes (the request hash test holds).

## [0.4.0-preview.2] - 2026-11-16

### Framework

- The second preview of 0.4.0, cut while Phase 4 (Evaluation harness) is under way, due 7 December. Notes for a developer are in `docs/releases/v0.4.0-preview.2.md`; the package's section of the same name has the API.

- **Phase 3 (Validation pipeline) closed** on 3 November when its gate (#110) passed: the
  guard pipeline and `SchemaLegalityGuard` (#106), target grounding (#105), its one-line
  fallback (#107), developer guards (#108) and contained refusals (#109, via #141), which keep
  an agent from saying what it will not do. See the package's `[Unreleased]` section.

### Added

- **Painted Realm R3: the land traditions live A/B** (#20), 12 pairs on Classic with `qwen3.5:4b`: with
  `LandTraditions` on, a seat buys 7 points more of the type its starting land favours (paired 95% +3 to +12), the
  persona still explains most of which types it buys, and nothing else moved outside noise. The rule stays off.

- **Painted Realm R3: land traditions** (#20), behind `GameRules.LandTraditions`, off. The share of a realm's held
  land that leans to a type (hills and mountains pikes, plains riders, forest bows) makes that type up to 15%
  stronger in battle, and the court reads it in one line. Scripted only so far.

- **Painted Realm: marches as coloured arrows** (#20). A march under way is a solid arrow in its owner's colour along
  its path; one ordered this council is the same arrow, pale. Both read the same at every zoom.

- **Painted Realm R3: hunger first** (#20), behind `GameRules.HungerFirst`, off. With supply on, a starving army
  and then one about to run out are asked first within the writs, and read what hunger costs and the nearest land
  that feeds them. Scripted only so far.

- **Painted Realm: give new orders to any army** (#20). On #327's recall, a holding or marching army's row offers new
  orders for a writ, the council counts the army writs left and shows orders the rules did not take, and New game's
  section hints are in a player's words.

- **Painted Realm R3: every army rule on, run again with the hunger wake and the siege floor** (#20). Sieges now
  last and are relieved; armies woken as they starve mostly attack on rather than go home, and half the starving
  army-turns get no writ. No default changes. Results in `findings.md`, 15 November.

- **Painted Realm: you may order any of your armies in the council, woken or not** (#20). `Game.Recall` asks the
  rules for a holding army's orders ("recalled by the court", for a writ); the rule game recalls every army your
  plan orders, refuses a plan with more army orders than the writs with the reason, and says any order not taken in
  `RuleSession.PlanRefusals`. Model rulers never recall, and every recording replays as before.

- **Painted Realm R3: the counters line, on whenever unit types are** (#20). The court's facts say what beats what
  and what each rival is mostly, and a march names the largest type it would meet. Twelve pairs on `qwen3.5:4b`:
  recruits that counter the type seen 20% → 67%, no illegal answers, nothing else measured worse beyond noise; the
  personas no longer differ in which types they buy. `GameRules.CountersLine`, on by default; unit types stay off.
  Results in `findings.md`, 15 November.

- **Painted Realm rule mode in plain words** (#20). The war score has one sign and a label; every number on the bar and
  army rows has a unit; the writs counter says "used"; the council warns before the treasury runs dry and says when no
  army awaits orders; a planned march is drawn at once; a holding army is not offered as orderable; menus lose ids,
  model names and "R3"; battle reports read each side's mix and commander from the rules' record.

- **Painted Realm rule mode, ready for a playtest with R3 on** (#20). Fixes from a pass with all four R3 settings on:
  typed recruits read as names in the chronicle, an army's row says why it waits and when it besieges, the siege tag
  shows beyond your borders, the battle report and the end card lose a stray sentence and comma.

- **Painted Realm R3: a fort holds the road, and a siege stops income** (#20), each behind its own switch, off by
  default (`GameRules.FortsHoldTheRoad`, `SiegeStopsIncome`). A march stops beside an enemy fort no one besieges,
  and from there may only besiege it or go back; a besieged province gives its owner nothing. A battle record now
  keeps each side's unit mix and commander as the battle began, for the replay. Scripted only.

- **Painted Realm R3: every army rule on at once, a first live look** (#20). Six pairs on `qwen3.5:4b`: no illegal
  answers and no extra model time, more battles and fewer treaties; every siege but one ended the turn it began, and
  armies left holding abroad starved where they stood, a rule bug fixed in its own PR. No default changes. Results in
  `findings.md`, 15 November.

- **Painted Realm replay: the council as the live game had it** (#20). `ArmySnapshot` now carries each army's mix,
  general, traits and stores, and `TurnSnapshot` each siege, so a replay's council shows the same pieces, generals,
  stores and siege tags as the live game did, and the turn's battle reports start from the exact mixes.

- **Painted Realm: a stalemate counter that reads war score and land by treaty** (#20), behind
  `GameRules.StalemateByWarScore`, off by default. Land taken or freed by force no longer restarts it; a treaty,
  free land, a broken realm, a new war or a 10-point swing does. Scripted only; no live run yet.

- **Painted Realm R3 sieges and supply on screen** (#20). New game has "Sieges" and "Supply" switches, off by
  default. A besieged province carries "Siege 2 of 4" beside its forts; your army rows show their stores as pips
  and a red "No stores" when there are none; the chronicle tells sieges begun, broken and ended, and hunger. A
  replay with sieges on no longer stops at the first siege that ends. With both off the screen is unchanged.

- **Painted Realm R3 armies on screen** (#20). New game has "Unit types" and "Generals" switches, off by default,
  for every way of playing the writs turn. With them on, pieces show their largest type, your army rows and
  tooltips the mix, a rival's piece only what it mostly is; the council offers the three recruit orders with cost
  and counter; army rows name their general; the chronicle tells a general's new trait or fall; the battle report
  shows both mixes and the counters' and generals' effect in words. With both off the screen is unchanged.

- **Painted Realm R3: unit types, a first live look** (#20). Six pairs on `qwen3.5:4b`: no illegal answers and no
  extra model time with unit types on, but the courts recruit mostly pikes and counter the type they see only 22% of
  the time. `UnitTypes` stays off. Results in `findings.md`, 14 November.

- **Painted Realm R3, part six: what a country sees of a rival army** (#20), behind `GameRules.Fog`, off by
  default. `ArmySight` holds the rules: rival armies near our land and armies show position, general and size
  rounded to 10, nothing in forest but presence, their mix only to our riders. The rulers' facts follow it;
  scripted players do not yet.

- **Painted Realm R3, part five: supply, model B** (#20), behind `GameRules.Supply`, off by default. Armies
  carry 0 to 4 turns of stores, refilled at home and eaten abroad, twice as fast in poor land; with none they
  lose 10% a turn and fight 15% weaker; a forager eats half. The rulers read each army's stores; scripted
  armies go home to refill. The rules page records the three models considered and why B.

- **Painted Realm pacing settings, measured live** (#20). On two pairs of uncapped `qwen3.5:4b` games, ownership
  after 8 turns with the break rule made games longer (249 turns against 101): each province that passes resets
  the stalemate counter. Both stay off; the rules v2 page lists what to try instead. Results in `findings.md`.

- **Painted Realm R3, part four: sieges at forts** (#20), behind `GameRules.Sieges`, off by default. Enemy
  land with forts is besieged over 2 turns a fort (less with a siegewright or three to one, a 10% breach a turn)
  and occupied one fort fewer; the siege breaks when the besiegers leave or lose. Both sides read it.

- **Painted Realm R3, part three: generals with traits** (#20), behind `GameRules.Generals`, off by default.
  Every army has a general with one of seven traits (bold, wary, horse-born, bowmaster, swift, stubborn,
  inspiring); a side's commander counts in strength, losses and marches, wins a second trait after three
  victories, and falls 5% of the time in a lost battle. The report and the rulers' facts name them.

- **Painted Realm R3, part two: the model rulers recruit by type and read the mix** (#20), only with
  `GameRules.UnitTypes`, still off. The court registers `recruit_pikes`, `recruit_riders` and `recruit_bows`
  in place of `recruit`; the facts give each army's mix and what a rival's armies mostly are. Off, every prompt
  is as before. Headless table runs take `-strategyRules "Field=value;..."` for rule settings.

- **Painted Realm: the storyteller's history check is a guard** (#20). With `+history`, a story that tells
  of a fight that never happened is replaced through `GuardVerdict.ReplaceStatement` (#292) before the event
  is queued, and the event stands. `Game.HistoryVerdict` runs the event's own checks in the same order, so
  the verdicts, stories and the record of the model's words are the same as before, which a test checks
  against `+history-in-game` (the check at the queue, kept for comparison).

- **Painted Realm: the storyteller caps its replies, and dilemmas can come with the call** (#20).
  - The storyteller's event and title calls send `MaxReplyTokens` 400 (#244 item 11), which binds only a
    runaway; `+no-reply-cap` sends none, as before.
  - `+call-choices` gives a dilemma's options with the call as `DecideOptions.Choices` (#293, DR-022) in place
    of registering them as the seat's actions. It is an arm, unmeasured, until its A/B; the default is unchanged.

- **Painted Realm: the end of a game, and a first look** (#20). An end screen in every way of playing: who won
  and how, provinces per realm over the turns, wars and treaties, each ruler in its own words, and "watch the
  replay" or "new game". A first-turn help layer for rule mode, six notes at most, which opens once and stays in
  the pause menu.

- **Painted Realm: the advisor in rule mode** (#20). A model on your own seat proposes each writs turn's plan in
  the council: its counsel, each order with Take and Why, and "Take the advice". It is on by default with model
  rulers and can be switched in New game and the pause menu. It is asked alongside the rulers, its orders always
  map to legal moves, and only advice you take is recorded as yours.

- **Painted Realm R3, part one: pikes, riders and bows with the counter rule** (#20), behind
  `GameRules.UnitTypes`, off by default.
  - Armies keep soldiers by type; losses keep the mix; `Army.Soldiers` stays the total.
  - `recruit_pikes`, `recruit_riders` and `recruit_bows` replace `recruit`; riders cost twice a pike to raise and keep.
  - Battles weigh each type by the counter rule, and the report names the largest effect.
  - Scripted players recruit what counters their strongest rival. Scripted numbers in `findings.md`, 14 November.

- **Painted Realm: two pacing settings for the writs turn, both off** (#20).
  `GameRules.OccupationBecomesOwnership` makes a province held N turns the occupier's, and
  `GameRules.BreakWhenAllOccupied` breaks a fully occupied realm with armies left. Scripted they leave the pace
  as it was; the models' stall waits for a live run. Numbers in `findings.md`, 14 November.

- **`tools/benchmarks/closed_choice_grammar_probe.py`** (#266 item 2): asks Ollama, with no framework code,
  whether its grammar keeps an enum field beside `action` and `target` and an array of target ids with
  `minItems`/`maxItems`, and in which key order. First run on `qwen3.5:4b`, RTX 5080: every constraint held on
  `/api/chat`, and a strength placed after `statement` was written into the statement 3 times in 6. The
  gateway refuses `/v1/chat/completions`, so that half is unmeasured. Results in `findings.md`, 14 November.
- **Painted Realm: silent armies, an arm for the writs turn** (#20). `+silent-armies` asks the marshal's army
  orders without a statement (`DecideOptions.AskForStatement`, #266). On `qwen3.5:4b`, 15 games an arm, it saves
  0.59 s a turn with repeats and legality unchanged, but treaties fell from 4.7 to 3.5 a game within noise, so
  `default` keeps every line. Results in `findings.md`, 14 November.

- **Painted Realm: detail up close, fields that show, rule mode on a big map** (#20).
  - Zoomed in, the visible part of the chart is drawn again at screen scale (trees, fields, settlements, roads),
    not magnified.
  - Farms and settlements grow visibly with development.
  - Rule mode has a "next army awaiting orders" jump, and markers at the map's edge for off-screen battles and
    your capital.
  - The province panel speaks to a player.
  - New game: "Your writs: unlimited" for rule mode, off by default; the council reads "no limit".

- **Painted Realm: a ruler's own last lines, the writs turn's default, and a country's own writ count** (#20).
  - Two voice arms for the writs turn: `+one-voice` (only the first court decision of a turn speaks) and
    `+own-lines` (a decision that speaks reads the ruler's last four lines and is asked to say something new).
  - Measured on `qwen3.5:4b`, 15 games an arm: own lines cut word-for-word repeats from 36% to 22% with
    legality, model time and persona unchanged, so the demo's `default` has it now (`+no-own-lines` for the
    old one). One voice made repeats worse and halved the treaties. Results in `findings.md`, 13–14 November.
  - `GameRules.WritsOverride` gives one country its own writs a turn, or `UnlimitedWrits`, for the person's
    unlimited writs on screen.
  - `model.csv` gains an `unspoken` column: a line written where none was asked.
  - With own lines on, the rulers keep 13 observation lines, not 12, so the extra line no longer pushes out
    "Ordered this turn" (cut from 43% of later orders in the arm as measured) or an army's moves line.

- **Painted Realm: a sharp chart and names that never collide** (#20).
  - Borders and occupation hatching stay sharp at any zoom: the shader takes each pixel's province from the
    world's cell grid, by the CPU raster's own vote.
  - Pieces, march tags, realm, region, capital and province names are kept clear of each other at every zoom.
  - Realm names appear zoomed out.
  - The province panel shows the land: terrain, region, settlement and development, population, goods, and a
    special place's story.
  - Panels are opaque.

- **Painted Realm: the writs turn on generated worlds** (#20). New game plays a generated world of any size
  and number of countries in all three ways: a scripted replay, model rulers live, or ruling a realm.
  - The camera zooms and pans comfortably on any size, and opens on your realm.
  - Pieces scale with how close provinces stand on screen.
  - Long realm lists and the chronicle fold.
  - A huge world plays at about 6 ms a frame.
  - The lit destinations no longer fill solid red on the chart's west side.

- **Painted Realm: the writs turn polished** (#20).
  - The council's buttons read as offered, chosen or not offered, with the reason.
  - The chronicle and the panel use names, never ids.
  - A ruler's orders of a turn are one entry with its line once.
  - Refused destinations are the nearest three.
  - Pieces in neighbouring provinces no longer overlap, and a treaty's seal shows above them.

- **Painted Realm rules v2, R1c: the writs turn measured live on `qwen3.5:4b`** (#20). Tables can play the
  writs turn (`-strategyTurn writs`, with `-strategyCap`, `-strategyMap`, `-strategyMapSeed` and
  `-strategyVictory`), and a writs run writes `writs-turns.csv`. 20 writs games on Classic against 20 one-move
  games, then 5 uncapped and 5 on a medium world: 7.1 s of model time a turn, no capped game finished, armies
  used, treaties made, personas distinct, statements repeated far more. Results in `findings.md`, 13 November.

- **Painted Realm: rule mode on the writs turn** (#20). You rule one country against four model rulers
  with a plan a turn: a court order, an order for each army with a writ, a second court order.
  - Your writs are counted, and armies waiting for want of a writ are marked.
  - An army chosen on the map lights its legal destinations; the others say why not.
  - A treaty term put to you is a card with the war score.
  - Rival armies show only where your court sees.
  - The storyteller plays the writs turn.
  - A ruler's line said again shows once.

- **Painted Realm: model rulers play the writs turn live on screen** (#20). Each country has a court
  and a marshal with its persona, on the RTX 5080.
  - Every decision is recorded as the game asked it, with the army a marshal's order is for.
  - The inspector opens each decision with its prompt and facts.
  - The RTX 5080's lock is not taken while its pause file is set.
  - Wars with a country out of the game no longer show.
  - Province names stay above the army plates.

- **Painted Realm: the writs turn on screen, watch and replay** (#20). New game offers the writs
  turn with stand-in rulers, on Classic or a generated world.
  - Every army is a piece on the map at all times, with its march line and the turns left, and it
    steps when the turn's armies march.
  - A battle clashes where it happens; its report card shows each term from the rules' record.
  - Occupation is the occupier's inked hatching over the owner's wash, with a pennant. A treaty
    turns it into the new owner's wash under a seal.
  - War scores show beside each war.
  - The dev menu can raise, order and fight armies, occupy and free land, set a war score and land a
    treaty. A generated chart is drawn again when the window's size needs it.

- **Painted Realm: the drawn chart shows development, rivers, roads and bridges, drawn on the GPU** (#20).
  - Each province's development decides its settlement (hamlet to large town, a capital walled, forts
    as towers) and how much farmland lies around it.
  - Forests and mountains are massed, plains carry trees and hedgerows, scenery islands are drawn as
    land the rules never see, and special places have their own marks.
  - Rivers and roads come from the generator's `MapGeometry`, with a bridge at every crossing.
  - The ground is a shader and the marks one atlas, so a medium world at 3840 × 2400 draws in about
    0.1 s instead of 7.3 s; a loading card shows the generator's progress.
  - An open side panel no longer covers the council panel's buttons.

- **Painted Realm rules v2, R1b's second part: model rulers for the writs turn** (#20). `WritRuler` is two
  framework agents with one persona: a court for court orders, treaties and dilemmas, and a marshal for
  army orders, the army carried in the decision's correlation. Each keeps a memory of four decisions.
  They read local facts (at most eight lines on any map, rivals limited to those at war or bordering),
  a moves line of what is offered, and the orders already given this turn. A fake model playing like
  the script plays exactly the scripted game through them. A `domination_75` victory preset sits beside
  conquest, which stays the default until the lead chooses.
- **Painted Realm: the storyteller on screen** (#20). New game → Storyteller: off, or one of its
  five presets, for watch live and rule games.
  - Its events land as the chronicler's banner where they strike and as lines in the chronicle,
    with its own crest.
  - Each opens into an event card: who it struck and how, what each chose and said, and its tale.
    From the card, the storyteller's decision and the title call open in the inspector.
  - In rule mode, a dilemma that reaches you stops the turn behind a choice card that only a choice
    closes.
  - A Tales panel follows each tale from start to end.
  - The dev menu fires any event, dilemma or tale.
  - The replay rebuilds a storyteller game exactly from its recording.
- **Painted Realm rules v2, R1b's first part: the writs turn's pace, battle reports, armies in snapshots**
  (#20). A Classic game with scripted rulers now takes 78 turns, down from 123; a medium world takes
  about 180 (median 152), down from 226. The levers: two march steps a turn over open ground, three writs, a weaker militia,
  shorter truces and stalemates, demands enforced at 80, and scripted rulers who fight wars out. Every
  battle is recorded with its terms and a sentence on why it went as it did (`TurnReport.BattleRecords`).
  Each turn's snapshot holds the armies and occupations, so any past turn can be shown.
- **Painted Realm's generated worlds look like land, not figures** (#20). Coasts have bays and
  headlands, inland seas are irregular, lobes are uneven, and no land meets the frame. Small scenery
  islands lie offshore. When a world's starts are unfair, the generator searches again on the same
  geometry before making a new one. Worlds now have rivers, roads with bridges, and a development
  value per province, all drawn on the contact sheet; no rule reads them yet. The generator reports its
  progress and stops at a time budget with the best world found. Every seed now makes a different
  world than before.
- **Painted Realm rules v2, slice R1a: the writs turn and armies as pieces, headless** (#20). The turn
  of rules v2 is a setting, `GameSetup.Writs`, beside today's one-move game, which stays the default
  and unchanged. Each ruler has a few writs a turn: a court order, orders for its armies awaiting them,
  and a second court order. Armies stand on the map and march with terrain costs, all stepping at
  once. They fight with today's battle formula, retreat or are routed, occupy enemy land and take
  neutral land. Wars end in treaties: white peace, demanding what is occupied, ceding it. A demand at
  a war score of 90 is enforced, and broken realms fall to their occupiers. Conquest has a stalemate
  ending. The scripted and random players play it. Model rulers come in R1b.
- **Painted Realm: a generated world drawn as a sea chart by code** (#20, the screen half of R2).
  New game → Map: Generated, or the dev menu's `generated` command. Scripted rulers play a world
  of any size and shape, and the screen replays it over a chart drawn at the screen's size: sea,
  coast, terrain glyphs, ridges and passes, settlements, ports, special places, a compass rose, and
  names placed to fit. The owner wash, the borders and the capture work as on the Classic board,
  with ten owner colours checked to stay apart. The Classic board and its painting are unchanged.
- **Painted Realm rules v2, slice R2: the map generator, headless** (#20). GreyBoxStrategy generates
  worlds from a seed: small to huge (30 to 150 provinces), five land shapes, terrain, coasts and
  ports, ridges with passes, regions, fair capitals and starting realms, goods, population, names from
  tables and special places. Each world is checked for connectivity, shape and fairness, and made again
  from the next sub-seed when it fails. A world comes out the same on every machine, and its geometry
  is plain data for the screen to draw. The world-maker agent, the Cartographer and model-written names
  plug in through checked hooks. Today's rules play on any generated world headless.
  `ArtSource/world_sheet.py` draws exported worlds on one sheet.
- **The RTX 5080 gateway passes `/v1/systemone`**, the route Ollama (0.35 and later) serves decision
  models on, and `ollama_remote.py systemone <model>` checks it. The lead applies the Caddyfile on the
  machine with the steps in `docs/llm-wiki/non-llm-deciders.md`, "What to change on the RTX 5080 for
  decision models". No other `/v1` route opens.
- **Decision models researched** (Gemini Decision 1, Jev and the open-weight ones in the Ollama
  library), with their question format measured on `qwen3.5:4b`: 272/389 and 62/76 against 330 and 70,
  3.2 times faster. Both named models are hosted only. The open ones ran on `/v1/systemone` once
  the lead opened it: `tev1:4b` 248/389, `strands-decider:2b` 231, `d1:3b` 228, all beyond noise below
  the 4B, refusing commands. No decision-model provider recommended. They lead the page below.
- **Non-generative deciders researched and measured against `qwen3.5:4b`**, on the RTX 5080 with the
  control re-run in the same session: a new wiki page, `docs/llm-wiki/non-llm-deciders.md`, with a
  survey and the results, an entry in `findings.md` and a row in `live-runs.md`. The probe is
  `tools/benchmarks/non_llm_decider_probe.py`; its reference and tuning examples, written new and
  checked against both sets, are in `non_llm_examples.json`.
  - The best engine, `bge-m3` embeddings with a trained head, scores 271/389 and 63/76 against the
    4B's 330 and 70, beyond noise on both sets.
  - A cascade that lets the engine answer only when it is confident kept the 4B's score within noise
    while answering 28% of interim decisions itself: the one idea left to A/B.
  - No reranker runs on Ollama 0.40.14.
  - Five small models pulled onto the server: three embedders and two reranker GGUFs. No framework
    code changed.

- **Painted Realm rules v2, slice R0: settings and the map as data** (#20). GreyBoxStrategy's map is
  now data (`WorldMap`, JSON, with terrain, coasts, ports and population no rule reads yet), and
  today's board is the Classic preset, loaded from it. `GameSetup` holds a new game's settings (seed,
  map, countries, victory mode, storyteller preset, advisor) with a saved form that refuses invalid
  settings with a message. Conquest and turn-limit victory modes join today's domination, which stays
  the default until R1. A test pins today's 200-game series byte for byte. `GreyBoxStrategy.Sim` now
  references Newtonsoft JSON.
- **Painted Realm rules v2: the design for the deeper game** (#20),
  `docs/demos/painted-realm-rules-v2.md`. Design only, no game code. It records the lead's
  34 answers of 12 November and his answers to its own eight questions, and settles, for build sessions to take one slice at a time:
  - **The turn:** writs (2 to 5 orders a turn), standing orders, and a model ruler asked only about
    the court and the armies awaiting orders. About 7 s of model time a turn for six `qwen3.5:4b`
    rulers, 14 s at worst; five ways compared.
  - **A seeded map generator** with fairness and connectivity checks, special places named and told
    by a model, and a sea chart drawn by code at any resolution. Today's board stays as the Classic
    preset.
  - **Armies:** three unit types with counters, generals with traits, sieges, supply as stores, fog
    of war, and a survey of what gives army play depth.
  - **The rest:** population, food, goods and buildings shown as development; agreements and opinions
    with reasons; conquest with no turn limit; the settings and presets; what each decision asks of
    the models and the framework; the A/B each slice owes.
  - **Conquest by treaty:** armies occupy land, shown as hatching, and a peace treaty transfers it.
    The treaty is a closed set of terms bounded by a war score, answered by the other ruler.
  - **Later stages:** orders without a cap (automation, groups, a decision budget), a world shaped
    by a model through the framework, and names and histories written by a model, each with its
    A/B. Research on making the unit roster our own.
  - **The build:** eleven slices with issue-ready checklists. The lead's answers to the first
    draft's eight questions are recorded beside his other 12 November answers.

- **Painted Realm: a dev menu** (#20). F1 opens it, in the editor and in development builds.
  - Play with stand-in rulers and no card. Jump, step, autoplay and set any speed.
  - Change gold, soldiers, stability, forts, owners, wars and eliminations, and fire any of the
    storyteller's event templates. Edits are recorded and replayed at the same turn.
  - Pretend the card is held, the server is down, a round times out, or a reply is unreadable,
    without touching the real lock.
  - Readouts, screenshots, save and load a recording, and window sizes.
  - Everything runs through `DevTools.Run("…")` too. A game it touches is marked DEV on screen
    and in its recording.

- **Painted Realm: a main menu, New game, Settings and a pause menu** (#20).
  - The game opens on a main menu: New game, Replay, Settings, Quit.
  - New game chooses watch or rule, your country, the model and the seed. It lists the map,
    persona mix, storyteller and advisor as coming.
  - Settings: display mode, resolution, UI scale, VSync, frame cap, playback speed and sound
    volumes. They are saved in `settings.json` and applied at once. A display change reverts
    unless kept.
  - Esc opens a pause menu in a game.
  - In rule mode, rivals' decisions and words open as they happen; only their court's report
    stays private until the game ends.
  - Every country's army stands on the map at its capital, with its size, in every map mode.

- **Two 4B-class candidates measured against `qwen3.5:4b`** (#252's first arms), on the RTX 5080
  with the control re-run in the same session. The candidates are `gemma4:e4b-it-qat` and
  `nemotron-3.5-bolt:e4b`. Results are in `findings.md` and `model-candidates.md`'s "Measured",
  with a row in `live-runs.md` and a candidates table and a fourth game account in the
  GreyBoxStrategy README.
  - Both pass the pre-checks: no thinking, field order kept, probabilities from before the mask.
  - Correct answers, interim and curated: 330 / 329 / 324 and 69 / 69 / 66 (control, Gemma,
    Bolt). All within noise.
  - Gemma E4B handles impossible requests worse (−18.8, beyond noise). At the persona table it
    plays the control's game in shorter lines.
  - Bolt E4B plays a passive game and repeats half its statements.
  - `/api/ps` under-reports Bolt: 950 MB, about 2.8 GB real.
  - No default changed.

- **GreyBoxStrategy: the storyteller's stage S2** (#20, demo only, no framework change). Each piece
  is a modifier on `+storyteller`, off in `default`:
  - `+choices`: six dilemmas whose options the struck ruler chooses, as one more decision (`Moment.Choice`);
    a person's seat answers through `Game.PendingChoices` and `Game.Choose`.
  - `+multi`: group events that leave out the members the fairness rules protect, each member with its
    own amount or choice.
  - `+chains-free` and `+chains-skeleton`: tales over several turns, held by the game (`Game.Chains`),
    written freely by the model or on four skeletons the game registers.
  - `+history`: a recent-happenings line, and a story check that replaces an invented battle.
  - `+traits`: a terrain, a landmark and a resource for every province, and three events that need one.
  - `+title-call`: the title from a second, short call.
  - `+preset-<name>`: five storyteller presets (`StorytellerSettings.Presets`); `+s2` is every piece but
    the chains.
  - The game deals each turn's kind (a tale, a dilemma or an ordinary event) by the preset's chances.
    Effects, dilemmas, skeletons and traits are data, with no province or country named.
  - `-strategyIndex` lets one block of a longer series seat everyone as the series would.
  - Measured against S1: findings, 12 November, "The storyteller's stage S2".
- **GreyBoxStrategy: a storyteller that invents the game's events** (#20, stage S1 of
  `docs/demos/painted-realm-research.md`, demo only, no framework change). One more `Agent` with no
  body, asked before each upkeep from turn 3, picks one of eight effect templates and a country,
  group or province, and writes the title and story; the game sets the strength, keeps it fair
  through availability (a budget, no gift to the leader or blow on the weak, cooldowns, no third
  blow or gift in a row), replaces a story that names the wrong country or holds a number, and tells
  the rulers the title. An arm, `+storyteller`, off in `default`; it replaces the random event table
  (`Game.EventTable`). `StrategyTableMenu.RunInterleavedFromCommandLine` runs several arms on the
  same seeds in blocks, every run writes `events.csv` and `events.md`, and the scorecard has an
  events section. Measured against the table on `qwen3.5:4b`: findings, 12 November, "A storyteller
  in GreyBoxStrategy".
- **GreyBoxStrategy, Painted Realm: rule mode** (#20). The start menu's third choice: you rule
  one country against four model rulers with personas.
  - The rulers decide at once, in one `DecisionRound`, while your order waits. The turn then
    plays back as in watch mode.
  - The orders panel offers exactly the moves `Legality` offers a model seat in your place. A
    move that is not offered says why. Province and rival panels have Order buttons, and a peace
    offer to you opens the envoy's card.
  - Fog of war is decided and documented: you know what a model ruler is told, no more.
  - The RTX 5080's lock is taken for each round of model calls only, and the model is unloaded
    after each.
  - Tests drive the four seats with a `ScriptedProvider`.
- **Painted Realm: three fixes to #260's live game.**
  - The lock now resolves to the main checkout's from a git worktree too.
  - The server check and the unload use `HttpClient`, as the framework's provider does. Before,
    `UnityWebRequest` refused the plain-HTTP gateway.
  - The start menu fits at 1366 × 768.

- **GreyBoxStrategy, Painted Realm: a start menu and "Play it"** (#20).
  - The Watch scene opens on a menu: replay the recorded game, or watch a live game (model and
    seed).
  - A live game checks first and says why it cannot start: either gateway variable missing, the
    RTX 5080's lock held (and by whom), the server unreachable, or the key refused.
  - It takes the lock while the model plays, unloads the model, and releases the lock at once. A
    game that stops mid-way says so on the map.
  - The three-turn stop is now enforced where the game asks its rulers, and two tests drive a
    whole live session with a `ScriptedProvider`.
  - The demo README opens with the steps.

- **GreyBoxStrategy, the screen follows a live game** (#20).
  - Five `qwen3.5:4b` persona seats play through `TableRunner`, and the screen reads the
    framework's `DecisionLog` as it grows: a partial replay build, and the log read while it is
    written.
  - A turn plays only once it has fully resolved.
  - Checked with one full live game on the RTX 5080, where Ilvar won on turn 24; no timing claims.
  - Also: open panels no longer cover the map-mode bar, and following a country centres its land
    in the free map area.
  - 3 new EditMode tests.

- **GreyBoxStrategy, the screen's panels and map modes** (#20, still on the replay).
  - **Province and country panels** on click: defence, who may attack a province and why not,
    and a country's persona, treasury, last facts, offered moves and decisions.
  - **Map modes:** Political, the main one, keeps capitals and forts; Armies; Forts; and Reach,
    which shows the followed country's legal attacks with win chances.
  - **A diplomacy matrix.**
  - **Following a country** turns the top bar into its full values, the groundwork for rule mode.
  - **The map** is a 4096 × 2304 master with open sea on every side, upscaled from codex-image's
    painting and re-baked; the sea beyond it no longer repeats visibly.
  - `RealmQueries`' reach is checked against every attack the recorded game offered. 3 new
    EditMode tests.

- **GreyBoxStrategy, stage 3, slice 2: the decision inspector** (#20). Any chronicle line or
  speech banner opens the decision behind it. It shows six sections, from the recorded telemetry
  alone: the model's raw answer; the game's offered moves with the choice marked, and those not
  offered with each reason; the facts sent; the guards with target grounding and the re-check when
  the move landed; memory; model, tokens and queue time. Also: the map now fills the screen edge to
  edge over a tile of its own sea, the scroller and buttons are styled, tooltips work in play, the
  top bar turns compact below 1600 px, and banners stay clear of the panels. The URP upgrade
  Unity asked for on first open is committed, so a fresh checkout opens without the modal dialog
  that blocked the Unity CLI. 4 new EditMode tests.

- **GreyBoxStrategy, stage 3, slice 1: watch mode plays back a recorded game** (#20, working
  title Painted Realm). `Screen/Watch.unity` replays seed 4 of the v248 persona 4b table with every
  ruler's own words and no model call. `ReplayBuilder` rebuilds the game from its recorded decisions,
  since the rules are deterministic per seed, and refuses a recording the rules no longer fit.
  The map is one quad and one shader over a sea-chart painting, with a province id map baked from
  the rule graph. Owners tint the painting's hue, borders between owners redraw themselves, and a
  capture plays as the design page times it: strike, fall, spread from the attacker's side,
  settle. A UI Toolkit screen adds the top bar, realm list, filtered chronicle, speech at the
  capital and time controls. 6 new EditMode tests. Assets and their licences are in the design
  page's asset list.

- **GreyBoxStrategy, stage 3's design: the painted map and the screen** (#20), for the lead to
  approve or redirect: [`docs/demos/grey-box-strategy-screen.md`](docs/demos/grey-box-strategy-screen.md)
  with eight mock-ups (three looks for the parchment map, the capture of a province step by step,
  rule and advise modes, a court scene). It specifies the colour change to the millisecond, the
  three modes, the Why card over `DecisionFeed`, a single-shader map built from the rule graph
  with a painted fallback, and an asset list. Round 2 follows the lead's choices (look C,
  "Painted Realm" for now, dense terrain, a portrait per persona with several faces): a clickable
  grand-strategy screen in HTML, `docs/demos/grey-box-strategy-screen/ui/index.html`, with
  watch, rule and advise modes, a decision inspector, two styles, and twelve screenshots. The
  lead's answers to 28 design questions are recorded, each marked as met by the mock-up or not.
  Docs only.

- **GreyBoxStrategy: what a remembered move holds, and invented grievances** (#244 item 4, #216
  item 3, gap N7). After each turn resolves, `CountryAgent.Learn` attaches every landed move's
  line from the resolution report (`"took fenmark from orsk (34 against 21); lost 6"`) to its
  remembered decision through the framework's new `Agent.SetOutcome`. The model-seat modifiers
  `+memory-move` and `+memory-outcome` set `RollingHistory.Remembers`. The default arm keeps the
  whole decision, so no existing arm changes. The scorecard's voice section gains **claims land
  taken** and **invented grievance**: a claim against a country that took none of our land
  earlier that game. 6 new EditMode tests. Measured on `qwen3.5:4b`, 20 games an arm: both settings
  made statements name their target far less often (72% to 33% and 43%) and contradict the move
  more, beyond noise, while repetition (5%) and invented grievances (1.4%) were already rare and
  did not move. The demo keeps the whole decision. `qwen3.5:2b` was not measured. See `findings.md`.
- **GreyBoxStrategy: arms for #244's prompt options, and a rule-copy count** (#244 items 5 and 8).
  - The model-seat modifiers `+no-moves-line`, `+moves-sentence` (`LegalTargets = ObservationLine`),
    `+how-it-reads` and `+own-words` (`StatementRulesWording`).
  - The `Scorecard`'s voice section counts statements that copy their persona's whole statement
    rule, or one sentence of it.
  - At the persona 2b table, `+own-words` took those copies from 15% to none; at the 4b table,
    which never copied, it changed nothing beyond noise but statements repeated word for word (5%
    to 10%). In stage 2, on the 4B only, the framework's moves sentence kept the attack share
    within noise of the game's line but ended with fewer provinces (0.7 against 2.1, the band's
    edge), so the game keeps its line. See the demo README's gaps N8 and N9.

- **GreyBoxStrategy: models at one table** (#20). Any seat can be a model, a script or random
  (`TableDefinition`, `Tables.Named`, `StrategyTableMenu`). Each council is one framework
  `DecisionRound`, executed in the game's own order. There are five personas built only from
  `AgentIdentity`, and a `Scorecard` scoring liveliness, sense, character, voice and strength from
  the logs, with all-script and all-random tables as reference points. On the RTX 5080, 20 games a
  table: a persona explains 84% of a 4B seat's aggression (placebo 3%) and makes the game livelier
  (domination 20% → 60%, quiet turns 39% → 25%). The 2B copies its statement rule into its
  statements (new gap N9). 16 new EditMode tests. See the demo README's "Models at one table" and
  `findings.md`, 11 November.
- **GreyBoxStrategy: the grounding guard plays legal moves again** (#244 item 1, gap N4). New arm
  modifiers `+threshold-<x>` and `+alternatives-<n>`, and the `default` arm now sets the grounding
  threshold to 0.6 on top of the framework's new 20 alternatives a token. On the RTX 5080, 30 games
  an arm, the guard's containments of legal moves fell from 72 to 3 (`qwen3.5:4b`) and 94 to 3
  (`qwen3.5:2b`), and the attack share rose from 22% to 32% and 12% to 21%, as with the guard off;
  provinces within noise. The arm measured as `default` before is `control+paired+alternatives-5`.
  The framework's side, and the evaluation-set measurement, is in the package's changelog and
  `findings.md` (11 November).

- **GreyBoxStrategy: can the framework replace the moves line?** (#20, #244 item 5, #151). The
  model seat gains arms for the framework's legal-target listing (`per-target`, `per-target-paired`)
  and modifiers on any arm (`+paired`, `+listed`, `+no-grounding`). Its report adds illegal answers,
  containments on legal answers and attacks, and attacks landed. On the RTX 5080, 30 games an arm,
  `LegalTargets = PerTarget` in place of the game's line cut the 4B's attack share from 23% to 15%
  (17% with pairing), so the line stays. The paired schema took illegal answers from 30 to 0 (4B)
  and 62 to 0 (2B) at no measured cost, and is now the seat's default (`ModelSeatOptions.Default`,
  the `default` arm); stage 2's `control` is unchanged. Grounding off with pairing raised the attack
  share to 33%, sizing gap N4. A new gap, N8, is in the demo's `README.md`. 82 EditMode tests.
- **GreyBoxStrategy, stage 2: a model plays a country** (#20). A framework `Agent` built in code
  with no scene plays one seat. Its eight moves are registered once. Availability comes from the
  game's rules, action-wide and per target (`ITargetAvailability`), with categories for provinces
  and countries. Standing facts come from an observation source, and this turn's facts go with the
  call. `Agent.Execute` runs as the re-check at the moment the game lands each move, through a new
  `IMoveGate` in the simulation. A game-side line names each move's legal targets, standing in for
  stage 1's gap N1. On the RTX 5080, 30 games per arm against four scripted countries: `qwen3.5:4b`
  ends with 1.8 provinces (random 1.4, scripted 3.1 to 4.3), `qwen3.5:2b` with 0.4, and neither
  wins a game. Without the moves line the 4B's attacks fall from 15% to 2% of its moves. The
  grounding guard contains legal attacks when several provinces are open. Five arms and the
  baselines are in the demo's `README.md` and `findings.md`. The menu and the CLI entry points run a
  model seat, and the logs show each model answer and statement. 77 EditMode tests, 15 of them on
  the model seat through `ScriptedProvider`.
- **GreyBoxStrategy, stage 1: the country game, headless** (#20). `Demos/GreyBoxStrategy/` is
  a new Unity project (Universal 2D, the framework by relative path, `com.unity.pipeline`). Its
  simulation assembly has no engine references at all: five countries on a 5 × 5 map of 25
  provinces, ten of them neutral, one move each a turn (recruit, fortify, raise taxes, declare
  war, attack a province, offer peace), envoys that accept or refuse peace before anything
  lands, every move re-checked at resolution so a stale one is refused, and dice keyed by
  seed, turn and purpose so a game replays exactly. A scripted AI in two temperaments wins 98 to
  99% of games against four random players and 27% and 24% per seat in a mixed line-up; random
  wins none of 200. A runner plays N games from the editor menu, the Unity CLI or
  `-executeMethod` and writes a summary, a CSV and a per-game log of every decision with the
  facts the player saw. Facts come in two kinds from the start, standing and this turn's, for
  `ObservationPlacement.WithStimulus`. 59 EditMode tests. The design moved on from the 9
  November draft (`docs/demos/grey-box-strategy.md` says what changed and why), and the demo's
  `README.md` answers #20's four questions and checks #216 against the game.
- **In-game checks go through the Unity CLI.** Living Vale now has `com.unity.pipeline`
  0.9.1-exp.1, as GreyBoxVillage does, so `unity command` drives its editor: Play mode, a
  captured frame, the console and C# run in the game, without taking over the user's screen.
  `AGENTS.md` makes it the way agents check a running game, with computer use only for what it
  cannot do. `environment.md` has the loop as checked on Living Vale on 10 November, and
  `Demos/README.md` adds the package to every new game. Git ignores the package's per-machine
  `ProjectSettings/Packages/com.unity.pipeline/`. Living Vale's EditMode tests are unchanged:
  577 passed, 4 skipped.
- **An Ollama server on the RTX 5080 for other machines**, in `tools/ollama-server/`: Ollama
  0.40.14 in Docker, pinned by its image tag, with the model-sweep kit's settings, behind a Caddy
  gateway on port 11436 that wants a key on every request and passes only the routes the framework
  and the kits use. The laptop runs Unity, the live tests and the kits against the 5080's card,
  at home or over the VPN. `setup.ps1` prepares the server and writes the key; `ollama_remote.py`
  checks it, lists and warms models, unloads them and pulls new ones; `AGENT_USAGE.md` is the guide
  an agent on the laptop follows, and `AGENTS.md` points to it. The kit's `sweep_one.sh` and
  `probe.py` and its Unity entry point send the key, which `sweep_one.sh` reads from that folder's
  `.env` when `OLLAMA_URL` is unset, and `LiveOllama` reads `AGENERELA_OLLAMA_API_KEY` for the
  `RequiresOllama` tests, whose own calls to the server now send it too, and which a 401 fails
  rather than skips. All nine passed through the gateway from its LAN address on 9 November. `environment.md`'s network
  section, the sweep README and run request 001 now use it, in place of opening the Ollama app's
  port, which has no login. The framework's side is the package's new `OllamaSettings.ApiKey`.
  Its logs: the gateway writes one short line per request instead of its header dump, Docker
  rotates both containers' logs (5 files of 20 MB), the health check runs every 5 minutes instead
  of 30 s, and `logs.py` shows both containers as one timeline of requests, model loads, pulls and
  problems, cutting about 9,000 lines to about 300. It runs without `OLLAMA_NUM_PARALLEL`, which
  Ollama ignores for `qwen3.5` and which changed replies on models it does batch (findings,
  11 November).
- **Run requests**, in `docs/run-requests/`: a run one machine should do, written down for another
  session or person to pick up. Each is a folder with a `request.md`, what to run step by step, and
  a `results.md` to fill in, with a status that goes open, claimed, done. Request 001 is the
  13-model sweep on the interim set, for the RTX 5080. Its kit, `tools/live-runs/model-sweep/`,
  is the 9 November sweep's scripts made portable: the server, project and set come from
  environment variables, and the Unity entry point is a file to copy in, not a committed test.
  `environment.md` gains a section on serving Ollama from another machine over the local network,
  so the laptop can use the 5080's card. It is untested until someone runs it.
- **An interim evaluation set of 389 prompts**, in `UnityProject/Assets/Evaluation/Interim/`
  (#151), for A/B runs until #147's curated 200+ set exists. It is measured against the curated
  set's agent, with the same actions and 11 targets, and is a set of its own with its own
  `agent.json` and `int_` ids. It was written and first labelled by Claude, then labelled blind by
  Codex: they agreed on 391 of 392. The one split was dropped, and so were two prompts Codex's
  review of the pull request found ambiguous or too near a few-shot example. `none` is 40% of the
  expected answers, and each acting action has 46 or more, where the curated set has 4 to 7. Its
  noise floor is about 3.6 points overall and 9 per category, against 8 and 20 to 30 at 76. It is
  AI-written and interim, not a replacement for #147; its `README.md` says how it was made and
  checked.
- **GreyBoxVillageClassic keeps the grey-box village from before v2**, in
  `Demos/GreyBoxVillageClassic/`: `Demos/GreyBoxVillage` as it stood at 396f266, the commit
  before #157, with its files and `.meta` GUIDs unchanged, as a Unity project of its own named
  "GreyBoxVillage Classic". It is kept for comparison and frozen, changing only to keep
  compiling against the framework.
- **GreyBoxVillage became Ashford, a village worth exploring** (#153).
  - **Art:** low-poly art built by a Blender script in `Demos/GreyBoxVillage/ArtSource/`, 77
    models on one palette. The grey boxes stay as invisible colliders, so the NavMesh and the
    tests are unchanged.
  - **Atmosphere:** sky, fog, post-processing, water, lamps, fire, smoke and a day and night
    cycle.
  - **Controls:** a third-person camera, running, and E to talk or pick up.
  - **UI Toolkit:** one theme for the HUD, dialogue panel, speech bubbles, framework view (Tab,
    with target ids over places and the request queue), pack (I), journal (J), menu and title
    screen.
  - **Two more agents:** Odile the merchant and Captain Hale, on the same provider config.
  - **Quests and an inventory:** quests reach the model as targets through a custom
    `ITargetSource`.
  - **New game guards:** `cannot_afford`, `no_free_gifts`, `quest_not_ready` and
    `target_fits_action`.
- **GreyBoxVillage is ready to present** (#153, polish slice).
  - **Play mode changes no file:** the day and night cycle drives copies of the palette and sky,
    and the default volume profile no longer names two scripts the project lacks.
  - **No static state** outlives a play session, so it plays the same with the domain reload off;
    a test checks every static field.
  - **With no model running**, a HUD banner and a red bubble say so, and the agents stop asking on
    their own until it answers.
  - **The scene file went from 4.96 MB to about 1.2 MB:** the palette comes with the FBX import,
    the nature scatter is drawn with GPU instancing (`ScatterField`), and the particle effects are
    prefabs. The bushes, flowers and grass inside the walls now appear: the builder's check for
    buildings in the way had always found the ground.
  - **The capture tool draws the UI** (`CaptureUiFromCommandLine`) and measures the frame time.
    The layout fixes it found:
    - the agent list clear of the purse, on a panel of its own, like the key hints;
    - toasts, at most three, stacked under the quest tracker, away from speech bubbles;
    - world labels kept out from under every panel and from each other;
    - bubbles above name tags;
    - a card title that wraps;
    - opaque book, menu, framework view and title panels.
  - **Portraits** lit from the viewer's side, so Odile's face reads, and a title screen backdrop.
- **GreyBoxVillage's situations, and a five-minute presenter script** (#153, situations slice).
  Each situation chains one agent's decision into another's, through the game alone.
  - **The thief:** it takes a ware from Odile's counter and runs for the eastern road. Odile can
    `call_guard`, whose target is a guard from a custom `ITargetSource`, and her call becomes that
    guard's `Merchant` stimulus. Wren can `chase` the thief, and Bram goes after it with
    `attack_target`; caught, it drops the ware back on the counter.
  - **Night at the gate:** nightfall shuts the gate. Wren takes the night watch and alone gets
    `open_gate` and `close_gate`, and Bram goes off watch. A test checks that Bram, the evaluation
    agent, is offered the same actions by night as by day.
  - **A fire** at the bread stall: whoever sees the smoke is asked, and Wren can `fetch_water`
    from the well until three buckets put it out.
  - **Bram keeps his actions:** `chase`, `fetch_water` and the gate's actions sit on components only
    Wren carries, and a test checks that whatever happens Bram is offered nothing new.
  - **No `bell_cooldown` guard:** availability already keeps the bell from ringing twice within
    30 s, and a test checks two guards answering at once ring it once.
  - **Presenter keys** F1 to F5 (reset, the wolf, the thief, a fire, dusk) and a panel (F12).
    They work with the framework view open, not while typing.
  - **The presenter script** in the README runs end to end as a Play-mode test against scripted
    replies, and once live through `PresenterLiveFromCommandLine`.
  - **Two kit models,** `gate_door` and `bucket`, and `KIT_ONLY` to rebuild only the models named.
  - **Fixes the live run found:** a guard attacking a running thief now runs after it, and a wolf
    running for its den is no longer reported. Agents are told when it is night.
- **GreyBoxVillage's day and its weather** (#153, explore slice, first part).
  - **A daily routine:** the four villagers go to the well at dawn, to work (the fields outside the
    gate, or the market), to the square at midday, to the campfire at dusk, and home after dark,
    where the lamp by each door comes on. The bell sends them to the shelter, and they go back to
    their day when it stops. F5 puts them at the campfire, inside the gate it shuts.
  - **Every agent is told who is where,** such as "In the village: the market is busy (ada, mira),
    the square is empty, tomas and pell are working the fields outside the gate."
  - **Weather:** clear, overcast, rain and fog, changing by itself a few times a day and on a new
    presenter key, **F6**. Rain falls round the camera, the ground darkens, mist drifts and the sky
    greys, all on the runtime copies of the palette and the sky.
  - **It changes what the agents notice:** rain and fog shorten a guard's sight to 22 m and 15 m,
    so the wolf is seen later and a thief lost sooner, and every agent is told the weather and how
    far it can see. It never changes what an agent is offered.
  - **Bram keeps his actions and targets:** tests check that no hour and no weather gives him or
    takes from him an action or a target, and that the slice adds no target to the village.
  - `CaptureExploreFromCommandLine` captures the routine at four hours and each weather.
- **GreyBoxVillage's reset, after #157's landing review** (#153). F1 now cancels what the old
  agents still have queued or with the model, so the next stage never waits behind an answer nobody
  will use, and it restarts the guards' quiet timers, so nobody is asked about a quiet moment the
  moment the village resets. F3 pressed while a thief runs puts its ware back first.
- **An editor UI kit** (#167) in the package's `Editor/UI/`, for the Phase 5 screens to share.
  It is internal to `Agenerela.Editor`, so it adds no public API.
  - `Agenerela.uss` holds colour, spacing and type variables (`--ag-*`) built on Unity's own
    theme colours, so they suit both editor skins.
  - `Chip` shows an action or target id in monospace, struck through with a dashed outline when
    it is not offered.
  - `OutcomeIcon` shows Executed, No action, Contained or Error with Unity's built-in icons.
  - `ProblemBox` shows a message with an optional fix button.
  - `SectionTitle` heads a section in small, spaced, muted capitals, such as "EXPECTED ANSWER".
  - `AgenerelaButtons` adds two styles to Unity's plain button: a filled primary button for
    the one action a screen is for (**Save answer**), and a dashed one for an open choice
    (**Open choice**).
  - `EditorUiFixtures` in `Tests/Editor/UI/` builds a hosted element, an inspector or a window
    in an EditMode test, and finds its parts by name. **Window → Agenerela → Tests → UI Kit
    Gallery** shows every piece on one page, for checking both skins by hand. It is in the test
    assembly, so it does not ship in the package.
    A test that opens a window needs a graphics device, so under `-nographics` it is reported as
    ignored rather than failed.
  - USS has no muted text colour that reaches an editor window, no dashed border and no
    `text-transform`. The kit sets the colour itself, draws dashed outlines in
    `DashedOutline`, and upper-cases titles in code. A test catches a variable that silently
    fails to resolve.
  - After its review (#181): setting a chip's `text` sets its id, so the strike always follows
    `Offered`; the light-skin class is checked again whenever an element's styles resolve,
    not only when it is built; and `DashedOutline.Attach` attaches once, however often it is
    called.
- **GreyBoxVillage has two guards and an agent board** (#143), the first slice of the demo's
  upgrade.
  - Bram at the gate and Wren at the bridge are each an `AgentBehaviour` with a profile asset.
    Both ask one `OllamaProviderConfig`, so they share one queue.
  - The player speaks to the nearest guard. The bell is heard by every agent except the one who
    rang it.
  - A game guard, `never_attack_villagers`, contains an attack on the village's people, and each
    guard says its own refusal line.
  - The board shows each agent's stimulus, offered actions, decision, the guard that stopped it,
    and its queue wait. The request history can be filtered by agent.
  - The recorder reads `DecisionResult.Request` and `Reply` (#142) instead of wrapping the
    provider.

- **The evaluation set opens in the Prompt Set window** (#134). `agent.json` now lists its six
  categories, each with its file and the prefix its ids use (`command_with_target`'s are
  `target_001`, ...), so the window and the Phase 4 runner find every prompt. No prompt changed:
  a test loads and saves all 76 and compares them. The files are now in the layout the window
  writes, which a test keeps them in, so the first save from the window shows only what it
  changed rather than reflowing every line. Blind second labels go to
  `Assets/Evaluation/labels/<annotator>/<category>.json`; the README says how.
- **Screen 8, the Prompt Set window**, in `docs/design/`: the wireframe drawn for #134 before the
  window was built, with its notes.
- **Living Vale, a third-person RPG demo built on Agenerela** (#69), in `Demos/LivingVale/`: every
  NPC is talked to in typed chat, and each reply is a framework decision that the game validates and
  executes. It uses only the framework's public API and loads it by relative path.
  - **The first adventure:** *The Missing Wagon*, with three recovery routes (fight the camp, pay
    Kest or do Iven's herb favour, or bring Fen's account), three endings with visible changes in
    the valley, and two side quests (herbs, Brann's badge). Every deal and hand-over is a card in the
    chat, and only its button acts. Claims in chat record nothing.
  - **Eight NPCs**, each a framework `Agent` on a local model (default `gemma4:e2b-it-qat`; F7 moves
    to the next model Ollama has, loading only the one the player stops on). F6 switches to scripted
    replies, which also decide through `Agent`, with `ScriptedProvider`.
  - **Game systems:** trade with exact quote cards and all-or-nothing transfers; combat with a raider
    and a wolf, loot and respawn; quests, XP, levels and perks; saves with F9/F10 that include what
    each NPC remembers. A reply that arrives after the player cancelled, closed, switched or loaded is
    never applied or remembered.
  - **The valley:** six places on a 600 m map, routines, discovery, a compass with the quest goal,
    NPC name tags and a map on M. The art is low-poly, generated by our own Blender scripts
    (`Demos/LivingVale/ART.md`).
  - **On the framework:** it uses #193's prompt switches, #194's scripted provider and #195's
    results, correlation and commit-on-execute memory in place of its own workarounds, after
    same-session A/B runs where the prompt changed (findings, 5–6 November).
    `docs/demos/living-vale-framework-gaps.md` lists the 23 gaps the game found. #190 collects
    them for the framework.
  - 581 EditMode tests. How to play, and the known issues: `Demos/LivingVale/PLAYTEST.md`.
- **`tools/benchmarks/paired_schema_probe.py`** (#190 B, DR-020): checks that Ollama compiles the
  paired schema into a grammar that keeps every reply to a pair it offers, against the flat schema
  and both again with `none` removed. Its first run, on 6 November, is in `findings.md`: no paired
  reply held a wrong pair on either chat path. A grammar check, not an accuracy claim.
- **The risk management plan** in `docs/course/2026-10-29-risk-management/`: an Excel
  register of 14 risks, two per member, with a risk matrix and a sprint review log, reviewed
  once per sprint. XLSX now goes through Git LFS.
- **The Phase 3 gate's checks** (#110). `Phase3GateTests` proves each guard rule in EditMode
  with no model: a substitution is rewritten to `none`, an unavailable action and a
  target-needing action with `no_target` are rejected, verdicts reach telemetry, a reading
  below 0.8 is rewritten while a split between two listed targets passes, `CheckTarget = false`
  skips the guard for one call, and a provider without token probabilities is recorded as such.
  `Phase3LiveSuiteTests` runs the prototype's 20-prompt suite live on a 2B (`RequiresOllama`),
  guards on against a `CheckTarget = false` control arm in one session; its bar is 19/20 or
  better with the guards on. **It passed on 3 November**: 19/20 with the guards on, 18/20 in
  the control, on `qwen3.5:2b` and Ollama 0.40.14, recorded in `findings.md`. At n = 20 that
  says the gate passed, not by how much the guard helps.


### Changed

- **Painted Realm: R3's army rules on by default, a generated world first** (#20, the lead's call). `UnitTypes`, `Generals`,
  `Sieges`, `Supply`, `Fog` and `HungerFirst` are on for the writs turn; the one-move game carries them off. New game
  starts on a generated world on the writs turn; Classic and each rule's Off stay choices. Headless runs keep Classic;
  an arm repeats an earlier run with `-strategyRules "Supply=false"` and so on.

- **GreyBoxStrategy marks the moves that take no target** (#244 item 2): recruit, raise_taxes and
  the two envoy answers set `ActionDefinition.TakesNoTarget`, so the framework drops a target the
  model names for one and records it, and the seat's `TargetIgnored` reads the framework's
  telemetry. The seat's own drop stays as a second check.

- **Living Vale runs on the framework features its own gap list asked for** (#190, #69). One
  commit per feature replaces the game's workaround with the framework's API: the identity's
  knowledge and statement rules (#231), target categories (#208) and a per-target check (#235) in
  place of three pair guards, fixed examples with `INamedTarget` and `ExampleTargetFallback` in
  place of three `RefreshExamples` (#234), the provider's model list, warm-up and unload and a
  provider swap in place of the game's Ollama calls and driver rebuilds (#198), one agent per NPC
  for the script and the model (#194, LV #23), `Conversation` for the chat's turns (#209),
  `Proposals` for the route cards (#236), `Agent.Id` (#217), `CanImport` (#205) and the decision
  log (#229). The game's code is 268 lines shorter (blank and comment lines not counted). What did
  not fit, and why, is in `docs/demos/living-vale-framework-gaps.md`, "The adoption". The model
  now reads the personas' facts in the system prompt and slightly different examples. Living
  Vale's EditMode tests: 568 passed, 4 skipped, of 572. A same-session check on the RTX 5080
  (findings, 10 November) found one regression, on the route examples, fixed in the branch.

### Fixed

- **Painted Realm R3: an army starving abroad is asked for orders again, and a siege lasts two turns at least**
  (#20). The first live look with every army rule on found armies starving where a hold had left them (nothing woke
  them as their stores ran out) and sieges falling the turn they began. With supply on, an army abroad is woken when
  a turn's food is left and each turn it starves; with sieges on, a siege never falls the turn it begins. An army's
  facts no longer read "led by Maren the Wary,, stores 4 of 4".

- **GreyBoxStrategy's map generator speed test no longer fails when the machine is busy** (#20). It timed one
  Huge try in wall time, which doubled when other Unity runs shared the CPU (two failures on 14 November, both passing
  alone). It now takes the cheapest of three tries in this process's CPU time, under the same 3 s; a generator made
  about three times slower still fails it.

- **Painted Realm: a writs ruler's targets are the decision's own list** (#20). The court's and the marshal's
  availability followed the rules alone, so a model could name a march or fortify target the capped list left
  out and the game held it as "not offered" (61 army orders in R1c's main run). The scorecard also counted a
  second court order as a second council move in the same turn.

- **Painted Realm: two offers of peace to you in one turn** were answered only once. The
  replay then stopped at that turn. Each envoy now waits for its own answer. A replay that
  cannot rebuild a turn that resolved now says so on screen.

- **Painted Realm: sharp on large screens, and never silent while the card is busy** (#20).
  - **Large screens.** The UI now grows with the screen: 1.33× at 1440 and 2× at 2160. Before,
    it stayed 1080p-sized below 2000 pixels tall.
    - In the editor, a notice says when the Game view draws the game at a fixed size such as
      1920 × 1080 and stretches it. That is what the lead saw.
  - **The RTX 5080 in rule mode.** A rule game now holds the card for the whole game, as the
    lead decided, and the top bar says so.
    - It waits with the holder and a clock while another session has the card.
    - It says when the server is slow, and stops a round with no answer in 150 s.
    - Menu returns to the start menu from any game.
    - The lock records the Unity that took it, and is let go, with the model unloaded, on every
      way out: the end, Menu, stopping Play mode, quitting, a script reload, or an error.

- **Painted Realm: fixes from the night's play-through** (#20).
  - A move that is not offered shows its reason on hover again: disabled buttons got no hover,
    so the reason never appeared.
  - Once your country is out, the orders panel says so.
  - A ruler's speech no longer sits under the open inspector.
  - The README's Play it section opens with "What to try".

- **The model-sweep kit no longer takes Unity Hub's CLI server for an Editor.** `sweep_one.sh`
  refused every model while `Unity Hub\resources\unity.exe serve` was running, since it counted
  any process named Unity. It now counts Editors only. `OLLAMA_SERVER_ENV` points a copy of the kit
  in a worktree at another checkout's `tools/ollama-server/.env`. Found running request 001.
- **Release notes no longer break mid-sentence.** GitHub shows every newline in a release's
  notes as a line break, so notes copied from wrapped Markdown came out as ragged paragraphs
  stopping halfway across the page, as 0.2.0, 0.3.0 and 0.4.0-preview.1 did (the last was
  fixed by hand). `tools/ci/release.py notes` now joins wrapped lines, leaving code, headings,
  HTML, tables and alert markers alone.
- **The evaluation set names its real annotator on `target_001` to `target_009`.** They held
  #13's placeholder names, `alice` and `bob`; Maxim labelled them. No prompt is doubly labelled
  now, so Phase 4's second labels are still to come, from the Prompt Set window (#134).
- **GreyBoxVillage reads the guard pipeline's verdict.** Since #106 a guard that stops an answer
  returns it as `none`, so the demo logged refusals as `none` and four of its tests failed. It now
  takes the outcome from the verdict and `Execute`: `refused` for a rejected answer, `contained`
  for one the grounding guard rewrote, with the model's answer, the guard and its reason on the
  overlay and in the history. A new test covers `contained`.

## [0.4.0-preview.1] - 2026-10-29

### Framework

- A preview of 0.4.0, cut before Phase 3 closes and lightly tested. Phase 3 (Validation pipeline) is under way, due 9 November. The guard pipeline and
  `SchemaLegalityGuard` (#106, via #115) are in, and so is target grounding (#105, via #124,
  DR-016): `TargetGroundingGuard` reads the model's token probabilities at the target, and turns
  a decision into `none` when the model wanted something not on the list ("Attack the
  scarecrow." beside a training dummy). A live hand check on Ollama 0.34.2 read 0.051 there,
  recorded in `docs/llm-wiki/findings.md`. Its fallback is in too (#107, via #130): when a
  provider reports no token probabilities, the system prompt carries one line naming the
  targets that are here, an unmeasured wording owed a Phase 4 A/B. Developer guards (#108),
  contained refusals (#109) and the gate (#110) are not in yet.
  See the package's [`[0.4.0-preview.1]`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md#040-preview1---2026-10-29).
- From Phase 2's leftovers, observation sources are in (#91, via #123): `IObservationSource`,
  the extension point for the Observations research area (#122), with one built-in source,
  `ProximityObservationSource`. So is the provider config asset (#92, via #129, DR-013): the
  model is chosen once as an asset (**Create → Agenerela → Ollama Provider**), with a project
  default under **Project Settings → Agenerela**, and `ProviderConfig` is where other
  providers will plug in. `AgentBehaviour` (#93) is not in yet.

### Added

- **Preview releases and release notes written for people.** `tools/ci/release.py` accepts a
  pre-release version such as `0.4.0-preview.1`, which the release workflow publishes as a
  GitHub pre-release, so the "latest release" badge stays on the last full one. A release's
  notes are `docs/releases/<tag>.md` when it exists, in plain terms, followed by the install
  line and a link to the changelog; the changelog itself stays the detailed record.
- **The repository is MIT-licensed** (DR-007), in `LICENSE.md` at the root, settled once the
  team confirmed it owns the work. What the asset server generates is not covered: the models'
  own terms apply, which `Demos/README.md` sums up, and a game that commits a generated asset
  lists it in a `GENERATED.md`. The README says how to install the package from its git URL.
- **The evaluation set's second batch** (part of #85, via #118): 76 prompts, 38 of them
  game-triggered. It adds situations where acting is right, more targets found only in the
  observations, three open choices with a list `expectedTarget`, and three `checkTarget: false`
  cases; `none` falls from 52% to 39% of the answers. Every target is one GreyBoxVillage has.
  Real annotators and their own answers on the doubly labelled subset are still to do.
- **Branding in `tools/branding/`.** The logo as 3D-printable pins, a keychain and a sign
  (STL, in one- and two-colour versions), 4K stills and a 4K animation with sound, each
  rebuilt in Blender by the scripts beside it. STL, 3MF and WebP now go through Git LFS.
- **A `changelog` hygiene check, as a reminder.** A pull request that changes anything
  outside `docs/` and Markdown but neither changelog gets a warning, never a failure, unless
  its description says why with a line `No changelog: <reason>`. The pre-commit hook skips
  it. The pull request template asks for the entry and for the wiki pages the change
  touches, and the reviewer checks both.

### Changed

- This changelog replaces `docs/STATUS.md`. Its per-merge history duplicated the package
  changelog and had to be updated in a separate commit after every merge; what it recorded
  beyond the API is in the sections below.

## [0.3.0] - 2026-10-25

### Framework

- **Phase 2 (Ollama provider, queue, memory) closed** when the live checks in its gate (#94,
  via #111) passed: `OllamaProvider`, typed provider errors, the per-provider request queue
  and short-term memory. See the package's
  [`[0.3.0]`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md#030---2026-10-25).
  Still open from Phase 2, off its gate's path: observation sources (#91), the provider config
  asset (#92) and `AgentBehaviour` (#93), so an agent is still built in code.

### Added

- `UnityProject/Assets/Sandbox/`, a scene where a person can type to the guard and watch it
  decide (#94).
- `Demos/GreyBoxVillage` driven by `qwen3.5:2b` through `OllamaProvider` (#19, via #112). The
  game decides when to ask (a player line, a trespass, a wolf, a quiet moment) and offers
  actions by who is asking, so chat never gets an unprompted `patrol`. A request history panel
  and a JSONL log show what was sent and what came back. It uses only the public API, and is
  driven with the Unity CLI; Unity Version Control was dropped from it.
- The first in-Unity latency since the prototype, in `findings.md`: 0.23 to 0.56 s warm on
  `qwen3.5:2b`, an RTX 5080.

### Changed

- A newer push to a pull request cancels its hygiene run still in progress.

## [0.2.0] - 2026-10-18

### Framework

- **Phase 1 (Core, Actions, Schema) closed on 11 October**, when the five checks in #11 (via
  #84) passed: actions, targets, availability, few-shot examples, the decision schema and its
  JSON Schema serializer, prompts, `Agent`, telemetry and target discovery, all testable with
  no model running. See the package's
  [`[0.2.0]`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md#020---2026-10-18).
- Newtonsoft JSON became the core's one declared dependency (DR-009, #24), and MCP for Unity
  was added to `UnityProject/` for agents.

### Added

- **Tagged releases** of the framework package: `tools/ci/release.py`, the `Release` workflow
  and [`docs/RELEASING.md`](docs/RELEASING.md) (#97).
- **The evaluation set**: the first 54 prompts, nine in each of six categories (#13, via #65),
  then `agent.json`, the guard every prompt is measured against, with observations rewritten
  as facts about the world (#66, via #76 and #86). Its `README.md` documents the format. Still
  open, in #85: the real annotators and their answers on the 18 doubly labelled prompts, and
  the next batch of prompts.
- **Demo games as separate Unity projects** under `Demos/`, each loading the package by
  relative path (DR-010, #27), starting with the `GreyBoxVillage` grey box (#19). The rest are
  sub-issues of #47, starting with `GreyBoxStrategy` (#20); code two games share moves into
  `Demos/Shared/` once a second game needs it (#14).
- **The asset server** in `tools/comfyui/`: ComfyUI in Docker on the RTX 5080 machine, making
  images, 3D models and sounds for the demo games, and `comfy.py`, which agents call it with
  (#70). Its first run there found four faults, fixed in #71; #72 moved the image workflow to
  Z-Image Turbo's NVFP4 build, about twice as fast; #73 wrote down how agents use it.
- **Repo hygiene checks** for the hard rules a script can check, run on every Unity project
  (#27): missing `.meta` files, including folders' (#24); "only `Runtime/Unity/` touches a scene"
  (DR-011, #38, #40); a committed `.meta` whose GUID changed, and a `.gitignore` rule that
  hides tracked files (#41); a moved asset whose `.meta` was regenerated (#52). All of them
  moved into `tools/ci/hygiene.py` (#97), which also runs on a laptop and as a pre-commit
  hook, and added a check for a binary file outside Git LFS. CI still compiles no C#, so a
  green check does not prove `test` builds.
- [`REVIEWING.md`](REVIEWING.md), the review procedure with its summary template, and the
  issue templates for tasks, findings and bugs.
- **Measurements** in [`findings.md`](docs/llm-wiki/findings.md): the grounding guard reads
  the model's confidence rather than the player's words (5 October, DR-016), and Ollama never
  shows the response schema to the model (10 October), with the probes in
  `tools/benchmarks/`.
- **Design docs**: the sitemap and six wireframes in [`docs/design/`](docs/design/README.md),
  the RiskRace write-up in [`docs/demos/`](docs/demos/risk-race.md), the Phase 2 page in
  [`docs/phases/`](docs/phases/phase-2.html), and the course pages in
  [`docs/course/`](docs/course/README.md).

## [0.1.0] - 2026-09-03

### Framework

- **Phase 0 (skeleton)**: the package layout of build plan §1.2, its assemblies and
  `AgenerelaInfo`, with smoke tests. See the package's
  [`[0.1.0]`](UnityProject/Packages/com.agenerela.framework/CHANGELOG.md#010---2026-09-03).

### Added

- The repository: the empty Unity project on 6000.3.23f1 with URP, `.gitattributes` and
  `.gitignore` before anything else, `test` as the integration branch and `main` protected.
- The project docs: the build plan, `AGENTS.md`, the llm-wiki and the `.env.example` secrets
  template.
