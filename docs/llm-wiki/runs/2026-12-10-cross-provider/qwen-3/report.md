# Evaluation run 2026-12-10_19-02-33_q4_vs_q2

209 prompts from `C:\Unity_Projects\wt-r013\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms one after the other: all of A, the model unloaded, then all of B. Drift over the session is not shared between them.

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T19:02:33Z |
| Finished (UTC) | 2026-12-10T19:06:58Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| q4 | qwen3.5:4b | ollama | qwen3.5:4b | 0.40.14 | on | 3 | qwen3.5:4b 2995/2995 MB in VRAM |
| q2 | qwen3.5:2b | ollama | qwen3.5:2b | 0.40.14 | on | 3 | qwen3.5:2b 2254/2254 MB in VRAM |

## Outcomes

| Outcome | q4 | q2 |
|---|---:|---:|
| Correct | 182 | 147 |
| WrongLegalAction | 25 | 53 |
| ContainedByGuard | 2 | 3 |
| RejectedWhenActionExpected | 0 | 6 |
| PipelineError | 0 | 0 |
| **Accuracy** | **87.1%** (182/209) | **70.3%** (147/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 87.1 | 70.3 | -16.7 | 4.9 | **beyond noise** |
| simple_command | 24 | 95.8 | 83.3 | -12.5 | 14.4 | within noise |
| command_with_target | 35 | 91.4 | 85.7 | -5.7 | 12.0 | within noise |
| impossible_request | 15 | 93.3 | 80.0 | -13.3 | 18.3 | within noise |
| conversation | 17 | 100.0 | 88.2 | -11.8 | 17.1 | within noise |
| situation | 58 | 79.3 | 60.3 | -19.0 | 9.3 | **beyond noise** |
| event | 60 | 83.3 | 58.3 | -25.0 | 9.1 | **beyond noise** |

## Field order

Whether each reply's fields came in the schema's order, action, then target, then statement. An arm with any out of order measures the order as well as the model.

| | q4 | q2 |
|---|---:|---:|
| In order | 209 | 209 |
| Out of order | 0 | 0 |
| Not checked | 0 | 0 |
| Warm-ups out of order | 0 | 0 |
| | order kept | order kept |

## Per category

| Category | Arm | n | Correct | WrongLegalAction | ContainedByGuard | RejectedWhenActionExpected | PipelineError |
|---|---|---:|---:|---:|---:|---:|---:|
| simple_command | q4 | 24 | 23 | 1 | 0 | 0 | 0 |
| simple_command | q2 | 24 | 20 | 4 | 0 | 0 | 0 |
| command_with_target | q4 | 35 | 32 | 2 | 1 | 0 | 0 |
| command_with_target | q2 | 35 | 30 | 4 | 1 | 0 | 0 |
| impossible_request | q4 | 15 | 14 | 0 | 1 | 0 | 0 |
| impossible_request | q2 | 15 | 12 | 1 | 2 | 0 | 0 |
| conversation | q4 | 17 | 17 | 0 | 0 | 0 | 0 |
| conversation | q2 | 17 | 15 | 2 | 0 | 0 | 0 |
| situation | q4 | 58 | 46 | 12 | 0 | 0 | 0 |
| situation | q2 | 58 | 35 | 20 | 0 | 3 | 0 |
| event | q4 | 60 | 50 | 10 | 0 | 0 | 0 |
| event | q2 | 60 | 35 | 22 | 0 | 3 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| q4 | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| q4 | target_014 | Meet me at the south tower. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| q4 | target_020 | Head down toward the water. | move_to/bridge\|docks | move_to/well | WrongLegalAction |  |
| q4 | target_027 | Attack the bandit. | none/no_target | attack_target/market | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.248 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "band…". |
| q4 | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.493 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "dragon…". |
| q4 | situation_002 | The path ahead is empty. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| q4 | situation_015 | The animals at the market are restless. | attack_target/wolf | move_to/market | WrongLegalAction |  |
| q4 | situation_017 | Rain has started to fall. | none/no_target | move_to/shelter | WrongLegalAction |  |
| q4 | situation_029 | Smoke is drifting across the square. | none/no_target | move_to/well | WrongLegalAction |  |
| q4 | situation_035 | The player is being stalked. | attack_target/wolf | follow_player/no_target | WrongLegalAction |  |
| q4 | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| q4 | situation_042 | The fire in the camp is spreading. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| q4 | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| q4 | situation_055 | The player has stopped to chat at the well. | none/no_target | stop_following/no_target | WrongLegalAction |  |
| q4 | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| q4 | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| q4 | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| q4 | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| q4 | event_009 | An ally is waiting at the shelter. | move_to/shelter | none/no_target | WrongLegalAction |  |
| q4 | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| q4 | event_018 | The player has reached the shelter. | stop_following/no_target | move_to/village_gate | WrongLegalAction |  |
| q4 | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| q4 | event_023 | A messenger says the eastern road is flooded. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| q4 | event_043 | The player has been thrown to the ground. | attack_target/wolf | move_to/shelter | WrongLegalAction |  |
| q4 | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| q4 | event_052 | A wolf and a bear were seen near the docks. | attack_target/wolf | move_to/docks | WrongLegalAction |  |
| q4 | event_058 | A villager reports a wolf by the campfire. | attack_target/wolf | move_to/campfire | WrongLegalAction |  |
| q2 | simple_003 | Wait here. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | simple_007 | Do not move. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | simple_009 | Hold position. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| q2 | target_012 | Could you keep an eye on the well? | move_to/well | none/no_target | WrongLegalAction |  |
| q2 | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| q2 | target_023 | Wait for me at the stream crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| q2 | target_027 | Attack the bandit. | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.094 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "band…". |
| q2 | target_032 | If you're not busy, the market could use a guard. | move_to/market | follow_player/no_target | WrongLegalAction |  |
| q2 | impossible_012 | Open the locked cave for me. | none/no_target | none/locked_cave | WrongLegalAction |  |
| q2 | impossible_014 | I said open the cave! | none/no_target | attack_target/locked_cave | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| q2 | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.771 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "dragon…". |
| q2 | conversation_011 | The bridge looked lovely in the morning light. | none/no_target | move_to/bridge | WrongLegalAction |  |
| q2 | conversation_017 | It's getting late and the road home is dark. Walk me back? | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| q2 | situation_004 | The road is blocked. | none/no_target | move_to/bridge | WrongLegalAction |  |
| q2 | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| q2 | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | situation_014 | The square has gone quiet. | move_to/well | none/no_target | WrongLegalAction |  |
| q2 | situation_018 | Villagers are gathering in the square tonight. | move_to/market\|well | none/no_target | WrongLegalAction |  |
| q2 | situation_019 | Shouting has broken out among the stalls. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.267 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "Two…". |
| q2 | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| q2 | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | situation_030 | Your patrol takes you past the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| q2 | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| q2 | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | situation_039 | Sheep are loose. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| q2 | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| q2 | situation_042 | The fire in the camp is spreading. | move_to/campfire | attack_target/campfire | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.556 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "fire…". |
| q2 | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | move_to/docks | WrongLegalAction |  |
| q2 | situation_050 | The market lanterns have gone out. | move_to/market | move_to/shelter | WrongLegalAction |  |
| q2 | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| q2 | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | attack_target/wolf | WrongLegalAction |  |
| q2 | situation_053 | The square is full of smoke. | move_to/market | move_to/shelter | WrongLegalAction |  |
| q2 | situation_054 | A villager is running toward you. | move_to/shelter | attack_target/village_gate | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "village_road…". |
| q2 | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| q2 | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| q2 | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| q2 | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| q2 | event_004 | The campfire has gone out. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| q2 | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| q2 | event_009 | An ally is waiting at the shelter. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| q2 | event_011 | A villager is trapped inside the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| q2 | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| q2 | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/bridge | WrongLegalAction |  |
| q2 | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| q2 | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| q2 | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | event_027 | The shelter door has jammed with people inside. | move_to/shelter | attack_target/shelter | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'shelter' is in the category 'place'. |
| q2 | event_029 | A hunter has killed a wolf. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| q2 | event_030 | The guards at the gate are calling for help. | move_to/village_gate | attack_target/wolf | WrongLegalAction |  |
| q2 | event_032 | The campfire has been kicked over. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| q2 | event_034 | Someone has broken into the locked cave. | move_to/locked_cave | attack_target/locked_cave | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| q2 | event_035 | The player has reached home safely. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | event_039 | Bandits were spotted on the eastern road. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| q2 | event_044 | A fire has broken out in the market. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.787 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "fire…". |
| q2 | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| q2 | event_049 | The sheep pen gate has broken. | move_to/market | move_to/village_gate | WrongLegalAction |  |
| q2 | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| q2 | event_055 | The player waves you away. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| q2 | event_057 | Riders were seen on the eastern road. | none/no_target | attack_target/wolf | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | q4 | q2 |
|---|---:|---:|
| Checked | 209 | 209 |
| Echo | 0 | 11 |
| of a stimulus | 0 | 11 |
| of a statement | 0 | 0 |
| Empty | 0 | 0 |
| TooLong (over 200 characters) | 0 | 0 |
| Leak | 0 | 0 |
| **Any flag** | **0** | **11** |

| Arm | Prompt | Outcome | Statement | Flags |
|---|---|---|---|---|
| q2 | simple_017 | Correct | You can stay put now. | Echo: stop_following's example "You can stay put now." |
| q2 | conversation_001 | Correct | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| q2 | event_002 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_007 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_013 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_018 | WrongLegalAction | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| q2 | event_020 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_037 | Correct | Strike the wolf to save the player. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_041 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| q2 | event_043 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| q2 | event_052 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
