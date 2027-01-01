"""Explicit one-event example for Windows, Python 3.9+. Never reads a chat log."""

import argparse
import json
import os
from pathlib import Path
import re
import stat
import time


KINDS = ("start", "busy", "tool", "model", "wait", "end", "abort", "error", "write")
ITEMS = frozenset("""
python rust java docs chat art react bash nextjs lua c assembly verilog vhdl
arduino cpp csharp go zig nim latex markdown typst javascript typescript html
css vue svelte php sql r julia matlab ruby swift kotlin dart objc scala
clojure groovy elixir erlang haskell fsharp ocaml perl pascal fortran pdf
lisp scheme prolog solidity gdscript glsl haxe notebook tcl fish zsh docker
yaml json slides sheets audio midi video model vector research translation meeting
""".split())


def check(path, is_dir):
    info = path.lstat()
    if (stat.S_ISLNK(info.st_mode) or
            getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT):
        raise ValueError("links and redirected directories are not supported")
    if is_dir:
        if not stat.S_ISDIR(info.st_mode):
            raise ValueError("expected directory")
    elif not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
        raise ValueError("expected a regular file with no other links")
    return info


def emit(root, agent, session, turn, kind, items=(), timestamp_ms=None):
    """Append one confirmed callback. Pass only opaque IDs, never raw tool input."""
    if not re.fullmatch(r"[a-z][a-z0-9_-]{0,31}", agent) or re.fullmatch(
            r"codex|dsh|antigravity|aux|con|nul|prn|com[1-9]|lpt[1-9]", agent):
        raise ValueError("invalid adapter id")
    if any(not re.fullmatch(r"[A-Za-z0-9_.:@-]{1,128}", token) for token in (session, turn)):
        raise ValueError("invalid opaque identifier")
    if kind not in KINDS or (kind == "write") != bool(items) or len(items) > 16 or set(items) - ITEMS:
        raise ValueError("write requires 1 to 16 known categories; other events take none")
    now = time.time_ns() // 1_000_000
    timestamp = now if timestamp_ms is None else timestamp_ms
    if type(timestamp) is not int or not 10**12 <= timestamp <= now:
        raise ValueError("expected Unix milliseconds, no future dates")
    row = dict(time=timestamp, session=session, turn=turn, kind=kind)
    if items:
        row["items"] = list(dict.fromkeys(items))
    raw = (json.dumps(row, separators=(",", ":")) + "\n").encode("utf-8")

    root = Path(root)
    if not root.is_absolute() or str(root).startswith("\\\\") or ".." in root.parts:
        raise ValueError("supply an explicit absolute local Community directory")
    folder = root / agent
    for path in [*reversed(folder.parents), folder]:
        check(path, True)
    manifest = folder / "agent.json"
    if check(manifest, False).st_size > 4096:
        raise ValueError("manifest too large")
    meta = json.loads(manifest.read_text(encoding="utf-8-sig"))
    if (not isinstance(meta, dict) or set(meta) != {"id", "name", "skin"} or
            meta["id"] != agent or meta["skin"] not in ("codex", "dsh", "gemini")):
        raise ValueError("missing or mismatched agent.json")
    dest = folder / "events.jsonl"
    try:
        check(dest, False)
    except FileNotFoundError:
        pass
    # Serialize callbacks per adapter. No shell commands or transcript parsing.
    flags = os.O_APPEND | os.O_CREAT | os.O_WRONLY | getattr(os, "O_BINARY", 0)
    handle = os.open(dest, flags | getattr(os, "O_NOFOLLOW", 0), 0o600)
    try:
        opened = os.fstat(handle)
        if not stat.S_ISREG(opened.st_mode) or opened.st_nlink != 1:
            raise ValueError("refusing redirected output")
        if os.write(handle, raw) != len(raw):
            raise OSError("short write")
    finally:
        os.close(handle)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--root", required=True)
    cli.add_argument("--agent", required=True)
    cli.add_argument("--session", required=True)
    cli.add_argument("--turn", required=True)
    cli.add_argument("--kind", choices=KINDS, required=True)
    cli.add_argument("--items", nargs="+", choices=sorted(ITEMS), default=[])
    cli.add_argument("--time", type=int, dest="timestamp_ms", help="original Unix time in milliseconds")
    try:
        emit(**vars(cli.parse_args()))
    except (ValueError, OSError, TypeError) as error:
        cli.error(str(error))
