import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
OUT_PATH = ROOT / "Assets" / "notation" / "glyph-maps" / "ez-special-1-user-map.json"
OUT_PATH.parent.mkdir(parents=True, exist_ok=True)

USER_MAP = {
    5: "trigorgon",
    13: "digorgon with apli first note",
    15: "trigorgon with apli first note",
    17: "trigorgon with apli 4th note",
    19: "digorgon with apli 3rd note",
    23: "tripli",
    31: "korona",
    44: "speed modifier troparesc",
    45: "speed modifier stihiraric",
    46: "speed modifier recitativ",
    47: "speed modifier super papadic",
    52: "hamili over petasti (-4)",
    53: "hamili plus apostrof over petasti (-5)",
    54: "hamili plus elafron over petasti (-6)",
    55: "hamili with elafron plus apostrof over petasti (-7)",
    56: "double apostrof",
    57: "ison plus apostrof",
    70: "apostrof linked with elafron plus kentemata over oligon",
    71: "iporoi plus kentemata over oligon",
    74: "ipsili right plus kentemata over oligon",
    75: "ipsili left plus kentemata over oligon",
    76: "digorgon with apli on 2nd note",
    82: "petasti with double ipsili plus kentemata (+9)",
    83: "double hamili over petasti",
    84: "diargon",
    85: "double hamili plus apostrof over petasti",
    89: "speed modifier medium",
    92: "speed modifier papadic",
    94: "iporoi over oligon",
}

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))
font = next(f for f in dump["fonts"] if f["fileName"] == "EZ Special-I.TTF")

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
    "subFontId": "ez_special1",
    "fileName": "EZ Special-I.TTF",
    "mappedCount": len(entries),
    "missingGlyphIds": missing,
    "glyphs": entries,
}

OUT_PATH.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(f"Wrote {OUT_PATH} with {len(entries)} entries (missing: {missing})")
