#!/usr/bin/env python3
"""CL06: move the design prose out of the hashed game bundle.

    python3 -I scripts/migrations/cl06-prose-out.py [--check]

Every `about`, `notes` or `description` string in content/game-v1 longer than 160 characters keeps one short line
(its first sentence, or the first words that fit, then "(notes: content/notes/<file>.md)"), and its prose moves
unchanged to content/notes/<the data file's path, .json replaced by .md>.md. content/notes/README.md lists the notes
files. The move is a text edit of the one line that holds the value, so the rest of each JSON file (indentation, key
order, comments, escapes) stays byte for byte. It is idempotent: a second run changes nothing, because a moved field is
already short, and the notes and the README are rewritten only when their text differs.

--check exits 1 when a run would change anything (it writes nothing).
"""
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[2]
BUNDLE = ROOT / "content" / "game-v1"
NOTES = ROOT / "content" / "notes"
LIMIT = 160
SHORT_MAX = 110
KEYS = ("about", "notes", "description")
LINE = re.compile(
    r'^(?P<indent>[ \t]*)"(?P<key>about|notes|description)": (?P<value>"(?:[^"\\]|\\.)*")(?P<comma>,?)(?P<eol>\r?\n|$)',
    re.MULTILINE,
)
SENTENCE = re.compile(r"^(.+?[.!?])(\s|$)", re.DOTALL)


def short_line(prose: str, pointer: str) -> str:
    """The one short line kept in the data file, pointing at the notes file, at most LIMIT characters in all."""
    flat = " ".join(prose.split())
    room = min(SHORT_MAX, LIMIT - len(pointer) - 1)
    match = SENTENCE.match(flat)
    if match and len(match.group(1)) <= room:
        head = match.group(1)
    else:
        words = []
        for word in flat.split(" "):
            if len(" ".join(words + [word])) > room - 3:
                break
            words.append(word)
        head = " ".join(words) + "..."
    return f"{head} {pointer}"


def notes_text(sections: list[tuple[str, str]]) -> str:
    if len(sections) == 1:
        return sections[0][1] + "\n"
    return "".join(f"## {key}\n\n{prose}\n\n" for key, prose in sections).rstrip("\n") + "\n"


def readme(notes: list[pathlib.Path]) -> str:
    lines = [
        "# Notes: the design prose of the game bundle",
        "",
        "The `about`, `notes` and `description` texts longer than 160 characters live here, outside the bundle's hash (CL06).",
        "Each file is the prose of one data file in `content/game-v1`, unchanged; the data file keeps a one-line summary that",
        "points here. Edit the prose in the note; the bundle hash does not move. Written by `scripts/migrations/cl06-prose-out.py`.",
        "",
    ]
    for path in notes:
        rel = path.relative_to(NOTES).as_posix()
        lines.append(f"- `{rel}`: the prose of `content/game-v1/{rel[:-3]}.json`")
    return "\n".join(lines) + "\n"


def main() -> int:
    check = "--check" in sys.argv[1:]
    changed = []
    moved_fields = 0
    moved_chars = 0
    note_files: dict[pathlib.Path, str] = {}
    for data in sorted(BUNDLE.rglob("*.json")):
        if data.name == "manifest.json":
            continue
        text = data.read_text(encoding="utf-8")
        candidates = []
        for match in LINE.finditer(text):
            prose = json.loads(match.group("value"))
            if len(prose) > LIMIT:
                candidates.append((match, prose))
        if not candidates:
            continue
        rel = data.relative_to(BUNDLE).as_posix()
        note = NOTES / (rel[: -len(".json")] + ".md")
        pointer = f"(notes: {note.relative_to(ROOT).as_posix()})"
        sections = [(m.group("key"), prose) for m, prose in candidates]
        note_files[note] = notes_text(sections)
        pieces = []
        last = 0
        for match, prose in candidates:
            pieces.append(text[last : match.start("value")])
            pieces.append(json.dumps(short_line(prose, pointer), ensure_ascii=False))
            last = match.end("value")
            moved_fields += 1
            moved_chars += len(prose)
        pieces.append(text[last:])
        new_text = "".join(pieces)
        if new_text != text:
            changed.append(data)
            if not check:
                data.write_text(new_text, encoding="utf-8", newline="")
    for note, body in note_files.items():
        current = note.read_text(encoding="utf-8") if note.exists() else None
        if current != body:
            changed.append(note)
            if not check:
                note.parent.mkdir(parents=True, exist_ok=True)
                note.write_text(body, encoding="utf-8", newline="")
    notes_now = sorted(NOTES.rglob("*.md")) if NOTES.exists() else []
    notes_now = [p for p in notes_now if p.name != "README.md"]
    index = NOTES / "README.md"
    if notes_now or note_files:
        index_text = readme(sorted(set(notes_now) | set(note_files)))
        if (index.read_text(encoding="utf-8") if index.exists() else None) != index_text:
            changed.append(index)
            if not check:
                index.write_text(index_text, encoding="utf-8", newline="")
    for path in changed:
        print(("would change " if check else "changed ") + path.relative_to(ROOT).as_posix())
    print(f"{moved_fields} fields moved ({moved_chars} characters) into {len(note_files)} notes files")
    return 1 if check and changed else 0


if __name__ == "__main__":
    sys.exit(main())
