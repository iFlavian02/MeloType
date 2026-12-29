import html
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DUMP_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-dump.json"
PROFILE_PATH = ROOT / "Assets" / "notation" / "profiles" / "ez-psaltica-v1.json"
CATALOG_PATH = ROOT / "Assets" / "notation" / "catalog-v1.json"
OUT_PATH = ROOT / "spikes" / "font-inspect" / "ez-glyph-sheet.html"

dump = json.loads(DUMP_PATH.read_text(encoding="utf-8"))
profile = json.loads(PROFILE_PATH.read_text(encoding="utf-8"))
catalog = json.loads(CATALOG_PATH.read_text(encoding="utf-8"))

subfont_by_file = {sf["fileName"]: sf for sf in profile["subFonts"]}

# Map signId -> display name from catalog-v1.json
sign_names: dict[str, str] = {}
for entry in catalog.get("signs", []):
    sid = entry.get("signId") or entry.get("id")
    if sid:
        name = entry.get("nameEn") or entry.get("displayName") or entry.get("name") or sid
        sign_names[sid] = name

# Build reverse lookup: (subFontId, charCode) -> list of signIds
mapped_by_glyph: dict[tuple[str, int], list[str]] = {}
for sign_id, sign_data in profile["signs"].items():
    g = sign_data.get("defaultGlyph")
    if g:
        key = (g["subFontId"], int(g["charCode"]))
        mapped_by_glyph.setdefault(key, []).append(sign_id)

font_faces = []
for sf in profile["subFonts"]:
    if sf["subFontId"] == "ez_omega":
        continue
    rel_path = f"../../Assets/fonts/{sf['fileName']}"
    font_faces.append(
        f'@font-face {{ font-family: "{sf["subFontId"]}"; src: url("{rel_path}") format("truetype"); }}'
    )

# Section 1: All catalog signs in exact catalog-v1.json order (1-113)
current_rows = []
for idx, entry in enumerate(catalog.get("signs", []), 1):
    sign_id = entry.get("signId") or entry.get("id") or ""
    tier = entry.get("tier", "")
    name = sign_names.get(sign_id, sign_id)
    sign_data = profile["signs"].get(sign_id)
    g = sign_data.get("defaultGlyph", {}) if sign_data else {}
    sf_id = g.get("subFontId", "")
    code = int(g.get("charCode", 0)) if g else 0
    ch = chr(code) if 32 <= code <= 126 else ""
    hex_str = g.get("charHex", f"U+{code:04X}") if code > 0 else ""
    if code > 0:
        copy_text = f"{idx}. {sign_id} -> {sf_id} {hex_str} ({code})"
        glyph_html = f'<span class="glyph" style="font-family: \'{sf_id}\', serif;">&#x{code:X};</span>'
        sf_html = f'<code>{html.escape(sf_id)}</code>'
        uni_html = f'<code class="uni">{html.escape(hex_str)}</code> <span class="dec">({code})</span>'
        ch_html = f'<code>{html.escape(ch)}</code>' if ch else ''
        cls = "is-mapped"
    else:
        copy_text = f"{idx}. {sign_id} -> "
        glyph_html = '<span class="unmapped">—</span>'
        sf_html = '<span class="unmapped">—</span>'
        uni_html = '<span class="unmapped">—</span>'
        ch_html = ''
        cls = ""
    search_text = f"{idx} {sign_id} {name} {tier} {sf_id} {hex_str} {code} {ch}".lower()
    current_rows.append(
        f'<tr class="{cls}" data-search="{html.escape(search_text)}">'
        f'<td class="dec">{idx}</td>'
        f'<td class="glyph-cell">{glyph_html}</td>'
        f'<td><div class="sign-name">{html.escape(name)}</div><div class="sign-id">{html.escape(sign_id)}</div></td>'
        f'<td><span class="dec">{html.escape(tier)}</span></td>'
        f'<td>{sf_html}</td>'
        f'<td>{uni_html}</td>'
        f'<td>{ch_html}</td>'
        f'<td><button class="copy-btn" data-copy="{html.escape(copy_text)}">Copy</button></td>'
        f'</tr>'
    )

# Section 2: All glyphs per font as copyable tables
font_sections = []
for font in dump["fonts"]:
    sf = subfont_by_file.get(font["fileName"])
    if not sf or sf["subFontId"] == "ez_omega":
        continue
    sf_id = sf["subFontId"]
    rows = []
    seen = set()
    for m in sorted(font["mappings"], key=lambda x: x["codepointInt"]):
        code = int(m["codepointInt"])
        if code < 32 or code in seen:
            continue
        seen.add(code)
        hex_str = m["codepoint"]
        ch = chr(code) if 32 <= code <= 126 else ""
        signs = mapped_by_glyph.get((sf_id, code), [])
        mapped_html = "<br>".join(
            f'<span class="mapped-name">{html.escape(sign_names.get(s, s))}</span> <span class="sign-id">({html.escape(s)})</span>'
            for s in signs
        ) or '<span class="unmapped">—</span>'
        copy_text = f"{sf_id} {hex_str} ({code})"
        cls = "is-mapped" if signs else ""
        search_text = f"{sf_id} {hex_str} {code} {ch} " + " ".join(
            f"{s} {sign_names.get(s, '')}" for s in signs
        )
        rows.append(
            f'<tr class="{cls}" data-search="{html.escape(search_text.lower())}">'
            f'<td class="glyph-cell"><span class="glyph" style="font-family: \'{sf_id}\', serif;">&#x{code:X};</span></td>'
            f'<td><code class="uni">{html.escape(hex_str)}</code> <span class="dec">({code})</span></td>'
            f'<td>' + (f'<code>{html.escape(ch)}</code>' if ch else '') + '</td>'
            f'<td>{mapped_html}</td>'
            f'<td><button class="copy-btn" data-copy="{html.escape(copy_text)}">Copy</button></td>'
            f'</tr>'
        )
    font_sections.append(
        f'<section class="font-section">'
        f'<h2>{html.escape(font["fileName"])} <span class="sub">({html.escape(sf_id)} · {len(rows)} glyphs)</span></h2>'
        f'<table><thead><tr><th>Sign</th><th>Unicode</th><th>Char</th><th>Currently Mapped Name</th><th>Copy</th></tr></thead>'
        f'<tbody>{"".join(rows)}</tbody></table>'
        f'</section>'
    )

