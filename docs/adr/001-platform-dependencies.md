# ADR 001: Platform Dependencies for Shaping, Vector PDF, PDF Rasterization, and PCM Audio

* **Status:** Accepted
* **Date:** 2026-12-02
* **Stage:** `S00.4` (`PLAN/stages/S00-feasibility.md`)
* **Supersedes / Extends:** Initial stack baseline in `PLAN/architecture.md` and `PLAN/acceptance-criteria.md`

---

## 1. Context

`ByzWrite` is a cross-platform (Windows and macOS) Byzantine music and document editor targeting **.NET 10 LTS** and **Avalonia UI**. Stage `S00.4` requires freezing exact versions, APIs, native assets, and licenses for four critical platform subsystems:

1. **Text & Notation Shaping Engine** (`ITextShaper`)
2. **Vector PDF Export Backend** (`IPdfExporter`) — subject to the **mandatory unified shaping invariant** (editor and PDF must consume the exact same HarfBuzz-resolved glyph IDs and `pt` positions)
3. **PDF Page Rasterizer** (`IPdfRasterizer`) — for PDF import/crop (`Stage 10`)
4. **Cross-Platform PCM Audio Output** (`IAudioOutput`) — for simultaneous melody + ison playback (`Stage 08–09`)

---

## 2. Decision Summary

| Subsystem | Contract | Chosen Package(s) | Exact Version | License | Target Layer |
| --- | --- | --- | --- | --- | --- |
| Runtime & UI | — | `.NET 10 LTS` / `Avalonia` (+ `Desktop`, `Themes.Fluent`, `Fonts.Inter`) / `CommunityToolkit.Mvvm` | `10.0.x` / `12.1.4` / `8.4.2` | MIT | `ByzWrite.Desktop` |
| Shaping Engine | `ITextShaper` | `HarfBuzzSharp` + `HarfBuzzSharp.NativeAssets.{Win32,macOS,Linux}` | `8.3.1.3` | MIT | `ByzWrite.Infrastructure` (`Fonts/`) |
| Vector PDF Backend | `IPdfExporter` | `SkiaSharp` + `SkiaSharp.NativeAssets.{Win32,macOS,Linux}` | `3.119.4` | MIT | `ByzWrite.Infrastructure` (`Pdf/`) |
| PDF Rasterizer | `IPdfRasterizer` | `PDFtoImage` (+ `bblanchon.PDFium.{Win32,macOS,Linux}`) | `5.2.1` (`PDFium 147.0.7690`) | MIT (`PDFtoImage`) + Apache-2.0 (`PDFium`) | `ByzWrite.Infrastructure` (`Pdf/`) |
| PCM Audio Output | `IAudioOutput` | `SoundFlow` (`MiniAudioEngine`) | `1.4.2` | MIT | `ByzWrite.Infrastructure` (`Audio/`) |

> **Important version pin note:** `PDFtoImage` `5.4.0` requires `SkiaSharp >= 4.150.1`, which conflicts (`NU1605`) with `Avalonia 12.1.4`'s `SkiaSharp 3.119.4` dependency. `PDFtoImage 5.2.1` is explicitly pinned because it shares `SkiaSharp 3.119.4` cleanly without downgrades or conflicts.

---

## 3. Mandatory Invariant: Unified Shaping (Editor = PDF)

`ByzWrite.Layout` and `ByzWrite.Infrastructure` **must never** re-shape raw text strings in the PDF exporter:

1. `ITextShaper` (`HarfBuzzSharp.Font.Shape`, `TryGetGlyph` with `0xF000 + charCode` fallback for Windows Symbol `(3,0)` EZ fonts, and `GetHorizontalGlyphAdvance`) resolves all notation clusters and Unicode text (Romanian `ă â î ș ț` and Greek polytonic `U+1F00..U+1FFF`) into immutable `PositionedGlyphRun` values containing `(SKTypeface, ushort[] glyphIds, SKPoint[] positionsPt)` in typographic points (`1 pt = 1/72 in`).
2. `DisplayListRenderer` builds `SKTextBlob` via `SKTextBlobBuilder.AllocatePositionedRun(SKFont, count)` and draws through a single `Draw(SKCanvas, ...)` entry point:
   * **On Screen (Avalonia):** `ICustomDrawOperation` acquires `ISkiaSharpApiLeaseFeature` and calls `Draw(lease.SkCanvas, ...)`.
   * **Vector PDF Export:** `SKDocument.CreatePdf(outputPath)` calls `Draw(pdfCanvas, ...)` on each page.
3. Calling `SKCanvas.DrawText(string, ...)` in PDF export is forbidden.

---

## 4. Exact APIs Consumed

* **Shaping (`HarfBuzzSharp 8.3.1.3`):**
  * `Blob`, `Face`, `Font` (`SetScale(unitsPerEm, unitsPerEm)`), `Buffer` (`AddUtf16`, `GuessSegmentProperties`), `Font.Shape(Buffer)`
  * `Font.TryGetGlyph`, `Font.GetHorizontalGlyphAdvance`, `Font.TryGetGlyphExtents`
* **Vector Rendering & PDF (`SkiaSharp 3.119.4`):**
  * `SKTypeface.FromData`, `SKFont`, `SKTextBlobBuilder.AllocatePositionedRun`, `SKCanvas.DrawText(SKTextBlob, ...)`
  * `SKDocument.CreatePdf`, `BeginPage`, `EndPage`, `Close`
