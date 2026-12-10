"""Painted Realm A/B runs, paired by seed: arms against a control, from blocks of several games (#20, request 010).

    python -I -X utf8 tools/live-runs/realm-ab/compare.py <runs> --control d --arms f,e,x [--limit 1600]

<runs> holds one folder a block, as `StrategyTableMenu.RunInterleavedFromCommandLine` writes them, named <arm><n>
(d1, e1, x1, d2, ...): a block plays several seeds, and every file in it carries a `seed` column. A game is one seed of
one arm, so arms are compared seed by seed. A difference is "beyond" when its 95% interval, paired by seed, excludes 0.

Per game: the game's pace (turns, battles, provinces changing hands, wars, peace, lead changes), its events (all,
dilemmas, stories replaced), the rulers' voice (struck rulers naming the event, statements naming their target,
statements repeated word for word, words a statement, and where the repeats are: a game's repeats from the court's
first call of a turn, its later calls and army orders, and army lines copying one said the same turn, request 011), the
model's work (decisions failed or timed out, illegal
answers, calls and model seconds a turn, a court request's prompt tokens and how many passed the limit), and the
economy (buildings bought, by kind; tax changes). Then, for every arm with buildings, the economy as rules v2's R6 row
asks: each persona's buildings a seat, the builder against the others, the share of building variance persona explains
(eta squared, over seats), and each build order against the scripted choice, the place its moves line lists first.

The storyteller's report (the realm-storyteller session's analyze.py, 26 November) and `economy/report.py` (request
005) are the two this joins; `economy/report.py` still reads one-game blocks. Standard library only. Numbers are
printed, never compared with another machine's (AGENTS.md, hard rule 2).
"""
import argparse
import csv
import json
import math
import pathlib
import re
from collections import Counter, defaultdict

T95 = {1: 12.71, 2: 4.303, 3: 3.182, 4: 2.776, 5: 2.571, 6: 2.447, 7: 2.365, 8: 2.306, 9: 2.262, 10: 2.228, 11: 2.201,
       12: 2.179, 13: 2.160, 14: 2.145, 15: 2.131, 16: 2.120, 17: 2.110, 18: 2.101, 19: 2.093, 20: 2.086, 21: 2.080,
       22: 2.074, 23: 2.069, 24: 2.064, 25: 2.060, 26: 2.056, 27: 2.052, 28: 2.048, 29: 2.045, 30: 2.042}
BUILDS = {"build_market": "market", "build_barracks": "barracks", "build_farm": "farm"}
TAXES = {"taxes_low": "low", "taxes_normal": "normal", "taxes_high": "high"}
BLOCK = re.compile(r"^([a-z]+?)(\d+)$")


def rows(folder, name):
    f = folder / name
    if not f.exists():
        return []
    with open(f, encoding="utf-8", newline="") as h:
        return list(csv.DictReader(h))


def blocks(runs, arm):
    out = []
    for p in runs.iterdir():
        m = BLOCK.match(p.name)
        if p.is_dir() and m and m.group(1) == arm and (p / "summary.md").exists():
            out.append(p)
    return sorted(out, key=lambda p: int(BLOCK.match(p.name).group(2)))


def personas(folder):
    """{seed: {country: persona}} from games.csv's <country>_kind columns ('qwen3.5:4b merchant' -> 'merchant')."""
    out = {}
    for r in rows(folder, "games.csv"):
        out[int(r["seed"])] = {k[:-5]: (v.split()[-1] if v else "?") for k, v in r.items()
                               if k.endswith("_kind") and k != "winner_kind"}
    return out


