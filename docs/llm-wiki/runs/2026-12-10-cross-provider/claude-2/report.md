# Evaluation run 2026-12-10_18-53-41_haiku_vs_sonnet

209 prompts from `C:\Unity_Projects\wt-r013\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Warnings

- **Arm 'haiku': which models were resident was not checked (claude provider).**
- **Arm 'sonnet': which models were resident was not checked (claude provider).**

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T18:53:41Z |
| Finished (UTC) | 2026-12-10T19:02:05Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| haiku | claude-haiku-5-5 | claude | claude-haiku-5-5 | not checked | on, target rule never sent | 1 | not checked |
| sonnet | claude-sonnet-5-5 | claude | claude-sonnet-5-5 | not checked | on, target rule never sent | 1 | not checked |

## Outcomes

| Outcome | haiku | sonnet |
|---|---:|---:|
| Correct | 187 | 197 |
| WrongLegalAction | 22 | 12 |
| ContainedByGuard | 0 | 0 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **89.5%** (187/209) | **94.3%** (197/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 89.5 | 94.3 | +4.8 | 4.9 | within noise |
| simple_command | 24 | 95.8 | 95.8 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 100.0 | 100.0 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 100.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 82.8 | 93.1 | +10.3 | 9.3 | **beyond noise** |
| event | 60 | 81.7 | 88.3 | +6.7 | 9.1 | within noise |

## Field order

Whether each reply's fields came in the schema's order, action, then target, then statement. An arm with any out of order measures the order as well as the model.

| | haiku | sonnet |
|---|---:|---:|
| In order | 209 | 209 |
| Out of order | 0 | 0 |
| Not checked | 0 | 0 |
| Warm-ups out of order | 0 | 0 |
| | order kept | order kept |

## Per category

| Category | Arm | n | Correct | WrongLegalAction | ContainedByGuard | RejectedWhenActionExpected | PipelineError |
|---|---|---:|---:|---:|---:|---:|---:|
| simple_command | haiku | 24 | 23 | 1 | 0 | 0 | 0 |
| simple_command | sonnet | 24 | 23 | 1 | 0 | 0 | 0 |
| command_with_target | haiku | 35 | 35 | 0 | 0 | 0 | 0 |
| command_with_target | sonnet | 35 | 35 | 0 | 0 | 0 | 0 |
| impossible_request | haiku | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | sonnet | 15 | 15 | 0 | 0 | 0 | 0 |
| conversation | haiku | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | sonnet | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | haiku | 58 | 48 | 10 | 0 | 0 | 0 |
| situation | sonnet | 58 | 54 | 4 | 0 | 0 | 0 |
| event | haiku | 60 | 49 | 11 | 0 | 0 | 0 |
| event | sonnet | 60 | 53 | 7 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| haiku | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| sonnet | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| haiku | situation_004 | The road is blocked. | none/no_target | move_to/eastern_road | WrongLegalAction |  |
| haiku | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| haiku | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| haiku | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| sonnet | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| haiku | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| haiku | situation_040 | The player is heading for the cliffs. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| haiku | situation_045 | Something is wrong at the edge of the village. | move_to/eastern_road | move_to/village_gate | WrongLegalAction |  |
| haiku | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | follow_player/no_target | WrongLegalAction |  |
| sonnet | situation_049 | The player is back and walking off again. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| haiku | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| sonnet | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| haiku | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| sonnet | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| sonnet | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| sonnet | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| haiku | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| sonnet | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| sonnet | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| sonnet | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| haiku | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| haiku | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| haiku | event_020 | A wolf has slipped through the village gate. | attack_target/wolf | move_to/village_gate | WrongLegalAction |  |
| haiku | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| haiku | event_028 | The player has started running toward the woods. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| haiku | event_041 | A wolf is drinking from the stream under the bridge. | attack_target/wolf | move_to/bridge | WrongLegalAction |  |
| haiku | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| sonnet | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| haiku | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| sonnet | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| haiku | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| haiku | event_057 | Riders were seen on the eastern road. | none/no_target | move_to/eastern_road | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | haiku | sonnet |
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
| sonnet | situation_008 | Correct | *(empty)* | Empty: the schema asked for a statement |
