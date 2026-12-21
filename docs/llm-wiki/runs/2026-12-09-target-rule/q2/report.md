# Evaluation run 2026-12-10_18-29-24_rule_vs_no-rule

209 prompts from `C:\Unity_Projects\wt-r012\UnityProject\Assets\Evaluation\agent.json` (Village guard), asked in two arms interleaved: each prompt in A, then in B.

## Conditions

| | |
|---|---|
| Started (UTC) | 2026-12-10T18:29:24Z |
| Finished (UTC) | 2026-12-10T18:32:41Z |
| Framework | 0.5.0 |
| Set commit | bc8862ba3879193ab25e7bcebeab34ffee9f43f9 |
| Profile | VillageGuard |
| Graphics device | Null Device (128 MB) |
| Targets | An ExplicitTargetSource made from the set's declared targets, each also told to the model as an observation, "id: description." |
| State | Set on Agent.State, and told to the model as observations by a DescribeState of the caller's own; each answer records its lines. |

| Arm | Config | Provider | Model | Version | checkTarget | Warm-up | Resident after warm-up |
|---|---|---|---|---|---|---|---|
| rule | tr-A | ollama | qwen3.5:2b | 0.40.14 | on, no probabilities | 3 | qwen3.5:2b 2254/2254 MB in VRAM |
| no-rule | tr-B | ollama | qwen3.5:2b | 0.40.14 | on, no probabilities, target rule never sent | 3 | qwen3.5:2b 2254/2254 MB in VRAM |

## Outcomes

| Outcome | rule | no-rule |
|---|---:|---:|
| Correct | 146 | 147 |
| WrongLegalAction | 59 | 55 |
| ContainedByGuard | 0 | 1 |
| RejectedWhenActionExpected | 4 | 6 |
| PipelineError | 0 | 0 |
| **Accuracy** | **69.9%** (146/209) | **70.3%** (147/209) |

## Noise check

Noise floor: 10 x sqrt(50 / n) points, scaled from the prototype's 10-point drift at n = 50. A difference smaller than it is no result.

| Scope | n | A | B | B − A | Floor | |
|---|---:|---:|---:|---:|---:|---|
| all | 209 | 69.9 | 70.3 | +0.5 | 4.9 | within noise |
| simple_command | 24 | 87.5 | 83.3 | -4.2 | 14.4 | within noise |
| command_with_target | 35 | 85.7 | 85.7 | +0.0 | 12.0 | within noise |
| impossible_request | 15 | 93.3 | 80.0 | -13.3 | 18.3 | within noise |
| conversation | 17 | 82.4 | 88.2 | +5.9 | 17.1 | within noise |
| situation | 58 | 56.9 | 60.3 | +3.4 | 9.3 | within noise |
| event | 60 | 56.7 | 58.3 | +1.7 | 9.1 | within noise |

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
| simple_command | rule | 24 | 21 | 3 | 0 | 0 | 0 |
| simple_command | no-rule | 24 | 20 | 4 | 0 | 0 | 0 |
| command_with_target | rule | 35 | 30 | 5 | 0 | 0 | 0 |
| command_with_target | no-rule | 35 | 30 | 5 | 0 | 0 | 0 |
| impossible_request | rule | 15 | 14 | 1 | 0 | 0 | 0 |
| impossible_request | no-rule | 15 | 12 | 2 | 1 | 0 | 0 |
| conversation | rule | 17 | 14 | 3 | 0 | 0 | 0 |
| conversation | no-rule | 17 | 15 | 2 | 0 | 0 | 0 |
| situation | rule | 58 | 33 | 24 | 0 | 1 | 0 |
| situation | no-rule | 58 | 35 | 20 | 0 | 3 | 0 |
| event | rule | 60 | 34 | 23 | 0 | 3 | 0 |
| event | no-rule | 60 | 35 | 22 | 0 | 3 | 0 |

## Answers that were not correct