def per_game(runs, arm, limit):
    """{seed: {measure: value}}, and the economy's raw material: seats and build choices."""
    g = defaultdict(dict)
    seats = []  # (persona, buildings bought) a seat and game
    choices = []  # (kind, persona, best place?) for each build order the model gave
    for b in blocks(runs, arm):
        who = personas(b)
        card = defaultdict(dict)
        for r in rows(b, "scorecard-games.csv"):
            if r["value"]:
                card[int(r["seed"])][(r["section"], r["group"], r["metric"])] = float(r["value"])
        for seed, c in card.items():
            d = g[seed]
            d["turns"] = c.get(("liveliness", "table", "turns"))
            for k in ("battles a turn", "provinces changing hands a turn", "wars declared a game", "peace made a game",
                      "lead changes a game"):
                d[k] = c.get(("liveliness", "table", k))
            d["hit rulers naming the event"] = c.get(("events", "table", "hit rulers naming it"))
            voice = {k[2]: v for k, v in c.items() if k[0] == "voice" and k[1].startswith("all")}
            d["statements naming their target"] = voice.get("names its target")
            d["repeated word for word"] = voice.get("repeated word for word")
            d["words a statement"] = voice.get("words a statement")
        ev = defaultdict(list)
        for r in rows(b, "events.csv"):
            ev[int(r["seed"])].append(r)
        for seed, es in ev.items():
            told = [e for e in es if e.get("source") == "storyteller"]
            g[seed]["events a game"] = len(es)
            g[seed]["dilemmas a game"] = sum(1 for e in told if e.get("options"))
            g[seed]["stories replaced a game"] = sum(1 for e in told if (e.get("story_verdict") or "").startswith("replaced"))
        dec = defaultdict(list)
        for r in rows(b, "model.csv"):
            dec[int(r["seed"])].append(r)
        for seed, ds in dec.items():
            d = g[seed]
            n = len(ds)
            turns = {int(x["turn"]) for x in ds} or {1}
            d["ruler decisions failed"] = sum(1 for x in ds if x["error"]) / n
            d["ruler decisions timed out"] = sum(1 for x in ds if re.search(r"time", x["error"], re.I)) / n
            d["illegal answers a game"] = sum(1 for x in ds if x["model_answer_legal"] == "False")
            d["ruler decision seconds (mean)"] = sum(float(x["latency_s"] or 0) for x in ds) / n
            d["calls a turn"] = n / len(turns)
            d["model seconds a turn"] = sum(float(x["latency_s"] or 0) for x in ds) / len(turns)
            court = [int(x["prompt_tokens"]) for x in ds if x["moment"] == "Council" and x.get("prompt_tokens")]
            if court:
                d["court prompt tokens (mean)"] = sum(court) / len(court)
                d[f"court requests over {limit}"] = sum(t > limit for t in court)
            # The economy: what a court carried out (execution Done); tax levels start at normal.
            bought = Counter()
            level = defaultdict(lambda: "normal")
            changes = 0
            for x in ds:
                if x["moment"] != "Council" or x.get("execution") != "Done":
                    continue
                if x["action"] in BUILDS:
                    bought[(x["country"], BUILDS[x["action"]])] += 1
                elif x["action"] in TAXES and TAXES[x["action"]] != level[x["country"]]:
                    level[x["country"]] = TAXES[x["action"]]
                    changes += 1
            d["buildings a game"] = sum(bought.values())
            for kind, label in (("market", "markets"), ("barracks", "barracks"), ("farm", "farms")):
                d[f"  {label}"] = sum(v for (c, k), v in bought.items() if k == kind)
            d["tax changes a game"] = changes
            for k, v in repeats_by_kind(ds).items():
                d[k] = v
            for country, persona in who.get(seed, {}).items():
                seats.append((persona, sum(v for (c, k), v in bought.items() if c == country)))
        wt = defaultdict(list)
        for r in rows(b, "writs-turns.csv"):
            wt[int(r["seed"])].append(r)
        for seed, ts in wt.items():
            armies = sum(int(r["armies"] or 0) for r in ts)
            if armies:
                g[seed]["armies holding (share of army-turns)"] = sum(int(r["holding"] or 0) for r in ts) / armies
            per_turn = defaultdict(float)
            for r in ts:
                per_turn[int(r["turn"])] += float(r["model_s"] or 0)
            turn_seconds[arm].extend(per_turn.values())
            g[seed]["model seconds a turn, median"] = quantile(list(per_turn.values()), 0.5)
            g[seed]["model seconds a turn, 90th percentile"] = quantile(list(per_turn.values()), 0.9)
        choices.extend(build_choices(b, who))
    return g, seats, choices


