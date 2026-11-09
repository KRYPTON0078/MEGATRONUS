"""Compile and run every code-output quiz question and compare stdout with the keyed answer.

Usage: python tools/verify_cpp_quiz.py [BANK ...]   (default: all banks)
Needs g++ on PATH (MSYS2 ucrt64). Snippets that read input, are compile-error questions,
or do not ask for output are skipped.
"""
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
QUIZ = ROOT / "CYPHER" / "Assets" / "_Project" / "Resources" / "Quiz"
HEADER = (
    "#include <bits/stdc++.h>\n#include <cstdio>\n#include <cstring>\nusing namespace std;\n"
)
ASKS_OUTPUT = re.compile(r"\b(print|prints|printed|output|outputs|display|displays|displayed)\b", re.I)


def norm(s: str) -> str:
    return " ".join(s.replace("\r", "").replace(" / ", " ").split())


def run(code: str, workdir: Path):
    if re.search(r"\bint\s+main\s*\(", code):
        src = HEADER + code
    elif re.search(r"^\s*(class|struct|template|namespace|\w[\w:<>*&\s]*\s+\w+\s*\([^;]*\)\s*\{)", code, re.M):
        return None, "fragment with declarations"
    else:
        src = HEADER + "int main() {\n" + code + "\nreturn 0;\n}\n"
    (workdir / "q.cpp").write_text(src, encoding="utf-8")
    exe = workdir / "q.exe"
    c = subprocess.run(["g++", "-std=c++17", "-w", "-o", str(exe), str(workdir / "q.cpp")],
                       capture_output=True, text=True, timeout=60)
    if c.returncode != 0:
        return None, "compile: " + c.stderr.strip().splitlines()[0][:160] if c.stderr.strip() else "compile failed"
    try:
        r = subprocess.run([str(exe)], capture_output=True, text=True, timeout=5, input="")
    except subprocess.TimeoutExpired:
        return None, "timeout"
    return r.stdout, None


def main():
    banks = sys.argv[1:] or [p.stem for p in sorted(QUIZ.glob("*.json"))]
    bad = checked = skipped = 0
    with tempfile.TemporaryDirectory() as td:
        wd = Path(td)
        for b in banks:
            data = json.loads((QUIZ / f"{b}.json").read_text(encoding="utf-8"))
            for q in data["questions"]:
                code = q.get("code") or ""
                if not code or "cin" in code or "scanf" in code or not ASKS_OUTPUT.search(q["text"]):
                    continue
                out, err = run(code, wd)
                if err:
                    skipped += 1
                    print(f"SKIP {q['id']}: {err}")
                    continue
                checked += 1
                got = norm(out)
                counted = re.search(r'^How many\b.*?"([^"]+)"', q["text"])
                if q["type"] == "numeric" and counted:
                    n = out.count(counted.group(1))
                    ok = n == int(q["answer"])
                    expect = f"{q['answer']} occurrences of {counted.group(1)!r} (got {n})"
                elif q["type"] == "numeric":
                    try:
                        ok = abs(float(got) - float(q["answer"])) <= max(abs(float(q["answer"])) * q.get("tolerance", 0.0), 1e-4)
                    except ValueError:
                        ok = False
                    expect = q["answer"]
                else:
                    opts = [norm(o) for o in q["options"]]
                    expect = opts[q["answer"]]
                    ok = got == expect
                    if not ok and got in opts:
                        expect += f"  (output matches option {opts.index(got)})"
                if not ok:
                    bad += 1
                    print(f"MISMATCH {q['id']}: got {got!r} expected {expect!r}")
    print(f"checked {checked}, mismatches {bad}, skipped {skipped}")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
