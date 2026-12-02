#!/usr/bin/env python3
"""Inspect EZ Byzantine TrueType fonts and dump glyph metrics and cmap mappings to JSON."""

from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any

from fontTools.ttLib import TTFont

EZ_FONT_FILES = [
    "EZ Psaltica.TTF",
    "EZ Fthora.TTF",
    "EZ Special-I.TTF",
    "EZ Special-II.TTF",
    "EZ Oxeia.ttf",
    "EZ Omega.ttf",
]


def get_name_record(font: TTFont, name_id: int) -> str | None:
    if "name" not in font:
        return None
    # Prefer Windows Unicode (3, 1) or (3, 0), then Mac (1, 0), then any
    for platform_id, enc_id in ((3, 1), (3, 0), (1, 0)):
        rec = font["name"].getName(name_id, platform_id, enc_id)
        if rec is not None:
            return rec.toUnicode()
    for rec in font["name"].names:
        if rec.nameID == name_id:
            return rec.toUnicode()
    return None


def get_glyph_bbox(font: TTFont, glyph_name: str) -> dict[str, int] | None:
    if "glyf" not in font:
        return None
    glyf = font["glyf"]
    if glyph_name not in glyf:
        return None
    glyph = glyf[glyph_name]
    if glyph.numberOfContours == 0:
        return {"xMin": 0, "yMin": 0, "xMax": 0, "yMax": 0}
    if not hasattr(glyph, "xMin"):
        glyph.recalcBounds(glyf)
    return {
        "xMin": int(getattr(glyph, "xMin", 0)),
        "yMin": int(getattr(glyph, "yMin", 0)),
        "xMax": int(getattr(glyph, "xMax", 0)),
        "yMax": int(getattr(glyph, "yMax", 0)),
    }


def extract_cmap(font: TTFont) -> tuple[dict[int, str], list[dict[str, Any]]]:
    if "cmap" not in font:
        return {}, []
    subtables = []
    for t in font["cmap"].tables:
        subtables.append({
            "platformID": t.platformID,
            "platEncID": t.platEncID,
            "format": t.format,
            "isUnicode": bool(t.isUnicode()),
            "mappingCount": len(t.cmap),
        })
    best = font.getBestCmap()
    if best:
        return best, subtables
    # Fallback for symbol/Mac-only cmaps if getBestCmap() returns None
    for t in font["cmap"].tables:
        if t.cmap:
            return dict(t.cmap), subtables
    return {}, subtables


def inspect_font(font_path: Path) -> dict[str, Any]:
    with TTFont(font_path) as font:
        head = font["head"]
        hhea = font["hhea"]
        hmtx = font["hmtx"]
        maxp = font["maxp"]
        glyph_order = font.getGlyphOrder()
        glyph_id_map = {name: idx for idx, name in enumerate(glyph_order)}

        cmap, subtables = extract_cmap(font)

        mappings: list[dict[str, Any]] = []
        backstrike_count = 0
        for codepoint in sorted(cmap.keys()):
            glyph_name = cmap[codepoint]
            glyph_id = glyph_id_map.get(glyph_name, -1)
            advance_width, lsb = hmtx.metrics.get(glyph_name, (0, 0))
            bbox = get_glyph_bbox(font, glyph_name)
            is_backstrike = advance_width <= 0
            if is_backstrike:
                backstrike_count += 1

            char_repr = chr(codepoint) if 0x20 <= codepoint <= 0x10FFFF and not (0xD800 <= codepoint <= 0xDFFF) else None
            mappings.append({
                "codepoint": f"U+{codepoint:04X}",
                "codepointInt": codepoint,
                "char": char_repr,
                "glyphId": glyph_id,
                "glyphName": glyph_name,
                "advanceWidth": int(advance_width),
                "lsb": int(lsb),
                "bbox": bbox,
                "isBackstrike": is_backstrike,
            })

        return {
            "fileName": font_path.name,
            "familyName": get_name_record(font, 1),
            "subfamilyName": get_name_record(font, 2),
            "fullName": get_name_record(font, 4),
            "unitsPerEm": int(head.unitsPerEm),
            "ascender": int(hhea.ascender),
            "descender": int(hhea.descender),
            "lineGap": int(hhea.lineGap),
            "numGlyphs": int(maxp.numGlyphs),
            "tables": sorted(font.keys()),
            "hasGPOS": "GPOS" in font,
            "hasGSUB": "GSUB" in font,
            "cmapSubtables": subtables,
            "mappedCodepointCount": len(mappings),
            "backstrikeCount": backstrike_count,
            "mappings": mappings,
        }


def main() -> None:
    parser = argparse.ArgumentParser(description="Dump EZ Byzantine font metrics and cmap mappings.")
    parser.add_argument(
        "--fonts-dir",
        type=Path,
        default=Path(__file__).resolve().parents[2] / "Assets" / "fonts",
        help="Directory containing the 6 EZ .ttf/.TTF font files.",
    )
    parser.add_argument(
        "--out",
        type=Path,
        default=Path(__file__).resolve().parent / "ez-glyph-dump.json",
        help="Output JSON path.",
    )
    args = parser.parse_args()

    fonts_data: list[dict[str, Any]] = []
    for filename in EZ_FONT_FILES:
        font_path = args.fonts_dir / filename
        if not font_path.exists():
            raise FileNotFoundError(f"Expected EZ font not found: {font_path}")
        fonts_data.append(inspect_font(font_path))

    payload = {
        "sourceDirectory": str(args.fonts_dir.as_posix()),
        "fontCount": len(fonts_data),
        "fonts": fonts_data,
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(payload, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    for f in fonts_data:
        print(
            f"{f['fileName']}: family={f['familyName']!r}, subfamily={f['subfamilyName']!r}, "
            f"upm={f['unitsPerEm']}, asc={f['ascender']}, desc={f['descender']}, "
            f"mapped={f['mappedCodepointCount']}, backstrike={f['backstrikeCount']}, "
            f"GPOS={f['hasGPOS']}, GSUB={f['hasGSUB']}"
        )


if __name__ == "__main__":
    main()
