#!/bin/sh
# Painted Realm A/B blocks on the home server (RTX 4070 SUPER), one clean lease a block (tech lead, 23 November).
#   sh run.sh <out> <spec> [<spec> ...]
# spec "name|seed|index|games|arm|max|extra": one arm, games seeds from seed, one lease, StrategyTableMenu interleaved.
# Per block: take a Unity slot, then degen_lease.py run --clean around (warm qwen3.5:4b; the Unity block), release both.
# The key is never on a command line: Unity, ollama_remote.py and degen_lease.py read it from the environment.
REPO=/c/Unity_Projects/agenerela
WT=${WT:-/c/Unity_Projects/wt-r010}; export WT
WIN_WT=$(cygpath -m "$WT")
SLOT=$REPO/.scratch/unity-slot
LEASE=/c/Users/Draga/.claude/skills/degenerator/scripts/degen_lease.py
STATUS=/c/Users/Draga/.claude/skills/degenerator/scripts/degen_status.py
HERE=$(cd "$(dirname "$0")" && pwd)
OUT=$1; shift
mkdir -p "$OUT"
H=""
L=""
LOCK=$REPO/.scratch/degen-agenerela-lock
release_slot() { [ -n "$H" ] && rm -rf "$H"; H=""; }
release_lock() { [ -n "$L" ] && rm -rf "$L"; L=""; }
trap 'release_slot; release_lock' EXIT
trap 'release_slot; release_lock; exit 130' INT TERM

for spec in "$@"; do
  name=$(echo "$spec" | cut -d'|' -f1); seed=$(echo "$spec" | cut -d'|' -f2); index=$(echo "$spec" | cut -d'|' -f3)
  games=$(echo "$spec" | cut -d'|' -f4); arm=$(echo "$spec" | cut -d'|' -f5); max=$(echo "$spec" | cut -d'|' -f6); extra=$(echo "$spec" | cut -d'|' -f7); kind=watch
  if [ -f "$OUT/$name/summary.md" ]; then echo "$(date -Iseconds) $name done already; skipping"; continue; fi
  while [ -e "$SLOT/pause" ]; do echo "$(date -Iseconds) unity-slot pause; waiting"; sleep 60; done
  until [ "$(powershell -NoProfile -Command "[int]((Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory/1MB)" | tr -d '\r')" -ge 4 ]; do echo "$(date -Iseconds) under 4 GB free; waiting"; sleep 60; done
  until { mkdir "$SLOT/held-1" 2>/dev/null && H=$SLOT/held-1; } || { mkdir "$SLOT/held-2" 2>/dev/null && H=$SLOT/held-2; }; do sleep 15; done
  echo "phase4-runs session for request 010, GreyBoxStrategy block $name in $WT under a home-server lease, since $(date)" > "$H/owner.txt"
  # Open the project once outside the lease, so import and compile never spend lease time (23 November: t1's start
  # took 53 min on a starved laptop, past its lease).
  echo "$(date -Iseconds) block $name: opening the project outside the lease"
  "/c/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "$WIN_WT/Demos/GreyBoxStrategy" -logFile "$OUT/$name.open.log"
  echo "$(date -Iseconds) block $name: project open exit $?, $(grep -o 'Loading completed in [0-9.]* seconds' "$OUT/$name.open.log")"
  { echo "## $name before"; python "$STATUS" --json 2>&1 | python -c "import json,sys; d=json.load(sys.stdin); print('gate', d['gate']['commit'], '| card', d['gpu']['name'], '| state', d['state'], '| lease', d['lease'])"; } >> "$OUT/gate.log"
  # The laptop-side lock every agenerela lease takes (agreed with the Phase 4 runs session, 23 November): a lease is
  # per client, so two agenerela sessions would otherwise join each other's.
  # Only the card owner named in queue.md takes leases (tech lead, 23 November).
  until grep -m1 "^Card owner:" $REPO/.scratch/phase4-runs/queue.md | grep -q "^Card owner: phase4-runs"; do echo "$(date -Iseconds) card not ours in queue.md; waiting"; sleep 60; done
  until mkdir "$LOCK" 2>/dev/null; do echo "$(date -Iseconds) agenerela lease lock held: $(head -1 "$LOCK/owner.txt" 2>/dev/null); waiting"; sleep 30; done
  L=$LOCK
  echo "phase4-runs session (hungry-hermann), block $name, since $(date)" > "$L/owner.txt"
  echo "$(date -Iseconds) block $name ($arm, $games games from seed $seed, index $index, $extra): taking a clean lease, max $max min"
  started=$(date +%s)
  python "$LEASE" --env-file "$REPO/.scratch/phase4-runs/runs.env" --key-env AGENERELA_RUNS_API_KEY --url http://192.168.1.4:11436 \
    run --clean --max "$max" --wait 600 --note "agenerela realm-ab $name ($arm), qwen3.5:4b" -- \
    sh "$HERE/block.sh" "$OUT" "$name" "$seed" "$index" "$games" "$arm" "$extra" "$max" > "$OUT/$name.lease.log" 2>&1
  code=$?
  # A lease that ended before the block did leaves part of the block unleased: not a clean measurement.
  if [ $code -eq 0 ] && grep -q "touch failed\|had already ended" "$OUT/$name.lease.log"; then echo "block $name outlived its lease"; code=6; fi
  # A lease another agenerela session already held (same client, same key) is not this block's: its requests share
  # the card (23 November, t3 under "phase 4 A/B: gate").
  if grep -q "already held lease" "$OUT/$name.lease.log"; then echo "block $name ran under another session's lease"; code=7; fi
  cat "$OUT/$name.lease.log" | grep -v "^GreyBoxStrategy" | tail -15
  { echo "## $name after (exit $code)"; python "$STATUS" --json 2>&1 | python -c "import json,sys; d=json.load(sys.stdin); print('gate', d['gate']['commit'], '| state', d['state'], '| lease', d['lease'])"; } >> "$OUT/gate.log"
  release_lock
  release_slot
  echo "$(date -Iseconds) block $name exit $code, $(( ($(date +%s) - started) / 60 )) min"
  if [ $code -ne 0 ]; then echo "block $name failed: stopping"; exit $code; fi
done
echo "$(date -Iseconds) runner finished"
