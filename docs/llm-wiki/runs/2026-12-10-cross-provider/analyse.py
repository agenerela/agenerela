"""Request 013: qwen and Claude on one commit, in one sitting. Reads every block folder (report.json and
decisions.csv), and prints what results.md asks for.

    python analyse.py qwen-1 claude-1 qwen-2 claude-2 qwen-3 claude-3

- per model and round: correct of 209 and the five outcomes, and the mean of the rounds;
- each model against qwen3.5:4b, paired by prompt: each prompt's share of rounds answered correctly, model minus
  4B, mean +- 1.96 standard errors (the stats page's method, with the rounds averaged first), and per round;
- latency median and p90 per model and per provider;
- tokens a decision and dollars per 1,000 decisions, from the decisions' own usage;
- the conditions a verdict depends on: commit, Ollama version, residency, rule sent, pipeline errors.
"""
import collections, csv, json, math, statistics, sys

OUTCOMES = ['Correct', 'WrongLegalAction', 'ContainedByGuard', 'RejectedWhenActionExpected', 'PipelineError']
MODEL = {'q4': 'qwen3.5:4b', 'q2': 'qwen3.5:2b', 'haiku': 'claude-haiku-5-5', 'sonnet': 'claude-sonnet-5-5'}
ORDER = ['q4', 'q2', 'haiku', 'sonnet']
PROVIDER = {'q4': 'Ollama, home server over the LAN', 'q2': 'Ollama, home server over the LAN',
            'haiku': 'Claude API over the internet', 'sonnet': 'Claude API over the internet'}


def pct(xs, p):
    xs = sorted(xs); k = (len(xs) - 1) * p; f = int(k); c = min(f + 1, len(xs) - 1)
    return xs[f] + (xs[c] - xs[f]) * (k - f)


def paired(base, mine):
    """base, mine: {promptId: value in [0, 1]}. Mean difference in points with a 95% interval."""
    ids = sorted(set(base) & set(mine))
    d = [mine[i] - base[i] for i in ids]
    mean = statistics.mean(d); sd = statistics.stdev(d) if len(d) > 1 else 0.0; se = sd / math.sqrt(len(d))
    return 100 * mean, 100 * (mean - 1.96 * se), 100 * (mean + 1.96 * se), len(ids)


