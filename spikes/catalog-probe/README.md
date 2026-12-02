# ByzWrite — `CatalogProbe` (`S00.6`)

Deterministic verifier and specimen sheet generator for the frozen Stage 00 (`M0`) notation catalog:

- Validates `Assets/notation/catalog-v1.json` against `docs/contracts/notation-catalog.schema.json` rules.
- Validates `Assets/notation/profiles/ez-psaltica-v1.json` against `docs/contracts/notation-font-profile.schema.json` rules and verifies SHA-256 hashes of all 6 EZ fonts in `Assets/fonts/`.
- Cross-checks 100% coverage of `MinimalVertical` signs in `ez-psaltica-v1.json` and resolves every `ezReference` and profile glyph via `HarfBuzzSharp` (`glyphId != 0`).
- Renders a 2-page vector specimen sheet (`catalog-minimal-specimen.pdf` + `catalog-minimal-specimen-p1.png`, `p2.png`) using unified shaping (`HarfBuzzSharp` + `SKTextBlobBuilder.AllocatePositionedRun`).

## Run
```powershell
dotnet build spikes\catalog-probe\CatalogProbe.csproj
dotnet run --project spikes\catalog-probe\CatalogProbe.csproj --no-build -- --out spikes\catalog-probe\out
```
