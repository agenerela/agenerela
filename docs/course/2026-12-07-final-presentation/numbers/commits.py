# Commits per member, counting every commit that reached GitHub: on test, on any other branch, and in
# any pull request, open, closed or merged, so commits a squash merge folded away still count.
# Merge commits are left out. Run: python commits.py   (needs gh, signed in, and git with origin fetched).
# Writes data/pr_commits.json (not committed) and prints the counts slide 17 uses.
import collections, json, os, subprocess
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'data')
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', '..'))
os.makedirs(D, exist_ok=True)
Q = '''query($c:String){repository(owner:"agenerela",name:"agenerela"){pullRequests(first:10,after:$c){pageInfo{hasNextPage endCursor}
nodes{number state author{login} commits(first:100){totalCount nodes{commit{oid parents{totalCount} author{user{login} email name}}}}}}}}'''
prs, c = [], None
while True:
    a = ['gh', 'api', 'graphql', '-f', 'query=' + Q] + (['-F', 'c=' + c] if c else [])
    d = json.loads(subprocess.run(a, capture_output=True, text=True, check=True).stdout)['data']['repository']['pullRequests']
    prs += d['nodes']
    if not d['pageInfo']['hasNextPage']: break
    c = d['pageInfo']['endCursor']
json.dump(prs, open(os.path.join(D, 'pr_commits.json'), 'w'))
# A pull request lists at most 100 commits here; the longer ones (all the lead's) are on test anyway.
print('PRs', len(prs), '; over 100 commits:', [p['number'] for p in prs if p['commits']['totalCount'] > 100])
LOGIN = {'Draganoider': 'Yevhen', 'phupanawat': 'Hero', 'MaximGolubitsky': 'Maxim', 'TimBrustinov': 'Tim', 'JaySlifer': 'Tigran', 'Hunaveli': 'Hunter'}
EMAIL = {'draganoider': 'Yevhen', 'herojdai': 'Hero', 'mak9golub': 'Maxim', 'timbrustinov': 'Tim', 'tigrankolsuzyan': 'Tigran',
         'jayslifer': 'Tigran', 'hunter.hudson': 'Hunter', 'anthropic': 'Claude'}
def who(login, email, name):
    if login in LOGIN: return LOGIN[login]
    for k, v in EMAIL.items():
        if k in (email or '').lower(): return v
    return f'unmatched: {name} <{email}>'
def git(*a): return subprocess.run(['git', '-C', ROOT] + list(a), capture_output=True, text=True, check=True).stdout
by = {}
for line in git('log', '--remotes=origin', '--no-merges', '--format=%H|%ae|%an').splitlines():
    h, e, n = line.split('|', 2); by[h] = who(None, e, n)
for p in prs:
    for n in p['commits']['nodes']:
        cm = n['commit']
        if cm['parents']['totalCount'] > 1: continue
        a = cm['author']
        by.setdefault(cm['oid'], who((a.get('user') or {}).get('login'), a.get('email'), a.get('name')))
on_test = set(git('log', 'origin/test', '--no-merges', '--format=%H').split())
every = collections.Counter(by.values())
test = collections.Counter(v for h, v in by.items() if h in on_test)
print(f'every commit {sum(every.values())}, on test {len(on_test)}')
for k, v in every.most_common(): print(f'  {k:8} every {v:5}   on test {test[k]:5}')
