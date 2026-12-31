import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
OUT_PATH = ROOT / "Assets" / "notation" / "glyph-maps" / "ez-special-2-user-map.json"
OUT_PATH.parent.mkdir(parents=True, exist_ok=True)

USER_MAP = {
    1: "ison mark zo'",
    4: "mode 1 initial martyria sign",
    5: "martyria sign diatonic di",
    6: "mode 4 initial martyria sign",
    7: "martyria sign soft chromatic ni vu di zo' pa'",
    9: "mode 7 initial martyria sign",
    10: "ison mark vu",
    15: "ison mark ni",
    16: "ison mark pa",
    17: "ison mark ga",
    18: "ison mark di",
    19: "ison mark ke",
    20: "ison mark zo",
    21: "ison mark melos",
    30: "initial martyria note start mode 2",
    35: "initial martyria before mode sign",
    42: "initial martyria soft chromatic start note vu",
    43: "initial martyria hard chromatic start note pa",
    50: "hamili over oligon",
    53: "elafron over oligon",
    54: "elafron plus apostrof over oligon",
    57: "ison over oligon",
    59: "apostrof linked with elafron over petasti",
    60: "iporoi over petasti",
    61: "initial martyria plagal mode sign",
    72: "initial martyria soft chromatic start note di",
    80: "ison mark lower di",
    81: "ison mark lower ke",
}

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))
font = next(f for f in dump["fonts"] if f["fileName"] == "EZ Special-II.TTF")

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
    "subFontId": "ez_special2",
    "fileName": "EZ Special-II.TTF",
    "mappedCount": len(entries),
    "missingGlyphIds": missing,
    "glyphs": entries,
}

OUT_PATH.write_text(json.dumps(doc, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(f"Wrote {OUT_PATH} with {len(entries)} entries (missing: {missing})")
