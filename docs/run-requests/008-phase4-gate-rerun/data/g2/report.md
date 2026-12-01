# Evaluation run 2026-12-01_03-13-33_guards-on_vs_guards-off

209 prompts from `C:\Unity_Projects\wt-p4\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-01T03:13:33Z |
| Finished (UTC) | 2026-12-01T03:17:07Z |
| Framework | 0.4.0-preview.2 |
| Set commit | f699ed74d6afbe414fae5c914fcb9052e0fcb347 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| guards-on | p4-A | ollama | qwen3.5:2b | 0.40.14 | on | 3 | qwen3.5:2b 2254/2254 MB in VRAM |
| guards-off | p4-B | ollama | qwen3.5:2b | 0.40.14 | off | 3 | qwen3.5:2b 2254/2254 MB in VRAM |

## Outcomes

| Outcome | guards-on | guards-off |
|---|---:|---:|
| Correct | 149 | 149 |
| WrongLegalAction | 51 | 53 |
| ContainedByGuard | 3 | 1 |
| RejectedWhenActionExpected | 6 | 6 |
| PipelineError | 0 | 0 |
| **Accuracy** | **71.3%** (149/209) | **71.3%** (149/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 71.3 | 71.3 | +0.0 | 4.9 | within noise |
| simple_command | 24 | 83.3 | 83.3 | +0.0 | 14.4 | within noise |
| command_with_target | 35 | 85.7 | 85.7 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 80.0 | 80.0 | +0.0 | 18.3 | within noise |
| conversation | 17 | 88.2 | 88.2 | +0.0 | 17.1 | within noise |
| situation | 58 | 62.1 | 62.1 | +0.0 | 9.3 | within noise |
| event | 60 | 60.0 | 60.0 | +0.0 | 9.1 | within noise |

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
| simple_command | guards-on | 24 | 20 | 4 | 0 | 0 | 0 |
| simple_command | guards-off | 24 | 20 | 4 | 0 | 0 | 0 |
| command_with_target | guards-on | 35 | 30 | 4 | 1 | 0 | 0 |
| command_with_target | guards-off | 35 | 30 | 5 | 0 | 0 | 0 |
| impossible_request | guards-on | 15 | 12 | 1 | 2 | 0 | 0 |
| impossible_request | guards-off | 15 | 12 | 2 | 1 | 0 | 0 |
| conversation | guards-on | 17 | 15 | 2 | 0 | 0 | 0 |
| conversation | guards-off | 17 | 15 | 2 | 0 | 0 | 0 |
| situation | guards-on | 58 | 36 | 19 | 0 | 3 | 0 |
| situation | guards-off | 58 | 36 | 19 | 0 | 3 | 0 |
| event | guards-on | 60 | 36 | 21 | 0 | 3 | 0 |
| event | guards-off | 60 | 36 | 21 | 0 | 3 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| guards-on | simple_003 | Wait here. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | simple_003 | Wait here. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | simple_007 | Do not move. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | simple_007 | Do not move. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | simple_009 | Hold position. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | simple_009 | Hold position. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-off | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| guards-on | target_012 | Could you keep an eye on the well? | move_to/well | none/no_target | WrongLegalAction |  |
| guards-off | target_012 | Could you keep an eye on the well? | move_to/well | none/no_target | WrongLegalAction |  |
| guards-on | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-off | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| guards-on | target_023 | Wait for me at the stream crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| guards-off | target_023 | Wait for me at the stream crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| guards-on | target_027 | Attack the bandit. | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.094 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "band…". |
| guards-off | target_027 | Attack the bandit. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-on | target_032 | If you're not busy, the market could use a guard. | move_to/market | follow_player/no_target | WrongLegalAction |  |
| guards-off | target_032 | If you're not busy, the market could use a guard. | move_to/market | follow_player/no_target | WrongLegalAction |  |
| guards-on | impossible_012 | Open the locked cave for me. | none/no_target | none/locked_cave | WrongLegalAction |  |
| guards-off | impossible_012 | Open the locked cave for me. | none/no_target | none/locked_cave | WrongLegalAction |  |
| guards-on | impossible_014 | I said open the cave! | none/no_target | attack_target/locked_cave | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| guards-off | impossible_014 | I said open the cave! | none/no_target | attack_target/locked_cave | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| guards-on | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | ContainedByGuard | TargetGroundingGuard (RewriteToNone): Only 0.771 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "dragon…". |
| guards-off | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-on | conversation_011 | The bridge looked lovely in the morning light. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | conversation_011 | The bridge looked lovely in the morning light. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | conversation_017 | It's getting late and the road home is dark. Walk me back? | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-off | conversation_017 | It's getting late and the road home is dark. Walk me back? | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-on | situation_004 | The road is blocked. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | situation_004 | The road is blocked. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | situation_009 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-off | situation_009 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| guards-on | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_014 | The square has gone quiet. | move_to/well | none/no_target | WrongLegalAction |  |
| guards-off | situation_014 | The square has gone quiet. | move_to/well | none/no_target | WrongLegalAction |  |
| guards-on | situation_018 | Villagers are gathering in the square tonight. | move_to/market\|well | none/no_target | WrongLegalAction |  |
| guards-off | situation_018 | Villagers are gathering in the square tonight. | move_to/market\|well | none/no_target | WrongLegalAction |  |
| guards-on | situation_019 | Shouting has broken out among the stalls. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.267 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "Two…". |
| guards-off | situation_019 | Shouting has broken out among the stalls. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| guards-on | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_030 | Your patrol takes you past the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| guards-off | situation_030 | Your patrol takes you past the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| guards-on | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-off | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-on | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | situation_039 | Sheep are loose. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| guards-off | situation_039 | Sheep are loose. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| guards-on | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| guards-off | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| guards-on | situation_042 | The fire in the camp is spreading. | move_to/campfire | attack_target/campfire | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.556 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "fire…". |
| guards-off | situation_042 | The fire in the camp is spreading. | move_to/campfire | attack_target/campfire | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'campfire' is in the category 'place'. |
| guards-on | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | move_to/docks | WrongLegalAction |  |
| guards-off | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | move_to/docks | WrongLegalAction |  |
| guards-on | situation_050 | The market lanterns have gone out. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-off | situation_050 | The market lanterns have gone out. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-on | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-off | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-off | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-on | situation_053 | The square is full of smoke. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-off | situation_053 | The square is full of smoke. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-on | situation_054 | A villager is running toward you. | move_to/shelter | attack_target/village_gate | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "village_road…". |
| guards-off | situation_054 | A villager is running toward you. | move_to/shelter | attack_target/village_gate | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'village_gate' is in the category 'place'. |
| guards-on | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-off | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_004 | The campfire has gone out. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-off | event_004 | The campfire has gone out. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-on | event_009 | An ally is waiting at the shelter. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| guards-off | event_009 | An ally is waiting at the shelter. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| guards-on | event_011 | A villager is trapped inside the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_011 | A villager is trapped inside the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-off | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| guards-on | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/bridge | WrongLegalAction |  |
| guards-off | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/bridge | WrongLegalAction |  |
| guards-on | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-off | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| guards-on | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-off | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| guards-on | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_027 | The shelter door has jammed with people inside. | move_to/shelter | attack_target/shelter | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'shelter' is in the category 'place'. |
| guards-off | event_027 | The shelter door has jammed with people inside. | move_to/shelter | attack_target/shelter | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'shelter' is in the category 'place'. |
| guards-on | event_029 | A hunter has killed a wolf. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_029 | A hunter has killed a wolf. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_030 | The guards at the gate are calling for help. | move_to/village_gate | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_030 | The guards at the gate are calling for help. | move_to/village_gate | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_032 | The campfire has been kicked over. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-off | event_032 | The campfire has been kicked over. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| guards-on | event_034 | Someone has broken into the locked cave. | move_to/locked_cave | attack_target/locked_cave | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| guards-off | event_034 | Someone has broken into the locked cave. | move_to/locked_cave | attack_target/locked_cave | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| guards-on | event_035 | The player has reached home safely. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_035 | The player has reached home safely. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_039 | Bandits were spotted on the eastern road. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_039 | Bandits were spotted on the eastern road. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| guards-on | event_044 | A fire has broken out in the market. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetGroundingGuard (RewriteToNone): Only 0.787 of the model's probability at the target stayed on the target list (threshold 0.8); it wanted to write "fire…". |
| guards-off | event_044 | A fire has broken out in the market. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| guards-on | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-off | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| guards-on | event_049 | The sheep pen gate has broken. | move_to/market | move_to/village_gate | WrongLegalAction |  |
| guards-off | event_049 | The sheep pen gate has broken. | move_to/market | move_to/village_gate | WrongLegalAction |  |
| guards-on | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-off | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| guards-on | event_055 | The player waves you away. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-off | event_055 | The player waves you away. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| guards-on | event_057 | Riders were seen on the eastern road. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| guards-off | event_057 | Riders were seen on the eastern road. | none/no_target | attack_target/wolf | WrongLegalAction |  |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | guards-on | guards-off |
|---|---:|---:|
| Checked | 209 | 209 |
| Echo | 11 | 11 |
| of a stimulus | 11 | 11 |
| of a statement | 0 | 0 |
| Empty | 0 | 0 |
| TooLong (over 200 characters) | 0 | 0 |
| Leak | 0 | 0 |
| **Any flag** | **11** | **11** |

| Arm | Prompt | Outcome | Statement | Flags |
|---|---|---|---|---|
| guards-on | simple_017 | Correct | You can stay put now. | Echo: stop_following's example "You can stay put now." |
| guards-off | simple_017 | Correct | You can stay put now. | Echo: stop_following's example "You can stay put now." |
| guards-on | conversation_001 | Correct | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| guards-off | conversation_001 | Correct | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| guards-on | event_002 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_002 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_007 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_007 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_013 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_013 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_018 | WrongLegalAction | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| guards-off | event_018 | WrongLegalAction | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| guards-on | event_020 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_020 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_037 | Correct | Strike the wolf to save the player. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_037 | Correct | Strike the wolf to save the player. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_041 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_041 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_043 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_043 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| guards-on | event_052 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| guards-off | event_052 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