doc = f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>EZ Psaltica Glyph Sheet</title>
<style>
  {chr(10).join("  " + f for f in font_faces)}
  :root {{ color-scheme: light dark; font-family: system-ui, -apple-system, sans-serif; }}
  body {{ margin: 24px; background: #14161a; color: #e8ecf2; }}
  h1, h2 {{ margin: 0 0 12px; }}
  h2 {{ margin-top: 28px; border-bottom: 1px solid #2c3340; padding-bottom: 6px; }}
  .sub {{ font-weight: 400; font-size: 14px; color: #9aa6b8; }}
  .toolbar {{ position: sticky; top: 0; background: #14161a; padding: 10px 0 14px; z-index: 10; border-bottom: 1px solid #2c3340; display: flex; gap: 12px; align-items: center; }}
  input[type=search] {{ width: 340px; padding: 8px 10px; border-radius: 6px; border: 1px solid #394252; background: #1c2129; color: #e8ecf2; font-size: 14px; }}
  table {{ width: 100%; border-collapse: collapse; margin-top: 10px; background: #1c2129; border: 1px solid #2c3340; border-radius: 8px; overflow: hidden; }}
  th, td {{ padding: 8px 12px; border-bottom: 1px solid #262d38; text-align: left; vertical-align: middle; }}
  th {{ background: #202631; font-size: 12px; text-transform: uppercase; letter-spacing: 0.04em; color: #9aa6b8; }}
  tr.is-mapped {{ background: #1a2436; }}
  .glyph-cell {{ width: 96px; text-align: center; }}
  .glyph {{ font-size: 46px; line-height: 1.4; display: inline-block; min-width: 56px; }}
  .sign-name, .mapped-name {{ font-weight: 600; font-size: 14px; color: #e8ecf2; }}
  .sign-id {{ font-size: 12px; color: #93c5fd; font-family: ui-monospace, SFMono-Regular, monospace; }}
  .uni {{ font-size: 13px; color: #fde68a; }}
  .dec, .unmapped {{ font-size: 12px; color: #9aa6b8; }}
  code {{ background: #262d38; padding: 2px 5px; border-radius: 4px; font-family: ui-monospace, SFMono-Regular, monospace; }}
  .copy-btn {{ background: #2563eb; color: #fff; border: none; border-radius: 5px; padding: 5px 10px; cursor: pointer; font-size: 12px; }}
  .copy-btn:hover {{ background: #1d4ed8; }}
  .copy-btn.copied {{ background: #16a34a; }}
</style>
</head>
<body>
  <h1>EZ Psaltica Glyph Sheet</h1>
  <div class="toolbar">
    <input id="q" type="search" placeholder="Filter by name, signId, font, U+XXXX, or char..." />
    <span class="sub">Click <b>Copy</b> on any row to copy its exact mapping string</span>
  </div>
  <h2>All Catalog Signs in Order ({len(current_rows)} signs: 1–49 MinimalVertical, 50–113 ExtendedPlanned)</h2>
  <table>
    <thead><tr><th>#</th><th>Sign</th><th>Name / signId</th><th>Tier</th><th>Sub-font</th><th>Unicode</th><th>Char</th><th>Copy</th></tr></thead>
    <tbody>{"".join(current_rows)}</tbody>
  </table>
  {"".join(font_sections)}
<script>
  const q = document.getElementById('q');
  const rows = Array.from(document.querySelectorAll('tr[data-search]'));
  q.addEventListener('input', () => {{
    const term = q.value.trim().toLowerCase();
    for (const row of rows) {{
      row.style.display = !term || row.dataset.search.includes(term) ? '' : 'none';
    }}
  }});
  document.addEventListener('click', (e) => {{
    const btn = e.target.closest('.copy-btn');
    if (!btn) return;
    navigator.clipboard.writeText(btn.dataset.copy).then(() => {{
      const prev = btn.textContent;
      btn.textContent = 'Copied';
      btn.classList.add('copied');
      setTimeout(() => {{ btn.textContent = prev; btn.classList.remove('copied'); }}, 1000);
    }});
  }});
</script>
</body>
</html>
"""

OUT_PATH.write_text(doc, encoding="utf-8")
print(f"Wrote {OUT_PATH} ({len(current_rows)} mapped signs, {len(font_sections)} fonts)")
