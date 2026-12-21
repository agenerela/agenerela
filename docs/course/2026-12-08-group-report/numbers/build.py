# Collects every number in the group report and draws its charts.
# Run from anywhere:  python build.py      (needs gh signed in, git with origin fetched, matplotlib)
# Writes ../numbers.json and ../figures/*.png. Raw API data goes to data/ (gitignored).
import collections as C, datetime as dt, json, os, subprocess
import matplotlib
matplotlib.use('Agg')
import matplotlib.pyplot as plt

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
ROOT = os.path.normpath(os.path.join(OUT, '..', '..', '..'))
FIG = os.path.join(OUT, 'figures'); DATA = os.path.join(HERE, 'data')
os.makedirs(FIG, exist_ok=True); os.makedirs(DATA, exist_ok=True)

def run(*a): return subprocess.run(list(a), capture_output=True, text=True, check=True, encoding='utf-8').stdout
def git(*a): return run('git', '-C', ROOT, *a)

MEMBERS = ['Yevhen', 'Hero', 'Maxim', 'Tim', 'Tigran', 'Hunter']
FULL = {'Yevhen': 'Yevhen Mishchenko', 'Hero': 'Hero Jaiyen', 'Maxim': 'Maxim Goloubitsky',
        'Tim': 'Timothy Brustinov', 'Tigran': 'Tigran Kolsuzyan', 'Hunter': 'Hunter Hudson'}
LOGIN = {'Draganoider': 'Yevhen', 'phupanawat': 'Hero', 'MaximGolubitsky': 'Maxim', 'TimBrustinov': 'Tim',
         'JaySlifer': 'Tigran', 'Hunaveli': 'Hunter'}
NAME = {'Yevhen Mishchenko': 'Yevhen', 'Yevhen': 'Yevhen', 'Maxim Goloubitsky': 'Maxim', 'MaximGolubitsky': 'Maxim',
        'Timothy Brustinov': 'Tim', 'TimBrustinov': 'Tim', 'phupanawat': 'Hero', 'Hero Jaiyen': 'Hero',
        'JaySlifer': 'Tigran', 'Hunaveli': 'Hunter', 'Claude': 'Claude'}
# Reference categorical palette (dataviz skill, light mode), fixed order by member.
COL = {'Yevhen': '#257de0', 'Hero': '#f47230', 'Maxim': '#00b894', 'Tim': '#f2a600', 'Tigran': '#ee7fac',
       'Hunter': '#008a17', 'Claude': '#9c9c9c', 'Unassigned': '#c8c8c8'}

# ---------- GitHub data ----------
issues = json.loads(run('gh', 'issue', 'list', '-R', 'agenerela/agenerela', '--state', 'all', '--limit', '1000', '--json',
                        'number,title,state,stateReason,assignees,createdAt,closedAt,milestone,labels'))
prs = json.loads(run('gh', 'pr', 'list', '-R', 'agenerela/agenerela', '--state', 'all', '--limit', '1000', '--json',
                     'number,title,state,author,createdAt,mergedAt,baseRefName,headRefName,mergedBy'))
miles = json.loads(run('gh', 'api', 'repos/agenerela/agenerela/milestones?state=all&per_page=100'))
json.dump({'issues': issues, 'prs': prs, 'milestones': miles}, open(os.path.join(DATA, 'github.json'), 'w'))

N = {'read_on': dt.date.today().isoformat(), 'test_head': git('rev-parse', '--short', 'origin/test').strip()}

# ---------- commits ----------
def shortlog(*rng):
    c = C.Counter()
    for line in git('log', *rng, '--format=%an').splitlines():
        c[NAME.get(line, 'unmatched:' + line)] += 1
    return c
N['commits_test_all'] = int(git('rev-list', '--count', 'origin/test'))
N['commits_test_nomerge'] = int(git('rev-list', '--count', '--no-merges', 'origin/test'))
N['commits_test_merges'] = N['commits_test_all'] - N['commits_test_nomerge']
N['commits_main_all'] = int(git('rev-list', '--count', 'origin/main'))
N['commits_every_branch_nomerge'] = int(git('rev-list', '--count', '--no-merges', '--remotes=origin'))
N['by_member_test'] = dict(shortlog('origin/test', '--no-merges'))
N['by_member_test_with_merges'] = dict(shortlog('origin/test'))
N['by_member_every_branch'] = dict(shortlog('--remotes=origin', '--no-merges'))
N['test_not_main'] = dict(shortlog('origin/test', '--not', 'origin/main'))