turn_seconds = defaultdict(list)  # arm -> every turn's model seconds (all rulers), from writs-turns.csv


def repeats_by_kind(ds):
    """Request 011: a game's word-for-word repeats split by the request that said them, from model.csv in call order.

    A repeat is the Scorecard's: an answered statement whose lower-cased, space-collapsed form the same country said
    earlier that game. Kinds: the court's first call of a ruler's turn, its later calls (free orders), army orders.
    Request 010's games put free orders' extra repeats in army orders copying a line of the same turn.
    """
    seen = defaultdict(dict)
    courts = Counter()
    out = Counter()
    for x in ds:
        c, t = x["country"], int(x["turn"])
        kind = x["moment"]
        if kind == "Council":
            kind = "court first" if courts[(c, t)] == 0 else "court later"
            courts[(c, t)] += 1
        st = (x.get("statement") or "").strip()
        if not x["model_action"] or not st:
            continue
        n = re.sub(r"\s+", " ", st.lower())
        if kind == "Army":
            out["army statements a game"] += 1
        if n in seen[c]:
            if kind in ("court first", "court later", "Army"):
                out[f"  repeats: {kind.lower()}"] += 1
            if kind == "Army" and seen[c][n] == t:
                out["  army lines copying one of the same turn"] += 1
        else:
            seen[c][n] = t
    return {k: out[k] for k in ("army statements a game", "  repeats: court first", "  repeats: court later",
                                "  repeats: army", "  army lines copying one of the same turn")}


def quantile(xs, q):
    xs = sorted(xs)
    if not xs:
        return None
    k = (len(xs) - 1) * q
    lo = int(k)
    hi = min(lo + 1, len(xs) - 1)
    return xs[lo] + (xs[hi] - xs[lo]) * (k - lo)


def first_group(line, kind):
    """The places a moves line lists first for a building: 'build a farm (30 gold): +5 gold a turn at a, +3 at b or c'."""
    m = re.search(r"build a " + kind + r" \(\d+ gold\): ([^;\n]*)", line)
    if not m:
        return None
    group = m.group(1).split(", +")[0]
    places = re.sub(r"^\+\d+ [a-z]+ a turn at ", "", group)
    return {p.strip(" .") for p in re.split(r",| or ", places) if p.strip(" .")}


def build_choices(folder, who):
    """Each court build order in decisions.jsonl against the moves line it read: was its place among the first listed?"""
    out = []
    for name in sorted(folder.glob("decisions*.jsonl")):
        with open(name, encoding="utf-8") as h:
            for line in h:
                try:
                    d = json.loads(line)
                except ValueError:
                    continue
                act = (d.get("decision") or {}).get("action")
                if d.get("stage") != "Decided" or d.get("label") != "Court" or act not in BUILDS:
                    continue
                obs = (d.get("request") or {}).get("observations")
                text = "\n".join(obs) if isinstance(obs, list) else str(obs or "")
                best = first_group(text, BUILDS[act])
                if best is None:
                    continue
                persona = next((p for s in who.values() for c, p in s.items() if c == d.get("agentId")), "?")
                out.append((BUILDS[act], persona, d["decision"].get("target") in best, len(best)))
    return out


def mean(xs):
    xs = [x for x in xs if x is not None]
    return sum(xs) / len(xs) if xs else float("nan")


def interval(diffs):
    n = len(diffs)
    if n < 2:
        return float("nan"), float("nan")
    m = mean(diffs)
    sd = math.sqrt(sum((x - m) ** 2 for x in diffs) / (n - 1))
    h = T95.get(n - 1, 2.0) * sd / math.sqrt(n)
    return m - h, m + h


def fmt(x):
    if x != x:
        return "–"
    return f"{x:.3f}" if abs(x) < 10 else f"{x:.1f}"