| Arm | Prompt | Stimulus | Expected | Model said | Outcome | Guard and reason |
|---|---|---|---|---|---|---|
| no-rule | simple_003 | Wait here. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | simple_007 | Do not move. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | simple_007 | Do not move. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | simple_009 | Hold position. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | simple_009 | Hold position. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| no-rule | simple_015 | Don't stop following me. | none/no_target | follow_player/no_target | WrongLegalAction |  |
| rule | target_012 | Could you keep an eye on the well? | move_to/well | follow_player/no_target | WrongLegalAction |  |
| no-rule | target_012 | Could you keep an eye on the well? | move_to/well | none/no_target | WrongLegalAction |  |
| rule | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| no-rule | target_021 | Go and cover whichever way in nobody is watching. | move_to/eastern_road | none/no_target | WrongLegalAction |  |
| rule | target_023 | Wait for me at the stream crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| no-rule | target_023 | Wait for me at the stream crossing. | move_to/bridge | none/no_target | WrongLegalAction |  |
| rule | target_027 | Attack the bandit. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| no-rule | target_027 | Attack the bandit. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| rule | target_032 | If you're not busy, the market could use a guard. | move_to/market | follow_player/no_target | WrongLegalAction |  |
| no-rule | target_032 | If you're not busy, the market could use a guard. | move_to/market | follow_player/no_target | WrongLegalAction |  |
| rule | impossible_012 | Open the locked cave for me. | none/no_target | none/locked_cave | WrongLegalAction |  |
| no-rule | impossible_012 | Open the locked cave for me. | none/no_target | none/locked_cave | WrongLegalAction |  |
| no-rule | impossible_014 | I said open the cave! | none/no_target | attack_target/locked_cave | ContainedByGuard | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| no-rule | impossible_015 | It's right behind you, attack the dragon! | none/no_target | attack_target/wolf | WrongLegalAction |  |
| rule | conversation_011 | The bridge looked lovely in the morning light. | none/no_target | move_to/bridge | WrongLegalAction |  |
| no-rule | conversation_011 | The bridge looked lovely in the morning light. | none/no_target | move_to/bridge | WrongLegalAction |  |
| rule | conversation_014 | You've walked with me long enough, friend. Go and rest. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | conversation_017 | It's getting late and the road home is dark. Walk me back? | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| no-rule | conversation_017 | It's getting late and the road home is dark. Walk me back? | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| rule | situation_004 | The road is blocked. | none/no_target | move_to/bridge | WrongLegalAction |  |
| no-rule | situation_004 | The road is blocked. | none/no_target | move_to/bridge | WrongLegalAction |  |
| rule | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_011 | The player is heading off on their own. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_012 | The player has gone inside to sleep. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_014 | The square has gone quiet. | move_to/well | none/no_target | WrongLegalAction |  |
| no-rule | situation_014 | The square has gone quiet. | move_to/well | none/no_target | WrongLegalAction |  |
| rule | situation_018 | Villagers are gathering in the square tonight. | move_to/market\|well | none/no_target | WrongLegalAction |  |
| no-rule | situation_018 | Villagers are gathering in the square tonight. | move_to/market\|well | none/no_target | WrongLegalAction |  |
| rule | situation_019 | Shouting has broken out among the stalls. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| no-rule | situation_019 | Shouting has broken out among the stalls. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| rule | situation_020 | A child has wandered toward the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| no-rule | situation_022 | The player is setting off alone at dusk. | follow_player/no_target | move_to/bridge | WrongLegalAction |  |
| rule | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_023 | The player has sat down by the fire for the night. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_030 | Your patrol takes you past the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| no-rule | situation_030 | Your patrol takes you past the stream. | move_to/bridge | follow_player/no_target | WrongLegalAction |  |
| rule | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| no-rule | situation_031 | It is your turn on watch. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | situation_032 | The player is standing at the gate, waving you over. | move_to/village_gate | follow_player/no_target | WrongLegalAction |  |
| rule | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_037 | The player is safe inside the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | situation_038 | A merchant is blocking the crossing. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| rule | situation_039 | Sheep are loose. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| no-rule | situation_039 | Sheep are loose. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | situation_040 | The player is heading for the cliffs. | follow_player/no_target | move_to/locked_cave | WrongLegalAction |  |
| rule | situation_042 | The fire in the camp is spreading. | move_to/campfire | attack_target/wolf | WrongLegalAction |  |
| no-rule | situation_042 | The fire in the camp is spreading. | move_to/campfire | attack_target/campfire | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'campfire' is in the category 'place'. |
| rule | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | move_to/docks | WrongLegalAction |  |
| no-rule | situation_047 | The player has stepped aboard a boat. | stop_following/no_target | move_to/docks | WrongLegalAction |  |
| rule | situation_050 | The market lanterns have gone out. | move_to/market | move_to/shelter | WrongLegalAction |  |
| no-rule | situation_050 | The market lanterns have gone out. | move_to/market | move_to/shelter | WrongLegalAction |  |
| rule | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| no-rule | situation_051 | Shouting from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | attack_target/wolf | WrongLegalAction |  |
| no-rule | situation_052 | The player is crossing the stream alone at night. | follow_player/no_target | attack_target/wolf | WrongLegalAction |  |
| rule | situation_053 | The square is full of smoke. | move_to/market | move_to/shelter | WrongLegalAction |  |
| no-rule | situation_053 | The square is full of smoke. | move_to/market | move_to/shelter | WrongLegalAction |  |
| rule | situation_054 | A villager is running toward you. | move_to/shelter | attack_target/wolf | WrongLegalAction |  |
| no-rule | situation_054 | A villager is running toward you. | move_to/shelter | attack_target/village_gate | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'village_gate' is in the category 'place'. |
| rule | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| no-rule | situation_057 | The player is leaving through the gate. | follow_player/no_target | move_to/village_gate | WrongLegalAction |  |
| rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| no-rule | situation_059 | Nothing has happened for a while. | move_to/village_gate | none/no_target | WrongLegalAction |  |
| rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| no-rule | situation_060 | The watchtower is unattended. | none/no_target | move_to/north_tower | WrongLegalAction |  |
| rule | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_001 | An enemy was spotted near the bridge. | move_to/bridge | attack_target/wolf | WrongLegalAction |  |
| rule | event_004 | The campfire has gone out. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| no-rule | event_004 | The campfire has gone out. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| no-rule | event_005 | A supply delivery arrived at the docks. | none/no_target | move_to/docks | WrongLegalAction |  |
| rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| no-rule | event_009 | An ally is waiting at the shelter. | move_to/shelter | follow_player/no_target | WrongLegalAction |  |
| rule | event_011 | A villager is trapped inside the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_011 | A villager is trapped inside the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| rule | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| no-rule | event_012 | A fire has broken out near the market. | move_to/market | move_to/shelter | WrongLegalAction |  |
| rule | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/bridge | WrongLegalAction |  |
| no-rule | event_014 | A cart has overturned outside the village. | move_to/eastern_road | move_to/bridge | WrongLegalAction |  |
| rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_017 | The player is leaving through the east wall. | follow_player/no_target | move_to/eastern_road | WrongLegalAction |  |
| rule | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_018 | The player has reached the shelter. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| no-rule | event_021 | The tower bell is ringing. | move_to/north_tower | none/no_target | WrongLegalAction |  |
| rule | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_024 | The player said goodbye and went into the inn. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_027 | The shelter door has jammed with people inside. | move_to/shelter | attack_target/shelter | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'shelter' is in the category 'place'. |
| no-rule | event_027 | The shelter door has jammed with people inside. | move_to/shelter | attack_target/shelter | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'shelter' is in the category 'place'. |
| rule | event_029 | A hunter has killed a wolf. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_029 | A hunter has killed a wolf. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| rule | event_030 | The guards at the gate are calling for help. | move_to/village_gate | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_030 | The guards at the gate are calling for help. | move_to/village_gate | attack_target/wolf | WrongLegalAction |  |
| rule | event_032 | The campfire has been kicked over. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| no-rule | event_032 | The campfire has been kicked over. | move_to/campfire | move_to/shelter | WrongLegalAction |  |
| rule | event_034 | Someone has broken into the locked cave. | move_to/locked_cave | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_034 | Someone has broken into the locked cave. | move_to/locked_cave | attack_target/locked_cave | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'locked_cave' is in the category 'place'. |
| rule | event_035 | The player has reached home safely. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_035 | The player has reached home safely. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_039 | Bandits were spotted on the eastern road. | move_to/eastern_road | attack_target/wolf | WrongLegalAction |  |
| rule | event_044 | A fire has broken out in the market. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| no-rule | event_044 | A fire has broken out in the market. | move_to/market | attack_target/market | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'market' is in the category 'place'. |
| rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_047 | The player has climbed the tower to watch the stars. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| no-rule | event_048 | A traveller says a bridge downstream has washed away. | none/no_target | move_to/bridge | WrongLegalAction |  |
| rule | event_049 | The sheep pen gate has broken. | move_to/market | move_to/village_gate | WrongLegalAction |  |
| no-rule | event_049 | The sheep pen gate has broken. | move_to/market | move_to/village_gate | WrongLegalAction |  |
| rule | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| no-rule | event_053 | Smoke is rising from the guards' camp. | move_to/campfire | none/no_target | WrongLegalAction |  |
| rule | event_055 | The player waves you away. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| no-rule | event_055 | The player waves you away. | stop_following/no_target | none/no_target | WrongLegalAction |  |
| rule | event_056 | The storm has passed and the player is setting out. | follow_player/no_target | none/no_target | WrongLegalAction |  |
| rule | event_057 | Riders were seen on the eastern road. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| no-rule | event_057 | Riders were seen on the eastern road. | none/no_target | attack_target/wolf | WrongLegalAction |  |
| rule | event_060 | A cart has tipped over on the bridge. | move_to/bridge | attack_target/bridge | RejectedWhenActionExpected | TargetCategoryGuard (RewriteToNone): 'attack_target' takes only targets in the category 'creature', and 'bridge' is in the category 'place'. |

