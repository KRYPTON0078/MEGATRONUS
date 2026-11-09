"""Validate study-quiz banks in CYPHER/Assets/_Project/Resources/Quiz/*.json.

Schema (one file per course):
{
  "code": "EMEN3010", "title": "Computer Technology in Engineering",
  "topics": ["C++ classes", ...],
  "questions": [
    {"id": "EMEN3010-001", "topic": "C++ classes", "difficulty": 1,
     "type": "mcq", "text": "...", "code": "optional snippet (\\n newlines)",
     "options": ["a", "b", "c", "d"], "answer": 2,
     "explanation": "...", "source": "Lesson03 p.12"},
    {"id": "ECEN3008-014", "type": "numeric", "answer": 0.95, "tolerance": 0.02, "unit": "pu", ...}
  ]
}
difficulty: 1 = recall/definition, 2 = apply one step, 3 = multi-step / exam level.
tolerance is relative (0.02 = 2 %). Text is plain Unicode (no LaTeX), shown with Unity IMGUI.

Usage: python tools/validate_quiz.py [file ...]   (default: every bank)
"""
import glob
import json
import os
import sys
from collections import Counter

DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "CYPHER", "Assets", "_Project", "Resources", "Quiz")


def check(path):
    errs = []
    try:
        bank = json.load(open(path, encoding="utf8"))
    except Exception as e:  # noqa: BLE001
        return [f"invalid JSON: {e}"], None
    for k in ("code", "title", "topics", "questions"):
        if k not in bank:
            errs.append(f"missing '{k}'")
    if errs:
        return errs, None
    topics = set(bank["topics"])
    ids = Counter(q.get("id") for q in bank["questions"])
    for i, n in ids.items():
        if n > 1:
            errs.append(f"duplicate id {i}")
    texts = Counter(q.get("text", "").strip().lower() for q in bank["questions"])
    for t, n in texts.items():
        if n > 1:
            errs.append(f"duplicate text: {t[:60]}")
    for q in bank["questions"]:
        qid = q.get("id", "?")
        for k in ("id", "topic", "difficulty", "type", "text", "answer", "explanation", "source"):
            if k not in q or q[k] in ("", None):
                errs.append(f"{qid}: missing {k}")
        if q.get("topic") not in topics:
            errs.append(f"{qid}: topic '{q.get('topic')}' not in topics")
        if q.get("difficulty") not in (1, 2, 3):
            errs.append(f"{qid}: difficulty must be 1-3")
        if "\\(" in q.get("text", "") or "$" in q.get("text", ""):
            errs.append(f"{qid}: looks like LaTeX")
        if q.get("type") == "mcq":
            opts = q.get("options") or []
            if len(opts) != 4 or len(set(opts)) != 4:
                errs.append(f"{qid}: mcq needs 4 distinct options")
            if not isinstance(q.get("answer"), int) or not 0 <= q["answer"] < len(opts):
                errs.append(f"{qid}: answer index out of range")
        elif q.get("type") == "numeric":
            if not isinstance(q.get("answer"), (int, float)):
                errs.append(f"{qid}: numeric answer must be a number")
            if not isinstance(q.get("tolerance"), (int, float)) or q["tolerance"] < 0:
                errs.append(f"{qid}: numeric needs tolerance >= 0")
        else:
            errs.append(f"{qid}: type must be mcq or numeric")
    return errs, bank


def main():
    files = sys.argv[1:] or sorted(glob.glob(os.path.join(DIR, "*.json")))
    total, bad = 0, 0
    for f in files:
        errs, bank = check(f)
        name = os.path.basename(f)
        if bank:
            qs = bank["questions"]
            diff = Counter(q.get("difficulty") for q in qs)
            ans = Counter(q.get("answer") for q in qs if q.get("type") == "mcq")
            total += len(qs)
            print(f"{name}: {len(qs)} q | diff {dict(sorted(diff.items()))} | mcq answers {dict(sorted(ans.items()))} | numeric {sum(q.get('type') == 'numeric' for q in qs)}")
        for e in errs[:30]:
            print(f"  ERROR {e}")
        bad += len(errs)
    print(f"TOTAL {total} questions, {bad} errors")
    sys.exit(1 if bad else 0)


if __name__ == "__main__":
    main()
