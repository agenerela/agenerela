"""Run a command with the repository's root .env in its environment, and nowhere else.

    python tools/live-runs/with_env.py [--env FILE] [--require NAME ...] -- <command> [args...]

Unity reads keys from its process environment (ClaudeProvider reads AGENERELA_ANTHROPIC_API_KEY,
DR-034), never from a file. This script reads the .env, adds its variables to a copy of this
environment without overriding one already set, and starts the command with that copy: `unity open`,
Unity in batch mode, or a test run. The keys stay out of the command line, of the parent shell, and of
any Windows variable. Claude Code reads ANTHROPIC_API_KEY itself, which is why the framework's name
for the key is not that one.

It never prints a value. For each --require name it prints whether it is set, and stops before
starting anything if one is not.

The .env is the repository's root one: this checkout's, or, from a worktree that has none, the main
checkout's (git's common directory). --env names another.
"""
import argparse
import os
import subprocess
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent


def main_checkout():
    """The main checkout's root, from git's common directory; None outside git."""
    try:
        common = subprocess.run(["git", "rev-parse", "--git-common-dir"], cwd=ROOT, capture_output=True,
                                text=True, check=True).stdout.strip()
    except (OSError, subprocess.CalledProcessError):
        return None
    path = Path(common)
    if not path.is_absolute():
        path = (ROOT / path).resolve()
    return path.parent


def default_env():
    here = ROOT / ".env"
    if here.is_file():
        return here
    main = main_checkout()
    if main is not None and (main / ".env").is_file():
        return main / ".env"
    return here


def read_env(path):
    """NAME=value lines, as tools/ollama-server/ollama_remote.py reads them. Never printed."""
    values = {}
    for line in path.read_text(encoding="utf-8-sig").splitlines():
        line = line.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, value = line.split("=", 1)
        values[key.strip()] = value.strip().strip("\"'")
    return values


def main(argv):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--env", type=Path, help="the .env to read (default: the repository's root one)")
    parser.add_argument("--require", action="append", default=[], metavar="NAME",
                        help="a variable that must be set; checked, never printed")
    parser.add_argument("command", nargs=argparse.REMAINDER, help="the command, after --")
    args = parser.parse_args(argv)
    command = args.command[1:] if args.command[:1] == ["--"] else args.command

    path = args.env or default_env()
    child = dict(os.environ)
    if path.is_file():
        for key, value in read_env(path).items():
            if not child.get(key):
                child[key] = value
        print(f"with_env: read {path}")
    else:
        print(f"with_env: no .env at {path}")

    missing = []
    for name in args.require:
        present = bool(child.get(name, "").strip())
        print(f"with_env: {name} is {'set' if present else 'NOT set'}")
        if not present:
            missing.append(name)
    if missing:
        return 2
    if not command:
        return 0

    sys.stdout.flush()
    return subprocess.run(command, env=child).returncode


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
