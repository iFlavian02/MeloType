# Neume Menus & Combinations Expansion Plan

Status: **Planned (before S12)** — discussion captured; not yet implemented.

## Goal

Expose the validated `ExtendedPlanned` signs and compound combinations already present in `assets/notation/catalog-v1.json` inside the Melodos-style Neume Mode popup menus (`NeumeInputMenu.cs`) and palette (`NeumePaletteModel.cs`), with improved keyboard ergonomics and placement rules.

## Catalog Baseline

`assets/notation/catalog-v1.json` already contains **190 signs**:
- **49 `MinimalVertical`** (`editing: Supported`, 48 `display: Validated`, 1 `MappedUnverified`)
- **141 `ExtendedPlanned`** (`editing: Planned`, **124 `display: Validated`**, 17 `MappedUnverified`):
  - `IntervalCompound`: 50 (49 validated)
  - `Martyria`: 31 (29 validated)
  - `Fthora`: 14 (12 validated)
  - `TimeSign`: 11 (10 validated)
  - `Accidental`: 10 (7 validated)
  - `QualitySign`: 9 (4 validated)
  - `TempoSign`: 7 (6 validated)
  - `MeasureAndBreath`: 5 (3 validated)
  - `IsonIndicator`: 4 (4 validated)

Current gap: `NeumeInputMenuMap.FromCatalog` and `NeumeKeyMap.FromCatalog` both filter strictly to `Tier == CatalogTier.MinimalVertical && Status.Editing == EditingSupportStatus.Supported`.

## Agreed Design

### 1. Interval-number mapping + cycling for compound combinations
- In every base neume's `Ascending` / `Descending` submenu (`I`, `O`, `K`, `P`, `A`, `E`, `U`, `J`, `X`), map each combination to its net interval step count (`1`..`9` for `+1`..`+9` ascending or `-1`..`-9` descending).
- Pressing digit `N`:
  - **If only one combination** exists for step `N`: **insert immediately**.
  - **If multiple combinations** exist for step `N`: **highlight** in the menu and cycle through them (`1/k → 2/k → ... → 1/k`) on repeated taps of `N`; confirm with `Enter`.
- Display a count/position badge on grouped rows (e.g. `[2] (1/3)`).

### 2. Two-step placement prompt (`Above` / `Below`)
- Applies to `TimeSign`, `Fthora`, and `QualitySign` when a sign allows more than one anchor role.
- Flow: press trigger key (e.g. `T` for Klasma) → select sign (repeat key, digit, or `Enter`) → compact **Above / Below** prompt (`1`/`2` or `↑`/`↓` + `Enter`).
- Remove duplicated `(Above)` / `(Below)` entries from the top-level menus (e.g. Gorgon, Klasma) so each sign appears once.
- If a sign only allows one anchor role in `catalog-v1.json`, skip the prompt and insert directly.

### 3. Predetermined placement rules (skip prompt)
- **Accidentals** (`Q`):
  - `dies` variants → always `AnchorRole.Below`
  - `ifes` variants → always `AnchorRole.Above`
- **Hapli / Dipli / Tripli** (`time.hapli`, `time.dipli`, `time.tripli`) → always `AnchorRole.Below`.
- **Target is a `MartyriaNode`** (e.g. placing a `Fthora` or `TempoSign` on a martyria) → always `AnchorRole.Above`, never `Below`.

### 4. New trigger keys
- `Q` → **Accidentals** (7 validated)
- `C` → **Tempo signs** (6 validated)

### 5. Files expected to change when implementing
- `assets/notation/catalog-v1.json` — promote validated `ExtendedPlanned` signs (or relax the filter in menu/palette builders; promoting in the catalog keeps it the single source of truth for S12).
- `src/ByzWrite.Application/Editing/NeumeInputMenu.cs` — expand menus, add interval-number grouping/cycling, add `Q` (Accidentals) and `C` (Tempo), add placement stage to `NeumeMenuState`, apply predetermined anchor rules.
- `src/ByzWrite.Application/Editing/NeumePaletteModel.cs` — align filter and shortcut labels.
- `src/ByzWrite.Desktop/Controls/NeumeMenuOverlayRenderer.cs` — render the `Above / Below` placement card and handle taller submenus if needed.
- `tests/ByzWrite.UnitTests/Editing/NeumeModeTests.cs` — cover cycling, immediate insert for single-match digits, placement prompt, and predetermined rules (`dies`/`ifes`, `hapli`/`dipli`/`tripli`, martyria target).
