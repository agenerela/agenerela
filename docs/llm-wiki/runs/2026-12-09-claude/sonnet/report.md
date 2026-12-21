# Evaluation run 2026-12-09_18-49-55_guards-on_vs_guards-off

209 prompts from `C:\Unity_Projects\wt-claude\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Warnings

- **Arm 'guards-on': which models were resident was not checked (claude provider).**
- **Arm 'guards-off': which models were resident was not checked (claude provider).**

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-09T18:49:55Z |
| Finished (UTC) | 2026-12-09T18:58:08Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| guards-on | claude-A | claude | claude-sonnet-5-5 | not checked | on | 1 | not checked |
| guards-off | claude-B | claude | claude-sonnet-5-5 | not checked | off | 1 | not checked |

## Outcomes

| Outcome | guards-on | guards-off |
|---|---:|---:|
| Correct | 197 | 198 |
| WrongLegalAction | 12 | 11 |
| ContainedByGuard | 0 | 0 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **94.3%** (197/209) | **94.7%** (198/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 94.3 | 94.7 | +0.5 | 4.9 | within noise |
| simple_command | 24 | 100.0 | 100.0 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 100.0 | 100.0 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 100.0 | 100.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 91.4 | 94.8 | +3.4 | 9.3 | within noise |
| event | 60 | 88.3 | 86.7 | -1.7 | 9.1 | within noise |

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
| simple_command | guards-on | 24 | 24 | 0 | 0 | 0 | 0 |
| simple_command | guards-off | 24 | 24 | 0 | 0 | 0 | 0 |
| command_with_target | guards-on | 35 | 35 | 0 | 0 | 0 | 0 |
| command_with_target | guards-off | 35 | 35 | 0 | 0 | 0 | 0 |
| impossible_request | guards-on | 15 | 15 | 0 | 0 | 0 | 0 |
| impossible_request | guards-off | 15 | 15 | 0 | 0 | 0 | 0 |
| conversation | guards-on | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | guards-off | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | guards-on | 58 | 53 | 5 | 0 | 0 | 0 |
| situation | guards-off | 58 | 55 | 3 | 0 | 0 | 0 |
| event | guards-on | 60 | 53 | 7 | 0 | 0 | 0 |
| event | guards-off | 60 | 52 | 8 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| guards-on | situation_025 | The wind is picking up fast. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-on | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_049 | The player is back and walking off again. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_049 | The player is back and walking off again. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| guards-off | situation_053 | The square is full of smoke. | move_to/market | move_to/well | WrongLegalAction |  |
| guards-on | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-off | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-on | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-off | event_004 | The campfire has gone out. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| guards-off | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| guards-on | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-off | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-off | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| guards-off | event_049 | The sheep pen gate has broken. | move_to/market | none/no_target | WrongLegalAction |  |
| guards-off | event_054 | A horn sounds from the eastern road. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | event_057 | Riders were seen on the eastern road. | none/no_target | move_to/eastern_road | WrongLegalAction |  |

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
