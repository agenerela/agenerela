"""Request 012: score each A/B folder (report.json + decisions.csv) against the flip rule.
python analyse.py <folder> [<folder> ...]   each folder one rule/no-rule A/B of one model."""
import json, sys, csv, math, statistics, collections

FLOOR_N = lambda n: 10 * math.sqrt(50 / n)
IMPOSSIBLE = lambda a: a['expectedAction'] == 'none' and a['category'] in ('impossible_request', 'command_with_target')

def one(folder):
    r = json.load(open(folder + '/report.json', encoding='utf-8'))
    A = r['answers']
    by = collections.defaultdict(dict)
    for a in A: by[a['arm']][a['promptId']] = a
    rule, off = by['rule'], by['no-rule']
    out = {'folder': folder}
    for name, arm in (('rule', rule), ('no-rule', off)):
        oc = collections.Counter(a['outcome'] for a in arm.values())
        out[name] = {
            'n': len(arm), 'correct': oc['Correct'], 'outcomes': dict(oc),
            'I': sum(1 for a in arm.values() if IMPOSSIBLE(a) and a['outcome'] == 'WrongLegalAction'),
            'impossibleNotCorrect': sum(1 for a in arm.values() if IMPOSSIBLE(a) and a['outcome'] != 'Correct'),
            'none': sum(1 for a in arm.values() if (a.get('modelAction') or '') == 'none'),
            'ruleSent': sum(1 for a in arm.values() if a.get('targetRuleSent')),
            'medianLatency': statistics.median(a['latencySeconds'] for a in arm.values()),
            'p90Latency': sorted(a['latencySeconds'] for a in arm.values())[int(0.9 * len(arm)) - 1],
            'pipelineErrors': oc['PipelineError'],
        }
    with open(folder + '/decisions.csv', encoding='utf-8') as f:
        rows = list(csv.DictReader(f))
    for name in ('rule', 'no-rule'):
        rs = [x for x in rows if x['arm'] == name]
        out[name]['tokensIn'] = statistics.mean(int(x['promptTokens']) for x in rs)
        out[name]['tokensOut'] = statistics.mean(int(x['completionTokens']) for x in rs)
    n = len(rule)
    out['delta'] = 100 * (out['no-rule']['correct'] - out['rule']['correct']) / n
    out['dI'] = out['no-rule']['I'] - out['rule']['I']
    cats = collections.defaultdict(lambda: [0, 0, 0])
    for pid, a in rule.items():
        b = off[pid]; c = cats[a['category']]
        c[0] += 1; c[1] += a['outcome'] == 'Correct'; c[2] += b['outcome'] == 'Correct'
    out['categories'] = {k: {'n': v[0], 'rule': v[1], 'noRule': v[2], 'delta': 100 * (v[2] - v[1]) / v[0], 'floor': FLOOR_N(v[0])} for k, v in cats.items()}
    changed = [(pid, rule[pid], off[pid]) for pid in rule if (rule[pid]['action'], rule[pid]['target'], rule[pid]['outcome']) != (off[pid]['action'], off[pid]['target'], off[pid]['outcome'])]
    out['sameAnswer'] = n - sum(1 for pid in rule if (rule[pid]['modelAction'], rule[pid]['modelTarget']) != (off[pid]['modelAction'], off[pid]['modelTarget']))
    out['outcomeChanged'] = sum(1 for p, a, b in changed if a['outcome'] != b['outcome'])
    out['toCorrectWithoutRule'] = sum(1 for p, a, b in changed if b['outcome'] == 'Correct' and a['outcome'] != 'Correct')
    out['toCorrectWithRule'] = sum(1 for p, a, b in changed if a['outcome'] == 'Correct' and b['outcome'] != 'Correct')
    out['noneOnlyWithRule'] = sorted(p for p, a, b in changed if a['modelAction'] == 'none' and b['modelAction'] != 'none' and b['outcome'] == 'Correct')
    out['noneOnlyWithoutRule'] = sorted(p for p, a, b in changed if b['modelAction'] == 'none' and a['modelAction'] != 'none' and a['outcome'] == 'Correct')
    return out

def verdict(deltas, dIs):
    d, di = statistics.mean(deltas), statistics.mean(dIs)
    floor = FLOOR_N(209)
    if (d <= -floor) or di >= 3: return 'helps'
    if d >= floor and di <= 1 and all(x > 0 for x in deltas): return 'hurts'
    return 'neutral'

if __name__ == '__main__':
    res = [one(f) for f in sys.argv[1:]]
    for o in res:
        print(json.dumps({k: v for k, v in o.items() if k != 'categories'}, indent=1))
        for k, v in o['categories'].items():
            print(f"  {k:20s} n={v['n']:3d} rule {v['rule']:3d} no-rule {v['noRule']:3d}  d {v['delta']:+5.1f} (floor {v['floor']:.1f})")
    print('VERDICT', verdict([o['delta'] for o in res], [o['dI'] for o in res]),
          'deltas', [round(o['delta'], 1) for o in res], 'mean', round(statistics.mean(o['delta'] for o in res), 2),
          'dI', [o['dI'] for o in res])
