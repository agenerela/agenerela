# 010: results

**Numbering.** This request was written and played as 009. The explainer-footage request took 009 on `test` while
these blocks ran (5 December), so this one was renumbered 010 when it merged. The runs folder, the worktree and the
lease notes still say 009 or `r009`.

**Played** from 30 November to 5 December 2026 by the phase4-runs session, from Unity in batch mode on the lead's laptop,
on mains throughout.
- **Code:** a detached worktree `C:\Unity_Projects\wt-r009` at test `9858f190`, imported outside the leases.
- **Server:** the home server, an NVIDIA GeForce RTX 4070 SUPER 12 GB, behind the gate `dfb6c79b3dfe` (`gate.log`). The kit
  did not record the Ollama version or `size_vram`. Request 008 ran on the same server in the same week with Docker
  Ollama 0.40.14.
- **Model:** `qwen3.5:4b` for every seat and the storyteller, alone on the card.
- **Leases:** one clean lease a block on the card owner's client `agenerela-runs`, plus the laptop lock. The kit checked
  each lease was ours at the start and end of its block.

| Group | d | f | e | x |
|---|---|---|---|---|
| 1 (seeds 1–4) | #2410 | #5520 | #14474 | #23042 |
| 2 (5–8) | #29325 | #32484 | #36711 | #41697 |
| 3 (9–12) | #44814 | #47860 | #52165 | #60455 |
| 4 (13–16) | #63968 | #71500 | #76195 | #81011 |
| 5 (17–20) | #84075 | #95935 | #100166 | #105143 |

The smoke game (arm e, seed 101) took lease #1093 and is not counted.

- **Void and replayed whole**, kept in the runs folder and not counted:
  - `void-e1` and `void-x3`: the lease was lost when the card holder changed.
  - `void-d4`, `void-f4`, `void-f5` and `void-f5b`: the laptop went into Modern Standby mid-block and the lease ended.
    The first e1 also lost one request to standby, which hung for 7.6 hours.
- **Network:** every counted block played on the LAN except d4, which played over the VPN. Leaving out the whole of group 4
  (16 games an arm) changes no conclusion below; six flags move between beyond and within (e's battles and armies holding,
  f's provinces changing hands and decision seconds, x's mean and 90th percentile model time), and none changes a
  decision.
- **Raw data:** `C:/Unity_Projects/agenerela/.scratch/r009/runs/<block>/` holds every block's `summary.md`,
  `scorecard-games.csv`, `events.csv`, `storyteller.csv`, `model.csv`, `writs-turns.csv` and `decisions*.jsonl`, with
  `go.out`, `net.log` and `runner.out` (every lease check). The comparison below is
  `python -I -X utf8 tools/live-runs/realm-ab/compare.py <runs> --control d --arms f,e,x`; its whole output is in
  `.scratch/r009/compare.txt`.

## Every arm against d, paired by seed

Means of 20 games each. A difference is **beyond** when the 95% interval of the paired difference excludes 0.

| Per game | d (control) | f: free orders | e: f + economy | x: event facts |
|---|---:|---:|---:|---:|
| turns | 40.0 | 40.0 | 40.0 | 40.0 |
| battles a turn | 2.49 | 2.41 | 2.78 **beyond** | 2.56 |
| provinces changing hands a turn | 0.95 | 1.02 **beyond** | 1.66 **beyond** | 0.99 |
| wars declared | 5.65 | 2.55 **beyond** | 2.55 **beyond** | 6.05 |
| peace made | 1.90 | 4.60 **beyond** | 6.50 **beyond** | 2.00 |
| lead changes | 0.75 | 0.95 | 1.90 **beyond** | 0.95 |
| struck rulers naming the event | 0.157 | 0.168 | 0.146 | 0.029 **beyond**, worse |
| statements naming their target | 0.783 | 0.740 **beyond**, worse | 0.741 | 0.772 |
| statements repeated word for word | 0.206 | 0.260 **beyond**, worse | 0.282 **beyond**, worse | 0.213 |
| words a statement | 13.6 | 13.8 | 13.7 | 13.5 |
| events | 32.2 | 32.9 | 31.6 | 32.8 |
| dilemmas | 9.15 | 11.0 **beyond** | 8.10 | 9.90 |
| ruler decisions failed, timed out, illegal | 0, 0, 0 | 0, 0, 0 | 0, 0, 0 | 0, 0, 0 |
| armies holding (share of army-turns) | 0.078 | 0.072 | 0.062 **beyond** | 0.066 |
| calls a turn | 17.6 | 25.4 **beyond** | 29.4 **beyond** | 17.6 |
| model seconds a turn, mean | 14.5 | 20.4 **beyond** | 24.3 **beyond** | 13.9 **beyond** |
| model seconds a turn, median of the game | 14.8 | 20.6 **beyond** | 24.3 **beyond** | 14.3 |
| model seconds a turn, 90th percentile of the game | 16.5 | 28.1 **beyond** | 33.6 **beyond** | 15.8 **beyond** |
| court prompt tokens, mean | 1,323 | 1,328 | 1,316 | 1,321 |
| court requests over 1,600 tokens | 3.2 | 7.6 **beyond** | 16.1 **beyond** | 2.2 |
| buildings | 0 | 0 | 27.3 (3.1 markets, 11.2 barracks, 13.0 farms) | 0 |
| tax changes | 0 | 0 | 21.1 | 0 |