# Long-lived and still-present non-feature branches: commits not on test, by author.
heads = [l.split('refs/heads/')[1] for l in git('ls-remote', '--heads', 'origin').splitlines()]
N['branches_on_github'] = len(heads)
N['feature_branches_on_github'] = sum(1 for h in heads if h.split('-')[0].isdigit())
branch_auth = {}
for h in heads:
    if h in ('main', 'test'): continue
    branch_auth[h] = dict(shortlog('origin/' + h, '--no-merges', '--not', 'origin/test'))
N['branch_authors_not_on_test'] = branch_auth
first = git('log', 'origin/test', '--reverse', '--format=%ad', '--date=short').split()[0]
N['first_commit'] = first
N['last_commit'] = git('log', 'origin/test', '-1', '--format=%ad', '--date=short').strip()

# ---------- issues ----------
done = [i for i in issues if i['state'] == 'CLOSED']
N['issues_total'] = len(issues); N['issues_closed'] = len(done); N['issues_open'] = len(issues) - len(done)
assigned, solved = C.Counter(), C.Counter()
for i in issues:
    who = [LOGIN[a['login']] for a in i['assignees']] or ['Unassigned']
    for w in who:
        assigned[w] += 1
        if i['state'] == 'CLOSED': solved[w] += 1
N['issues_assigned'] = dict(assigned); N['issues_solved'] = dict(solved)
N['issues_labels'] = dict(C.Counter(l['name'] for i in issues for l in i['labels']).most_common())

# ---------- pull requests ----------
merged = [p for p in prs if p['state'] == 'MERGED']
N['prs_total'] = len(prs); N['prs_merged'] = len(merged)
N['prs_state'] = dict(C.Counter(p['state'] for p in prs))
N['prs_merged_by_base'] = dict(C.Counter(p['baseRefName'] for p in merged).most_common())
N['prs_by_author'] = dict(C.Counter(LOGIN[p['author']['login']] for p in prs))
N['prs_merged_by_author'] = dict(C.Counter(LOGIN[p['author']['login']] for p in merged))
N['prs_merged_by_merger'] = dict(C.Counter(LOGIN.get((p.get('mergedBy') or {}).get('login'), '?') for p in merged))
N['prs_merged_month'] = dict(sorted(C.Counter(p['mergedAt'][:7] for p in merged).items()))
N['prs_into_main'] = [{'n': p['number'], 'title': p['title'], 'date': p['mergedAt'][:10]}
                      for p in sorted(merged, key=lambda p: p['number']) if p['baseRefName'] == 'main']
N['pr_head_branches'] = len({p['headRefName'] for p in prs})
demo = {}
for b in ('69-living-vale', '153-gbv-v2', 'gbv-lab'):
    ps = [p for p in prs if p['baseRefName'] == b]
    into_test = [p for p in merged if p['headRefName'] == b and p['baseRefName'] == 'test']
    demo[b] = {'prs_into': len(ps), 'authors': dict(C.Counter(LOGIN[p['author']['login']] for p in ps)),
               'merged_into_test': [(p['number'], p['mergedAt'][:10]) for p in into_test]}
N['demo_branches'] = demo
# Feature branches by author of the PR that carried them
N['feature_branches_by_author'] = dict(C.Counter(LOGIN[p['author']['login']] for p in
                                       {p['headRefName']: p for p in prs}.values()))

# ---------- active days (time proxy) ----------
days = C.defaultdict(set)
for line in git('log', '--remotes=origin', '--no-merges', '--format=%an|%ad', '--date=short').splitlines():
    n, d = line.split('|'); days[NAME.get(n, n)].add(d)
for p in prs:
    days[LOGIN[p['author']['login']]].add(p['createdAt'][:10])
N['active_days'] = {k: len(v) for k, v in days.items() if k in MEMBERS}

# ---------- sprints = phase milestones ----------
sprints = []
for m in sorted(miles, key=lambda m: m['number']):
    mi = [i for i in issues if (i['milestone'] or {}).get('title') == m['title']]
    created = [i['createdAt'][:10] for i in mi]; closed = [i['closedAt'][:10] for i in mi if i['closedAt']]
    sprints.append({'title': m['title'], 'state': m['state'], 'due': (m['due_on'] or '')[:10],
                    'closed_at': (m['closed_at'] or '')[:10], 'issues': len(mi),
                    'issues_closed': sum(1 for i in mi if i['state'] == 'CLOSED'),
                    'first_issue': min(created) if created else '', 'last_close': max(closed) if closed else '',
                    'owners': dict(C.Counter(LOGIN[a['login']] for i in mi for a in i['assignees']))})
