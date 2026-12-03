"""Unpack Moodle batches fetched through the logged-in Cursor browser (see tools/moodle_sync.md).

Each batch is a CDP response file whose string value is
    MOODLE:{"course": "EMEN3010", "files": [{"id": 34828, "name": "Lesson 1", "url": "...", "b64": "..."}]}
Files land in tools/_cache/moodle/<course>/ (gitignored) next to a .txt with the extracted text.
UM course material never leaves that cache; only the questions we author are committed.

Usage: python tools/moodle_extract.py <cdp-response.json> [...]
"""
import base64
import io
import json
import os
import re
import sys
import zipfile

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "_cache", "moodle")


def pdf_text(data: bytes) -> str:
    import pypdf
    reader = pypdf.PdfReader(io.BytesIO(data))
    pages = []
    for i, page in enumerate(reader.pages):
        try:
            pages.append(f"--- page {i + 1} ---\n" + (page.extract_text() or ""))
        except Exception as e:  # noqa: BLE001 - one bad page must not kill the batch
            pages.append(f"--- page {i + 1} --- [unreadable: {e}]")
    return "\n".join(pages)


def office_text(data: bytes) -> str:
    """pptx/docx: pull the <a:t>/<w:t> runs straight out of the XML."""
    out = []
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        names = sorted(n for n in z.namelist()
                       if re.match(r"(ppt/slides/slide\d+|word/document)\.xml$", n))
        names.sort(key=lambda n: int(re.sub(r"\D", "", n) or 0))
        for n in names:
            xml = z.read(n).decode("utf8", "ignore")
            runs = re.findall(r"<(?:a|w):t[^>]*>([^<]*)</(?:a|w):t>", xml)
            out.append(f"--- {n} ---\n" + " ".join(runs))
    return "\n".join(out)


def safe(name: str) -> str:
    return re.sub(r"[^\w\-. ]+", "_", name).strip()[:80] or "file"


def find_payload(node):
    if isinstance(node, str):
        return node if node.startswith("MOODLE:") else None
    children = node.values() if isinstance(node, dict) else node if isinstance(node, list) else []
    for c in children:
        hit = find_payload(c)
        if hit is not None:
            return hit
    return None


def unpack(path: str) -> None:
    text = find_payload(json.load(open(path, encoding="utf8")))
    if text is None:
        print(f"{path}: no MOODLE payload")
        return
    payload = json.loads(text[len("MOODLE:"):])
    for batch in payload.get("batches", [payload]):
        unpack_batch(batch)


def unpack_batch(payload: dict) -> None:
    course = payload["course"]
    folder = os.path.join(ROOT, course)
    os.makedirs(folder, exist_ok=True)
    for f in payload["files"]:
        data = base64.b64decode(f["b64"])
        ext = os.path.splitext(f["url"].split("?")[0])[1].lower() or ".bin"
        base = os.path.join(folder, f"{f['id']}_{safe(f['name'])}")
        with open(base + ext, "wb") as fh:
            fh.write(data)
        try:
            if ext == ".pdf":
                text = pdf_text(data)
            elif ext in (".pptx", ".docx"):
                text = office_text(data)
            elif ext in (".html", ".txt"):
                text = data.decode("utf8", "ignore")
            else:
                text = ""
        except Exception as e:  # noqa: BLE001
            text = f"[extract failed: {e}]"
        if text:
            with open(base + ".txt", "w", encoding="utf8") as fh:
                fh.write(f"# {course} | {f['name']} | moodle id {f['id']}\n{text}")
        print(f"{course}: {f['name']} ({ext}, {len(data) // 1024} KB, {len(text)} chars)")


if __name__ == "__main__":
    for p in sys.argv[1:]:
        unpack(p)