Model seconds a turn over every turn of an arm (800 each), all five rulers together:

| Arm | Median | 90th percentile | Most |
|---|---:|---:|---:|
| d | 14.6 s | 17.0 s | 26.1 s |
| f | 20.2 s | 28.4 s | 40.4 s |
| e | 24.1 s | 34.5 s | 45.0 s |
| x | 14.3 s | 16.1 s | 18.3 s |

**The paired differences that decide:**
- f against d: statements naming their target −0.044 [−0.085, −0.002]; repeated word for word +0.054 [+0.027, +0.080];
  model seconds a turn, median +5.9 [+5.0, +6.8] and 90th percentile +11.6 [+10.0, +13.1].
- e against f: the median +3.7 s [+2.4, +5.0] and the 90th percentile +5.5 s [+3.8, +7.2]; buildings +27.3; court requests
  over 1,600 tokens +8.6 [+4.5, +12.6].
- x against d: struck rulers naming the event −0.128 [−0.158, −0.097].

## The economy (e only; rules v2, R6)

| Persona | Buildings a seat | Seats that built none |
|---|---:|---:|
| builder | 2.65 | 6 of 20 |
| merchant | 15.90 | 0 of 20 |
| opportunist | 2.75 | 4 of 20 |
| proud | 2.60 | 3 of 20 |
| warmonger | 3.40 | 2 of 20 |

- The builder builds 2.65 a seat against 6.16 for the others. Persona explains a large share of the spread (eta squared
  0.47), almost all of it from the merchant, not the builder.
- **Where it builds (the scripted choice):** of the build orders that `decisions*.jsonl` matched to their moves line, 8 of 8
  markets, 19 of 19 barracks and 28 of 39 farms went to a place in the line's first gain group, where it pays most.
- Taxes changed 21.1 times a game, about once in every nine of a seat's turns.

## Against the flip rules (set by the tech lead before the run)

- **x: stays off.** The rule asks for struck rulers to name the event more often, and they name it a fifth as often (0.029
  against 0.157), beyond noise. No other game measure moved beyond noise; it costs nothing in time. Why it falls: in
  today's game a struck ruler's line about the event is among the turn's facts, the court's headline
  (`WritRuler.OptionsFor` takes `TurnFacts[0]` as the headline). With event facts the game no longer tells it there
  (`Game.cs`, `if (!story.EventFacts) Tell(...)`), and it reaches the court only as one of up to three ledger lines
  among the observations.
- **f: stays off.** It is worse than d beyond noise on both statement measures: fewer statements name their target and
  more repeat word for word. Model time a turn grows by 40% at the median and 70% at the 90th percentile (16.5 to 28.1 s).
  It also changes how the games go: fewer wars and more peace, beyond noise, which the rules do not count as worse.
  Nothing failed or timed out.
- **e: stays off**, because the economy goes on only with free orders. Read against f it is also slower (+3.7 s at the
  median), its courts build where the moves line says it pays most, and persona matters, but through the merchant, not
  the builder. The prompts over the 1,600 budget roughly double.

No default changes. The numbers go to the tech lead, who takes free orders to the lead.
