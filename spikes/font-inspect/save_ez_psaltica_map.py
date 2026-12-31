import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
OUT_PATH = ROOT / "Assets" / "notation" / "glyph-maps" / "ez-psaltica-user-map.json"
OUT_PATH.parent.mkdir(parents=True, exist_ok=True)

USER_MAP = {
    4: "oligon with double ipsili and kentema (+9)",
    5: "oligon",
    6: "kentemata",
    8: "gorgon",
    10: "oligon with kentemata above (sing oligon first)",
    11: "oligon with kentima above (+3)",
    12: "oligon with kentima below (+2)",
    13: "oligon with kentemata below (sing kentemata first)",
    14: "oligon with ipsili right (+4)",
    15: "oligon with ipsili left (+5)",
    16: "oligon with double ipsili (+8)",
    17: "oligon with ipsili over kentima (+7)",
    18: "oligon with ipsili plus kentima (+6)",
    19: "apostrof over oligon",
    20: "elafron",
    21: "elafron with apostrof (-3)",
    22: "apostrof linked with elafron (both do -1; apostrof has gorgon)",
    23: "elafron with apostrof plus kentemata over oligon",
    24: "klasma",
    27: "1 bar pause",
    28: "varia",
    29: "measure bar",
    31: "antichenoma",
    32: "eteron",
    33: "psifiston",
    35: "digorgon",
    36: "dipli",
    39: "hamili plus kentemata over oligon",
    40: "apostrof plus kentemata over oligon",
    41: "comma",
    42: "hamili over elafron (-6)",
    43: "hamili over elafron with apostrof (-7)",
    44: "double hamili (-8)",
    45: "double hamili plus apostrof (-9)",
    46: "hamili plus apostrof (-5)",
    47: "hamili",
    48: "elafron over petasti (-2)",
    49: "petasti",
    50: "stavros",
    51: "oligon over petasti (+2)",
    52: "petasti with ipsili left (+5)",
    53: "apostrof over petasti (-1)",
    54: "petasti with ipsili and kentima (+6)",
    55: "petasti with kentima above (+3)",
    56: "petasti with ipsili right (+4)",
    57: "short antichenoma (for short length neumes)",
    58: "iporoi",
    64: "trigorgon",
    66: "elafron with apostrof over petasti (-3)",
    68: "apli",
    72: "ison plus kentemata over oligon",
    73: "ison over petasti",
    74: "argon",
    75: "trimargon",
    76: "ison",
    77: "martyria letter pa",
    78: "martyria sign diatonic ga, ni'",
    79: "martyria letter ga",
    80: "martyria sign hard chromatic di, vu, zo', pa', ni",
    81: "martyria letter ke",
    82: "martyria letter zo",
    83: "martyria sign diatonic vu and zo'",
    84: "martyria sign diatonic zo",
    85: "higher register martyria mark (from zo' ni' pa' vu' ga' etc)",
    86: "martyria letter ni",
    87: "martyria sign diatonic ni, di",
    88: "martyria letter vu",
    89: "martyria mark for middle sign (for di, ke)",
    90: "martyria sign hard chromatic pa, ga, ke, ni'",
    92: "omalon",
    96: "martyria sign diatonic pa, ke",
    97: "martyria letter di",
    98: "petasti with ipsili over kentima (+7)",
    99: "petasti with double ipsili (+8)",
    102: "3-bar measure bar",
    103: "apostrof",
    104: "elafron plus kentemata over oligon",
}

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))
font = next(f for f in dump["fonts"] if f["fileName"] == "EZ Psaltica.TTF")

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
    "subFontId": "ez_psaltica",
    "fileName": "EZ Psaltica.TTF",
    "mappedCount": len(entries),
    "missingGlyphIds": missing,
    "glyphs": entries,
}

OUT_PATH.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(f"Wrote {OUT_PATH} with {len(entries)} entries (missing: {missing})")
