"""Blind labelling in the browser: answers go straight into the prompt set's labels folder.

    python tools/labelling/label.py

opens http://127.0.0.1:8765 in your browser. Pick your name, answer the prompts you are
given, then commit UnityProject/Assets/Evaluation/labels/<your name>/ (the .meta files
included). README.md beside this file has the steps.

It is the Prompt Set window's Label mode (#134, docs: the package's
Documentation~/evaluation.md, "Labelling blind") without opening Unity, and it keeps the same
rules:
- Blind by construction: the page is sent only a prompt's label, stimulus, observations,
  state and earlier turns. Expected answers, notes, categories and other people's answers
  never leave this script.
- Only the actions the state allows are offered, and each targeted action only the targets of
  its category (places for move_to, creatures for attack_target), as the agent is offered them.
- An answer once saved is never replaced: agreement is measured on first answers.
- Files are labels/<annotator>/<category>.json in the format AnnotatorLabels reads, with a
  .meta beside each new file and folder so Unity and CI's hygiene check accept them.

Who labels what is assignments.json. Standard library only; it listens on 127.0.0.1 alone.
"""
import argparse
import http.server
import json
import os
import random
import re
import sys
import threading
import uuid
import webbrowser

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
SET_DIR = os.path.join(ROOT, "UnityProject", "Assets", "Evaluation")
NAME_OK = re.compile(r"^[A-Za-z][A-Za-z0-9_-]{0,39}$")
LOCK = threading.Lock()

FILE_META = """fileFormatVersion: 2
guid: {guid}
TextScriptImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""
FOLDER_META = """fileFormatVersion: 2
guid: {guid}
folderAsset: yes
DefaultImporter:
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def read_json(path):
    with open(path, encoding="utf-8-sig") as f:
        return json.load(f)


