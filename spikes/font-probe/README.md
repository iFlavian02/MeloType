# ByzWrite `S00.2` — Font Composition, Text Shaping & Unified Screen/PDF Probe

Experimental prototype for **Stage 00 / Step `S00.2`** validating Byzantine neume composition, Romanian/Greek polytonic text shaping, and unified `Screen = PNG = Vector PDF` rendering.

## Chosen Composition Strategy: `GeometricAnchors`

Inspection of all 6 EZ fonts (`spikes/font-inspect/ez-glyph-dump.json`) shows:
- `hasGPOS = false`, `hasGSUB = false`, `unitsPerEm = 2048` on every EZ font.
- Five notation fonts (`EZ Psaltica.TTF`, `EZ Fthora.TTF`, `EZ Special-I.TTF`, `EZ Special-II.TTF`, `EZ Oxeia.ttf`) use **Windows Symbol (`platformID=3, platEncID=0`)** cmaps, where ASCII codepoints are mapped in HarfBuzz under `0xF000 + charCode` (`cmapMode = "SymbolPua"`).
- Backstrike marks often have **small non-zero advance widths** in the font (e.g. `EZ Psaltica` klasma `A/a/Z/z` have `adv=10`, gorgon `s/S/x` have `adv=38`, `EZ Special-I` `d` has `adv=6`). `ClusterComposer` enforces `advancePolicy = "ZeroAdvance"` so horizontal cursor drift is `0 pt`.
- Contextual variants (klasma `a/A/Z/z` + `EZ Oxeia` `a`, omalon `{/[`, gorgon `s/S/x`, fthora `d/D`, ison `C/c`) are driven declaratively by `ez-probe-profile.json`, validated against `docs/contracts/notation-font-profile.schema.json`.

## Observations for `S00.4` (Platform Dependencies)

1. **Unified Shaping (`ITextShaper` = `IPdfExporter`):**
   - `HarfBuzzSharp 8.3.1.3` resolves glyph IDs and positions in `pt` (`1 pt = 1/72 in`) into an immutable `ProbeDisplayList`.
   - `DisplayListRenderer.Draw(SKCanvas, ProbeDisplayList)` renders positioned glyph runs via `SKTextBlobBuilder.AllocatePositionedRun` and is the **only** drawing path used by:
     - Avalonia `DisplayListControl` (`ISkiaSharpApiLeaseFeature`)
     - Headless PNG (`SKSurface`)
     - Vector PDF (`SKDocument.CreatePdf` via `SkiaSharp 3.119.4`, embedding `/Type /Font` + `/FontFile2`, no rasterization).
2. **`EZ Omega.ttf` Unicode Limitations:**
   - `EZ Omega.ttf` lacks Greek Extended (`U+1F00..U+1FFF`) and Romanian comma-below `ș/ț` (`U+0219/U+021B`).
   - Lyrics and free text use a verified Unicode system font (`Times New Roman` on Windows), with `notdefCount == 0` verified across Romanian diacritics and Greek polytonic text.
3. **EZ Licensing:**
   - `ez-probe-profile.json` keeps `allowRedistribution`, `allowDocumentEmbedding`, and `allowPdfEmbedding` set to `false` until EZ license terms are confirmed in `S00.4`.
4. **Full Sign Catalog Mapping:**
   - Complete sign/shortcut mapping in `S00.6` still awaits `INSTRUCTIONS.doc` and `martyrias.doc`.

## Platform Verification Status

- **Windows:** Verified (`dotnet build`, `--headless` export of `out/probe.pdf`, `out/probe.png`, `out/probe-geometry.json`, visual inspection of `probe.png` & `probe.pdf`, `notdefCount=0`, `zeroAdvanceBackstrikeDriftPt=0`, `mixedLineCollisionCount=0`).
- **macOS:** Not yet tested (macOS hardware not available in this environment).

## Commands

```powershell
dotnet restore spikes\font-probe\FontProbe.csproj --source "$env:USERPROFILE\.nuget\packages"
dotnet build spikes\font-probe\FontProbe.csproj --no-restore
dotnet run --project spikes\font-probe\FontProbe.csproj --no-build -- --headless --out spikes\font-probe\out
```
