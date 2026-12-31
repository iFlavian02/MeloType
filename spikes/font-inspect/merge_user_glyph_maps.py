import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CAT_PATH = ROOT / "Assets/notation/catalog-v1.json"
PROF_PATH = ROOT / "Assets/notation/profiles/ez-psaltica-v1.json"
DUMP_PATH = ROOT / "spikes/font-inspect/ez-glyph-dump.json"
MAPS_DIR = ROOT / "Assets/notation/glyph-maps"

cat = json.loads(CAT_PATH.read_text(encoding="utf-8"))
prof = json.loads(PROF_PATH.read_text(encoding="utf-8"))
dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))

# Load user maps
user_glyphs = {}
for p in sorted(MAPS_DIR.glob("*.json")):
    d = json.loads(p.read_text(encoding="utf-8"))
    sf = d["subFontId"]
    for g in d["glyphs"]:
        user_glyphs[(sf, g["glyphId"])] = g

# Map (subFontId, glyphId) -> canonical signId (existing or new)
# Existing signIds are preserved; new signIds are added as ExtendedPlanned.
TARGET_SIGN_MAP = {
    # === EZ Psaltica.TTF ===
    ("ez_psaltica", 4): "neume.oligon_kentima_double_hypsili",
    ("ez_psaltica", 5): "neume.oligon",
    ("ez_psaltica", 6): "neume.kentemata",
    ("ez_psaltica", 8): "time.gorgon",
    ("ez_psaltica", 10): "neume.oligon_kentemata_above",
    ("ez_psaltica", 11): "neume.oligon_kentima_above",
    ("ez_psaltica", 12): "neume.oligon_kentima_below",
    ("ez_psaltica", 13): "neume.oligon_kentemata_below",
    ("ez_psaltica", 14): "neume.oligon_hypsili",
    ("ez_psaltica", 15): "neume.oligon_hypsili_left",
    ("ez_psaltica", 16): "neume.oligon_double_hypsili",
    ("ez_psaltica", 17): "neume.oligon_kentima_hypsili_left",
    ("ez_psaltica", 18): "neume.oligon_kentima_hypsili_right",
    ("ez_psaltica", 19): "neume.apostrophos_over_oligon",
    ("ez_psaltica", 20): "neume.elafron",
    ("ez_psaltica", 21): "neume.elafron_apostrophos",
    ("ez_psaltica", 22): "neume.syneches_elafron",
    ("ez_psaltica", 23): "neume.elafron_apostrophos_kentemata_over_oligon",
    ("ez_psaltica", 24): "time.klasma",
    ("ez_psaltica", 27): "measure.one_bar_pause",
    ("ez_psaltica", 28): "quality.vareia",
    ("ez_psaltica", 29): "measure.single_bar",
    ("ez_psaltica", 31): "quality.antikenoma",
    ("ez_psaltica", 32): "quality.heteron",
    ("ez_psaltica", 33): "quality.psifiston",
    ("ez_psaltica", 35): "time.digorgon",
    ("ez_psaltica", 36): "time.dipli",
    ("ez_psaltica", 39): "neume.chamilis_kentemata_over_oligon",
    ("ez_psaltica", 40): "neume.apostrophos_kentemata_over_oligon",
    ("ez_psaltica", 41): "measure.breath_comma",
    ("ez_psaltica", 42): "neume.chamilis_elafron",
    ("ez_psaltica", 43): "neume.chamilis_elafron_apostrophos",
    ("ez_psaltica", 44): "neume.double_chamilis",
    ("ez_psaltica", 45): "neume.double_chamilis_apostrophos",
    ("ez_psaltica", 46): "neume.chamilis_apostrophos",
    ("ez_psaltica", 47): "neume.chamilis",
    ("ez_psaltica", 48): "neume.elafron_over_petaste",
    ("ez_psaltica", 49): "neume.petaste",
    ("ez_psaltica", 50): "measure.stavros",
    ("ez_psaltica", 51): "neume.oligon_over_petaste",
    ("ez_psaltica", 52): "neume.petaste_hypsili_left",
    ("ez_psaltica", 53): "neume.apostrophos_over_petaste",
    ("ez_psaltica", 54): "neume.petaste_kentima_hypsili_right",
    ("ez_psaltica", 55): "neume.petaste_kentima_above",
    ("ez_psaltica", 56): "neume.petaste_hypsili_right",
    ("ez_psaltica", 57): "quality.antikenoma_short",
    ("ez_psaltica", 58): "neume.hyporrhoe",
    ("ez_psaltica", 64): "time.trigorgon",
    ("ez_psaltica", 66): "neume.elafron_apostrophos_over_petaste",
    ("ez_psaltica", 68): "time.hapli",
    ("ez_psaltica", 72): "neume.ison_kentemata_over_oligon",
    ("ez_psaltica", 73): "neume.ison_over_petaste",
    ("ez_psaltica", 74): "time.argon",
    ("ez_psaltica", 75): "time.triargon",
    ("ez_psaltica", 76): "neume.ison",
    ("ez_psaltica", 77): "martyria.pa_note",
    ("ez_psaltica", 78): "martyria.ga_sign",
    ("ez_psaltica", 79): "martyria.ga_note",
    ("ez_psaltica", 80): "martyria.hard_chromatic_di_sign",
    ("ez_psaltica", 81): "martyria.ke_note",
    ("ez_psaltica", 82): "martyria.zo_note",
    ("ez_psaltica", 83): "martyria.vu_sign",
    ("ez_psaltica", 84): "martyria.zo_sign",
    ("ez_psaltica", 85): "martyria.high_register_mark",
    ("ez_psaltica", 86): "martyria.ni_note",
    ("ez_psaltica", 87): "martyria.ni_sign",
    ("ez_psaltica", 88): "martyria.vu_note",
    ("ez_psaltica", 89): "martyria.middle_register_mark",
    ("ez_psaltica", 90): "martyria.hard_chromatic_pa_sign",
    ("ez_psaltica", 92): "quality.omalon",
    ("ez_psaltica", 96): "martyria.pa_sign",
    ("ez_psaltica", 97): "martyria.di_note",
    ("ez_psaltica", 98): "neume.petaste_kentima_hypsili_left",
    ("ez_psaltica", 99): "neume.petaste_double_hypsili",
    ("ez_psaltica", 102): "measure.triple_bar",
    ("ez_psaltica", 103): "neume.apostrophos",
    ("ez_psaltica", 104): "neume.elafron_kentemata_over_oligon",

    # === EZ Fthora.TTF ===
    ("ez_fthora", 1): "martyria.soft_chromatic_pa_sign",
    ("ez_fthora", 4): "accidental.yfesis",
    ("ez_fthora", 6): "accidental.diesis",
    ("ez_fthora", 8): "accidental.yfesis_double",
    ("ez_fthora", 10): "fthora.diatonic_ni",
    ("ez_fthora", 14): "fthora.diatonic_ke",
    ("ez_fthora", 18): "fthora.diatonic_pa",
    ("ez_fthora", 22): "fthora.diatonic_vu",
    ("ez_fthora", 26): "fthora.diatonic_zo",
    ("ez_fthora", 30): "fthora.diatonic_ga",
    ("ez_fthora", 36): "fthora.diatonic_di",
    ("ez_fthora", 38): "accidental.yfesis_micro",
    ("ez_fthora", 40): "accidental.diesis_micro",
    ("ez_fthora", 42): "fthora.spathi",
    ("ez_fthora", 44): "fthora.chromatic_soft_di",
    ("ez_fthora", 48): "fthora.chromatic_hard_pa",
    ("ez_fthora", 52): "fthora.enharmonic_ajemi",
    ("ez_fthora", 56): "fthora.nisabur",
    ("ez_fthora", 60): "fthora.mustaar",
    ("ez_fthora", 64): "fthora.diatonic_ni_high",
    ("ez_fthora", 66): "fthora.chromatic_soft_ni",
    ("ez_fthora", 76): "accidental.diesis_general",
    ("ez_fthora", 80): "accidental.yfesis_general",
    ("ez_fthora", 88): "fthora.chromatic_hard_di",

    # === EZ Special-I.TTF ===
    ("ez_special1", 5): "time.trigorgon_alt",
    ("ez_special1", 13): "time.digorgon_dotted",
    ("ez_special1", 15): "time.trigorgon_dotted_first",
    ("ez_special1", 17): "time.trigorgon_dotted_fourth",
    ("ez_special1", 19): "time.digorgon_dotted_third",
    ("ez_special1", 23): "time.tripli",
    ("ez_special1", 31): "time.korona",
    ("ez_special1", 44): "tempo.troparesc",
    ("ez_special1", 45): "tempo.stihiraric",
    ("ez_special1", 46): "tempo.recitativ",
    ("ez_special1", 47): "tempo.super_papadic",
    ("ez_special1", 52): "neume.chamilis_over_petaste",
    ("ez_special1", 53): "neume.chamilis_apostrophos_over_petaste",
    ("ez_special1", 54): "neume.chamilis_elafron_over_petaste",
    ("ez_special1", 55): "neume.chamilis_elafron_apostrophos_over_petaste",
    ("ez_special1", 56): "neume.apostrophos_double",
    ("ez_special1", 57): "neume.ison_apostrophos",
    ("ez_special1", 70): "neume.syneches_elafron_kentemata_over_oligon",
    ("ez_special1", 71): "neume.hyporrhoe_kentemata_over_oligon",
    ("ez_special1", 74): "neume.oligon_kentemata_hypsili",
    ("ez_special1", 75): "neume.oligon_kentemata_hypsili_left",
    ("ez_special1", 76): "time.digorgon_dotted_second",
    ("ez_special1", 82): "neume.petaste_kentemata_double_hypsili",
    ("ez_special1", 83): "neume.double_chamilis_over_petaste",
    ("ez_special1", 84): "time.diargon",
    ("ez_special1", 85): "neume.double_chamilis_apostrophos_over_petaste",
    ("ez_special1", 89): "tempo.medium",
    ("ez_special1", 92): "tempo.papadic",
    ("ez_special1", 94): "neume.hyporrhoe_over_oligon",

    # === EZ Special-II.TTF ===
    ("ez_special2", 1): "ison.high_zo",
    ("ez_special2", 4): "martyria.mode_pa",
    ("ez_special2", 5): "martyria.di_sign",
    ("ez_special2", 6): "martyria.mode_di",
    ("ez_special2", 7): "martyria.soft_chromatic_di_sign",
    ("ez_special2", 9): "martyria.mode_varys",
    ("ez_special2", 10): "ison.vu",
    ("ez_special2", 15): "ison.ni",
    ("ez_special2", 16): "ison.pa",
    ("ez_special2", 17): "ison.ga",
    ("ez_special2", 18): "ison.di",
    ("ez_special2", 19): "ison.ke",
    ("ez_special2", 20): "ison.zo",
    ("ez_special2", 21): "ison.stop",
    ("ez_special2", 30): "martyria.mode_vu",
    ("ez_special2", 35): "martyria.mode_header_ichos",
    ("ez_special2", 42): "martyria.initial_soft_chromatic_vu",
    ("ez_special2", 43): "martyria.initial_hard_chromatic_pa",
    ("ez_special2", 50): "neume.chamilis_over_oligon",
    ("ez_special2", 53): "neume.elafron_over_oligon",
    ("ez_special2", 54): "neume.elafron_apostrophos_over_oligon",
    ("ez_special2", 57): "neume.ison_over_oligon",
    ("ez_special2", 59): "neume.syneches_elafron_over_petaste",
    ("ez_special2", 60): "neume.hyporrhoe_over_petaste",
    ("ez_special2", 61): "martyria.mode_plagal_prefix",
    ("ez_special2", 72): "martyria.initial_soft_chromatic_di",
    ("ez_special2", 80): "ison.low_di",
    ("ez_special2", 81): "ison.low_ke",

    # === EZ Oxeia.ttf ===
    ("ez_oxeia", 5): "neume.oxeia",
    ("ez_oxeia", 24): "quality.tsakisma",
    ("ez_oxeia", 50): "neume.micro_ison",
    ("ez_oxeia", 57): "quality.lygisma",
    ("ez_oxeia", 78): "martyria.initial_diatonic_ga",
    ("ez_oxeia", 80): "martyria.initial_diatonic_di",
    ("ez_oxeia", 83): "martyria.initial_diatonic_vu",
    ("ez_oxeia", 84): "martyria.initial_diatonic_zo",
    ("ez_oxeia", 85): "quality.psifiston_inclined",
    ("ez_oxeia", 87): "martyria.initial_diatonic_ni",
    ("ez_oxeia", 89): "martyria.initial_diatonic_ke",
    ("ez_oxeia", 96): "martyria.initial_diatonic_pa",

    # === EZ Omega.ttf ===
    ("ez_omega", 384): "ison.low_ga",
}