def main(folders):
    answers = collections.defaultdict(dict)   # (arm, round) -> {promptId: answer}
    rows = []                                  # decisions.csv rows
    conditions = []
    for folder in folders:
        r = json.load(open(folder + '/report.json', encoding='utf-8'))
        with open(folder + '/decisions.csv', encoding='utf-8') as f:
            rs = list(csv.DictReader(f))
        rnd = rs[0]['round']
        rows += rs
        for a in r['answers']:
            answers[(a['arm'], rnd)][a['promptId']] = a
        c = r['conditions']
        conditions.append((folder, rnd, c))

    print('## Conditions')
    for folder, rnd, c in conditions:
        print(f"- {folder} (round {rnd}): {c['startedUtc']} to {c['finishedUtc']}, framework {c['frameworkVersion']}, "
              f"order {c['order']}, set commit {c['setCommit'][:8]}{' (uncommitted changes)' if c['setUncommitted'] else ''}, "
              f"{c['prompts']} prompts, cancelled {c.get('cancelled', False)}, warnings {c['warnings']}")
        for arm in c['arms']:
            res = '; '.join(f"{x['when']}: " + (', '.join(f"{m['name']} {m['sizeVram']}/{m['size']}" for m in x['models']) or (x['note'] or 'none'))
                            for x in arm.get('residency') or [])
            print(f"  - {arm['name']}: {arm['provider']} {arm['model']} answered by {arm['modelsAnswered']}, version {arm.get('providerVersion')}, "
                  f"checkTarget {arm['checkTarget']}, targetRule {arm.get('targetRule')}, unloaded {arm.get('unloaded')}; residency: {res}")
    sent = sum(1 for x in rows if x['targetRuleSent'] == '1')
    print(f"- target rule sent: {sent} decisions (must be 0)")

    rounds = sorted({rnd for (_, rnd) in answers})
    arms = [a for a in ORDER if any((a, rnd) in answers for rnd in rounds)]

    print('\n## Correct of 209 and the five outcomes')
    print('| Model | Round | ' + ' | '.join(OUTCOMES) + ' |')
    print('|---|---|' + '---:|' * len(OUTCOMES))
    for arm in arms:
        counts = []
        for rnd in rounds:
            got = answers.get((arm, rnd))
            if not got: continue
            oc = collections.Counter(a['outcome'] for a in got.values())
            counts.append(oc)
            print(f"| {MODEL[arm]} | {rnd} | " + ' | '.join(str(oc[o]) for o in OUTCOMES) + ' |')
        print(f"| {MODEL[arm]} | mean | " + ' | '.join(f"{statistics.mean(c[o] for c in counts):.1f}" for o in OUTCOMES) + ' |')

    print('\n## Against qwen3.5:4b, paired by prompt (95% interval, points)')
    print('| Model | Rounds averaged | ' + ' | '.join(f'Round {r}' for r in rounds) + ' | Prompts better / worse (averaged) |')
    print('|---|---|' + '---|' * len(rounds) + '---|')
    share = {}
    for arm in arms:
        per = collections.defaultdict(list)
        for rnd in rounds:
            for pid, a in answers.get((arm, rnd), {}).items():
                per[pid].append(1 if a['outcome'] == 'Correct' else 0)
        share[arm] = {pid: statistics.mean(v) for pid, v in per.items()}
    for arm in arms:
        if arm == 'q4': continue
        m, lo, hi, n = paired(share['q4'], share[arm])
        cells = []
        for rnd in rounds:
            b = {p: 1 if a['outcome'] == 'Correct' else 0 for p, a in answers.get(('q4', rnd), {}).items()}
            x = {p: 1 if a['outcome'] == 'Correct' else 0 for p, a in answers.get((arm, rnd), {}).items()}
            if b and x:
                rm, rlo, rhi, _ = paired(b, x); cells.append(f"{rm:+.1f} [{rlo:+.1f}, {rhi:+.1f}]")
            else:
                cells.append('-')
        better = sum(1 for p in share['q4'] if p in share[arm] and share[arm][p] > share['q4'][p])
        worse = sum(1 for p in share['q4'] if p in share[arm] and share[arm][p] < share['q4'][p])
        verdict = 'better, beyond chance' if lo > 0 else 'worse, beyond chance' if hi < 0 else 'no clear difference'
        print(f"| {MODEL[arm]} | {m:+.1f} [{lo:+.1f}, {hi:+.1f}], {verdict} (n={n}) | " + ' | '.join(cells) + f" | {better} / {worse} |")

    print('\n## Per category, correct share averaged over rounds (%)')
    cats = sorted({a['category'] for got in answers.values() for a in got.values()})
    print('| Category | n | ' + ' | '.join(MODEL[a] for a in arms) + ' |')
    print('|---|---:|' + '---:|' * len(arms))
    for cat in cats:
        ids = [p for p, a in answers[('q4', rounds[0])].items() if a['category'] == cat] if ('q4', rounds[0]) in answers else []
        cells = [f"{100 * statistics.mean(share[a][p] for p in ids if p in share[a]):.1f}" if ids else '-' for a in arms]
        print(f"| {cat} | {len(ids)} | " + ' | '.join(cells) + ' |')

    print('\n## Latency (seconds a decision, every round) and tokens and cost')
    print('| Model | Where | Median | p90 | Tokens in, mean | Tokens out, mean | $ per 1,000 decisions |')
    print('|---|---|---:|---:|---:|---:|---:|')
    by_provider = collections.defaultdict(list)
    for arm in arms:
        rs = [x for x in rows if x['arm'] == arm and int(x['promptTokens']) >= 0]
        lat = [float(x['latencySeconds']) for x in rs]
        by_provider[PROVIDER[arm]] += lat
        tin = statistics.mean(int(x['promptTokens']) for x in rs)
        tout = statistics.mean(int(x['completionTokens']) for x in rs)
        cost = 1000 * statistics.mean(float(x['costUsd']) for x in rs)
        print(f"| {MODEL[arm]} | {PROVIDER[arm]} | {statistics.median(lat):.2f} | {pct(lat, 0.9):.2f} | {tin:.0f} | {tout:.1f} | {cost:.3f} |")
    for where, lat in by_provider.items():
        print(f"| all of {where} | | {statistics.median(lat):.2f} | {pct(lat, 0.9):.2f} | | | |")
    spent = sum(float(x['costUsd']) for x in rows)
    print(f"\nScored decisions cost ${spent:.4f} (the XP-COST lines add the warm-ups).")


if __name__ == '__main__':
    main(sys.argv[1:])
