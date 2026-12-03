"""Generate UM-style facade texture sets (albedo, normal, metal-smooth, emission)
for UmOsmCampusBuilder. One tile = 4 bays x 4 floors; the builder maps UVs in
metres so floors and bays line up on every building.
"""
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, "..", "CYPHER", "Assets", "_Project", "Art", "Materials", "Campus")
STONE = os.path.join(ROOT, "Travertine009", "Travertine009_2K-JPG_Color.jpg")
SIZE = 2048
BAYS = FLOORS = 4
BAY = SIZE // BAYS
FLOOR = SIZE // FLOORS

# name: wall, band, frame, glass, window (w, h, sill) as fractions of a bay/floor, extras
# Tuned from public UM photos: Wu Yee Sun Library (cream stone + deep grey-blue glass,
# large bays, light frames) and FST/academic blocks (cooler stone, denser mullions / fins).
STYLES = {
    "Academic":    dict(wall=(216, 208, 192), band=(148, 118, 88),  frame=(238, 236, 230), glass=(42, 56, 72),
                        win=(0.68, 0.60, 0.22), mullions=3, balcony=False, band_h=0.09),
    "AcademicB":   dict(wall=(204, 202, 196), band=(108, 112, 118), frame=(64, 68, 74),  glass=(38, 52, 66),
                        win=(0.74, 0.64, 0.18), mullions=5, balcony=False, band_h=0.11, fins=True),
    "ResidentialB": dict(wall=(240, 214, 186), band=(250, 248, 242), frame=(250, 248, 242), glass=(58, 70, 82),
                        win=(0.48, 0.52, 0.26), mullions=1, balcony=True, band_h=0.08),
    # Library: He Jingtang — beige travertine, deep blue-grey curtain wall, wide windows.
    "Library":     dict(wall=(232, 222, 204), band=(168, 156, 140), frame=(244, 242, 236), glass=(36, 48, 64),
                        win=(0.88, 0.74, 0.14), mullions=4, balcony=False, band_h=0.06),
    "Residential": dict(wall=(236, 224, 200), band=(172, 120, 82), frame=(248, 246, 240), glass=(54, 66, 78),
                        win=(0.44, 0.50, 0.28), mullions=1, balcony=True, band_h=0.07),
    "Commercial":  dict(wall=(158, 166, 174), band=(112, 120, 128), frame=(198, 204, 208), glass=(36, 52, 68),
                        win=(0.88, 0.76, 0.12), mullions=4, balcony=False, band_h=0.05),
    "Service":     dict(wall=(194, 188, 174), band=(148, 142, 130), frame=(214, 212, 206), glass=(58, 66, 72),
                        win=(0.32, 0.32, 0.38), mullions=1, balcony=False, band_h=0.06),
}


def tinted_stone(color):
    base = Image.open(STONE).convert("L").resize((SIZE, SIZE), Image.LANCZOS)
    base = base.point(lambda v: int(180 + (v - 128) * 0.35))  # keep stone grain, flatten contrast
    tint = Image.new("RGB", (SIZE, SIZE), color)
    return ImageChops.multiply(Image.merge("RGB", (base, base, base)), tint).point(lambda v: min(255, int(v * 1.30)))


