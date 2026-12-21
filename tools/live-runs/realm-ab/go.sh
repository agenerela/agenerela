#!/bin/sh
# Requests 010 and 011 (docs/run-requests/): for the card owner (phase4-runs) only, which alone takes leases. Painted
# Realm's default game (a generated medium world, map seed 1, five personas seats, the writs turn, the storyteller on
# Saga), qwen3.5:4b, cap 40, seeds 1-20 in blocks of 4, one lease a block, the arms interleaved block by block. Skips
# blocks already done; stops at the first failed block, or before a block on low battery or with the gate unreachable.
#   REQUEST=011 OUT=<runs folder> WT=<run worktree> sh go.sh      (REQUEST defaults to 010, as it was played)
K=$(cd "$(dirname "$0")" && pwd)
REQUEST=${REQUEST:-010}
OUT=${OUT:-/c/Unity_Projects/agenerela/.scratch/r$REQUEST/runs}
export WT=${WT:-/c/Unity_Projects/wt-r$REQUEST}
C="-strategyTurn writs -strategyCap 40 -strategyMap medium"
# arm letter | -strategyArms | extra arguments | max minutes a block (four games)
case $REQUEST in
010)
  # Played on test 9858f190, where default was the writs turn. FreeOrders=false, the default there, keeps d and x the
  # writs turn on a later commit, where free orders are the default (9 December).
  ARMS="d|default|-strategyRules FreeOrders=false|110
f|default|-strategyRules FreeOrders=true|150
e|default|-strategyRules FreeOrders=true;Economy=true|150
x|default+event-facts|-strategyRules FreeOrders=false|110"
  SMOKE="smoke|101|100|1|default|60|$C -strategyRules FreeOrders=true;Economy=true" ;;
011)
  # Free orders are default from #20's flip (9 December); the arms change only who speaks among the army orders.
  ARMS="c|default||150
a|default+one-army-voice||150
s|default+silent-armies||150"
  SMOKE="smoke|101|100|1|default+one-army-voice|60|$C" ;;
*) echo "unknown REQUEST $REQUEST" >&2; exit 2 ;;
esac
log() { echo "$(date -Iseconds) $*" | tee -a "$OUT/go.out"; }
mkdir -p "$OUT"
one() {  # spec
  spec=$1; name=${spec%%|*}
  if [ -f "$OUT/$name/summary.md" ]; then log "$name already done, skipped"; return 0; fi
  set -- $(powershell -NoProfile -Command "\$b=Get-CimInstance Win32_Battery; \"\$(\$b.BatteryStatus) \$(\$b.EstimatedChargeRemaining) \$(\$b.EstimatedRunTime)\"" | tr -d '\r')
  st=$1; pct=$2; rt=$3
  if [ "$st" = "1" ] && { [ "$pct" -lt 45 ] || [ "$rt" -lt 50 ]; }; then log "STOP before $name: on battery, $pct%, about $rt min left"; return 9; fi
  curl -s -m 8 http://192.168.1.4:8291/status.json | grep -q '"state"' || { log "STOP before $name: gate unreachable"; return 8; }
  if ipconfig | grep -q "IPv4.*: 192\.168\.1\."; then net=LAN; else net=VPN; fi
  [ "$st" = "1" ] && pw="battery $pct%" || pw="mains"
  echo "$name start $(date -Iseconds) net=$net power=$pw" >> "$OUT/net.log"; log "$name: start, $net, $pw"
  sh "$K/run.sh" "$OUT" "$spec" >> "$OUT/runner.out" 2>&1; code=$?
  echo "$name end $(date -Iseconds) exit=$code" >> "$OUT/net.log"; log "$name: exit $code"
  return $code
}
# The smallest slice: one game on seed 101 (not a measured seed), to time a game: 010's with the economy, 011's arm a.
specs="$SMOKE"
for b in 1 2 3 4 5; do
  seed=$(( (b - 1) * 4 + 1 )); index=$(( (b - 1) * 4 ))
  specs="$specs
$(echo "$ARMS" | while IFS='|' read -r letter arm extra max; do echo "$letter$b|$seed|$index|4|$arm|$max|$C $extra"; done)"
done
echo "$specs" | while IFS= read -r spec; do
  one "$spec" || { log "stopped at ${spec%%|*}"; exit 1; }
done
log "=== request $REQUEST runs done"
