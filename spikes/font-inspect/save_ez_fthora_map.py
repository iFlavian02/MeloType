import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
OUT_PATH = ROOT / "Assets" / "notation" / "glyph-maps" / "ez-fthora-user-map.json"
OUT_PATH.parent.mkdir(parents=True, exist_ok=True)

USER_MAP = {
    1: "martyria sign soft chromatic pa ga ke ni'",
    4: "ifes",
    6: "diez",
    8: "double ifes",
    10: "fthora diatonic ni",
    14: "fthora diatonic ke",
    18: "fthora diatonic pa, pa'",
    22: "fthora diatonic vu, vu'",
    26: "fthora diatonic zo, zo'",
    30: "fthora diatonic ga, ga'",
    36: "fthora diatonic di, di'",
    38: "micro ifes",
    40: "micro diez",
    42: "hisar",
    44: "fthora soft chromatic ni vu di zo'",
    48: "fthora hard chromatic pa ke",
    52: "agem",
    56: "nisabur",
    60: "mustaar",
    64: "fthora diatonic ni'",
    66: "fthora soft chromatic pa ga ke ni'",
    76: "general diez",
    80: "general ifes",
    88: "fthora hard chromatic di pa'",
}

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))
font = next(f for f in dump["fonts"] if f["fileName"] == "EZ Fthora.TTF")

by_gid = {}
for m in font["mappings"]:
    gid = m["glyphId"]
    cp = m["codepointInt"]
    if gid not in by_gid or (by_gid[gid]["codepointInt"] < 32 and cp >= 32):
        by_gid[gid] = m

entries = []
missing = []
for gid, label in sorted(USER_MAP.items()):
    info = by_gid.get(gid)
    if info is None:
        missing.append(gid)
        entries.append({"glyphId": gid, "label": label, "codepoint": None, "codepointInt": None})
    else:
        entries.append({
            "glyphId": gid,
            "label": label,
            "codepoint": info["codepoint"],
            "codepointInt": info["codepointInt"],
            "charHex": f"0x{info['codepointInt']:04X}",
            "isBackstrike": info["isBackstrike"],
        })

doc = {
    "subFontId": "ez_fthora",
    "fileName": "EZ Fthora.TTF",
    "mappedCount": len(entries),
    "missingGlyphIds": missing,
    "glyphs": entries,
}

OUT_PATH.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(f"Wrote {OUT_PATH} with {len(entries)} entries (missing: {missing})")