* **PDF Rasterization (`PDFtoImage 5.2.1`):**
  * `PDFtoImage.Conversion.GetPageCount(Stream)`
  * `PDFtoImage.Conversion.GetPageSize(Stream, Index)`
  * `PDFtoImage.Conversion.ToImage(Stream, Index, options: new RenderOptions(Dpi: ..., Rotation: PdfRotation.*))` → `SKBitmap`
* **Audio PCM Output (`SoundFlow 1.4.2`):**
  * `SoundFlow.Backends.MiniAudio.MiniAudioEngine` (`UpdateAudioDevicesInfo`, `PlaybackDevices`, `InitializePlaybackDevice`)
  * `SoundFlow.Structs.AudioFormat` (`SampleFormat.F32`, `48000 Hz`, `2` channels), `StreamDataProvider`, `SoundPlayer`, `outputDevice.MasterMixer.AddComponent(...)`

---

## 5. Native Assets & Supported Platforms Matrix

Inspected from `spikes/platform-probe/obj/project.assets.json` (`net10.0`):

| Package | `win-x64` | `win-arm64` | `osx-x64` | `osx-arm64` |
| --- | --- | --- | --- | --- |
| `HarfBuzzSharp.NativeAssets.*` | `runtimes/win-x64/native/libHarfBuzzSharp.dll` | `runtimes/win-arm64/native/libHarfBuzzSharp.dll` | `runtimes/osx/native/libHarfBuzzSharp.dylib` (universal) | `runtimes/osx/native/libHarfBuzzSharp.dylib` (universal) |
| `SkiaSharp.NativeAssets.*` | `runtimes/win-x64/native/libSkiaSharp.dll` | `runtimes/win-arm64/native/libSkiaSharp.dll` | `runtimes/osx/native/libSkiaSharp.dylib` (universal) | `runtimes/osx/native/libSkiaSharp.dylib` (universal) |
| `bblanchon.PDFium.*` | `runtimes/win-x64/native/pdfium.dll` | `runtimes/win-arm64/native/pdfium.dll` | `runtimes/osx-x64/native/libpdfium.dylib` | `runtimes/osx-arm64/native/libpdfium.dylib` |
| `SoundFlow` | `runtimes/win-x64/native/miniaudio.dll` | `runtimes/win-arm64/native/miniaudio.dll` | `runtimes/osx-x64/native/libminiaudio.dylib` | `runtimes/osx-arm64/native/libminiaudio.dylib` |

**Minimum OS Targets (per Avalonia 12.1.x & native asset baseline):**
* **Windows:** Windows 10 (22H2, build 19045+) / Windows 11 (`win-x64`, `win-arm64`).
* **macOS:** macOS 14 Sonoma+ (`osx-arm64` Apple Silicon and `osx-x64`), with macOS 13 Ventura best-effort. *Note: macOS runtime verification is pending Mac hardware access.*

---

## 6. Licensing Audit

* All selected NuGet dependencies (`Avalonia`, `CommunityToolkit.Mvvm`, `HarfBuzzSharp`, `SkiaSharp`, `PDFtoImage`, `SoundFlow`) are **MIT**; `bblanchon.PDFium.*` is **Apache-2.0**.
* Zero GPL, AGPL, or commercial runtime dependencies are introduced.
* **EZ Font Package (`Assets/fonts/EZ *.TTF`):** License terms remain unverified; `allowRedistribution`, `allowDocumentEmbedding`, and `allowPdfEmbedding` remain `false` in `ez-probe-profile.json` until explicit confirmation.

---

## 7. Rejected Alternatives

* **QuestPDF / PdfSharpCore:** Rejected because they perform their own text layout/shaping instead of consuming HarfBuzz-resolved glyph IDs and positions directly, violating the unified `Editor = PDF` invariant.
* **NAudio:** Windows-only (`winmm`/`WASAPI`); does not support macOS.
* **ManagedBass:** Proprietary/commercial licensing for non-free software; unnecessary when `SoundFlow` (MIT + `miniaudio`) covers Windows and macOS cleanly.
* **Docnet.Core / Ghostscript:** `Docnet.Core` is less actively maintained for `SkiaSharp 3.x` / `win-arm64` + `osx-arm64`; Ghostscript is AGPL/commercial.

---

## 8. Verification Evidence

1. **`S00.2` Font & Unified PDF Probe (`spikes/font-probe/`):**
   * `notdefCount = 0`, `zeroAdvanceBackstrikeDriftPt = 0`, `mixedLineCollisionCount = 0`, `screenAndPdfUseSameDisplayList = true`.
   * `probe.pdf` verified as vector PDF (`%PDF-1.4`, `/Type /Font`, `/FontFile2`, no `/Subtype /Image`).
2. **`S00.4` Platform Probe (`spikes/platform-probe/`):**
   * `PDFtoImage 5.2.1` rasterized `probe.pdf` (`1p`, `595x842 pt` → `1190x1684 px` at 144 DPI, ink ratio `3.48%`) and `Assets/fonts/EZ-CharacterTables.pdf` (`5p`, `Rotate90` → `1649x1275 px`).
   * `SoundFlow 1.4.2` synthesized 1.2 s 48 kHz stereo PCM (Ison `293.66 Hz` + Melody `293.66 / 329.63 / 349.23 Hz`), verified simultaneous dual-tone Goertzel magnitudes (`ison=0.2131`, `melody=0.2546`, `control440Hz=0.0014`, `peak=0.5188`), wrote `dual-tone-probe.wav`, and played cleanly on Windows (`Speakers (Senary Audio)`).
   * macOS runtime execution remains pending Mac hardware access.
