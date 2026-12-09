"""Where a Painted Realm arm's word-for-word repeats come from, from each block's model.csv (#20; findings, 9 December).

    python -I -X utf8 tools/live-runs/realm-ab/repeats.py <runs> --arms d,f

A repeat is the Scorecard's: an answered statement (model_action set, statement not empty) whose lower-cased,
space-collapsed form the same country said earlier that game, at any moment. model.csv lists a game's decisions in
the order they were asked. For each arm, per game (mean of its games) and pooled:
- repeats by the request that said them: the court's first call of a ruler's turn, its later calls (free orders),
  army orders, treaty answers, dilemmas; and whether the line copied was said the same turn or earlier;
- army repeats by the army's place among its ruler's army orders that turn;
- how many repeated lines were among the ruler's last four distinct lines, which the own-lines fact shows
  (WritRuler.OwnLinesLine, rebuilt from model.csv);
- the share by turn band;
- arithmetic only: the share if some requests had said nothing, from the lines as said. Asking for fewer lines changes
  what the model says in the rest, so this bounds nothing and predicts nothing.
Paired differences against the first arm, by seed, 95% interval. Standard library only.
"""
import argparse
import csv
import math
import pathlib
import re
from collections import Counter, defaultdict

BLOCK = re.compile(r"^([a-z]+?)(\d+)$")
T95 = {1: 12.71, 2: 4.303, 3: 3.182, 4: 2.776, 5: 2.571, 6: 2.447, 7: 2.365, 8: 2.306, 9: 2.262, 10: 2.228, 11: 2.201,
       12: 2.179, 13: 2.160, 14: 2.145, 15: 2.131, 16: 2.120, 17: 2.110, 18: 2.101, 19: 2.093, 20: 2.086}
KINDS = ["court first", "court later", "army", "treaty", "dilemma"]
OWN_LINES_SHOWN = 4


def norm(s):
    return re.sub(r"\s+", " ", s.strip().lower())


def games(runs, arm):
    """{seed: model.csv rows in call order} for every block of the arm with a summary."""
    out = {}
    for p in sorted(pathlib.Path(runs).iterdir()):
        m = BLOCK.match(p.name)
        if not (p.is_dir() and m and m.group(1) == arm and (p / "summary.md").exists()):
            continue
        with open(p / "model.csv", encoding="utf-8", newline="") as h:
            for r in csv.DictReader(h):
                out.setdefault(int(r["seed"]), []).append(r)
    return out


def lines(rows):
    """Every answered statement: dict(kind, place, turn, repeat, copied_kind, same_turn, shown)."""
    out = []
    seen = defaultdict(dict)  # country -> line -> (turn, kind)
    said = defaultdict(list)  # country -> every statement in order, for own lines
    courts, armies = Counter(), Counter()
    for r in rows:
        c, t, mom = r["country"], int(r["turn"]), r["moment"]
        place = None
        if mom == "Council":
            kind = "court first" if courts[(c, t)] == 0 else "court later"
            courts[(c, t)] += 1
        elif mom == "Army":
            kind = "army"
            armies[(c, t)] += 1
            place = armies[(c, t)]
        else:
            kind = {"Envoy": "treaty", "Choice": "dilemma"}.get(mom, mom.lower())
        st = (r.get("statement") or "").strip()
        own = []
        for x in reversed(said[c]):
            if x not in own:
                own.append(x)
            if len(own) == OWN_LINES_SHOWN:
                break
        if st:
            said[c].append(st)
        if not r["model_action"] or not st:
            continue
        n = norm(st)
        prev = seen[c].get(n)
        if prev is None:
            seen[c][n] = (t, kind)
        out.append({"kind": kind, "place": place, "turn": t, "country": c, "line": n, "repeat": prev is not None,
                    "copied": prev[1] if prev else None, "same_turn": prev is not None and prev[0] == t,
                    "shown": prev is not None and any(norm(x) == n for x in own)})
    return out


def mean(xs):
    xs = list(xs)
    return sum(xs) / len(xs) if xs else float("nan")


def paired(base, arm):
    seeds = sorted(set(base) & set(arm))
    d = [arm[s] - base[s] for s in seeds]
    if len(d) < 2:
        return float("nan"), float("nan"), float("nan")
    m = mean(d)
    h = T95.get(len(d) - 1, 2.0) * math.sqrt(sum((x - m) ** 2 for x in d) / (len(d) - 1)) / math.sqrt(len(d))
    return m, m - h, m + h


