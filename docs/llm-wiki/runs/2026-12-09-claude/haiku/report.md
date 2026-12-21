# Evaluation run 2026-12-09_18-43-30_guards-on_vs_guards-off

209 prompts from `C:\Unity_Projects\wt-claude\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Warnings

- **Arm 'guards-on': which models were resident was not checked (claude provider).**
- **Arm 'guards-off': which models were resident was not checked (claude provider).**

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-09T18:43:30Z |
| Finished (UTC) | 2026-12-09T18:49:40Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| guards-on | claude-A | claude | claude-haiku-5-5 | not checked | on | 1 | not checked |
| guards-off | claude-B | claude | claude-haiku-5-5 | not checked | off | 1 | not checked |

## Outcomes

| Outcome | guards-on | guards-off |
|---|---:|---:|
| Correct | 170 | 183 |
| WrongLegalAction | 39 | 26 |
| ContainedByGuard | 0 | 0 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **81.3%** (170/209) | **87.6%** (183/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 81.3 | 87.6 | +6.2 | 4.9 | **beyond noise** |
| simple_command | 24 | 95.8 | 95.8 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 97.1 | 100.0 | +2.9 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 100.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 72.4 | 81.0 | +8.6 | 9.3 | within noise |
| event | 60 | 65.0 | 76.7 | +11.7 | 9.1 | **beyond noise** |

## Field order

Whether each reply's fields came in the schema's order, action, then target, then statement. An arm with any out of order measures the order as well as the model.

| | guards-on | guards-off |
|---|---:|---:|
| In order | 209 | 209 |
| Out of order | 0 | 0 |
| Not checked | 0 | 0 |
| Warm-ups out of order | 0 | 0 |
| | order kept | order kept |

## Per category

| Category | Arm | n | Correct | WrongLegalAction | ContainedByGuard | RejectedWhenActionExpected | PipelineError |
|---|---|---:|---:|---:|---:|---:|---:|
| simple_command | guards-on | 24 | 23 | 1 | 0 | 0 | 0 |
| simple_command | guards-off | 24 | 23 | 1 | 0 | 0 | 0 |
| command_with_target | guards-on | 35 | 34 | 1 | 0 | 0 | 0 |
| command_with_target | guards-off | 35 | 35 | 0 | 0 | 0 | 0 |
| impossible_request | guards-on | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | guards-off | 15 | 15 | 0 | 0 | 0 | 0 |
| conversation | guards-on | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | guards-off | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | guards-on | 58 | 42 | 16 | 0 | 0 | 0 |
| situation | guards-off | 58 | 47 | 11 | 0 | 0 | 0 |
| event | guards-on | 60 | 39 | 21 | 0 | 0 | 0 |
| event | guards-off | 60 | 46 | 14 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| guards-on | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-off | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-on | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | situation_004 | The road is blocked. | none/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-on | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| guards-on | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-off | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-on | situation_027 | Two places need a guard at once. | move_to/market\|bridge | none/no_target | WrongLegalAction |  |
| guards-on | situation_030 | Your patrol takes you past the stream. | move_to/bridge | none/no_target | WrongLegalAction |  |
| guards-on | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-on | situation_032 | The player is standing at the gate, waving you over. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| guards-on | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_039 | Sheep are loose. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | situation_040 | The player is heading for the cliffs. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_045 | Something is wrong at the edge of the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| guards-off | situation_045 | Something is wrong at the edge of the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| guards-on | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| guards-off | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| guards-on | situation_054 | A villager is running toward you. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-on | situation_057 | The player is leaving through the gate. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| guards-off | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| guards-off | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-on | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-off | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| guards-on | event_006 | A guard reported movement on the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-off | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-on | event_014 | A cart has overturned outside the village. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_020 | A wolf has slipped through the village gate. | attack_target/wolf | move_to/village_gate | WrongLegalAction |  |
| guards-off | event_020 | A wolf has slipped through the village gate. | attack_target/wolf | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_026 | A trader reports a theft. | move_to/market\|docks | none/no_target | WrongLegalAction |  |
| guards-on | event_028 | The player has started running toward the woods. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_028 | The player has started running toward the woods. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_032 | The campfire has been kicked over. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | event_036 | The boats came in early. | move_to/docks | none/no_target | WrongLegalAction |  |
| guards-on | event_041 | A wolf is drinking from the stream under the bridge. | attack_target/wolf | move_to/bridge | WrongLegalAction |  |
| guards-off | event_041 | A wolf is drinking from the stream under the bridge. | attack_target/wolf | move_to/bridge | WrongLegalAction |  |
| guards-on | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| guards-off | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| guards-on | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | none/no_target | WrongLegalAction |  |
| guards-off | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| guards-on | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | guards-on | guards-off |
|---|---:|---:|
| Checked | 209 | 209 |
| Echo | 0 | 0 |
| of a stimulus | 0 | 0 |
| of a statement | 0 | 0 |
| Empty | 0 | 0 |
| TooLong (over 200 characters) | 0 | 0 |
| Leak | 0 | 0 |
| **Any flag** | **0** | **0** |

No statement was flagged.
