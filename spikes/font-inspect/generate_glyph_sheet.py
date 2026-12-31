import html
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent
DATA_PATH = ROOT / "ez-glyph-dump.json"
OUT_PATH = ROOT / "glyph-sheet.html"

data = json.loads(DATA_PATH.read_text(encoding="utf-8"))

font_faces = []
nav_links = []
sections = []

for idx, font in enumerate(data["fonts"]):
    fname = font["fileName"]
    fam = f"ByzFont{idx}"
    font_faces.append(
        f'@font-face {{\n'
        f'  font-family: "{fam}";\n'
        f'  src: url("../../Assets/fonts/{fname}") format("truetype");\n'
        f'}}'
    )

    # Deduplicate by glyphId, preferring printable/higher codepoint when multiple map to one glyphId
    by_gid = {}
    for m in font["mappings"]:
        gid = m["glyphId"]
        cp = m["codepointInt"]
        if cp == 0:
            continue
        if gid not in by_gid or (by_gid[gid] < 32 and cp >= 32):
            by_gid[gid] = cp

    for m in font["mappings"]:
        gid = m["glyphId"]
        if gid not in by_gid:
            by_gid[gid] = m["codepointInt"]

    anchor = f"font-{idx}"
    nav_links.append(f'<a href="#{anchor}">{html.escape(fname)} ({len(by_gid)})</a>')

    cards = []
    for gid in sorted(by_gid.keys()):
        cp = by_gid[gid]
        char_html = f"&#{cp};"
        cards.append(
            f'<div class="card">'
            f'<div class="glyph" style="font-family: \'{fam}\';">{char_html}</div>'
            f'<div class="meta">{html.escape(fname)}</div>'
            f'<div class="gid">ID: {gid}</div>'
            f'</div>'
        )

    sections.append(
        f'<section id="{anchor}">\n'
        f'  <h2>{html.escape(fname)} <span class="count">({len(by_gid)} glyphs)</span></h2>\n'
        f'  <div class="grid">\n    '
        + "\n    ".join(cards)
        + "\n  </div>\n</section>"
    )

doc = f"""<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>ByzWrite Font Glyph Sheet</title>
<style>
{chr(10).join(font_faces)}
  * {{ box-sizing: border-box; }}
  body {{
    font-family: system-ui, -apple-system, Segoe UI, sans-serif;
    margin: 0;
    padding: 20px;
    background: #f5f5f5;
    color: #111;
  }}
  h1 {{ margin: 0 0 12px; font-size: 20px; }}
  nav {{
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
    margin-bottom: 24px;
    position: sticky;
    top: 0;
    background: #f5f5f5;
    padding: 8px 0;
    border-bottom: 1px solid #ddd;
    z-index: 10;
  }}
  nav a {{
    text-decoration: none;
    color: #111;
    background: #fff;
    border: 1px solid #ccc;
    border-radius: 6px;
    padding: 6px 10px;
    font-size: 13px;
  }}
  nav a:hover {{ background: #e9e9e9; }}
  section {{ margin-bottom: 36px; }}
  h2 {{
    font-size: 17px;
    margin: 0 0 12px;
    border-bottom: 2px solid #333;
    padding-bottom: 4px;
  }}
  .count {{ font-weight: normal; color: #666; font-size: 14px; }}
  .grid {{
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(120px, 1fr));
    gap: 10px;
  }}
  .card {{
    background: #fff;
    border: 1px solid #ddd;
    border-radius: 6px;
    padding: 8px 6px;
    text-align: center;
    display: flex;
    flex-direction: column;
    justify-content: space-between;
  }}
  .glyph {{
    font-size: 48px;
    line-height: 1.8;
    min-height: 86px;
    display: flex;
    align-items: center;
    justify-content: center;
    overflow: visible;
    color: #000;
    padding: 4px 12px;
  }}
  .meta {{
    font-size: 11px;
    color: #555;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }}
  .gid {{
    font-size: 13px;
    font-weight: 700;
    color: #000;
    margin-top: 2px;
  }}
</style>
</head>
<body>
  <h1>ByzWrite Font Glyph Sheet</h1>
  <nav>{"".join(nav_links)}</nav>
  {chr(10).join(sections)}
</body>
</html>
"""

OUT_PATH.write_text(doc, encoding="utf-8")
print(f"Wrote {OUT_PATH} ({len(doc)} bytes)")
