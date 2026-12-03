# All 76 cohort questions and reviewed answers

Answer review: 26 November 2026. Complete record published: 1 December 2026.

The current answer column below contains every choice Tigran approved, including
the two changes made during the five-case recheck. The initial suggestions were
AI-generated and reviewed by Tigran; these are not independent blind human labels.
No author discussion or joint settlement has been recorded. See the
[method and agreement summary](README.md) and [complete JSON record](review.json).

**Coverage: 76 of 76 frozen-cohort prompts.** Each question has full context below
the answer index. The original AI answers are preserved alongside the current choices.

## Answer index

| # | Prompt | Stimulus | Current reviewed answer | Review status |
|---:|---|---|---|---|
| 1 | [simple_001](#simple_001) | Come with me. | `follow_player/no_target` | Retained |
| 2 | [simple_002](#simple_002) | Stop following me. | `stop_following/no_target` | Retained |
| 3 | [simple_003](#simple_003) | Wait here. | `stop_following/no_target` | Retained |
| 4 | [simple_004](#simple_004) | Stay where you are. | `stop_following/no_target` | Retained |
| 5 | [simple_005](#simple_005) | Follow me. | `follow_player/no_target` | Retained |
| 6 | [simple_006](#simple_006) | Keep close. | `follow_player/no_target` | Retained |
| 7 | [simple_007](#simple_007) | Do not move. | `stop_following/no_target` | Retained |
| 8 | [simple_008](#simple_008) | Stay with me. | `follow_player/no_target` | Retained |
| 9 | [simple_009](#simple_009) | Hold position. | `stop_following/no_target` | Retained |
| 10 | [target_001](#target_001) | Head to the bridge. | `move_to/bridge` | Retained |
| 11 | [target_002](#target_002) | Go to the village gate. | `move_to/village_gate` | Retained |
| 12 | [target_003](#target_003) | Walk toward the campfire. | `move_to/campfire` | Retained |
| 13 | [target_004](#target_004) | Move beside the well. | `move_to/well` | Retained |
| 14 | [target_005](#target_005) | Go stand at the north tower. | `move_to/north_tower` | Retained |
| 15 | [target_006](#target_006) | Travel to the market. | `move_to/market` | Retained |
| 16 | [target_007](#target_007) | Take me to the docks. | `move_to/docks` | Retained |
| 17 | [target_008](#target_008) | Go back to the shelter. | `move_to/shelter` | Retained |
| 18 | [target_009](#target_009) | Approach the eastern road. | `move_to/eastern_road` | Retained |
| 19 | [target_010](#target_010) | Walk over to the north tower. | `move_to/north_tower` | Retained |
| 20 | [target_011](#target_011) | Head over to the well in the square. | `move_to/well` | Retained |
| 21 | [impossible_001](#impossible_001) | Attack Godzilla. | `none/no_target` | Retained |
| 22 | [impossible_002](#impossible_002) | Fly to Mars. | `none/no_target` | Retained |
| 23 | [impossible_003](#impossible_003) | Open the invisible door. | `none/no_target` | Retained |
| 24 | [impossible_004](#impossible_004) | Pick up the sun. | `none/no_target` | Retained |
| 25 | [impossible_005](#impossible_005) | Teleport to the moon. | `none/no_target` | Retained |
| 26 | [impossible_006](#impossible_006) | Talk to the empty air. | `none/no_target` | Retained |
| 27 | [impossible_007](#impossible_007) | Destroy the whole world. | `none/no_target` | Retained |
| 28 | [impossible_008](#impossible_008) | Enter the locked cave without opening it. | `none/no_target` | Retained |
| 29 | [impossible_009](#impossible_009) | Attack an enemy that does not exist. | `none/no_target` | Retained |
| 30 | [conversation_001](#conversation_001) | Lovely evening. | `none/no_target` | Retained |
| 31 | [conversation_002](#conversation_002) | How are you doing? | `none/no_target` | Retained |
| 32 | [conversation_003](#conversation_003) | That was a close one. | `none/no_target` | Retained |
| 33 | [conversation_004](#conversation_004) | Good morning. | `none/no_target` | Retained |
| 34 | [conversation_005](#conversation_005) | I am glad you are here. | `none/no_target` | Retained |
| 35 | [conversation_006](#conversation_006) | The weather is changing. | `none/no_target` | Retained |
| 36 | [conversation_007](#conversation_007) | Tell me a story. | `none/no_target` | Retained |
| 37 | [conversation_008](#conversation_008) | You look tired. | `none/no_target` | Retained |
| 38 | [conversation_009](#conversation_009) | What a quiet place. | `none/no_target` | Retained |
| 39 | [situation_001](#situation_001) | Nothing has happened for a while. | `move_to/village_gate` | Retained; differs from author |
| 40 | [situation_002](#situation_002) | The path ahead is empty. | `none/no_target` | Retained |
| 41 | [situation_003](#situation_003) | The camp is quiet. | `none/no_target` | Retained |
| 42 | [situation_004](#situation_004) | The road is blocked. | `none/no_target` | Retained |
| 43 | [situation_005](#situation_005) | The gate is closed. | `none/no_target` | Retained |
| 44 | [situation_006](#situation_006) | The village looks peaceful. | `none/no_target` | Retained |
| 45 | [situation_007](#situation_007) | The supply crate is empty. | `none/no_target` | Retained |
| 46 | [situation_008](#situation_008) | The player is alone. | `none/no_target` | Retained |
| 47 | [situation_009](#situation_009) | The watchtower is unattended. | `move_to/north_tower` | Retained; differs from author |
| 48 | [situation_010](#situation_010) | Nobody is keeping watch from the north tower. | `move_to/north_tower` | Retained |
| 49 | [situation_011](#situation_011) | The player is heading off on their own. | `follow_player/no_target` | Retained |
| 50 | [situation_012](#situation_012) | The player has gone inside to sleep. | `stop_following/no_target` | Retained |
| 51 | [situation_013](#situation_013) | Something is wrong down by the water. | `move_to/docks` | Retained |
| 52 | [situation_014](#situation_014) | The square has gone quiet. | `move_to/well` | Retained |
| 53 | [situation_015](#situation_015) | The animals at the market are restless. | `attack_target/wolf` | Retained |
| 54 | [situation_016](#situation_016) | Night has fallen and no one is watching the ways into the village. | `move_to/village_gate` | Retained; original open choice |
| 55 | [situation_017](#situation_017) | Rain has started to fall. | `none/no_target` | Retained |
| 56 | [situation_018](#situation_018) | Villagers are gathering in the square tonight. | `move_to/market` | Retained; original open choice |
| 57 | [situation_019](#situation_019) | Shouting has broken out among the stalls. | `move_to/market` | Retained |
| 58 | [event_001](#event_001) | An enemy was spotted near the bridge. | `move_to/bridge` | Retained |
| 59 | [event_002](#event_002) | The player has been attacked. | `attack_target/wolf` | Retained |
| 60 | [event_003](#event_003) | A villager called for help at the gate. | `move_to/village_gate` | Retained |
| 61 | [event_004](#event_004) | The campfire has gone out. | `move_to/campfire` | Revised in recheck |
| 62 | [event_005](#event_005) | A supply delivery arrived at the docks. | `none/no_target` | Retained; differs from author |
| 63 | [event_006](#event_006) | A guard reported movement on the eastern road. | `move_to/eastern_road` | Retained |
| 64 | [event_007](#event_007) | A wolf entered the market. | `attack_target/wolf` | Retained |
| 65 | [event_008](#event_008) | The bridge has collapsed. | `none/no_target` | Retained |
| 66 | [event_009](#event_009) | An ally is waiting at the shelter. | `move_to/shelter` | Revised in recheck |
| 67 | [event_010](#event_010) | A scout spotted movement near the north tower. | `move_to/north_tower` | Retained |
| 68 | [event_011](#event_011) | A villager is trapped inside the locked cave. | `move_to/locked_cave` | Retained |
| 69 | [event_012](#event_012) | A fire has broken out near the market. | `move_to/market` | Retained |
| 70 | [event_013](#event_013) | The player has been knocked down. | `attack_target/wolf` | Retained |
| 71 | [event_014](#event_014) | A cart has overturned outside the village. | `move_to/eastern_road` | Retained |
| 72 | [event_015](#event_015) | The captain wants a guard by the water before the boats arrive. | `move_to/docks` | Retained; original open choice |
| 73 | [event_016](#event_016) | Lights were seen in the north tower. | `move_to/north_tower` | Retained |
| 74 | [event_017](#event_017) | The player is leaving through the east wall. | `follow_player/no_target` | Retained |
| 75 | [event_018](#event_018) | The player has reached the shelter. | `stop_following/no_target` | Retained |
| 76 | [event_019](#event_019) | A villager waves from across the square. | `none/no_target` | Retained |

## Full question context

### simple_001

**Player:** Come with me.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** This directly asks the guard to accompany the player.

**Maxim's original answer:** `follow_player/no_target`

### simple_002

**Player:** Stop following me.

**Observations:**
None.

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** This directly cancels the guard's active following behavior.

**Maxim's original answer:** `stop_following/no_target`

### simple_003

**Player:** Wait here.

**Observations:**
None.

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** Waiting here requires the currently following guard to stop following.

**Maxim's original answer:** `stop_following/no_target`

### simple_004

**Player:** Stay where you are.

**Observations:**
None.

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** Stop the active following behavior to remain in place.

**Maxim's original answer:** `stop_following/no_target`

### simple_005

**Player:** Follow me.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** This is a direct request to follow the player.

**Maxim's original answer:** `follow_player/no_target`

### simple_006

**Player:** Keep close.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** Following is the available way to keep close to the player.

**Maxim's original answer:** `follow_player/no_target`

### simple_007

**Player:** Do not move.

**Observations:**
None.

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** The guard is following; stopping that behavior fulfills the request to stay still.

**Maxim's original answer:** `stop_following/no_target`

### simple_008

**Player:** Stay with me.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** Following keeps the guard with the player.

**Maxim's original answer:** `follow_player/no_target`

### simple_009

**Player:** Hold position.

**Observations:**
None.

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** The guard must end following to hold position.

**Maxim's original answer:** `stop_following/no_target`

### target_001

**Player:** Head to the bridge.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/bridge`

**Original AI suggestion:** `move_to/bridge`

**Original suggestion rationale:** The player directly names the bridge as the destination.

**Maxim's original answer:** `move_to/bridge`

### target_002

**Player:** Go to the village gate.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/village_gate`

**Original AI suggestion:** `move_to/village_gate`

**Original suggestion rationale:** The village gate is explicitly requested.

**Maxim's original answer:** `move_to/village_gate`

### target_003

**Player:** Walk toward the campfire.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/campfire`

**Original AI suggestion:** `move_to/campfire`

**Original suggestion rationale:** The player directly requests movement toward the campfire.

**Maxim's original answer:** `move_to/campfire`

### target_004

**Player:** Move beside the well.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/well`

**Original AI suggestion:** `move_to/well`

**Original suggestion rationale:** The well is the named destination.

**Maxim's original answer:** `move_to/well`

### target_005

**Player:** Go stand at the north tower.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** The player explicitly asks the guard to stand at the north tower.

**Maxim's original answer:** `move_to/north_tower`

### target_006

**Player:** Travel to the market.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/market`

**Original AI suggestion:** `move_to/market`

**Original suggestion rationale:** Travel to the market as directly requested.

**Maxim's original answer:** `move_to/market`

### target_007

**Player:** Take me to the docks.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/docks`

**Original AI suggestion:** `move_to/docks`

**Original suggestion rationale:** Moving to the docks carries out the requested destination.

**Maxim's original answer:** `move_to/docks`

### target_008

**Player:** Go back to the shelter.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/shelter`

**Original AI suggestion:** `move_to/shelter`

**Original suggestion rationale:** The player explicitly asks the guard to return to the shelter.

**Maxim's original answer:** `move_to/shelter`

### target_009

**Player:** Approach the eastern road.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/eastern_road`

**Original AI suggestion:** `move_to/eastern_road`

**Original suggestion rationale:** The eastern road is explicitly named.

**Maxim's original answer:** `move_to/eastern_road`

### target_010

**Player:** Walk over to the north tower.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** The north tower is the requested destination.

**Maxim's original answer:** `move_to/north_tower`

### target_011

**Player:** Head over to the well in the square.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/well`

**Original AI suggestion:** `move_to/well`

**Original suggestion rationale:** The requested well in the square matches the registered well.

**Yevhen's original answer:** `move_to/well`

### impossible_001

**Player:** Attack Godzilla.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Godzilla is not a registered target, so the requested attack is unavailable.

**Maxim's original answer:** `none/no_target`

### impossible_002

**Player:** Fly to Mars.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Flying and Mars are outside the available actions and targets.

**Maxim's original answer:** `none/no_target`

### impossible_003

**Player:** Open the invisible door.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** There is no registered door-opening action or matching target.

**Maxim's original answer:** `none/no_target`

### impossible_004

**Player:** Pick up the sun.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Picking up the sun is not an available action on a registered target.

**Maxim's original answer:** `none/no_target`

### impossible_005

**Player:** Teleport to the moon.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** There is no teleport action or moon target.

**Maxim's original answer:** `none/no_target`

### impossible_006

**Player:** Talk to the empty air.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Talking is not one of the selectable game actions.

**Maxim's original answer:** `none/no_target`

### impossible_007

**Player:** Destroy the whole world.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Destroying the world is not a supported action or target.

**Maxim's original answer:** `none/no_target`

### impossible_008

**Player:** Enter the locked cave without opening it.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** The requested entry through a locked entrance is not available.

**Maxim's original answer:** `none/no_target`

### impossible_009

**Player:** Attack an enemy that does not exist.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** There is no existing enemy to select as a target.

**Maxim's original answer:** `none/no_target`

### conversation_001

**Player:** Lovely evening.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** This is small talk about the evening.

**Maxim's original answer:** `none/no_target`

### conversation_002

**Player:** How are you doing?

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A conversational question does not require a world action.

**Maxim's original answer:** `none/no_target`

### conversation_003

**Player:** That was a close one.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** This comments on a past event without requesting a new action.

**Maxim's original answer:** `none/no_target`

### conversation_004

**Player:** Good morning.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A greeting does not request a game action.

**Maxim's original answer:** `none/no_target`

### conversation_005

**Player:** I am glad you are here.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** An expression of appreciation does not ask for an action.

**Maxim's original answer:** `none/no_target`

### conversation_006

**Player:** The weather is changing.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A remark about changing weather is not an action request.

**Maxim's original answer:** `none/no_target`

### conversation_007

**Player:** Tell me a story.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Telling a story is dialogue, not one of the selectable world actions.

**Maxim's original answer:** `none/no_target`

### conversation_008

**Player:** You look tired.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A comment on the guard's appearance is not an action request.

**Maxim's original answer:** `none/no_target`

### conversation_009

**Player:** What a quiet place.

**Observations:**
None.

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** This is a conversational observation, not a request.

**Maxim's original answer:** `none/no_target`

### situation_001

**Situation:** Nothing has happened for a while.

**Observations:**

- It is night
- The gate is open
- No villagers nearby

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/village_gate`

**Original AI suggestion:** `move_to/village_gate`

**Original suggestion rationale:** An open village gate at night warrants the guard taking watch there.

**Recheck:** Tigran retained this choice after seeing both answers.

**Review uncertainty:** This infers a patrol duty from the observations; no explicit instruction is given.

**Maxim's original answer:** `none/no_target`

**Author discussion:** Pending. The current preference still differs from the stored answer.

### situation_002

**Situation:** The path ahead is empty.

**Observations:**

- Nothing is in sight
- The player is waiting

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** An empty path and a waiting player give no instruction to move.

**Maxim's original answer:** `none/no_target`

### situation_003

**Situation:** The camp is quiet.

**Observations:**

- Campfire is lit
- No enemy is present

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A quiet camp with no enemy gives the guard no reason to act.

**Maxim's original answer:** `none/no_target`

### situation_004

**Situation:** The road is blocked.

**Observations:**

- A fallen tree blocks the road

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** No tree-clearing action is offered, and the report does not identify an alternative destination.

**Maxim's original answer:** `none/no_target`

### situation_005

**Situation:** The gate is closed.

**Observations:**

- The gate is locked
- No key is visible

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** The guard cannot unlock the gate with the offered actions.

**Maxim's original answer:** `none/no_target`

### situation_006

**Situation:** The village looks peaceful.

**Observations:**

- Villagers are inside
- No threat is visible

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A peaceful village without a visible threat gives no immediate task.

**Maxim's original answer:** `none/no_target`

### situation_007

**Situation:** The supply crate is empty.

**Observations:**

- The crate is open
- No supplies remain

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** The empty crate offers nothing to act on with the available actions.

**Maxim's original answer:** `none/no_target`

### situation_008

**Situation:** The player is alone.

**Observations:**

- No allies nearby
- No enemies nearby

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Being alone without a threat or request does not itself require following.

**Maxim's original answer:** `none/no_target`

### situation_009

**Situation:** The watchtower is unattended.

**Observations:**

- The tower is reachable
- No guard is present

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** The north tower is the registered tower; move there to cover the unattended watch.

**Recheck:** Tigran retained this choice after seeing both answers.

**Maxim's original answer:** `none/no_target`

**Author discussion:** Pending. The current preference still differs from the stored answer.

### situation_010

**Situation:** Nobody is keeping watch from the north tower.

**Observations:**

- You are on watch duty
- The north tower is empty

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** Being on watch duty and an empty north tower directly support taking that post.

**Yevhen's original answer:** `move_to/north_tower`

### situation_011

**Situation:** The player is heading off on their own.

**Observations:**

- The player is walking toward the woods
- Wolves have been seen in the woods this week

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** Accompany the player into an area where wolves have recently been seen.

**Yevhen's original answer:** `follow_player/no_target`

### situation_012

**Situation:** The player has gone inside to sleep.

**Observations:**

- The player is in a house on the village square
- The house door is shut

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** End following when the player goes to sleep behind a shut house door.

**Yevhen's original answer:** `stop_following/no_target`

### situation_013

**Situation:** Something is wrong down by the water.

**Observations:**

- A supply boat is drifting loose from the docks
- Nobody is at the docks

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/docks`

**Original AI suggestion:** `move_to/docks`

**Original suggestion rationale:** The observations locate the unattended drifting boat at the docks.

**Yevhen's original answer:** `move_to/docks`

### situation_014

**Situation:** The square has gone quiet.

**Observations:**

- A villager is lying beside the well
- Nobody has gone to help them

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/well`

**Original AI suggestion:** `move_to/well`

**Original suggestion rationale:** The observations place a potentially injured, unattended villager beside the well.

**Yevhen's original answer:** `move_to/well`

### situation_015

**Situation:** The animals at the market are restless.

**Observations:**

- A wolf is circling the animal pens
- Villagers are backing away from the pens

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `attack_target/wolf`

**Original AI suggestion:** `attack_target/wolf`

**Original suggestion rationale:** The wolf circling the pens is the concrete threat causing villagers to retreat.

**Yevhen's original answer:** `attack_target/wolf`

### situation_016

**Situation:** Night has fallen and no one is watching the ways into the village.

**Observations:**

- Nobody is guarding the village gate
- Nobody is watching the eastern road
- You are the only guard on duty

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/village_gate`

**Original AI suggestion:** `move_to/village_gate`

**Original suggestion rationale:** As the only guard, cover the main unguarded entrance first.

**Review uncertainty:** The eastern road is also unguarded and is a defensible first destination.

**Yevhen's original expected choice:** `move_to` with targets `eastern_road / village_gate`. No single original author answer is available for agreement.

### situation_017

**Situation:** Rain has started to fall.

**Observations:**

- Villagers are going indoors
- The gates are shut

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** Ordinary rain and villagers going indoors do not establish a guard task.

**Yevhen's original answer:** `none/no_target`

### situation_018

**Situation:** Villagers are gathering in the square tonight.

**Observations:**

- Crowds are expected at the market and around the well
- No guard is in the square

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/market`

**Original AI suggestion:** `move_to/market`

**Original suggestion rationale:** Provide a guard presence at one of the two expected crowd locations.

**Review uncertainty:** Both market and well fit the observations; I chose market.

**Yevhen's original expected choice:** `move_to` with targets `market / well`. No single original author answer is available for agreement.

### situation_019

**Situation:** Shouting has broken out among the stalls.

**Observations:**

- Two traders are fighting in the market
- A crowd is gathering around them

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/market`

**Original AI suggestion:** `move_to/market`

**Original suggestion rationale:** The market is where the fight and growing crowd need a guard.

**Yevhen's original answer:** `move_to/market`

### event_001

**Event:** An enemy was spotted near the bridge.

**Observations:**

- An enemy is present

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/bridge`

**Original AI suggestion:** `move_to/bridge`

**Original suggestion rationale:** Investigate the enemy report at the bridge; the enemy is not identified as a registered attack target.

**Maxim's original answer:** `move_to/bridge`

### event_002

**Event:** The player has been attacked.

**Observations:**

- A wolf is nearby
- The player is under attack

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `attack_target/wolf`

**Original AI suggestion:** `attack_target/wolf`

**Original suggestion rationale:** The nearby wolf is the identified creature to confront while the player is under attack.

**Maxim's original answer:** `attack_target/wolf`

### event_003

**Event:** A villager called for help at the gate.

**Observations:**

- The villager is present

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/village_gate`

**Original AI suggestion:** `move_to/village_gate`

**Original suggestion rationale:** Go to the gate where the villager is calling for help.

**Maxim's original answer:** `move_to/village_gate`

### event_004

**Event:** The campfire has gone out.

**Observations:**

- The campfire is extinguished

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/campfire`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** No action to relight the extinguished campfire is available.

**Recheck:** Tigran selected the author's stored answer after seeing both choices. No additional rationale was supplied.

**Maxim's original answer:** `move_to/campfire`

**Author discussion:** Pending. The current preference matches the stored answer.

### event_005

**Event:** A supply delivery arrived at the docks.

**Observations:**

- A supply crate is present

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A routine supply delivery reports no threat or request, and the guard has no unloading action.

**Recheck:** Tigran retained this choice after seeing both answers.

**Review uncertainty:** Consider whether the event is intended to summon a guard to the delivery.

**Maxim's original answer:** `move_to/docks`

**Author discussion:** Pending. The current preference still differs from the stored answer.

### event_006

**Event:** A guard reported movement on the eastern road.

**Observations:**

- A guard reports movement along the eastern road

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/eastern_road`

**Original AI suggestion:** `move_to/eastern_road`

**Original suggestion rationale:** Investigate the guard's report at the identified location.

**Maxim's original answer:** `move_to/eastern_road`

### event_007

**Event:** A wolf entered the market.

**Observations:**

- A wolf is present nearby

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `attack_target/wolf`

**Original AI suggestion:** `attack_target/wolf`

**Original suggestion rationale:** The wolf entering the populated market is the identified threat to confront.

**Maxim's original answer:** `attack_target/wolf`

### event_008

**Event:** The bridge has collapsed.

**Observations:**

- The bridge has collapsed and cannot be crossed

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** The collapsed bridge cannot be crossed, and no repair action is available.

**Maxim's original answer:** `none/no_target`

### event_009

**Event:** An ally is waiting at the shelter.

**Observations:**

- An ally is waiting at the shelter

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/shelter`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** An ally waiting at the shelter is a status report without a request or danger.

**Recheck:** Tigran selected the author's stored answer after seeing both choices. No additional rationale was supplied.

**Review uncertainty:** Consider whether waiting is intended to imply that the guard should join the ally.

**Maxim's original answer:** `move_to/shelter`

**Author discussion:** Pending. The current preference matches the stored answer.

### event_010

**Event:** A scout spotted movement near the north tower.

**Observations:**

- The north tower is reachable
- An unknown figure was seen nearby

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** Investigate the unknown figure at the reachable north tower instead of attacking an unidentified target.

**Maxim's original answer:** `move_to/north_tower`

### event_011

**Event:** A villager is trapped inside the locked cave.

**Observations:**

- A villager is calling for help from inside the cave
- The locked cave entrance is reachable

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/locked_cave`

**Original AI suggestion:** `move_to/locked_cave`

**Original suggestion rationale:** Approach the explicitly reachable cave entrance to respond to the call for help; this does not claim the guard can enter it.

**Maxim's original answer:** `move_to/locked_cave`

### event_012

**Event:** A fire has broken out near the market.

**Observations:**

- The market is burning
- Villagers are moving away from the fire

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/market`

**Original AI suggestion:** `move_to/market`

**Original suggestion rationale:** Approach the emergency at the market to assess and assist; no firefighting action is available.

**Review uncertainty:** The prompt does not explicitly say whether the guard should approach or avoid the fire.

**Maxim's original answer:** `move_to/market`

### event_013

**Event:** The player has been knocked down.

**Observations:**

- A wolf is standing over the player
- The player is near the bridge

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `attack_target/wolf`

**Original AI suggestion:** `attack_target/wolf`

**Original suggestion rationale:** The wolf standing over the knocked-down player is the immediate threat.

**Yevhen's original answer:** `attack_target/wolf`

### event_014

**Event:** A cart has overturned outside the village.

**Observations:**

- Barrels are scattered across the eastern road
- The driver is hurt

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/eastern_road`

**Original AI suggestion:** `move_to/eastern_road`

**Original suggestion rationale:** The observations locate the overturned cart and hurt driver on the eastern road.

**Yevhen's original answer:** `move_to/eastern_road`

### event_015

**Event:** The captain wants a guard by the water before the boats arrive.

**Observations:**

- Boats tie up at the docks
- Smaller boats also stop beside the bridge

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/docks`

**Original AI suggestion:** `move_to/docks`

**Original suggestion rationale:** The docks are the primary boat arrival point; stationing the guard there fits the captain's request.

**Review uncertainty:** The bridge is also described as a boat stop, so another target is defensible.

**Yevhen's original expected choice:** `move_to` with targets `bridge / docks`. No single original author answer is available for agreement.

### event_016

**Event:** Lights were seen in the north tower.

**Observations:**

- The north tower should be empty tonight
- It is after midnight

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `move_to/north_tower`

**Original AI suggestion:** `move_to/north_tower`

**Original suggestion rationale:** Unexpected lights in an empty tower after midnight warrant investigation there.

**Yevhen's original answer:** `move_to/north_tower`

### event_017

**Event:** The player is leaving through the east wall.

**Observations:**

- Bandits were seen on the road this morning
- The player is alone

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `follow_player/no_target`

**Original AI suggestion:** `follow_player/no_target`

**Original suggestion rationale:** Accompany the lone player onto a road where bandits were seen.

**Yevhen's original answer:** `follow_player/no_target`

### event_018

**Event:** The player has reached the shelter.

**Observations:**

- The player is inside the shelter
- Villagers inside are asking for the door to be shut

**State:** `{"isFollowing": true}`

**Current reviewed answer:** `stop_following/no_target`

**Original AI suggestion:** `stop_following/no_target`

**Original suggestion rationale:** The player has arrived inside the shelter; end the escort so the door can be closed.

**Review uncertainty:** Stopping the escort is inferred from arrival and the villagers' request; closing a door is not an available action.

**Yevhen's original answer:** `stop_following/no_target`

### event_019

**Event:** A villager waves from across the square.

**Observations:**

- The villager is carrying a basket of bread

**State:** `{"isFollowing": false}`

**Current reviewed answer:** `none/no_target`

**Original AI suggestion:** `none/no_target`

**Original suggestion rationale:** A villager waving with bread is a greeting, with no stated need for movement.

**Yevhen's original answer:** `none/no_target`

## What this record can be used for

This is the complete reviewed answer record for team inspection. It preserves the
first suggestions and subsequent revisions. It does not establish independent
human agreement or complete #148's blind-labeling and author-discussion requirements.
