import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
OUT_DIR = ROOT / "Assets" / "notation" / "glyph-maps"
OUT_DIR.mkdir(parents=True, exist_ok=True)

MAPS = [
    (
        "ez_oxeia",
        "EZ Oxeia.ttf",
        OUT_DIR / "ez-oxeia-user-map.json",
        {
            5: "oxeia",
            24: "tsakisma",
            50: "micro ison",
            57: "lighisma",
            78: "initial martyria diatonic start note ga",
            80: "initial martyria diatonic start note di",
            83: "initial martyria diatonic start note vu",
            84: "initial martyria diatonic start note zo",
            85: "incline psifiston",
            87: "initial martyria diatonic start note ni",
            89: "initial martyria diatonic start note ke",
            96: "initial martyria diatonic start note pa",
        },
    ),
    (
        "ez_omega",
        "EZ Omega.ttf",
        OUT_DIR / "ez-omega-user-map.json",
        {
            384: "ison mark lower ga",
        },
    ),
]

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))

for sub_font_id, file_name, out_path, user_map in MAPS:
    font = next(f for f in dump["fonts"] if f["fileName"] == file_name)
    by_gid = {}
    for m in font["mappings"]:
        gid = m["glyphId"]
        cp = m["codepointInt"]
        if gid not in by_gid or (by_gid[gid]["codepointInt"] < 32 and cp >= 32):
            by_gid[gid] = m

    entries = []
    missing = []
    for gid, label in sorted(user_map.items()):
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
        "subFontId": sub_font_id,
        "fileName": file_name,
        "mappedCount": len(entries),
        "missingGlyphIds": missing,
        "glyphs": entries,
    }
    out_path.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Wrote {out_path} with {len(entries)} entries (missing: {missing})")
