# Painted Realm A/B runs, paired by seed

The kit for [request 009](../../../docs/run-requests/009-realm-economy-event-facts/request.md): Painted Realm's
default game against arms that change one thing, `qwen3.5:4b`, seeds in blocks of four, one clean lease a block on the
home server (RTX 4070 SUPER). **For the card owner only** (the phase4-runs session), which alone takes leases.

| File | Does |
|---|---|
| `go.sh` | Every block in order: a smoke game, then `d1 f1 e1 x1 ... d5 f5 e5 x5` (the arms in its `ARMS` list). Skips blocks already done; stops before a block on low battery or with the gate unreachable, and at the first failed block |
| `run.sh` | One block: a Unity slot, the project opened outside the lease, the laptop lock, then `degen_lease.py run --clean` around `block.sh`. A block that outlived its lease, or ran under someone else's, fails |
| `block.sh` | Inside the lease: warm the model, check the lease is ours, run `StrategyTableMenu.RunInterleavedFromCommandLine` under a watchdog, check the lease again, unload |
| `compare.py` | The report: every arm against the control, paired by seed (95% interval), then the arms pairwise, then the economy as rules v2's R6 row asks |

    OUT=<runs folder> WT=<run worktree> sh go.sh
    python -I -X utf8 compare.py <runs folder> --control d --arms f,e,x

`run.sh` and `block.sh` are the storyteller run's kit (#426, 26 November) with the worktree from `WT` and the lease
note `agenerela realm-ab <block>`. The key is read from `.scratch/phase4-runs/runs.env` into the block's own process
and never printed. `compare.py` reproduces #426's table from its blocks (`--control off --arms on`) and request 005's
building and tax totals, which is how it was checked.
