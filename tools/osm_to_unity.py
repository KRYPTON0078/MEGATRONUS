"""Convert the Overpass dump of the UM campus (Data/UM_OSM.json) into Unity-local
metres (Data/UM_Campus.json) for UmOsmCampusBuilder.

Coordinates are exact WGS84 ENU around the Cesium georeference origin, so the
generated campus lines up with the streamed Google tiles: +X east, +Z north.
"""
import json
import math
import os
import re
import sys

ORIGIN_LAT = 22.12843
ORIGIN_LON = 113.54375
CAMPUS_RELATION = 20002113

A = 6378137.0
E2 = 6.69437999014e-3

HERE = os.path.dirname(os.path.abspath(__file__))
DATA = os.path.join(HERE, "..", "CYPHER", "Assets", "_Project", "Data")


def ecef(lat, lon, h=0.0):
    la, lo = math.radians(lat), math.radians(lon)
    n = A / math.sqrt(1 - E2 * math.sin(la) ** 2)
    return ((n + h) * math.cos(la) * math.cos(lo),
            (n + h) * math.cos(la) * math.sin(lo),
            (n * (1 - E2) + h) * math.sin(la))


O = ecef(ORIGIN_LAT, ORIGIN_LON)
_la, _lo = math.radians(ORIGIN_LAT), math.radians(ORIGIN_LON)
EAST = (-math.sin(_lo), math.cos(_lo), 0.0)
NORTH = (-math.sin(_la) * math.cos(_lo), -math.sin(_la) * math.sin(_lo), math.cos(_la))


def enu(lat, lon):
    p = ecef(lat, lon)
    d = (p[0] - O[0], p[1] - O[1], p[2] - O[2])
    return (round(sum(a * b for a, b in zip(d, EAST)), 3),
            round(sum(a * b for a, b in zip(d, NORTH)), 3))


def signed_area(ring):
    return 0.5 * sum(ring[i][0] * ring[i + 1][1] - ring[i + 1][0] * ring[i][1]
                     for i in range(len(ring) - 1))


def point_in(pt, ring):
    x, z = pt
    inside = False
    for i in range(len(ring) - 1):
        x1, z1 = ring[i]
        x2, z2 = ring[i + 1]
        if (z1 > z) != (z2 > z) and x < (x2 - x1) * (z - z1) / (z2 - z1) + x1:
            inside = not inside
    return inside


def assemble(way_node_lists):
    """Join member ways end-to-end into closed rings."""
    pending = [list(w) for w in way_node_lists if len(w) > 1]
    rings = []
    while pending:
        ring = pending.pop(0)
        changed = True
        while ring[0] != ring[-1] and changed:
            changed = False
            for i, w in enumerate(pending):
                if w[0] == ring[-1]:
                    ring += w[1:]
                elif w[-1] == ring[-1]:
                    ring += w[-2::-1]
                elif w[-1] == ring[0]:
                    ring = w[:-1] + ring
                elif w[0] == ring[0]:
                    ring = w[:0:-1] + ring
                else:
                    continue
                pending.pop(i)
                changed = True
                break
        if ring[0] == ring[-1] and len(ring) >= 4:
            rings.append(ring)
    return rings


ROAD_WIDTH = {
    "primary": 14.0, "primary_link": 8.0, "secondary": 11.0, "secondary_link": 7.0,
    "tertiary": 9.0, "unclassified": 7.0, "residential": 7.5, "service": 5.0,
    "pedestrian": 8.0, "footway": 3.5, "cycleway": 2.5, "path": 2.0, "steps": 3.0,
}

AREA_KIND = [
    (("natural", "water"), "water"),
    (("leisure", "swimming_pool"), "water"),
    (("leisure", "pitch"), "pitch"),
    (("leisure", "stadium"), "pitch"),
    (("leisure", "track"), "track"),
    (("amenity", "parking"), "parking"),
    (("natural", "wood"), "wood"),
    (("landuse", "forest"), "wood"),
    (("leisure", "park"), "park"),
    (("leisure", "garden"), "park"),
    (("landuse", "grass"), "grass"),
    (("landuse", "flowerbed"), "flowerbed"),
    (("landuse", "recreation_ground"), "pitch"),
]


def building_height(tags, ref, area):
    if "height" in tags:
        try:
            return float(tags["height"].split()[0])
        except ValueError:
            pass
    levels = None
    if "building:levels" in tags:
        try:
            levels = max(1, int(float(tags["building:levels"])))
        except ValueError:
            levels = None
    kind = tags.get("building", "yes")
    name = (tags.get("name:en") or tags.get("name") or "").lower()
    if levels:
        floor = 3.0 if kind in ("apartments", "residential", "dormitory") else 3.8
        return levels * floor + 1.2
    # UM Hengqin heuristics (campus map / photos): faculties 6 floors, RCs 9-10, quarters 12.
    if ref.startswith("W") or ref.startswith("S9") or "college" in name or "postgraduate" in name:
        return 31.0
    if "library" in name:
        return 30.0
    if ref in ("N2", "N6"):
        return 28.0
    if ref.startswith("E") or ref.startswith("N"):
        return 24.0 if area > 1500 else 10.0
    if area < 150:
        return 4.0
    if area < 600:
        return 7.5
    return 12.0


def classify(tags, ref, name):
    k = tags.get("building", "yes")
    n = name.lower()
    if "college" in n or "postgraduate" in n or k in ("residential", "dormitory", "apartments"):
        return "residential"
    if "library" in n:
        return "library"
    if k == "university" or ref[:1] in ("E", "N"):
        return "academic"
    if k in ("commercial", "office", "retail", "train_station"):
        return "commercial"
    return "service"


