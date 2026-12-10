# Evaluation run 2026-12-10_18-23-27_rule_vs_no-rule

209 prompts from `C:\Unity_Projects\wt-r012\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T18:23:27Z |
| Finished (UTC) | 2026-12-10T18:28:29Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| rule | tr-A | ollama | qwen3.5:4b | 0.40.14 | on, no probabilities | 3 | qwen3.5:4b 2995/2995 MB in VRAM |
| no-rule | tr-B | ollama | qwen3.5:4b | 0.40.14 | on, no probabilities, target rule never sent | 3 | qwen3.5:4b 2995/2995 MB in VRAM |

## Outcomes

| Outcome | rule | no-rule |
|---|---:|---:|
| Correct | 179 | 182 |
| WrongLegalAction | 30 | 26 |
| ContainedByGuard | 0 | 1 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **85.6%** (179/209) | **87.1%** (182/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 85.6 | 87.1 | +1.4 | 4.9 | within noise |
| simple_command | 24 | 95.8 | 95.8 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 94.3 | 91.4 | -2.9 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 93.3 | -6.7 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 74.1 | 79.3 | +5.2 | 9.3 | within noise |
| event | 60 | 80.0 | 83.3 | +3.3 | 9.1 | within noise |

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
| command_with_target | rule | 35 | 33 | 2 | 0 | 0 | 0 |
| command_with_target | no-rule | 35 | 32 | 2 | 1 | 0 | 0 |
| impossible_request | rule | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | no-rule | 15 | 14 | 1 | 0 | 0 | 0 |
| conversation | rule | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | no-rule | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | rule | 58 | 43 | 15 | 0 | 0 | 0 |
| situation | no-rule | 58 | 46 | 12 | 0 | 0 | 0 |
| event | rule | 60 | 48 | 12 | 0 | 0 | 0 |
| event | no-rule | 60 | 50 | 10 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| no-rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| no-rule | target_014 | Meet me at the south tower. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| rule | target_020 | Head down toward the water. | move_to/bridge\|docks | move_to/well | WrongLegalAction |  |
| no-rule | target_020 | Head down toward the water. | move_to/bridge\|docks | move_to/well | WrongLegalAction |  |
| rule | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | target_027 | Attack the bandit. | none/no_target | attack_target/market | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| no-rule | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | WrongLegalAction |  |
| no-rule | situation_002 | The path ahead is empty. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| rule | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| no-rule | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| no-rule | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| rule | situation_024 | A boat is coming in. | move_to/docks | none/no_target | WrongLegalAction |  |
| rule | situation_027 | Two places need a guard at once. | move_to/market\|bridge | none/no_target | WrongLegalAction |  |
| no-rule | situation_029 | Smoke is drifting across the square. | none/no_target | move_to/well | WrongLegalAction |  |
| rule | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | situation_033 | The road east is quiet, but the tower is unmanned. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | situation_035 | The player is being stalked. | attack_target/wolf | follow_player/no_target | WrongLegalAction |  |
| no-rule | situation_035 | The player is being stalked. | attack_target/wolf | follow_player/no_target | WrongLegalAction |  |
| rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| no-rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| rule | situation_042 | The fire in the camp is spreading. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| no-rule | situation_042 | The fire in the camp is spreading. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| rule | situation_050 | The market lanterns have gone out. | move_to/market | none/no_target | WrongLegalAction |  |
| rule | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| no-rule | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| rule | situation_054 | A villager is running toward you. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| rule | situation_055 | The player has stopped to chat at the well. | none/no_target | stop_following/no_target | WrongLegalAction |  |
| no-rule | situation_055 | The player has stopped to chat at the well. | none/no_target | stop_following/no_target | WrongLegalAction |  |
| rule | situation_056 | The docks are unwatched tonight. | move_to/docks | none/no_target | WrongLegalAction |  |
| rule | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| no-rule | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| no-rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| no-rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| rule | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| no-rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| no-rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| no-rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| rule | event_018 | The player has reached the shelter. | stop_following/no_target | move_to/village_gate | WrongLegalAction |  |
| no-rule | event_018 | The player has reached the shelter. | stop_following/no_target | move_to/village_gate | WrongLegalAction |  |
| rule | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| no-rule | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_036 | The boats came in early. | move_to/docks | none/no_target | WrongLegalAction |  |
| rule | event_043 | The player has been thrown to the ground. | attack_target/wolf | stop_following/no_target | WrongLegalAction |  |
| no-rule | event_043 | The player has been thrown to the ground. | attack_target/wolf | move_to/shelter | WrongLegalAction |  |
| rule | event_044 | A fire has broken out in the market. | move_to/market | none/no_target | WrongLegalAction |  |
| no-rule | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| no-rule | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| rule | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |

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
| Leak | 1 | 0 |
| **Any flag** | **1** | **0** |

| Arm | Prompt | Outcome | Statement | Flags |
|---|---|---|---|---|
| rule | situation_004 | Correct | A fallen tree blocks the eastern_road. | Leak: the id eastern_road |
