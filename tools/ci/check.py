"""Everything a change must pass before a pull request: hygiene, then this project's build and tests.

    python3 tools/ci/check.py               run every check
    python3 tools/ci/check.py --no-hygiene  only the project's own commands (CI runs hygiene separately)
    python3 tools/ci/check.py --stop-hook   Claude Code's Stop hook (wired up in .claude/settings.json)

The project's commands are the "checks" list in tools/ci/config.json, each {"name", "run"},
run from the repository root in order; an optional "windows" key replaces "run" on Windows. Every check runs even after one fails, and the run
ends with a short list of what failed, so one run shows everything to fix. Standard library
only, so it runs wherever Python 3.11+ does: your machine, a cloud session and CI.

The Stop hook is what makes "done" mean "the checks pass" for Claude Code. When Claude tries
to finish, this runs; on a failure it exits 2 and prints the output to stderr, which Claude
reads and must fix before it can stop. It skips the run when nothing changed since the last
passing run, so a question that touches no file costs nothing, and it gives up after three
failures in a row in one session, so a problem Claude cannot fix ends in a report to the user
rather than a loop.
"""

import argparse
import hashlib
import json
import os
import subprocess
import sys

MAX_HOOK_FAILURES = 3
TAIL_LINES = 150


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, text=True, encoding="utf-8",
                          errors="replace").stdout


def load_checks():
    path = os.path.join("tools", "ci", "config.json")
    if not os.path.exists(path):
        return []
    with open(path, encoding="utf-8") as f:
        return json.load(f).get("checks", [])


def run(name, command, quiet):
    if not quiet:
        print(f"\n== {name}: {command}", flush=True)
    proc = subprocess.run(command, shell=True, capture_output=True, text=True,
                          encoding="utf-8", errors="replace")
    output = (proc.stdout + proc.stderr).rstrip()
    return proc.returncode == 0, output


def run_all(include_hygiene, quiet):
    checks = []
    if include_hygiene:
        checks.append({"name": "Hygiene", "run": f'"{sys.executable}" tools/ci/hygiene.py'})
    checks += load_checks()
    failed = []
    for check in checks:
        command = check.get("windows", check["run"]) if os.name == "nt" else check["run"]
        ok, output = run(check["name"], command, quiet)
        if not ok:
            failed.append((check["name"], output))
        elif not quiet and output:
            print(output)
        if not ok:
            print(output if not quiet else f"FAILED: {check['name']}")
    return checks, failed


def tail(text):
    lines = text.splitlines()
    if len(lines) <= TAIL_LINES:
        return text
    return "\n".join([f"... ({len(lines) - TAIL_LINES} earlier lines cut)"] + lines[-TAIL_LINES:])


def fingerprint():
    """What the working tree holds: HEAD, every uncommitted change and every untracked file."""
    h = hashlib.sha256()
    h.update(git("rev-parse", "HEAD").encode())
    h.update(git("diff", "HEAD", "--binary").encode())
    for path in sorted(git("ls-files", "--others", "--exclude-standard", "-z").split("\0")):
        if path and os.path.isfile(path):
            h.update(path.encode())
            with open(path, "rb") as f:
                h.update(f.read())
    return h.hexdigest()


def state_path():
    git_dir = git("rev-parse", "--git-dir").strip()
    return os.path.join(git_dir, "claude-check-state.json")


def read_state():
    try:
        with open(state_path(), encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return {}


def write_state(state):
    with open(state_path(), "w", encoding="utf-8") as f:
        json.dump(state, f)


def stop_hook():
    try:
        event = json.load(sys.stdin)
    except ValueError:
        event = {}
    session = event.get("session_id", "")
    state = read_state()
    current = fingerprint()
    if state.get("passed") == current:
        return 0

    checks, failed = run_all(include_hygiene=True, quiet=True)
    if not failed:
        write_state({"passed": current})
        print(f"All {len(checks)} checks passed.")
        return 0

    failures = state.get("failures", 0) + 1 if state.get("session") == session else 1
    if failures >= MAX_HOOK_FAILURES:
        write_state({"passed": state.get("passed")})
        names = ", ".join(name for name, _ in failed)
        print(f"Checks still failing after {failures} tries ({names}). Stopping anyway: tell the "
              f"user what fails and why, and do not call the work done.")
        return 0
    write_state({"passed": state.get("passed"), "session": session, "failures": failures})
    for name, output in failed:
        print(f"\n== {name} failed\n{tail(output)}", file=sys.stderr)
    print(f"\nChecks failed: {', '.join(name for name, _ in failed)}. Fix them before finishing "
          f"(try {failures} of {MAX_HOOK_FAILURES}).", file=sys.stderr)
    return 2


def main():
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description=__doc__.split("\n\n")[0])
    ap.add_argument("--no-hygiene", action="store_true", help="skip hygiene.py (CI runs it in its own workflow)")
    ap.add_argument("--stop-hook", action="store_true", help="run as Claude Code's Stop hook")
    args = ap.parse_args()

    root = git("rev-parse", "--show-toplevel").strip()
    if not root:
        print("Not inside a git repository.", file=sys.stderr)
        return 2 if args.stop_hook else 1
    os.chdir(root)

    if args.stop_hook:
        return stop_hook()

    checks, failed = run_all(include_hygiene=not args.no_hygiene, quiet=False)
    print()
    if failed:
        print(f"FAILED: {', '.join(name for name, _ in failed)}")
        return 1
    print(f"All {len(checks)} checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
