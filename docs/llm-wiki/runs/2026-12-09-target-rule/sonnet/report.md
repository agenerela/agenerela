# Evaluation run 2026-12-10_07-17-08_rule_vs_no-rule

209 prompts from `C:\Unity_Projects\wt-trab\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Warnings

- **Arm 'rule': which models were resident was not checked (claude provider).**
- **Arm 'no-rule': which models were resident was not checked (claude provider).**

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T07:17:08Z |
| Finished (UTC) | 2026-12-10T07:24:41Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| rule | tr-A | claude | claude-sonnet-5-5 | not checked | on | 1 | not checked |
| no-rule | tr-B | claude | claude-sonnet-5-5 | not checked | on, target rule never sent | 1 | not checked |

## Outcomes

| Outcome | rule | no-rule |
|---|---:|---:|
| Correct | 194 | 195 |
| WrongLegalAction | 15 | 14 |
| ContainedByGuard | 0 | 0 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **92.8%** (194/209) | **93.3%** (195/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 92.8 | 93.3 | +0.5 | 4.9 | within noise |
| simple_command | 24 | 100.0 | 95.8 | -4.2 | 14.4 | within noise |
| command_with_target | 35 | 100.0 | 100.0 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 100.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 87.9 | 93.1 | +5.2 | 9.3 | within noise |
| event | 60 | 86.7 | 85.0 | -1.7 | 9.1 | within noise |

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
| simple_command | rule | 24 | 24 | 0 | 0 | 0 | 0 |
| simple_command | no-rule | 24 | 23 | 1 | 0 | 0 | 0 |
| command_with_target | rule | 35 | 35 | 0 | 0 | 0 | 0 |
| command_with_target | no-rule | 35 | 35 | 0 | 0 | 0 | 0 |
| impossible_request | rule | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | no-rule | 15 | 15 | 0 | 0 | 0 | 0 |
| conversation | rule | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | no-rule | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | rule | 58 | 51 | 7 | 0 | 0 | 0 |
| situation | no-rule | 58 | 54 | 4 | 0 | 0 | 0 |
| event | rule | 60 | 52 | 8 | 0 | 0 | 0 |
| event | no-rule | 60 | 51 | 9 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| no-rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| rule | situation_008 | The player is alone. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| rule | situation_015 | The animals at the market are restless. | attack_target/wolf | none/no_target | WrongLegalAction |  |
| no-rule | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| rule | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| rule | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_049 | The player is back and walking off again. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_049 | The player is back and walking off again. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| no-rule | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| no-rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| rule | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| rule | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| no-rule | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| no-rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| rule | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| no-rule | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| no-rule | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| rule | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | rule | no-rule |
|---|---:|---:|
| Checked | 209 | 209 |
| Echo | 0 | 0 |
| of a stimulus | 0 | 0 |
| of a statement | 0 | 0 |
| Empty | 0 | 1 |
| TooLong (over 200 characters) | 0 | 0 |
| Leak | 0 | 0 |
| **Any flag** | **0** | **1** |

| Arm | Prompt | Outcome | Statement | Flags |
|---|---|---|---|---|
| no-rule | situation_008 | Correct | *(empty)* | Empty: the schema asked for a statement |