def build(name, s, seed):
    rnd = random.Random(seed)
    albedo = tinted_stone(s["wall"])
    height = Image.new("L", (SIZE, SIZE), 128)       # for the normal map
    smooth = Image.new("L", (SIZE, SIZE), 70)
    emission = Image.new("RGB", (SIZE, SIZE), (0, 0, 0))
    da, dh, ds, de = (ImageDraw.Draw(i) for i in (albedo, height, smooth, emission))

    ww, wh, sill = s["win"]
    for f in range(FLOORS):
        y0 = f * FLOOR
        band = int(FLOOR * s["band_h"])
        da.rectangle([0, y0, SIZE, y0 + band], fill=s["band"])
        dh.rectangle([0, y0, SIZE, y0 + band], fill=150)
        for b in range(BAYS):
            x0 = b * BAY
            w, h = int(BAY * ww), int(FLOOR * wh)
            left = x0 + (BAY - w) // 2
            bottom = y0 + FLOOR - int(FLOOR * sill)
            top = bottom - h
            fr = max(10, BAY // 40)
            da.rectangle([left - fr, top - fr, left + w + fr, bottom + fr], fill=s["frame"])
            dh.rectangle([left - fr, top - fr, left + w + fr, bottom + fr], fill=170)
            # glass with a soft sky reflection gradient
            g = s["glass"]
            for yy in range(top, bottom):
                k = (yy - top) / max(1, h)
                c = tuple(int(g[i] + (1 - k) * 38) for i in range(3))
                da.line([left, yy, left + w, yy], fill=c)
            dh.rectangle([left, top, left + w, bottom], fill=70)
            ds.rectangle([left, top, left + w, bottom], fill=235)
            for m in range(1, s["mullions"] + 1):
                mx = left + w * m // (s["mullions"] + 1)
                da.rectangle([mx - fr // 2, top, mx + fr // 2, bottom], fill=s["frame"])
                dh.rectangle([mx - fr // 2, top, mx + fr // 2, bottom], fill=165)
                ds.rectangle([mx - fr // 2, top, mx + fr // 2, bottom], fill=120)
            if s["balcony"]:
                rail = bottom - int(FLOOR * 0.02)
                da.rectangle([x0 + BAY // 12, rail - FLOOR // 7, x0 + BAY - BAY // 12, rail], outline=s["frame"], width=fr)
                for px in range(x0 + BAY // 12, x0 + BAY - BAY // 12, BAY // 14):
                    da.line([px, rail - FLOOR // 7, px, rail], fill=s["frame"], width=max(3, fr // 3))
                dh.rectangle([x0 + BAY // 12, rail - FLOOR // 7, x0 + BAY - BAY // 12, rail], outline=185, width=fr)
            if s.get("fins"):  # vertical sun-shading fins between bays
                for fx in (x0 + 2, x0 + BAY - 2):
                    da.rectangle([fx - BAY // 40, y0, fx + BAY // 40, y0 + FLOOR], fill=s["band"])
                    dh.rectangle([fx - BAY // 40, y0, fx + BAY // 40, y0 + FLOOR], fill=200)
            if rnd.random() < 0.55:  # warm interior light at night
                warm = rnd.choice([(255, 214, 160), (255, 236, 200), (210, 230, 255)])
                lvl = rnd.uniform(0.55, 1.0)
                de.rectangle([left, top, left + w, bottom], fill=tuple(int(c * lvl) for c in warm))

    # rain staining: soft darkening fading down from each sill, never over the glass
    stain = Image.new("L", (SIZE, SIZE), 0)
    dst = ImageDraw.Draw(stain)
    for f in range(FLOORS):
        y0 = f * FLOOR
        bottom = y0 + FLOOR - int(FLOOR * sill)
        run = int(FLOOR * sill) + int(FLOOR * s["band_h"])
        for b in range(BAYS):
            w = int(BAY * ww)
            left = b * BAY + (BAY - w) // 2
            for i in range(run):
                a = int(46 * (1 - i / run) ** 1.6 * rnd.uniform(0.8, 1.0))
                dst.line([left + rnd.randint(0, 6), bottom + 12 + i, left + w - rnd.randint(0, 6), bottom + 12 + i], fill=a)
    stain = stain.filter(ImageFilter.GaussianBlur(9))
    dark = ImageChops.multiply(albedo, Image.new("RGB", (SIZE, SIZE), (150, 145, 138)))
    albedo = Image.composite(dark, albedo, stain)
    albedo = albedo.filter(ImageFilter.GaussianBlur(0.6))

    normal = height_to_normal(height.filter(ImageFilter.GaussianBlur(2)), strength=3.0)
    black = Image.new("L", (SIZE, SIZE), 0)
    metal_smooth = Image.merge("RGBA", (black, black, black, smooth))

    out = os.path.join(ROOT, "Facade_" + name)
    os.makedirs(out, exist_ok=True)
    albedo.save(os.path.join(out, f"Facade_{name}_Color.png"), optimize=True)
    normal.save(os.path.join(out, f"Facade_{name}_NormalGL.png"), optimize=True)
    metal_smooth.save(os.path.join(out, f"Facade_{name}_MetalSmooth.png"), optimize=True)
    emission.save(os.path.join(out, f"Facade_{name}_Emission.png"), optimize=True)
    print("facade", name)


def height_to_normal(h, strength):
    w, hgt = h.size
    px = h.load()
    n = Image.new("RGB", (w, hgt))
    pn = n.load()
    for y in range(hgt):
        for x in range(w):
            dx = (px[(x + 1) % w, y] - px[(x - 1) % w, y]) / 255.0 * strength
            dy = (px[x, (y + 1) % hgt] - px[x, (y - 1) % hgt]) / 255.0 * strength
            l = (dx * dx + dy * dy + 1) ** 0.5
            # OpenGL convention (+Y up); image rows grow downward so flip dy.
            pn[x, y] = (int((-dx / l * 0.5 + 0.5) * 255), int((dy / l * 0.5 + 0.5) * 255), int((1 / l * 0.5 + 0.5) * 255))
    return n


if __name__ == "__main__":
    for i, (k, v) in enumerate(STYLES.items()):
        build(k, v, 1000 + i)
