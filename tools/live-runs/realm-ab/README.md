# Painted Realm A/B runs, paired by seed

The kit for [request 010](../../../docs/run-requests/010-realm-economy-event-facts/request.md) and
[request 011](../../../docs/run-requests/011-realm-army-voice/request.md): Painted Realm's
default game against arms that change one thing, `qwen3.5:4b`, seeds in blocks of four, one clean lease a block on the
home server (RTX 4070 SUPER). **For the card owner only** (the phase4-runs session), which alone takes leases.

| File | Does |
|---|---|
| `go.sh` | Every block in order: a smoke game, then the request's arms block by block, `REQUEST=010` (the default) `d1 f1 e1 x1 ... d5 f5 e5 x5`, `REQUEST=011` `c1 a1 s1 ... c5 a5 s5`. Skips blocks already done; stops before a block on low battery or with the gate unreachable, and at the first failed block. 010's `d` and `x` pass `FreeOrders=false`, the default where they were played, so they stay the writs turn on a later commit |
| `run.sh` | One block: a Unity slot, the project opened outside the lease, the laptop lock, then `degen_lease.py run --clean` around `block.sh`. A block that outlived its lease, or ran under someone else's, fails |
| `block.sh` | Inside the lease: warm the model, check the lease is ours, run `StrategyTableMenu.RunInterleavedFromCommandLine` under a watchdog, check the lease again, unload |
| `compare.py` | The report: every arm against the control, paired by seed (95% interval), then the arms pairwise, then the economy as rules v2's R6 row asks. Since request 011 it also splits a game's repeats word for word by the request that said them |
| `repeats.py` | Where an arm's repeats come from (findings, 9 December): by request kind, by the army's place in its ruler's turn, same turn or earlier, whether own lines had shown the line, by turn band, and the share if some requests had said nothing (arithmetic only) |

    OUT=<runs folder> WT=<run worktree> sh go.sh                 # request 010
    python -I -X utf8 compare.py <runs folder> --control d --arms f,e,x
    REQUEST=011 OUT=<runs folder> WT=<run worktree> sh go.sh     # request 011
    python -I -X utf8 compare.py <runs folder> --control c --arms a,s
    python -I -X utf8 repeats.py <runs folder> --arms c,a,s

`run.sh` and `block.sh` are the storyteller run's kit (#426, 26 November) with the worktree from `WT` and the lease
note `agenerela realm-ab <block>`. The key is read from `.scratch/phase4-runs/runs.env` into the block's own process
and never printed. `compare.py` reproduces #426's table from its blocks (`--control off --arms on`) and request 005's
building and tax totals, which is how it was checked.
