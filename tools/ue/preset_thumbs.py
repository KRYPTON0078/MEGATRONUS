"""Extract embedded package thumbnails of the MetaHuman presets into one contact sheet (tools/_cache/mh_presets.png)."""
import glob
import io
import os

from PIL import Image, ImageDraw

PRESETS = r"C:\Program Files\Epic Games\UE_5.8\Engine\Plugins\MetaHuman\MetaHumanCharacter\Content\Optional\Presets"
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "_cache", "mh_presets.png")


def thumbnail(path):
    data = open(path, "rb").read()
    for sig, end in ((b"\x89PNG\r\n\x1a\n", b"IEND\xaeB`\x82"), (b"\xff\xd8\xff", b"\xff\xd9")):
        i = data.find(sig)
        if i >= 0:
            j = data.find(end, i)
            if j > i:
                try:
                    return Image.open(io.BytesIO(data[i:j + len(end)])).convert("RGB")
                except Exception:
                    pass
    return None


files = sorted(glob.glob(os.path.join(PRESETS, "*.uasset")))
cells = [(os.path.splitext(os.path.basename(f))[0], thumbnail(f)) for f in files]
size, cols = 200, 8
rows = (len(cells) + cols - 1) // cols
sheet = Image.new("RGB", (cols * size, rows * (size + 20)), (30, 30, 30))
draw = ImageDraw.Draw(sheet)
for k, (name, im) in enumerate(cells):
    x, y = (k % cols) * size, (k // cols) * (size + 20)
    if im is not None:
        sheet.paste(im.resize((size, size)), (x, y))
    draw.text((x + 4, y + size + 3), name + ("" if im else " (none)"), fill=(255, 255, 255))
sheet.save(OUT)
print(OUT, sum(1 for _, im in cells if im), "/", len(cells))
