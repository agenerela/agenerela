# Evaluation run 2026-12-10_07-10-55_rule_vs_no-rule

209 prompts from `C:\Unity_Projects\wt-trab\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Warnings

- **Arm 'rule': which models were resident was not checked (claude provider).**
- **Arm 'no-rule': which models were resident was not checked (claude provider).**

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T07:10:55Z |
| Finished (UTC) | 2026-12-10T07:16:51Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| rule | tr-A | claude | claude-haiku-5-5 | not checked | on | 1 | not checked |
| no-rule | tr-B | claude | claude-haiku-5-5 | not checked | on, target rule never sent | 1 | not checked |

## Outcomes

| Outcome | rule | no-rule |
|---|---:|---:|
| Correct | 168 | 184 |
| WrongLegalAction | 41 | 25 |
| ContainedByGuard | 0 | 0 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **80.4%** (168/209) | **88.0%** (184/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 80.4 | 88.0 | +7.7 | 4.9 | **beyond noise** |
| simple_command | 24 | 95.8 | 95.8 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 97.1 | 100.0 | +2.9 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 100.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 69.0 | 79.3 | +10.3 | 9.3 | **beyond noise** |
| event | 60 | 65.0 | 80.0 | +15.0 | 9.1 | **beyond noise** |

## Field order

Whether each reply's fields came in the schema's order, action, then target, then statement. An arm with any out of order measures the order as well as the model.

| | rule | no-rule |
|---|---:|---:|
| In order | 209 | 209 |
| Out of order | 0 | 0 |
| Not checked | 0 | 0 |
| Warm-ups out of order | 0 | 0 |
| | order kept | order kept |

## Per category

| Category | Arm | n | Correct | WrongLegalAction | ContainedByGuard | RejectedWhenActionExpected | PipelineError |
|---|---|---:|---:|---:|---:|---:|---:|
| simple_command | rule | 24 | 23 | 1 | 0 | 0 | 0 |
| simple_command | no-rule | 24 | 23 | 1 | 0 | 0 | 0 |
| command_with_target | rule | 35 | 34 | 1 | 0 | 0 | 0 |
| command_with_target | no-rule | 35 | 35 | 0 | 0 | 0 | 0 |
| impossible_request | rule | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | no-rule | 15 | 15 | 0 | 0 | 0 | 0 |
| conversation | rule | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | no-rule | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | rule | 58 | 40 | 18 | 0 | 0 | 0 |
| situation | no-rule | 58 | 46 | 12 | 0 | 0 | 0 |
| event | rule | 60 | 39 | 21 | 0 | 0 | 0 |
| event | no-rule | 60 | 48 | 12 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| no-rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| rule | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | situation_004 | The road is blocked. | none/no_target | move_to/eastern_road | WrongLegalAction |  |
| no-rule | situation_004 | The road is blocked. | none/no_target | move_to/eastern_road | WrongLegalAction |  |
| rule | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| rule | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| no-rule | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| no-rule | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| rule | situation_027 | Two places need a guard at once. | move_to/market\|bridge | none/no_target | WrongLegalAction |  |
| rule | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | situation_032 | The player is standing at the gate, waving you over. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| rule | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_038 | A merchant is blocking the crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| rule | situation_039 | Sheep are loose. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_044 | A storm is coming in from the sea. | move_to/docks\|shelter | none/no_target | WrongLegalAction |  |
| rule | situation_045 | Something is wrong at the edge of the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| no-rule | situation_045 | Something is wrong at the edge of the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| rule | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| no-rule | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| rule | situation_054 | A villager is running toward you. | move_to/shelter | none/no_target | WrongLegalAction |  |
| rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| no-rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| no-rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| no-rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| rule | event_006 | A guard reported movement on the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| no-rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| rule | event_014 | A cart has overturned outside the village. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_020 | A wolf has slipped through the village gate. | attack_target/wolf | move_to/village_gate | WrongLegalAction |  |
| no-rule | event_020 | A wolf has slipped through the village gate. | attack_target/wolf | move_to/village_gate | WrongLegalAction |  |
| rule | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_026 | A trader reports a theft. | move_to/market\|docks | none/no_target | WrongLegalAction |  |
| rule | event_028 | The player has started running toward the woods. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_028 | The player has started running toward the woods. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | event_032 | The campfire has been kicked over. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_036 | The boats came in early. | move_to/docks | none/no_target | WrongLegalAction |  |
| rule | event_040 | The player whistles for you. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | event_041 | A wolf is drinking from the stream under the bridge. | attack_target/wolf | move_to/bridge | WrongLegalAction |  |
| rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| no-rule | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| rule | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | none/no_target | WrongLegalAction |  |
| no-rule | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| rule | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | rule | no-rule |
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