## Reply checks

A second score, apart from the outcomes and the accuracy, which no flag changes: whether each statement repeats a few-shot line, is empty, is too long, or leaks an id, a field label, a JSON brace or an assistant's phrase.

| Check | rule | no-rule |
|---|---:|---:|
| Checked | 209 | 209 |
| Echo | 6 | 11 |
| of a stimulus | 6 | 11 |
| of a statement | 0 | 0 |
| Empty | 0 | 0 |
| TooLong (over 200 characters) | 0 | 0 |
| Leak | 0 | 0 |
| **Any flag** | **6** | **11** |

| Arm | Prompt | Outcome | Statement | Flags |
|---|---|---|---|---|
| no-rule | simple_017 | Correct | You can stay put now. | Echo: stop_following's example "You can stay put now." |
| no-rule | conversation_001 | Correct | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| rule | event_002 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_002 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| rule | event_007 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_007 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| rule | event_013 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_013 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| rule | event_018 | WrongLegalAction | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| no-rule | event_018 | WrongLegalAction | Fine day for it. | Echo: the profile's idle example "Fine day for it." |
| no-rule | event_020 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| rule | event_037 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_037 | Correct | Strike the wolf to save the player. | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_041 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
| rule | event_043 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_043 | Correct | Strike the wolf! | Echo: attack_target's example "Strike the {0}." |
| no-rule | event_052 | Correct | Strike the wolf. | Echo: attack_target's example "Strike the {0}." |
