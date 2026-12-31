import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
cat = json.loads((ROOT / "Assets/notation/catalog-v1.json").read_text(encoding="utf-8"))
prof = json.loads((ROOT / "Assets/notation/profiles/ez-psaltica-v1.json").read_text(encoding="utf-8"))
dump = json.loads((ROOT / "spikes/font-inspect/ez-glyph-dump.json").read_text(encoding="utf-8"))

fname_to_sf = {sf["fileName"]: sf["subFontId"] for sf in prof["subFonts"]}
cp_to_gid = {}
for f in dump["fonts"]:
    sf = fname_to_sf[f["fileName"]]
    for m in f["mappings"]:
        cp_to_gid[(sf, m["codepointInt"])] = m["glyphId"]

user_by_sf_gid = {}
for p in sorted((ROOT / "Assets/notation/glyph-maps").glob("*.json")):
    d = json.loads(p.read_text(encoding="utf-8"))
    sf = d["subFontId"]
    for g in d["glyphs"]:
        user_by_sf_gid[(sf, g["glyphId"])] = g

print("=== EXISTING PROFILE SIGNS vs USER MAPS ===")
matched_user_keys = set()
for sid, sm in prof["signs"].items():
    dg = sm["defaultGlyph"]
    sf = dg["subFontId"]
    gid = dg.get("glyphId")
    cc = dg.get("charCode")
    if gid is None and cc is not None:
        gid = cp_to_gid.get((sf, cc))
    u = user_by_sf_gid.get((sf, gid))
    if u:
        matched_user_keys.add((sf, gid))
        lbl = u["label"]
        print(f"MATCH  {sid:38s} | {sf:11s} gid={str(gid):4s} cc={str(cc):4s} | USER: {lbl}")
    else:
        print(f"UNMAPD {sid:38s} | {sf:11s} gid={str(gid):4s} cc={str(cc):4s} | (not in user map)")

print("\n=== CATALOG SIGNS NOT IN PROFILE ===")
for s in cat["signs"]:
    if s["signId"] not in prof["signs"]:
        print(f"CAT_ONLY {s['signId']:38s} | {s['tier']:15s} | {s['category']:16s} | {s['nameEn']}")

print(f"\n=== USER MAP GLYPHS NOT MATCHED TO EXISTING PROFILE ({len(user_by_sf_gid) - len(matched_user_keys)}) ===")
for (sf, gid), u in sorted(user_by_sf_gid.items()):
    if (sf, gid) not in matched_user_keys:
        print(f"NEW    {sf:11s} gid={gid:4d} cc={u['codepointInt']:4d} bs={str(u['isBackstrike']):5s} | {u['label']}")