# Verify 1-to-1 coverage of all 171 user glyphs
assert set(TARGET_SIGN_MAP.keys()) == set(user_glyphs.keys()), (
    f"Mismatch: missing={set(user_glyphs.keys()) - set(TARGET_SIGN_MAP.keys())}, "
    f"extra={set(TARGET_SIGN_MAP.keys()) - set(user_glyphs.keys())}"
)
assert len(set(TARGET_SIGN_MAP.values())) == len(TARGET_SIGN_MAP), "Duplicate signId in TARGET_SIGN_MAP!"

# Also fix martyria.ke_sign which shares the same diatonic pa/ke glyph (ez_psaltica gid 96)
EXTRA_SHARED_UPDATES = {
    "martyria.ke_sign": ("ez_psaltica", 96),
}


def make_glyph_ref(sf, g):
    cp = g["codepointInt"]
    ref = {
        "subFontId": sf,
        "charCode": cp,
        "charHex": f"U+{cp:04X}",
        "glyphId": g["glyphId"],
    }
    return ref


def infer_catalog_metadata(sign_id, label, sf, g):
    prefix = sign_id.split(".")[0]
    title = label[0].upper() + label[1:]
    if prefix == "neume":
        cat_name = "IntervalCompound"
        role = "BaseNeume"
        anchors = ["above", "below", "left", "right", "ison", "lyrics"]
        compat = {"canBeClusterBase": True, "canBeComponent": False, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "time":
        cat_name = "TimeSign"
        role = "AttachedComponent"
        anchors = []
        compat = {"canBeClusterBase": False, "canBeComponent": True, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "quality":
        cat_name = "QualitySign"
        role = "AttachedComponent"
        anchors = []
        compat = {"canBeClusterBase": False, "canBeComponent": True, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "fthora":
        cat_name = "Fthora"
        role = "AttachedComponent"
        anchors = []
        compat = {"canBeClusterBase": False, "canBeComponent": True, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "accidental":
        cat_name = "Accidental"
        role = "AttachedComponent"
        anchors = []
        compat = {"canBeClusterBase": False, "canBeComponent": True, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "martyria":
        cat_name = "Martyria"
        role = "MartyriaComponent" if ("sign" in sign_id or "mark" in sign_id) else "MartyriaBase"
        anchors = ["above", "below"] if role == "MartyriaBase" else []
        compat = {"canBeClusterBase": role == "MartyriaBase", "canBeComponent": role != "MartyriaBase", "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "ison":
        cat_name = "IsonIndicator"
        role = "IsonIndicator"
        anchors = []
        compat = {"canBeClusterBase": False, "canBeComponent": True, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "measure":
        cat_name = "MeasureAndBreath"
        role = "StandaloneMark"
        anchors = []
        compat = {"canBeClusterBase": True, "canBeComponent": False, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    elif prefix == "tempo":
        cat_name = "TempoSign"
        role = "StandaloneMark"
        anchors = []
        compat = {"canBeClusterBase": True, "canBeComponent": False, "maxPerCluster": 1, "mutuallyExclusiveWith": []}
    else:
        raise ValueError(f"Unknown prefix for {sign_id}")

    cp = g["codepointInt"]
    ch = chr(cp) if 32 <= cp <= 126 else f"U+{cp:04X}"
    return {
        "signId": sign_id,
        "tier": "ExtendedPlanned",
        "category": cat_name,
        "semanticRole": role,
        "nameEn": title,
        "nameRo": title,
        "nameEl": title,
        "visualExample": f"{title} [{sf} glyphId={g['glyphId']}, {g['codepoint']}]",
        "allowedAnchorRoles": anchors,
        "compatibility": compat,
        "status": {
            "editing": "Planned",
            "display": "Validated",
            "playback": "NotApplicable" if prefix == "measure" else "PendingSpec",
            "ai": "PlannedExtended",
        },
        "openIssueIds": [],
        "ezReference": {
            "subFontId": sf,
            "char": ch,
            "charCode": cp,
            "verifiedInProbe": True,
        },
    }


def make_new_profile_mapping(sign_id, sf, g):
    prefix = sign_id.split(".")[0]
    is_bs = g["isBackstrike"]

    if prefix == "neume":
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "Advance",
            "advancePolicy": "UseFontAdvance",
            "widthClass": "Medium",
            "anchors": {
                "above": {"x": 0.45, "y": 0.65, "unit": "em"},
                "below": {"x": 0.45, "y": -0.22, "unit": "em"},
                "ison": {"x": 0.45, "y": 0.85, "unit": "em"},
                "lyrics": {"x": 0.45, "y": -0.35, "unit": "em"},
            },
            "defaultColorRole": "PrimaryInk",
        }
    elif prefix in ("time", "quality"):
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "BackstrikeFromBaseEnd" if is_bs else "AnchorToBase",
            "advancePolicy": "ZeroAdvance",
            "defaultColorRole": "PrimaryInk",
        }
    elif prefix in ("fthora", "accidental"):
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "BackstrikeFromBaseEnd" if is_bs else "AnchorToBase",
            "advancePolicy": "ZeroAdvance",
            "defaultColorRole": "RubricRed",
        }
    elif prefix == "ison":
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "BackstrikeFromBaseEnd" if is_bs else "AnchorToBase",
            "advancePolicy": "ZeroAdvance",
            "defaultColorRole": "RubricRed",
        }
    elif prefix == "martyria":
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "BackstrikeFromBaseEnd" if is_bs else "Advance",
            "advancePolicy": "ZeroAdvance" if is_bs else "UseFontAdvance",
            "defaultColorRole": "RubricRed",
        }
    elif prefix in ("measure", "tempo"):
        mapping = {
            "defaultGlyph": make_glyph_ref(sf, g),
            "placementMode": "BackstrikeFromBaseEnd" if is_bs else "Advance",
            "advancePolicy": "ZeroAdvance" if is_bs else "UseFontAdvance",
            "defaultColorRole": "RubricRed" if prefix == "tempo" else "PrimaryInk",
        }
    else:
        raise ValueError(f"Unknown prefix {prefix}")
    return mapping


cat_by_id = {s["signId"]: s for s in cat["signs"]}

updated_profile = 0
added_profile = 0
updated_catalog = 0
added_catalog = 0

for (sf, gid), sign_id in sorted(TARGET_SIGN_MAP.items(), key=lambda kv: kv[1]):
    g = user_glyphs[(sf, gid)]
    ref = make_glyph_ref(sf, g)

    # Update or add in profile
    if sign_id in prof["signs"]:
        prof["signs"][sign_id]["defaultGlyph"] = ref
        updated_profile += 1
    else:
        prof["signs"][sign_id] = make_new_profile_mapping(sign_id, sf, g)
        added_profile += 1

    # Update or add in catalog
    cp = g["codepointInt"]
    ch = chr(cp) if 32 <= cp <= 126 else f"U+{cp:04X}"
    if sign_id in cat_by_id:
        entry = cat_by_id[sign_id]
        entry["ezReference"] = {
            "subFontId": sf,
            "char": ch,
            "charCode": cp,
            "verifiedInProbe": True,
        }
        entry["status"]["display"] = "Validated"
        updated_catalog += 1
    else:
        new_entry = infer_catalog_metadata(sign_id, g["label"], sf, g)
        cat["signs"].append(new_entry)
        cat_by_id[sign_id] = new_entry
        added_catalog += 1

for sign_id, (sf, gid) in EXTRA_SHARED_UPDATES.items():
    g = user_glyphs[(sf, gid)]
    ref = make_glyph_ref(sf, g)
    if sign_id in prof["signs"]:
        prof["signs"][sign_id]["defaultGlyph"] = ref
    if sign_id in cat_by_id:
        cp = g["codepointInt"]
        ch = chr(cp) if 32 <= cp <= 126 else f"U+{cp:04X}"
        cat_by_id[sign_id]["ezReference"] = {
            "subFontId": sf,
            "char": ch,
            "charCode": cp,
            "verifiedInProbe": True,
        }
        cat_by_id[sign_id]["status"]["display"] = "Validated"

PROF_PATH.write_text(json.dumps(prof, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
CAT_PATH.write_text(json.dumps(cat, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

print(f"Profile: updated={updated_profile}, added={added_profile}, total={len(prof['signs'])}")
print(f"Catalog: updated={updated_catalog}, added={added_catalog}, total={len(cat['signs'])}")