def write_text(path, text):
    tmp = path + ".tmp"
    with open(tmp, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    os.replace(tmp, path)


def ensure_meta(path, folder):
    meta = path + ".meta"
    if not os.path.exists(meta):
        write_text(meta, (FOLDER_META if folder else FILE_META).format(guid=uuid.uuid4().hex))


class PromptSet:
    """The set as this script reads it: the agent, every prompt, and who is asked which."""

    def __init__(self):
        self.agent = read_json(os.path.join(SET_DIR, "agent.json"))
        self.prompts, self.order = {}, []
        for cat in self.agent["categories"]:
            for p in read_json(os.path.join(SET_DIR, cat["file"]))["prompts"]:
                p["_category"] = cat["id"]
                self.prompts[p["id"]] = p
                self.order.append(p["id"])
        subset = read_json(os.path.join(SET_DIR, "agreement-subset.json"))
        self.cohort = [i for c in subset["categories"] for i in c["promptIds"] if i in self.prompts]
        cohort = set(self.cohort)
        rest = [i for i in self.order if i not in cohort]
        # The prompts outside the cohort, split in two by alternating down the set, so each
        # half has every category.
        self.sets = {
            "cohort": ("the 76 prompts of the agreement cohort (#148)", self.cohort),
            "ai-a": ("the AI-labelled prompts, half A (#147)", rest[0::2]),
            "ai-b": ("the AI-labelled prompts, half B (#147)", rest[1::2]),
            "rest": ("every prompt outside the cohort (#147)", rest),
        }
        self.people = read_json(os.path.join(HERE, "assignments.json"))["people"]

    def person(self, name):
        return next((p for p in self.people if p["name"] == name), None)

    def ids_for(self, name):
        return self.sets[self.person(name)["set"]][1]

    def blind(self, pid):
        """What the page may see of a prompt: nothing that gives the answer away."""
        p = self.prompts[pid]
        out = {"id": pid, "label": p["label"], "stimulus": p["stimulus"],
               "observations": p.get("observations", []), "state": p.get("preconditionState", {})}
        if p.get("history"):
            out["history"] = [{k: t[k] for k in ("label", "stimulus", "action", "target", "statement") if k in t}
                              for t in p["history"]]
        return out

    def offered(self, state):
        """The actions the agent is offered in this state, each with the targets it may take."""
        targets = self.agent["targets"]
        kinds = {"move_to": "place", "attack_target": "creature"}
        out = []
        for a in self.agent["actions"]:
            when = a.get("onlyWhen") or {}
            if any(state.get(k) != v for k, v in when.items()):
                continue
            t = [x["id"] for x in targets if x.get("category") == kinds[a["id"]]] if a.get("needsTarget") and a["id"] in kinds \
                else [x["id"] for x in targets] if a.get("needsTarget") else []
            out.append({"id": a["id"], "targets": t})
        return out


def labels_dir(name):
    return os.path.join(SET_DIR, "labels", name)


def load_answers(ps, name):
    folder = labels_dir(name)
    answers = {}
    if not os.path.isdir(folder):
        return answers
    for cat in ps.agent["categories"]:
        path = os.path.join(folder, cat["id"] + ".json")
        if not os.path.exists(path):
            continue
        d = read_json(path)
        unsure, notes = set(d.get("unsure", [])), d.get("notes", {})
        for pid, ans in d.get("labels", {}).items():
            action, _, target = ans.partition("/")
            answers[pid] = {"action": action, "target": target, "unsure": pid in unsure, "note": notes.get(pid, "")}
    return answers


def save_answer(ps, name, pid, action, target, unsure, note):
    p = ps.prompts[pid]
    cat = p["_category"]
    folder = labels_dir(name)
    with LOCK:
        os.makedirs(folder, exist_ok=True)
        ensure_meta(folder, folder=True)
        path = os.path.join(folder, cat + ".json")
        d = read_json(path) if os.path.exists(path) else {"annotator": name, "category": cat, "labels": {}}
        if pid in d["labels"]:
            raise ValueError("This prompt is already answered, and a saved answer is never replaced.")
        d["labels"][pid] = action + "/" + target
        if unsure:
            d["unsure"] = sorted(set(d.get("unsure", [])) | {pid})
        if note:
            d.setdefault("notes", {})[pid] = note
        d.setdefault("source", "Blind labels from tools/labelling/label.py, the browser form of the Prompt Set window's Label mode.")
        write_text(path, json.dumps(d, ensure_ascii=False, indent=2) + "\n")
        ensure_meta(path, folder=False)


class Handler(http.server.BaseHTTPRequestHandler):
    ps = None

    def log_message(self, fmt, *args):
        pass

    def send(self, code, body, kind="application/json"):
        data = body if isinstance(body, bytes) else json.dumps(body, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", kind + "; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def name_arg(self, name):
        if not isinstance(name, str) or not NAME_OK.match(name) or not self.ps.person(name):
            raise ValueError("Unknown name. Names are listed in tools/labelling/assignments.json.")
        return name

    def do_GET(self):
        try:
            path, _, query = self.path.partition("?")
            if path in ("/", "/index.html"):
                with open(os.path.join(HERE, "index.html"), "rb") as f:
                    return self.send(200, f.read(), "text/html")
            if path == "/api/people":
                ps = self.ps
                return self.send(200, {"people": [
                    {"name": p["name"], "set": ps.sets[p["set"]][0], "total": len(ps.ids_for(p["name"])),
                     "done": sum(1 for i in ps.ids_for(p["name"]) if i in load_answers(ps, p["name"]))}
                    for p in ps.people]})
            if path == "/api/queue":
                name = self.name_arg(dict(x.split("=", 1) for x in query.split("&") if "=" in x).get("name"))
                ids = list(self.ps.ids_for(name))
                random.Random("agenerela-labels:" + name).shuffle(ids)  # an order of each person's own
                answers = load_answers(self.ps, name)
                prompts = []
                for pid in ids:
                    b = self.ps.blind(pid)
                    b["offered"] = self.ps.offered(b["state"])
                    prompts.append(b)
                return self.send(200, {"name": name, "set": self.ps.sets[self.ps.person(name)["set"]][0],
                                       "targets": {t["id"]: t["description"] for t in self.ps.agent["targets"]},
                                       "prompts": prompts, "answers": {i: answers[i] for i in ids if i in answers}})
            self.send(404, {"error": "Not found"})
        except ValueError as e:
            self.send(400, {"error": str(e)})

    def do_POST(self):
        try:
            if self.path != "/api/answer":
                return self.send(404, {"error": "Not found"})
            body = json.loads(self.rfile.read(int(self.headers.get("Content-Length", 0)) or 0) or b"{}")
            name = self.name_arg(body.get("name"))
            pid = body.get("id")
            if pid not in self.ps.ids_for(name):
                raise ValueError("That prompt is not one you are asked to label.")
            offered = {a["id"]: a["targets"] for a in self.ps.offered(self.ps.prompts[pid].get("preconditionState", {}))}
            action, target = body.get("action"), body.get("target") or "no_target"
            if action not in offered:
                raise ValueError("That action is not offered in this prompt's state.")
            if offered[action] and target not in offered[action]:
                raise ValueError("Pick one of the targets offered for that action.")
            if not offered[action]:
                target = "no_target"
            note = str(body.get("note") or "").strip()[:500]
            save_answer(self.ps, name, pid, action, target, bool(body.get("unsure")), note)
            self.send(200, {"saved": True})
        except ValueError as e:
            self.send(400, {"error": str(e)})
        except Exception as e:  # a write that failed: say so on the page rather than hang
            self.send(500, {"error": "Not saved: " + type(e).__name__ + ": " + str(e)})


def main():
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--port", type=int, default=8765)
    ap.add_argument("--no-browser", action="store_true")
    args = ap.parse_args()
    Handler.ps = PromptSet()
    server = None
    for port in range(args.port, args.port + 20):  # another program may hold the first port
        try:
            server = http.server.ThreadingHTTPServer(("127.0.0.1", port), Handler)
            break
        except OSError:
            continue
    if server is None:
        print(f"No free port between {args.port} and {args.port + 19}; try --port with another number.")
        return 1
    url = f"http://127.0.0.1:{port}/"
    print(f"Labelling at {url}  (answers go to {os.path.relpath(os.path.join(SET_DIR, 'labels'), ROOT)}/<your name>/)", flush=True)
    print("Press Ctrl+C here when you are done, then commit your labels folder.", flush=True)
    if not args.no_browser:
        threading.Timer(0.5, lambda: webbrowser.open(url)).start()
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        print("\nStopped.")


if __name__ == "__main__":
    sys.exit(main())
