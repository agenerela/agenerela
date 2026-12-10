# Pairs the two arms' request bodies for each prompt (same messages) and says how they differ.
import json, sys, collections, difflib
bodies = []
for line in open(sys.argv[1], encoding='utf-8'):
    line = line.strip()
    if line.startswith('{'):
        bodies.append(json.loads(line))
print('bodies:', len(bodies))
groups = collections.defaultdict(list)
for b in bodies:
    groups[json.dumps(b['messages'], sort_keys=True)].append(b)
kinds = collections.Counter(); extra = collections.Counter(); sizes = []
for key, bs in groups.items():
    if len(bs) != 2:
        kinds[f'group of {len(bs)}'] += 1
        continue
    a, b = bs
    keys = [k for k in set(a) | set(b) if a.get(k) != b.get(k)]
    kinds[tuple(sorted(keys))] += 1
    if keys == ['system']:
        sa, sb = a['system'], b['system']
        longer, shorter = (sa, sb) if len(sa) > len(sb) else (sb, sa)
        sm = difflib.SequenceMatcher(None, shorter, longer)
        added = ''.join(longer[j1:j2] for op, i1, i2, j1, j2 in sm.get_opcodes() if op in ('insert', 'replace'))
        removed = ''.join(shorter[i1:i2] for op, i1, i2, j1, j2 in sm.get_opcodes() if op in ('delete', 'replace'))
        extra[(added.strip()[:60] + '...' if added else '', removed)] += 1
        sizes.append(len(added))
print('what differs between the pair:', dict(kinds))
for (added, removed), n in extra.most_common(5):
    print(n, 'pairs add:', repr(added), 'and remove:', repr(removed))
if sizes: print('added characters: min', min(sizes), 'max', max(sizes))
# one full example of the added text
for key, bs in groups.items():
    if len(bs) == 2 and bs[0]['system'] != bs[1]['system']:
        sa, sb = bs[0]['system'], bs[1]['system']
        longer, shorter = (sa, sb) if len(sa) > len(sb) else (sb, sa)
        sm = difflib.SequenceMatcher(None, shorter, longer)
        print('EXAMPLE added:', repr(''.join(longer[j1:j2] for op, i1, i2, j1, j2 in sm.get_opcodes() if op in ('insert', 'replace'))))
        break
