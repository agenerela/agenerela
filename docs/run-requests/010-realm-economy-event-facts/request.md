# 010: Painted Realm's economy and `+event-facts`, each against today's default

Status: done, 5 December 2026 (played as 009 by phase4-runs; renumbered 010, see [results](results.md))

**Why.** Two built pieces of Painted Realm (#20) are still off because nothing has measured them in today's game:

1. **The economy** (`GameRules.Economy`, #372, #374, #378, #379): manpower, terrain yields, a standing tax level
   with a lock, market, barracks and farm, and the economy on screen. It applies only with **free orders**
   (`GameRules.EconomyOn`), which is off by default too. Request 005 played it three times on Classic before the
   storyteller and the court's budget; request 002 once, on the RTX 5080. Rules v2's R6 row asks for builds against
   the scripted choice, the economy measures, and whether the builder persona builds more.
2. **`+event-facts`** (#295, #426): each storyteller event goes into the struck rulers' `FactLedger`, worded for each,
   and is read for three turns, in place of one line among the next turn's facts. #426 turned the storyteller on
   (Saga) and left this off, unmeasured (findings, 26 November).

Each is a default to flip only if it is no worse beyond noise and has a clear benefit (hard rule 2). Since the economy
needs free orders, the run has an arm with free orders alone, so the economy is read against free orders and free
orders against today's game.

## The game

Painted Realm's default game, as #426 played it: a generated medium world (map seed 1), five seats from the `personas`
table, the writs turn, the storyteller on Saga (today's `default`), capped at 40 turns, `qwen3.5:4b` for every seat
and the storyteller. Method `GreyBoxStrategy.Editor.StrategyTableMenu.RunInterleavedFromCommandLine`, `-strategyTable
personas -strategyModel qwen3.5:4b -strategyTurn writs -strategyCap 40 -strategyMap medium`, four games a block
(`-strategyGames 4 -strategyBlock 4`), `-strategySeed`/`-strategyIndex` as below.

## The arms

| Arm | `-strategyArms` | `-strategyRules` | What differs from d |
|---|---|---|---|
| **d**: today's default (control) | `default` | none | – |
| **f**: free orders | `default` | `FreeOrders=true` | the court orders one at a time until `none` (at most 3), no writs |
| **e**: free orders and the economy | `default` | `FreeOrders=true;Economy=true` (one argument) | f, plus the economy |
| **x**: event facts | `default+event-facts` | none | storyteller events read from the ledger for three turns |

Read: x against d (event facts); e against f (the economy); f against d (free orders); e against d (both, what a
player would get if both went on).

## Blocks

Seeds 1–20, four a block, the arms interleaved block by block:

| Order | Blocks | Seeds (index) |
|---|---|---|
| 0 | `smoke`: one game, arm e, seed 101 (index 100), not measured; it times an e game and shows the courts build on a generated world | |
| 1–4 | d1 f1 e1 x1 | 1–4 (0–3) |
| 5–8 | d2 f2 e2 x2 | 5–8 (4–7) |
| ... | ... | ... |
| 17–20 | d5 f5 e5 x5 | 17–20 (16–19) |

80 games. #426's blocks of four took 37 to 45 minutes (d and x); request 005's free-orders games 13 to 17 minutes each
on Classic, so f and e blocks may take about an hour. About 15 hours in all; the smoke game says more. Report the smoke
game and d1 to x1 before going on.

**The kit:** [`tools/live-runs/realm-ab/`](../../../tools/live-runs/realm-ab/): `go.sh` plays every block above in order
(the smoke game first), skipping blocks already done; `run.sh` and `block.sh` are #426's kit (the phase4-runs
`rows/run2.sh` and `block2.sh`) with the worktree from `WT`, the lease note `agenerela realm-ab <block>` and the lease
check matching it. `OUT=<runs folder> WT=<run worktree> sh go.sh`.

**Code.** `test` at `9858f190` or later: every arm is in the code already, so no pull request needs to merge first.
Check out a fresh short-path worktree (`C:\Unity_Projects\wt-r010`) at that commit; `run.sh` opens the project outside
each lease. Record the commit.

**Machine.** The home server (RTX 4070 SUPER) through its gate, the card owner's client `agenerela-runs`, one clean
lease a block, the laptop lock `.scratch/degen-agenerela-lock`, `qwen3.5:4b` warmed first and nothing else on the
card, the laptop on mains. Per block: the lease is ours at its start and end (the kit checks, and voids the block
otherwise), and the network path (LAN or VPN) in `net.log`; compare arms within a block group only if it changes
mid-series. Never compared with request 002's (RTX 5080) or 005's numbers.

## What to record (`results.md`)

Keep every block's `summary.md`, `model.csv`, `games.csv`, `scorecard-games.csv`, `events.csv`, `storyteller.csv`
and `decisions*.jsonl`. Then

    python -I -X utf8 tools/live-runs/realm-ab/compare.py <runs> --control d --arms f,e,x

which pairs games by seed (95% interval of the difference) and prints, per game: pace (battles, provinces changing
hands, wars, peace, lead changes), events (all, dilemmas, stories replaced), voice (struck rulers naming the event,
statements naming their target, repeated word for word, words), the model's work (decisions failed or timed out,
illegal answers, calls and model seconds a turn with its median and 90th percentile, armies holding, court prompt tokens and requests over 1,600), and the economy
(buildings by kind, tax changes); then e against f and the rest pairwise; then, per arm with buildings, R6's
measures: buildings a seat by persona, the builder against the others, eta squared of persona, and build orders at the
place the moves line lists first (the scripted choice). Also: the commit, Ollama version, `size_vram`, the gate's
commit and every lease number. Send the runs folder's path to the requesting session (realm-economy-default), which
writes `results.md`, the findings entry and the defaults pull request.

**What would flip a default** (the tech lead's rules, 30 November, set before the run):

- **x** stands on its own against d: on only if no game measure is worse beyond noise and struck rulers name the event
  more often.
- **The economy goes on only together with free orders.** Free orders goes on only if f is no worse than d beyond
  noise on the game measures (length, battles, armies holding, failed or timed-out decisions, the statement measures)
  **and** model time a turn does not grow enough to hurt play: `compare.py` reports the median and the 90th percentile
  of model seconds a turn, per game (paired) and over every turn of an arm. Then the economy goes on if e is no worse
  than f the same way, and its courts build where it pays and by persona.
- **If f against d is mixed, both stay off** and the numbers go to the tech lead, who takes free orders to the lead:
  it changes how the game plays.

**Rules.** Control arm d in the same session and machine (hard rule 2); one model resident (rule 3); no default
changed during the run.
