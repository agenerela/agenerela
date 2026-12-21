"""Validate the AI annotator's blind answers, write them as labels/<annotator>/, and score agreement.

python apply_and_compare.py <answers.json> [--write]
"""
import collections, json, os, sys
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "labelling"))
import label

def kappa(pairs):
    n = len(pairs)
    if not n: return float("nan"), 0, 0
    same = sum(a == b for a, b in pairs)
    po = same / n
    ca, cb = collections.Counter(a for a, _ in pairs), collections.Counter(b for _, b in pairs)
    pe = sum(ca[k] * cb[k] for k in ca) / (n * n)
    return ((po - pe) / (1 - pe) if pe < 1 else 1.0), same, n

ps = label.PromptSet()
src = json.load(open(sys.argv[1], encoding="utf-8"))
name, ans = src["annotator"], src["answers"]
missing = [i for i in ps.order if i not in ans]
problems = []
for pid, a in ans.items():
    if pid not in ps.prompts: problems.append(f"{pid}: unknown id"); continue
    offered = {o["id"]: o["targets"] for o in ps.offered(ps.prompts[pid].get("preconditionState", {}))}
    if a["action"] not in offered: problems.append(f"{pid}: {a['action']} not offered")
    elif offered[a["action"]] and a["target"] not in offered[a["action"]]: problems.append(f"{pid}: {a['action']}/{a['target']} not offered")
print(f"{len(ans)} answers, {len(missing)} missing, {len(problems)} invalid"); [print(" ", p) for p in problems + missing]
if problems or missing: sys.exit(1)

def key(a): return a["action"] + "/" + (a.get("target") or "no_target")
mine = {pid: key(a) for pid, a in ans.items()}
def exp(pid, p):
    # An open choice (a list of targets) counts as the same when Claude picked any of them.
    t = p["expectedTarget"]
    if isinstance(t, list):
        t = ans[pid].get("target") if ans[pid]["action"] == p["expectedAction"] and ans[pid].get("target") in t else t[0]
    return p["expectedAction"] + "/" + t
expected = {pid: exp(pid, p) for pid, p in ps.prompts.items()}
writer = {pid: (lambda w: ", ".join(w) if isinstance(w, list) else str(w))(p.get("labelledBy", "?")) for pid, p in ps.prompts.items()}
ai = {}
d = os.path.join(ps_dir := label.SET_DIR, "labels", "AI-Codex-reviewed")
for f in os.listdir(d):
    if f.endswith(".json"): ai.update(json.load(open(os.path.join(d, f), encoding="utf-8-sig"))["labels"])
cohort = set(ps.cohort)

def row(title, ids, other):
    ids = [i for i in ids if i in other]
    k, same, n = kappa([(mine[i], other[i]) for i in ids])
    print(f"| {title} | {n} | {same} | {100*same/n:.1f}% | {k:.3f} |")
print("\n| Against | Prompts | Same | Raw | Cohen's kappa |\n|---|---:|---:|---:|---:|")
row("The set's answers, all 209", ps.order, expected)
row("The set's answers, cohort 76", ps.cohort, expected)
row("The set's answers, outside the cohort (AI-written, #147)", [i for i in ps.order if i not in cohort], expected)
for w in sorted(set(writer.values())):
    row(f"The set's answers, written by {w}", [i for i in ps.order if writer[i] == w], expected)
row("AI-Codex-reviewed record (cohort)", ps.cohort, ai)

by_cat = collections.defaultdict(lambda: [0, 0])
for i in ps.order:
    c = ps.prompts[i]["_category"]; by_cat[c][1] += 1; by_cat[c][0] += mine[i] == expected[i]
print("\n| Category | Same as the set | Of |\n|---|---:|---:|")
for c, (s, n) in by_cat.items(): print(f"| {c} | {s} | {n} |")

print("\nDisagreements with the set's answers (id | stimulus | set | Claude | unsure):")
for i in ps.order:
    if mine[i] != expected[i]:
        p = ps.prompts[i]
        print(f"- {i} | {p['stimulus'][:70]} | {expected[i]} | {mine[i]} | {'unsure: ' + ans[i].get('note','') if ans[i].get('unsure') else ''}")
print(f"\nUnsure: {sum(1 for a in ans.values() if a.get('unsure'))}")

if "--write" in sys.argv:
    for pid in ps.order:
        a = ans[pid]
        label.save_answer(ps, name, pid, a["action"], a.get("target") or "no_target", bool(a.get("unsure")), (a.get("note") or "").strip()[:500])
    print("written to", os.path.relpath(label.labels_dir(name), ROOT))
