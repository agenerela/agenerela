# Prints slide 14's merged pull requests a month, slide 13's distinct pull-request branches, and the PRs into main.
# Run after fetch_gh.py.
import json, os, collections as C
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data')
prs = json.load(open(os.path.join(D, 'prs.json')))
m = [p for p in prs if p['state'] == 'MERGED']
print('by month', sorted(C.Counter(p['mergedAt'][:7] for p in m).items()))
print('unique head branches', len({p['headRefName'] for p in prs}))
print('into main', sorted(p['number'] for p in m if p['baseRefName']=='main'))
