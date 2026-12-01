#!/bin/sh
# One block, run inside degen_lease.py run --clean: warm the model, then the Unity block, with a watchdog.
# Own client agenerela-runs from 24 Nov (tech lead): the lease and every request in it use the runs key, read from
# runs.env into this process only, never printed.
set -a; . /c/Unity_Projects/agenerela/.scratch/phase4-runs/runs.env; set +a
export AGENERELA_OLLAMA_API_KEY="$AGENERELA_RUNS_API_KEY"
export AGENERELA_OLLAMA_URL=http://192.168.1.4:11436
OUT=$1; name=$2; seed=$3; index=$4; games=$5; arm=$6; extra=$7; max=$8; kind=watch
WT=${WT:-/c/Unity_Projects/wt-r009}
UNITY="/c/Program Files/Unity/Hub/Editor/6000.3.23f1/Editor/Unity.exe"
PROJECT="$(cygpath -m "$WT")/Demos/GreyBoxStrategy"
# Tech lead, 24 Nov: before and after each block, check with degen_status that the lease is still this block's.
STATUS=/c/Users/Draga/.claude/skills/degenerator/scripts/degen_status.py
leasecheck() {  # when
  r=$(python "$STATUS" --json 2>&1 | python -c "import json,sys
d=json.load(sys.stdin); l=d.get('lease') or {}
ok=l.get('client')=='agenerela-runs' and 'realm-ab $name ' in (l.get('note') or '')
c={x['name']:x.get('requests_today') for x in d.get('clients',[])}
print(('OURS' if ok else 'NOT-OURS'), d['state'], l.get('client'), l.get('note'), 'requests today: agenerela-runs', c.get('agenerela-runs'), 'agenerela', c.get('agenerela'))" 2>&1)
  echo "$(date -Iseconds) lease check $1: $r" | tee -a "$OUT/leasecheck.log"
  case "$r" in OURS*) return 0;; *) return 1;; esac
}
echo "$(date -Iseconds) lease held; warming qwen3.5:4b"
python "$WT/tools/ollama-server/ollama_remote.py" warm qwen3.5:4b || { echo "warm-up failed"; exit 5; }
python "$WT/tools/ollama-server/ollama_remote.py" ps
# Watchdog: Unity past the lease's minutes (less one) is killed, so the lease ends on time. (A sleeping background
# subshell never fired on 23 November: t1 ran on past its lease. coreutils timeout does.)
T="timeout -s KILL $(( (max - 1) * 60 ))"
leasecheck "$name start" || { echo "$(date -Iseconds) block $name: lease not ours before Unity; VOID"; exit 7; }
echo "$(date -Iseconds) block $name starting Unity"
case "$kind" in
  played)
    # shellcheck disable=SC2086
    $T "$UNITY" -batchmode -nographics -projectPath "$PROJECT" -executeMethod GreyBoxStrategy.Realm.Editor.FreeOrdersLiveCheck.RunFromCommandLine \
      -strategySeed "$seed" -strategyArmNames "$name" -strategyOut "$OUT" $extra -logFile "$OUT/$name.log" ;;
  *)
    # shellcheck disable=SC2086
    $T "$UNITY" -batchmode -nographics -projectPath "$PROJECT" -executeMethod GreyBoxStrategy.Editor.StrategyTableMenu.RunInterleavedFromCommandLine \
      -strategyTable personas -strategyModel qwen3.5:4b -strategyArms "$arm" -strategyArmNames "$name" \
      -strategyGames "$games" -strategySeed "$seed" -strategyBlock "$games" -strategyIndex "$index" -strategyOut "$OUT" $extra -logFile "$OUT/$name.log" ;;
esac
code=$?
[ $code -eq 137 ] && echo "$(date -Iseconds) block $name past $((max - 1)) min: killed"
echo "$(date -Iseconds) block $name Unity exit $code"
leasecheck "$name end" || { echo "$(date -Iseconds) block $name: lease ended early; VOID"; [ $code -eq 0 ] && code=7; }
python "$WT/tools/ollama-server/ollama_remote.py" unload --all >/dev/null 2>&1
exit $code
