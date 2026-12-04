"""Write the blind view of every prompt (what label.py's page is sent), for an AI annotator."""
import json, os, random, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", "..", "tools", "labelling"))
import label
ps = label.PromptSet()
ids = list(ps.order)
random.Random("agenerela-labels:Claude-Opus-5.5").shuffle(ids)
out = {"agent": "Village guard",
       "targets": {t["id"]: {"description": t["description"], "kind": t.get("category")} for t in ps.agent["targets"]},
       "prompts": []}
for pid in ids:
    b = ps.blind(pid); b["offered"] = ps.offered(b["state"]); out["prompts"].append(b)
os.makedirs(os.path.join(os.path.dirname(os.path.abspath(__file__)), "blind"), exist_ok=True)
json.dump(out, open(os.path.join(os.path.dirname(__file__), "blind", "prompts.json"), "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(len(out["prompts"]), "prompts")