N['sprints'] = sprints
N['issues_no_milestone'] = sum(1 for i in issues if not i['milestone'])
N['issues_month'] = {'opened': dict(sorted(C.Counter(i['createdAt'][:7] for i in issues).items())),
                     'closed': dict(sorted(C.Counter(i['closedAt'][:7] for i in done).items()))}
N['tags'] = git('tag', '-l').split()
json.dump(N, open(os.path.join(OUT, 'numbers.json'), 'w'), indent=1)

# ---------- charts ----------
plt.rcParams.update({'font.family': 'Segoe UI', 'font.size': 11, 'axes.edgecolor': '#bbbbbb',
                     'axes.labelcolor': '#444444', 'xtick.color': '#555555', 'ytick.color': '#555555',
                     'axes.spines.top': False, 'axes.spines.right': False})
INK = '#191919'

def pie(counts, title, fname, unit):
    keys = [k for k in MEMBERS + ['Claude', 'Unassigned'] if counts.get(k)]
    vals = [counts[k] for k in keys]; tot = sum(vals)
    fig, ax = plt.subplots(figsize=(7.2, 4.4))
    w, _ = ax.pie(vals, colors=[COL[k] for k in keys], startangle=90, counterclock=False,
                  wedgeprops={'linewidth': 2, 'edgecolor': 'white'})
    labels = [f'{FULL.get(k, k)} — {v} {unit} ({v / tot:.0%})' for k, v in zip(keys, vals)]
    ax.legend(w, labels, loc='center left', bbox_to_anchor=(1.0, 0.5), frameon=False, fontsize=10.5)
    ax.set_title(title, loc='left', color=INK, fontsize=13, fontweight='semibold')
    ax.set_aspect('equal'); fig.tight_layout(); fig.savefig(os.path.join(FIG, fname), dpi=200, bbox_inches='tight'); plt.close(fig)

pie(N['issues_assigned'], f'Issues by assignee ({N["issues_total"]} issues)',
    'pie-issues-by-assignee.png', 'issues')
pie(N['active_days'], 'Time contribution: active days per member',
    'pie-active-days.png', 'days')
pie(N['by_member_test'], f'Commits on test by author ({N["commits_test_nomerge"]} commits, merges excluded)',
    'pie-commits.png', 'commits')

def hbar(series, title, fname, xlabel):
    fig, ax = plt.subplots(figsize=(8, 3.6))
    y = range(len(MEMBERS))
    left = [0] * len(MEMBERS)
    for name, vals, color in series:
        v = [vals.get(m, 0) for m in MEMBERS]
        ax.barh(list(y), v, left=left, color=color, height=0.6, edgecolor='white', linewidth=2, label=name)
        left = [a + b for a, b in zip(left, v)]
    for yi, tot in zip(y, left): ax.text(tot + max(left) * 0.01, yi, str(tot), va='center', color=INK, fontsize=10)
    ax.set_yticks(list(y)); ax.set_yticklabels([FULL[m] for m in MEMBERS]); ax.invert_yaxis()
    ax.set_xlabel(xlabel); ax.grid(axis='x', color='#eeeeee'); ax.set_axisbelow(True)
    ax.set_title(title, loc='left', color=INK, fontsize=13, fontweight='semibold')
    if len(series) > 1: ax.legend(frameon=False, loc='lower right')
    fig.tight_layout(); fig.savefig(os.path.join(FIG, fname), dpi=200); plt.close(fig)

hbar([('Closed', N['issues_solved'], '#257de0'),
      ('Open', {m: N['issues_assigned'].get(m, 0) - N['issues_solved'].get(m, 0) for m in MEMBERS}, '#f2a600')],
     'Issue status by assignee', 'bar-issue-status.png', 'issues')
hbar([('Merged PRs', N['prs_merged_by_author'], '#257de0')],
     f'Merged pull requests by author ({N["prs_merged"]} merged)', 'bar-prs.png', 'pull requests')

# Labels
lab = [(k, v) for k, v in N['issues_labels'].items()]
fig, ax = plt.subplots(figsize=(8, 4.2))
ax.barh([k for k, _ in lab], [v for _, v in lab], color='#257de0', height=0.6)
for i, (_, v) in enumerate(lab): ax.text(v + 0.5, i, str(v), va='center', fontsize=9.5, color=INK)
ax.invert_yaxis(); ax.grid(axis='x', color='#eeeeee'); ax.set_axisbelow(True); ax.set_xlabel('issues')
ax.set_title('Issues by label', loc='left', color=INK, fontsize=13, fontweight='semibold')
fig.tight_layout(); fig.savefig(os.path.join(FIG, 'bar-labels.png'), dpi=200); plt.close(fig)

