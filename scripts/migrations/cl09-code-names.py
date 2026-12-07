#!/usr/bin/env python3
"""CL09: the code's and the tests' names follow the content's (content migrate names).

Reads the map `content migrate names --map <file>` writes (old pool and prompt ids to new ones, NPC ids that change) and rewrites, in the game's
source, tests, tools and scripts, every token that is an old id, then the NPC `villager` as `mayor` (the word, and the identifiers Villager* as Mayor*).
A token is a word of letters, digits, `_`, `-` and `.`: its longest head up to a dot that is an old id is replaced, the rest is kept; a head that is
followed by a file extension is a file name and stays. `src/Vocaterra.Nlp*` (the core) is never touched.

    python3 scripts/migrations/cl09-code-names.py --map names-map.json [--check] [roots...]

Without roots it reads src, tests, tools and scripts. With --check it writes nothing and exits 1 if a file would change.
"""
import argparse
import json
import os
import re
import sys

TOKEN = re.compile(r"(?<!answer-sets/)[A-Za-z0-9_][A-Za-z0-9_.\-]*")
SKIP_DIRS = {"bin", "obj", ".git", "node_modules", "artifacts"}
SKIP_PREFIXES = (
    "src/Vocaterra.Nlp",           # the core
    "tools/Vocaterra.Authoring/Migration/Name",   # the tool that knows the old names
    "scripts/migrations/",
    "tests/Vocaterra.Authoring.Tests/NamesMigrationTests.cs",
    "tests/Vocaterra.Authoring.Tests/Fixtures/names-",
    "tests/Vocaterra.Authoring.Tests/Expected/names-",
    "tests/Vocaterra.Nlp.Golden.Tests/Data/",      # re-recorded by VOCATERRA_RECORD_GOLDEN=1, not rewritten
)
EXTENSIONS = (".cs", ".json", ".jsonl", ".txt", ".sh", ".md", ".py", ".yml", ".csproj")
FILE_TAILS = (".json", ".md", ".wav", ".txt", ".jsonl")


PREFIXES = ("line.prompt.", "prompt.", "line.")


def rewrite_core(core, ids):
    """One word without its trailing dots and hyphens: the id it starts with, up to a dot, is replaced; `line.` and `prompt.` are the speech-line prefixes."""
    for prefix in PREFIXES:
        if core.startswith(prefix) and len(core) > len(prefix):
            return prefix + rewrite_core(core[len(prefix):], ids)
    cut = len(core)
    while True:
        head = core[:cut]
        if head in ids:
            rest = core[cut:]
            return core if rest.startswith(FILE_TAILS) else ids[head] + rest
        dot = core.rfind(".", 0, cut)
        if dot <= 0:
            return core
        cut = dot


def rewrite(text, ids, npcs):
    def word(match):
        w = match.group(0)
        end = len(w)
        while end > 0 and w[end - 1] in ".-":
            end -= 1
        return rewrite_core(w[:end], ids) + w[end:]

    text = TOKEN.sub(word, text)
    for old, new in npcs.items():
        text = re.sub(r"\b" + re.escape(old) + r"\b", new, text)
        text = re.sub(old.capitalize() + r"(?!s\b)", new.capitalize(), text)
    return text


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--map", required=True)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("roots", nargs="*", default=["src", "tests", "tools", "scripts"])
    args = parser.parse_args()
    with open(args.map, encoding="utf-8") as handle:
        mapping = json.load(handle)
    ids = dict(mapping["pools"])
    ids.update(mapping["prompts"])
    for old, new in mapping["npcs"].items():  # a first pass without the prefixes turned villager-open into mayor-open: take that form too
        for prompt, renamed in mapping["prompts"].items():
            if old in prompt:
                ids.setdefault(prompt.replace(old, new), renamed)
    npcs = mapping["npcs"]
    changed = []
    for root in args.roots:
        for directory, subdirs, files in os.walk(root):
            subdirs[:] = [d for d in subdirs if d not in SKIP_DIRS]
            for name in files:
                path = os.path.join(directory, name).replace(os.sep, "/")
                if path.startswith("./"):
                    path = path[2:]
                if not path.endswith(EXTENSIONS) or path.startswith(SKIP_PREFIXES):
                    continue
                with open(path, encoding="utf-8", newline="") as handle:
                    try:
                        before = handle.read()
                    except UnicodeDecodeError:
                        continue
                after = rewrite(before, ids, npcs)
                if after != before:
                    changed.append(path)
                    if not args.check:
                        with open(path, "w", encoding="utf-8", newline="") as handle:
                            handle.write(after)
    for old, new in npcs.items():
        for directory, subdirs, files in os.walk("tests"):
            subdirs[:] = [d for d in subdirs if d not in SKIP_DIRS]
            for name in files:
                if name == old + ".json" and "Fixtures" in directory:
                    path = os.path.join(directory, name)
                    changed.append(path + " -> " + new + ".json")
                    if not args.check:
                        os.rename(path, os.path.join(directory, new + ".json"))
    for path in changed:
        print(path)
    print(f"{len(changed)} file(s) {'would change' if args.check else 'changed'}")
    return 1 if args.check and changed else 0


if __name__ == "__main__":
    sys.exit(main())