def share(ls, keep=lambda x: True):
    """The repeat share of the kept lines, counted again among them alone, and how many there are."""
    seen = defaultdict(set)
    kept = [x for x in ls if keep(x)]
    repeats = 0
    for x in kept:
        repeats += x["line"] in seen[x["country"]]
        seen[x["country"]].add(x["line"])
    return repeats / max(1, len(kept)), len(kept)


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("runs")
    ap.add_argument("--arms", default="d,f", help="the first is the base the others are paired against")
    a = ap.parse_args()
    arms = [x for x in a.arms.split(",") if x]
    per = {arm: {s: lines(rs) for s, rs in games(a.runs, arm).items()} for arm in arms}
    print("Games: " + ", ".join(f"{arm} {len(per[arm])}" for arm in arms) + "\n")
    measures = [("repeated word for word (share)", lambda ls: share(ls)[0]),
                ("statements", len),
                ("repeats", lambda ls: sum(x["repeat"] for x in ls))]
    measures += [(f"  statements: {k}", lambda ls, k=k: sum(x["kind"] == k for x in ls)) for k in KINDS]
    measures += [(f"  repeats: {k}", lambda ls, k=k: sum(x["kind"] == k and x["repeat"] for x in ls)) for k in KINDS]
    measures += [("repeats copying a line of the same turn", lambda ls: sum(x["same_turn"] for x in ls)),
                 ("repeats copying an earlier turn's line", lambda ls: sum(x["repeat"] and not x["same_turn"] for x in ls)),
                 ("army lines copying a line of the same turn", lambda ls: sum(x["kind"] == "army" and x["same_turn"] for x in ls)),
                 ("  of them, another army's", lambda ls: sum(x["kind"] == "army" and x["same_turn"] and x["copied"] == "army" for x in ls)),
                 ("repeats of a line own lines showed", lambda ls: sum(x["shown"] for x in ls))]
    print("| A game, mean | " + " | ".join(arms) + " |\n|---|" + "---:|" * len(arms))
    for name, f in measures:
        vals = {arm: {s: f(ls) for s, ls in per[arm].items()} for arm in arms}
        cells = [f"{mean(vals[arms[0]].values()):.3f}"]
        for arm in arms[1:]:
            m, lo, hi = paired(vals[arms[0]], vals[arm])
            tag = "" if lo != lo else (f" ({m:+.3f} [{lo:+.3f}, {hi:+.3f}]{', beyond' if lo > 0 or hi < 0 else ''})")
            cells.append(f"{mean(vals[arm].values()):.3f}{tag}")
        print(f"| {name} | " + " | ".join(cells) + " |")

    print("\nArmy lines that are repeats, by the army's place among its ruler's army orders that turn (pooled):")
    for arm in arms:
        pos = defaultdict(lambda: [0, 0])
        for ls in per[arm].values():
            for x in ls:
                if x["kind"] == "army":
                    k = min(x["place"], 6)
                    pos[k][0] += x["repeat"]
                    pos[k][1] += 1
        print(f"  {arm}: " + ", ".join(f"{k}{'+' if k == 6 else ''}: {v[0] / max(1, v[1]):.2f} of {v[1]}" for k, v in sorted(pos.items())))

    print("\nThe share by turn band (pooled):")
    for lo, hi in ((1, 5), (6, 10), (11, 20), (21, 30), (31, 40)):
        cells = []
        for arm in arms:
            xs = [x for ls in per[arm].values() for x in ls if lo <= x["turn"] <= hi]
            cells.append(f"{arm} {sum(x['repeat'] for x in xs) / max(1, len(xs)):.3f} of {len(xs)}")
        print(f"  turns {lo}-{hi}: " + "; ".join(cells))

    print("\nArithmetic only, from the lines as said (not a prediction): the share, and lines a game, if these said nothing:")
    for name, keep in [("as said", lambda x: True),
                       ("army orders after a ruler's first of the turn", lambda x: not (x["kind"] == "army" and x["place"] > 1)),
                       ("every army order", lambda x: x["kind"] != "army"),
                       ("the court's later calls", lambda x: x["kind"] != "court later"),
                       ("all but the court's first call", lambda x: x["kind"] == "court first")]:
        cells = []
        for arm in arms:
            v = [share(ls, keep) for ls in per[arm].values()]
            cells.append(f"{arm} {mean(s for s, _ in v):.3f} ({mean(n for _, n in v):.0f})")
        print(f"  {name}: " + "; ".join(cells))


if __name__ == "__main__":
    main()
