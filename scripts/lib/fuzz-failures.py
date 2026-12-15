#!/usr/bin/env python3
"""Lists the failed tests of one fuzz-soak pass as records separated by the unit separator (used by scripts/fuzz-soak.sh).

  python3 -I scripts/lib/fuzz-failures.py <pass-N.trx> <pass number>

One line per failed test: pass, Class, Method, CsCheck seed, oracle line. Fields are separated by the unit separator (\x1f, so
empty fields survive) and never contain it or a newline. The seed is the one in `Set seed: "<seed>"` (empty when the test failed without CsCheck). The oracle line is the first line
of the error message that starts with `[O`; without one, the first line after the `CsCheck.CsCheckException` line; for a failure
that is not a CsCheck one (a plain assertion or a crash), the message's first line. It is cut to about 300 characters.
"""
import re
import sys
import xml.etree.ElementTree as ET

ORACLE_MAX = 300
NS = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
SEED = re.compile(r'Set seed: "([^"]+)"')


def oracle_line(message):
    lines = [line.strip() for line in message.splitlines()]
    lines = [line for line in lines if line]
    for line in lines:
        if line.startswith("[O"):
            return line
    for index, line in enumerate(lines):
        if line.startswith("CsCheck.CsCheckException"):
            return lines[index + 1] if index + 1 < len(lines) else ""
    return lines[0] if lines else ""


def clean(text):
    text = " ".join(text.split())
    return text if len(text) <= ORACLE_MAX else text[: ORACLE_MAX - 3] + "..."


def main(path, pass_number):
    tree = ET.parse(path)
    definitions = {}
    for definition in tree.iter(f"{NS}UnitTest"):
        method = definition.find(f"{NS}TestMethod")
        if method is not None:
            definitions[definition.get("id")] = (method.get("className", ""), method.get("name", ""))
    for result in tree.iter(f"{NS}UnitTestResult"):
        if result.get("outcome") != "Failed":
            continue
        class_name, method_name = definitions.get(result.get("testId"), ("", ""))
        if not method_name:
            full = result.get("testName", "")
            class_name = full.rpartition(".")[0].rpartition(".")[2]
            method_name = full.rpartition(".")[2]
        message = ""
        error = result.find(f"{NS}Output/{NS}ErrorInfo/{NS}Message")
        if error is not None and error.text:
            message = error.text
        seed_match = SEED.search(message)
        seed = seed_match.group(1) if seed_match else ""
        fields = [str(pass_number), class_name, method_name, seed, clean(oracle_line(message))]
        print("\x1f".join(field.replace("\x1f", " ").replace("\n", " ") for field in fields))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