def main():
    src = os.path.join(DATA, "UM_OSM.json")
    raw = json.load(open(src, encoding="utf-8"))
    nodes = {e["id"]: (e["lat"], e["lon"]) for e in raw["elements"] if e["type"] == "node" and "lat" in e}
    ways = {e["id"]: e for e in raw["elements"] if e["type"] == "way"}
    rels = [e for e in raw["elements"] if e["type"] == "relation"]

    def ring_xz(node_ids):
        pts = [enu(*nodes[n]) for n in node_ids if n in nodes]
        if len(pts) < 4:
            return None
        if pts[0] != pts[-1]:
            pts.append(pts[0])
        if signed_area(pts) < 0:  # store outers counter-clockwise (seen from +Y)
            pts.reverse()
        return pts

    def flat(ring):
        return {"p": [c for pt in ring[:-1] for c in pt]}

    buildings, areas, roads = [], [], []
    boundary = []

    def add_building(tags, outer, holes, osm_id):
        area = abs(signed_area(outer))
        if area < 12:
            return
        ref = tags.get("ref", "")
        name = tags.get("name:en") or tags.get("name:pt") or tags.get("name") or ""
        if not ref and "(" in name and name.endswith(")"):
            ref = name[name.rfind("(") + 1:-1].split(",")[0].strip()
        if not ref and re.fullmatch(r"[ENSW]\d+[A-Z]?", name.strip()):
            ref = name.strip()
        h = building_height(tags, ref, area)
        holes = [list(reversed(hh)) if signed_area(hh) > 0 else hh for hh in holes]  # holes clockwise
        buildings.append({
            "id": osm_id, "refCode": ref, "name": name,
            "kind": classify(tags, ref, name), "height": round(h, 2),
            "levels": int(tags.get("building:levels", "0") or 0) if str(tags.get("building:levels", "0")).isdigit() else 0,
            "outer": flat(outer), "holes": [flat(hh) for hh in holes],
        })

    for w in ways.values():
        t = w.get("tags") or {}
        if "building" in t:
            r = ring_xz(w["nodes"])
            if r:
                add_building(t, r, [], w["id"])
            continue
        if "highway" in t and t.get("area") != "yes":
            if t.get("tunnel") or str(t.get("layer", "0")).startswith("-"):
                continue
            hw = t["highway"]
            if hw not in ROAD_WIDTH:
                continue
            pts = [enu(*nodes[n]) for n in w["nodes"] if n in nodes]
            if len(pts) < 2:
                continue
            width = ROAD_WIDTH[hw]
            nm = t.get("name:en") or t.get("name") or ""
            if nm == "Central Avenue":
                width = 12.0
            try:
                width = float(t.get("width", width))
            except ValueError:
                pass
            roads.append({"id": w["id"], "kind": hw, "name": nm, "width": width,
                          "bridge": t.get("bridge") == "yes", "p": [c for pt in pts for c in pt]})
            continue
        for (k, v), kind in AREA_KIND:
            if t.get(k) == v:
                r = ring_xz(w["nodes"])
                if r:
                    areas.append({"id": w["id"], "kind": kind, "outer": flat(r), "holes": []})
                break

    for rel in rels:
        t = rel.get("tags") or {}
        outers = [ways[m["ref"]]["nodes"] for m in rel["members"]
                  if m["type"] == "way" and m["role"] == "outer" and m["ref"] in ways]
        inners = [ways[m["ref"]]["nodes"] for m in rel["members"]
                  if m["type"] == "way" and m["role"] == "inner" and m["ref"] in ways]
        outer_rings = [r for r in (ring_xz(x) for x in assemble(outers)) if r]
        inner_rings = [r for r in (ring_xz(x) for x in assemble(inners)) if r]
        if rel["id"] == CAMPUS_RELATION:
            boundary = [flat(r) for r in outer_rings]
            continue
        if "building" in t:
            for o in outer_rings:
                hs = [i for i in inner_rings if point_in(i[0], o)]
                add_building(t, o, hs, rel["id"])
            continue
        for (k, v), kind in AREA_KIND:
            if t.get(k) == v:
                for o in outer_rings:
                    hs = [i for i in inner_rings if point_in(i[0], o)]
                    areas.append({"id": rel["id"], "kind": kind, "outer": flat(o),
                                  "holes": [flat(list(reversed(h)) if signed_area(h) > 0 else h) for h in hs]})
                break

    out = {
        "originLat": ORIGIN_LAT, "originLon": ORIGIN_LON,
        "source": "OpenStreetMap contributors (ODbL) - Overpass dump UM_OSM.json",
        "boundary": boundary, "buildings": buildings, "areas": areas, "roads": roads,
    }
    dst = os.path.join(DATA, "UM_Campus.json")
    with open(dst, "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, separators=(",", ":"))
    kinds = {}
    for b in buildings:
        kinds[b["kind"]] = kinds.get(b["kind"], 0) + 1
    print(f"buildings={len(buildings)} {kinds} areas={len(areas)} roads={len(roads)} "
          f"boundary_rings={len(boundary)} -> {os.path.normpath(dst)}")
    # sanity: N6 should be ~(51, 604) m from the Central Avenue origin
    for b in buildings:
        if b["refCode"] in ("N6", "E2", "E11"):
            p = b["outer"]["p"]
            cx = sum(p[0::2]) / (len(p) / 2)
            cz = sum(p[1::2]) / (len(p) / 2)
            print(f"  {b['refCode']}: centroid ({cx:.1f}, {cz:.1f}) h={b['height']}")


if __name__ == "__main__":
    sys.exit(main())