# Activity by month: issues opened/closed and PRs merged (small multiples, one axis each)
months = sorted(set(N['issues_month']['opened']) | set(N['issues_month']['closed']) | set(N['prs_merged_month']))
lab_m = [dt.date(int(m[:4]), int(m[5:]), 1).strftime('%b') for m in months]
fig, axs = plt.subplots(1, 2, figsize=(9, 3.4))
x = range(len(months)); w = 0.38
axs[0].bar([i - w / 2 for i in x], [N['issues_month']['opened'].get(m, 0) for m in months], w, color='#257de0', label='Opened')
axs[0].bar([i + w / 2 for i in x], [N['issues_month']['closed'].get(m, 0) for m in months], w, color='#00b894', label='Closed')
axs[0].set_title('Issues a month', loc='left', color=INK, fontweight='semibold'); axs[0].legend(frameon=False)
axs[1].bar(list(x), [N['prs_merged_month'].get(m, 0) for m in months], 0.6, color='#257de0')
for i, m in enumerate(months): axs[1].text(i, N['prs_merged_month'].get(m, 0) + 3, str(N['prs_merged_month'].get(m, 0)), ha='center', fontsize=9.5)
axs[1].set_title('Pull requests merged a month', loc='left', color=INK, fontweight='semibold')
for a in axs: a.set_xticks(list(x)); a.set_xticklabels(lab_m); a.grid(axis='y', color='#eeeeee'); a.set_axisbelow(True)
fig.tight_layout(); fig.savefig(os.path.join(FIG, 'bar-monthly.png'), dpi=200); plt.close(fig)

# Roadmap: one bar per phase milestone, from its first issue to its close (or due date while open),
# a tick at the due date, and the release tags under the axis.
D = lambda s: dt.date.fromisoformat(s)
fig, ax = plt.subplots(figsize=(10, 4.6))
rows = list(reversed(sprints))
prev_due = {}
for a, b in zip(sprints, sprints[1:]): prev_due[b['title']] = D(a['due'])
for yi, s in enumerate(rows):
    if s['issues'] == 0 and s['state'] == 'open': start = prev_due[s['title']]
    else: start = min(D(s['first_issue'] or '2026-09-06'), D(s['due']))
    end = D(s['closed_at'] or s['due']); color = '#00b894' if s['state'] == 'closed' else '#257de0'
    if s['title'].startswith('Phase 0'): start = D('2026-09-03'); end = D('2026-09-06')
    ax.barh(yi, (end - start).days or 2, left=start, color=color, height=0.55)
    ax.plot([D(s['due'])], [yi], marker='|', markersize=16, color=INK)
    txt = (f"{s['issues_closed']}/{s['issues']} issues closed" if s['issues'] else ('set-up, no issues' if s['state'] == 'closed' else 'no issues yet')) + (f", reached {s['closed_at']}" if s['state'] == 'closed' else '')
    ax.text(max(end, D(s['due'])) + dt.timedelta(days=3), yi, txt, va='center', fontsize=9, color='#444444')
ax.set_yticks(range(len(rows))); ax.set_yticklabels([s['title'] for s in rows], fontsize=9.5)
today = dt.date.today(); ax.axvline(today, color='#ec4647', linewidth=1.2)
ax.text(today, len(rows) - 0.4, ' today', color='#ec4647', fontsize=9)
ax.set_xlim(D('2026-09-01'), D('2027-06-20')); ax.grid(axis='x', color='#eeeeee'); ax.set_axisbelow(True)
import matplotlib.dates as md
ax.xaxis.set_major_locator(md.MonthLocator()); ax.xaxis.set_major_formatter(md.DateFormatter('%b %Y'))
plt.setp(ax.get_xticklabels(), fontsize=9)
ax.set_title('Roadmap: phase milestones (green = reached, blue = planned; | = due date)', loc='left',
             color=INK, fontsize=12, fontweight='semibold')
fig.tight_layout(); fig.savefig(os.path.join(FIG, 'roadmap.png'), dpi=200); plt.close(fig)
print(json.dumps({k: N[k] for k in ('commits_test_all', 'commits_test_nomerge', 'by_member_test', 'issues_total',
      'issues_closed', 'issues_assigned', 'issues_solved', 'prs_total', 'prs_merged', 'active_days')}, indent=1))