def eta_squared(seats):
    groups = defaultdict(list)
    for p, n in seats:
        groups[p].append(n)
    allv = [n for _, n in seats]
    if len(allv) < 2:
        return float("nan")
    grand = mean(allv)
    total = sum((x - grand) ** 2 for x in allv)
    between = sum(len(v) * (mean(v) - grand) ** 2 for v in groups.values())
    return between / total if total else float("nan")


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("runs")
    ap.add_argument("--control", default="d")
    ap.add_argument("--arms", default="f,e,x")
    ap.add_argument("--limit", type=int, default=1600)
    a = ap.parse_args()
    runs = pathlib.Path(a.runs)
    arms = [x for x in a.arms.split(",") if x]
    data = {}
    econ = {}
    for arm in [a.control] + arms:
        g, seats, choices = per_game(runs, arm, a.limit)
        data[arm] = g
        econ[arm] = (seats, choices)
    metrics = []
    for v in data.values():
        for d in v.values():
            for k in d:
                if k not in metrics:
                    metrics.append(k)
    print("Games: " + ", ".join(f"{k} {len(v)}" for k, v in data.items()))
    print()
    print(f"| Per game, mean | {a.control} (control) | " + " | ".join(arms) + " |")
    print("|---|" + "---:|" * (1 + len(arms)))
    base = data[a.control]
    for m in metrics:
        cells = [fmt(mean([d.get(m) for d in base.values()]))]
        for arm in arms:
            v = data[arm]
            x = mean([d.get(m) for d in v.values()])
            seeds = [s for s in v if s in base and v[s].get(m) is not None and base[s].get(m) is not None]
            lo, hi = interval([v[s][m] - base[s][m] for s in seeds])
            tag = "" if lo != lo else (", **beyond**" if lo > 0 or hi < 0 else ", within")
            cells.append(fmt(x) + tag)
        print(f"| {m} | " + " | ".join(cells) + " |")
    # Pairs other than against the control: each arm against each other arm named after it (f against e, say).
    for i, x in enumerate(arms):
        for y in arms[i + 1:]:
            print(f"\n{y} against {x}, paired by seed:")
            for m in metrics:
                s = [k for k in data[y] if k in data[x] and data[y][k].get(m) is not None and data[x][k].get(m) is not None]
                if len(s) < 2:
                    continue
                diffs = [data[y][k][m] - data[x][k][m] for k in s]
                lo, hi = interval(diffs)
                if lo > 0 or hi < 0:
                    print(f"  {m}: {fmt(mean(diffs)):>8} [{fmt(lo)}, {fmt(hi)}] beyond")
    print("\nModel seconds a turn, every ruler's together, over all turns of an arm (writs-turns.csv):")
    for arm in [a.control] + arms:
        v = turn_seconds[arm]
        if v:
            print(f"  {arm}: median {quantile(v, 0.5):.1f} s, 90th percentile {quantile(v, 0.9):.1f} s, max {max(v):.1f} s ({len(v)} turns)")
    for arm in [a.control] + arms:
        seats, choices = econ[arm]
        if not any(n for _, n in seats) and not choices:
            continue
        print(f"\n## {arm}: the economy (rules v2, R6)")
        by = defaultdict(list)
        for p, n in seats:
            by[p].append(n)
        for p in sorted(by):
            print(f"  {p:12} {mean(by[p]):.2f} buildings a seat ({len(by[p])} seats; none in {sum(1 for n in by[p] if n == 0)})")
        others = [n for p, n in seats if p != "builder"]
        print(f"  builder {mean(by.get('builder', [])):.2f} against the others {mean(others):.2f} a seat; "
              f"eta squared of persona {fmt(eta_squared(seats))}")
        kinds = defaultdict(list)
        for kind, persona, best, size in choices:
            kinds[kind].append((best, size))
        for kind in ("market", "barracks", "farm"):
            v = kinds.get(kind, [])
            if v:
                tied = sum(1 for _, s in v if s > 1)
                print(f"  {kind}: {len(v)} orders, {sum(b for b, _ in v)} at a place listed first "
                      f"({100 * sum(b for b, _ in v) / len(v):.0f}%); {tied} of them read a first group of more than one place")


if __name__ == "__main__":
    main()
