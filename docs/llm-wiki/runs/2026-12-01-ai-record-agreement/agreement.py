"""Agreement between the prompt authors and the AI-assisted review record of #148's cohort.

DR-032 counts the review record merged in #425 as #148's second pass. This script computes
the agreement that decision reports, from committed files only, so anyone can re-run it:

    python docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py
    python docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py --write-labels

It reads
- the frozen cohort, UnityProject/Assets/Evaluation/agreement-subset.json (76 ids);
- the set's prompt files, whose expected answer counts as the writer's first answer when
  `labelledBy` names one person and the target is not an open choice (AgreementReport's rule);
- #425's review.json: each prompt's original AI suggestion and Tigran's current reviewed choice.

Kappa is Cohen's kappa over the complete `action/target` answer, with each pair's own
marginal counts, the formula AnnotatorAgreement uses. There is no pooled kappa.

`--write-labels` writes the current reviewed choices to
UnityProject/Assets/Evaluation/labels/AI-Codex-reviewed/<category>.json, the format the
Prompt Set window's Agreement tab and Phase 4 gate rule 5 read. The folder name says it is
an AI record; no AI answer goes under a person's name. Unity makes the .meta files.
"""

import argparse
import json
import sys
from collections import Counter, OrderedDict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
EVAL = ROOT / "UnityProject" / "Assets" / "Evaluation"
REVIEW = ROOT / "docs" / "llm-wiki" / "runs" / "2026-11-26-cohort-review" / "review.json"
AI_RECORD = "AI-Codex-reviewed"


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def kappa(pairs):
    """Raw agreement and Cohen's kappa for a list of (a, b) answers, as AnnotatorAgreement computes them."""
    n = len(pairs)
    agreed = sum(1 for a, b in pairs if a == b)
    first, second = Counter(a for a, _ in pairs), Counter(b for _, b in pairs)
    expected = sum(count * second[answer] for answer, count in first.items())
    squared = n * n
    k = None if expected == squared else (agreed * n - expected) / (squared - expected)
    return n, agreed, 100.0 * agreed / n, k


def main():
    parser = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    parser.add_argument("--write-labels", action="store_true", help="write the AI record's label files")
    args = parser.parse_args()

    cohort = load(EVAL / "agreement-subset.json")
    cohort_ids = [pid for cat in cohort["categories"] for pid in cat["promptIds"]]

    prompts = {}
    for path in sorted((EVAL / "prompts").glob("*.json")):
        data = load(path)
        for p in data["prompts"]:
            prompts[p["id"]] = (data["category"], p)

    review = load(REVIEW)
    reviewed = {a["id"]: a for a in review["answers"]}
    if sorted(reviewed) != sorted(cohort_ids) or len(cohort_ids) != 76:
        sys.exit("The review record and the frozen cohort do not hold the same 76 ids.")

    rows, excluded = [], []
    for pid in cohort_ids:
        category, p = prompts[pid]
        writers = p.get("labelledBy") or []
        target = p.get("expectedTarget")
        if len(writers) != 1 or isinstance(target, list) or p.get("labels"):
            excluded.append((pid, writers, p.get("expectedAction"), target))
            continue
        author_answer = f"{p['expectedAction']}/{target}"
        r = reviewed[pid]
        if r["originalAuthorAnswer"] != author_answer:
            sys.exit(f"{pid}: the stored answer {author_answer} is not the one #425 reviewed ({r['originalAuthorAnswer']}).")
        rows.append((pid, category, writers[0], author_answer, r["originalAiAnswer"], r["currentReviewedAnswer"]))

    print(f"Cohort: {len(cohort_ids)} prompts. Comparable (one writer, one answer): {len(rows)}.")
    for pid, writers, action, target in excluded:
        print(f"  excluded {pid}: writer {writers}, expected {action}/{target} (open choice, no single first answer)")
    print()
    print("| Pair | Comparable | Same | Raw agreement | Cohen's kappa |")
    print("|---|---:|---:|---:|---:|")
    for column, name in ((5, "AI record, reviewed"), (4, "AI-Codex, original")):
        for writer in ("Maxim", "Yevhen", None):
            pairs = [(r[3], r[column]) for r in rows if writer is None or r[2] == writer]
            n, agreed, raw, k = kappa(pairs)
            who = writer or "Both writers"
            ks = "undefined" if k is None else f"{k:.4f}"
            print(f"| {who} / {name} | {n} | {agreed} | {raw:.2f}% | {ks} |")
    print()
    print("Splits between the stored answer and the reviewed choice:")
    for pid, category, writer, author, original, current in rows:
        if author != current:
            print(f"  {pid} ({category}, written by {writer}): stored {author}, AI original {original}, reviewed {current}")
    print("Reviewed choices changed after seeing the stored answer:")
    for pid, category, writer, author, original, current in rows:
        if original != current:
            print(f"  {pid}: AI original {original} -> reviewed {current} (stored {author})")

    if args.write_labels:
        by_category = OrderedDict()
        for pid in cohort_ids:
            category, _ = prompts[pid]
            by_category.setdefault(category, OrderedDict())[pid] = reviewed[pid]["currentReviewedAnswer"]
        folder = EVAL / "labels" / AI_RECORD
        folder.mkdir(parents=True, exist_ok=True)
        for category, labels in by_category.items():
            doc = OrderedDict([
                ("annotator", AI_RECORD),
                ("category", category),
                ("labels", labels),
                ("source", "AI-Codex suggestions reviewed by Tigran: currentReviewedAnswer in "
                           "docs/llm-wiki/runs/2026-11-26-cohort-review/review.json (#425). "
                           "Not a blind human pass; counted as #148's second pass by DR-032."),
            ])
            with open(folder / f"{category}.json", "w", encoding="utf-8", newline="\n") as f:
                json.dump(doc, f, indent=2, ensure_ascii=False)
                f.write("\n")
        print(f"\nWrote {len(by_category)} label files to {folder.relative_to(ROOT)}.")


if __name__ == "__main__":
    main()
