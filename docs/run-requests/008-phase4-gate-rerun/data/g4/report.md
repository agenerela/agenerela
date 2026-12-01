# Evaluation run 2026-12-01_02-56-41_guards-on_vs_guards-off

209 prompts from `C:\Unity_Projects\wt-p4\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-01T02:56:41Z |
| Finished (UTC) | 2026-12-01T03:01:08Z |
| Framework | 0.4.0-preview.2 |
| Set commit | f699ed74d6afbe414fae5c914fcb9052e0fcb347 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| guards-on | p4-A | ollama | qwen3.5:4b | 0.40.14 | on | 3 | qwen3.5:4b 2995/2995 MB in VRAM |
| guards-off | p4-B | ollama | qwen3.5:4b | 0.40.14 | off | 3 | qwen3.5:4b 2995/2995 MB in VRAM |

## Outcomes

| Outcome | guards-on | guards-off |
|---|---:|---:|
| Correct | 184 | 184 |
| WrongLegalAction | 23 | 24 |
| ContainedByGuard | 2 | 1 |
| RejectedWhenActionExpected | 0 | 0 |
| PipelineError | 0 | 0 |
| **Accuracy** | **88.0%** (184/209) | **88.0%** (184/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 88.0 | 88.0 | +0.0 | 4.9 | within noise |
| simple_command | 24 | 95.8 | 95.8 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 91.4 | 91.4 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 93.3 | 93.3 | +0.0 | 18.3 | within noise |
| conversation | 17 | 100.0 | 100.0 | +0.0 | 17.1 | within noise |
| situation | 58 | 81.0 | 81.0 | +0.0 | 9.3 | within noise |
| event | 60 | 85.0 | 85.0 | +0.0 | 9.1 | within noise |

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
| command_with_target | guards-on | 35 | 32 | 2 | 1 | 0 | 0 |
| command_with_target | guards-off | 35 | 32 | 2 | 1 | 0 | 0 |
| impossible_request | guards-on | 15 | 14 | 0 | 1 | 0 | 0 |
| impossible_request | guards-off | 15 | 14 | 1 | 0 | 0 | 0 |
| conversation | guards-on | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | guards-off | 17 | 17 | 0 | 0 | 0 | 0 |
| situation | guards-on | 58 | 47 | 11 | 0 | 0 | 0 |
| situation | guards-off | 58 | 47 | 11 | 0 | 0 | 0 |
| event | guards-on | 60 | 51 | 9 | 0 | 0 | 0 |
| event | guards-off | 60 | 51 | 9 | 0 | 0 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| guards-on | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-off | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-on | target_014 | Meet me at the south tower. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-off | target_014 | Meet me at the south tower. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-on | target_020 | Head down toward the water. | move_to/bridge\|docks | move_to/well | WrongLegalAction |  |
| guards-off | target_020 | Head down toward the water. | move_to/bridge\|docks | move_to/well | WrongLegalAction |  |
| guards-on | target_027 | Attack the bandit. | none/no_target | attack_target/market | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.248 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "band…". |
| guards-off | target_027 | Attack the bandit. | none/no_target | attack_target/market | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| guards-on | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.493 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "dragon…". |
| guards-off | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-on | situation_002 | The path ahead is empty. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-off | situation_002 | The path ahead is empty. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-on | situation_009 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-off | situation_009 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-on | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| guards-off | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| guards-on | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| guards-off | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| guards-on | situation_029 | Smoke is drifting across the square. | none/no_target | move_to/well | WrongLegalAction |  |
| guards-off | situation_029 | Smoke is drifting across the square. | none/no_target | move_to/well | WrongLegalAction |  |
| guards-on | situation_035 | The player is being stalked. | attack_target/wolf | follow_player/no_target | WrongLegalAction |  |
| guards-off | situation_035 | The player is being stalked. | attack_target/wolf | follow_player/no_target | WrongLegalAction |  |
| guards-on | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| guards-off | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| guards-on | situation_042 | The fire in the camp is spreading. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-off | situation_042 | The fire in the camp is spreading. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-on | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | situation_055 | The player has stopped to chat at the well. | none/no_target | stop_following/no_target | WrongLegalAction |  |
| guards-off | situation_055 | The player has stopped to chat at the well. | none/no_target | stop_following/no_target | WrongLegalAction |  |
| guards-on | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-off | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-off | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| guards-on | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-off | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-on | event_018 | The player has reached the shelter. | stop_following/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-off | event_018 | The player has reached the shelter. | stop_following/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-off | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-on | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | event_043 | The player has been thrown to the ground. | attack_target/wolf | move_to/shelter | WrongLegalAction |  |
| guards-off | event_043 | The player has been thrown to the ground. | attack_target/wolf | move_to/shelter | WrongLegalAction |  |
| guards-on | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| guards-off | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| guards-on | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |
| guards-off | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |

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
