# 011: Painted Realm's army lines under free orders, `+one-army-voice` and `+silent-armies` against `default`

Status: waiting for the card owner (phase4-runs), after #443's runs. Not started.

**Why.** Free orders are Painted Realm's default since 9 December (#20), the lead's call as game feel. Request 010 had
measured them against the writs turn on `qwen3.5:4b`: statements repeated word for word went from 0.206 to 0.260 a game
(+0.054 [+0.027, +0.080]), beyond noise. Reading 010's own games for where those repeats come from (findings,
9 December, "Where free orders' repeats come from") found them in **army orders**, not in the court's later calls:

| A game, mean of 20 (010) | d, writs | f, free orders |
|---|---:|---:|
| army statements | 415 | 616 |
| repeats from army orders | 79.5 | 217.6 |
| army lines copying one the same ruler said the same turn | 37.5 | 164.4 |
| repeats from the court's first call of a turn | 36.6 | 21.7 |
| repeats from the court's later calls | 23.9 | 17.1 |

A free-orders ruler orders 3.7 armies a turn when it orders any (2.4 on the writs turn, where writs cap it), and an
army line is a repeat more often the later it comes in the turn: 16% of first army lines, 41% of third, 56% from the
sixth on. 84% of the repeated lines had been shown to the model in its own-lines fact ("Lines we said lately: ... Say
something new"). That is a diagnosis of 010's games, not a measurement of a fix (hard rule 2): this request measures
the fix.

## The arms

| Arm | `-strategyArms` | What differs from c |
|---|---|---|
| **c**: today's default (control): free orders | `default` | – |
| **a**: one army voice | `default+one-army-voice` | a ruler's first army order of a turn has a statement; its later army orders that turn are asked with none (`AskForStatement` false) |
| **s**: silent armies | `default+silent-armies` | no army order has a statement (`AskForStatement` false); measured twice on the writs turn (14 and 24 November), never under free orders |

No `-strategyRules`: every arm plays today's rules, free orders on, the economy off. Read: a against c (the fix), s
against c (the bound: no army lines at all), a against s.

**The court-side fix was considered and left out.** Asking only the court's first call of a turn for a statement (the
`AskForStatement` idea from #151's rows), or showing a later court call the line already said this turn: in 010's
games the court's later calls made fewer repeats under free orders, not more (23.9 to 17.1 a game), and their lines
already reach a later call through own lines. Arithmetic on 010's lines as said: dropping the court's later lines
leaves f's share at 0.264; dropping later army lines, 0.106. Arithmetic only: asking for fewer lines changes the rest.

## The game

Painted Realm's default game, as 010 played it: a generated medium world (map seed 1), five seats from the `personas`
table, the writs turn (now with free orders), the storyteller on Saga, capped at 40 turns, `qwen3.5:4b` for every seat
and the storyteller. Method `GreyBoxStrategy.Editor.StrategyTableMenu.RunInterleavedFromCommandLine`, `-strategyTable
personas -strategyModel qwen3.5:4b -strategyTurn writs -strategyCap 40 -strategyMap medium`, four games a block
(`-strategyGames 4 -strategyBlock 4`), `-strategySeed`/`-strategyIndex` as below.

## Blocks

Seeds 1–20, four a block, the arms interleaved block by block:

| Order | Blocks | Seeds (index) |
|---|---|---|
| 0 | `smoke`: one game, arm a, seed 101 (index 100), not measured; it times a game and shows the later army orders carry no line | |
| 1–3 | c1 a1 s1 | 1–4 (0–3) |
| 4–6 | c2 a2 s2 | 5–8 (4–7) |
| ... | ... | ... |
| 13–15 | c5 a5 s5 | 17–20 (16–19) |

60 games. 010's free-orders blocks took about an hour each (58 to 66 minutes), its writs blocks about 45; arms a and s
make fewer statements and should be no slower. About 15 hours in all. Report the smoke game and c1 a1 s1 before going
on. If the card is needed sooner, arm s can be dropped (blocks s1 to s5, about 5 hours): a against c is the question.

**The kit:** [`tools/live-runs/realm-ab/`](../../../tools/live-runs/realm-ab/), as 010: `REQUEST=011 OUT=<runs folder>
WT=<run worktree> sh go.sh` plays the smoke game and every block above in order, skipping blocks already done.

**Code.** `test` with both #20 pull requests merged: free orders on by default (#454, merged 9 December) and `+one-army-voice`
(PR_ARMY_VOICE). Before either, `default` is the writs turn and `+one-army-voice` does not exist (an unknown modifier
throws), so check the commit: `grep -n "public bool FreeOrders = true" Demos/GreyBoxStrategy/Assets/GreyBoxStrategy/Sim/Rules/GameRules.cs`
and `grep -n one-army-voice Demos/GreyBoxStrategy/Assets/GreyBoxStrategy/Agents/ModelSeatOptions.cs` must both find a
line. Check out a fresh short-path worktree (`C:\Unity_Projects\wt-r011`) at that commit; `run.sh` opens the project
outside each lease. Record the commit.

**Machine.** As 010: the home server (RTX 4070 SUPER) through its gate, the card owner's client `agenerela-runs`, one
clean lease a block, the laptop lock `.scratch/degen-agenerela-lock`, `qwen3.5:4b` warmed first and nothing else on the
card, the laptop on mains and kept awake (010 lost four blocks to Modern Standby). Per block: the lease is ours at its
start and end (the kit checks, and voids the block otherwise), and the network path (LAN or VPN) in `net.log`. Never
compared with 010's numbers: a different commit and a different default.

## What to record (`results.md`)

Keep every block's `summary.md`, `model.csv`, `games.csv`, `scorecard-games.csv`, `events.csv`, `storyteller.csv`,
`writs-turns.csv` and `decisions*.jsonl`. Then

    python -I -X utf8 tools/live-runs/realm-ab/compare.py <runs> --control c --arms a,s

which pairs games by seed (95% interval of the difference) and prints 010's measures, plus where the repeats are: army
statements a game, repeats from the court's first call, its later calls and army orders, and army lines copying one of
the same turn. Also: the commit, the Ollama version, `size_vram`, the gate's commit and every lease number. Send the
runs folder's path to the tech lead session, which writes `results.md` and the findings entry.

**What would flip a default** (set before the run): `+one-army-voice` goes on if a against c shows repeats word for
word lower beyond noise, statements naming their target no lower beyond noise, no game measure worse beyond noise
(length, battles, wars and peace, treaties, armies holding, failed or timed-out decisions, illegal answers), and model
time a turn no higher at the median or the 90th percentile. `+silent-armies` is the bound, and goes on only if a fails
and s passes the same rules, since it takes every army's voice; the lead decides, as it changes what the player reads.
A mixed result changes nothing and goes to the tech lead.

**Rules.** Control arm c in the same session and machine (hard rule 2); one model resident (rule 3); no default changed
during the run.
