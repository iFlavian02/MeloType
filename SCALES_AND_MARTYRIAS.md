# Custom Scales & Initial Martyrias Plan

Reference procedure for extending ByzWrite playback from the single hardcoded diatonic scale to user-selectable custom scales and initial martyrias.

## Current State

- Playback pipeline: `DocumentSnapshot` -> `IScoreInterpreter` -> `TimelineSampleMap` -> `TwoVoicePcmSynthesizer` -> `SoundFlowAudioOutput`.
- Orchestrated by [`src/ByzWrite.Desktop/Services/PlaybackCoordinator.cs`](src/ByzWrite.Desktop/Services/PlaybackCoordinator.cs) (`CompileAndStartLockedAsync`).
- Only one scale is supported today in [`src/ByzWrite.Playback/Interpretation/MinimalPlaybackProfile.cs`](src/ByzWrite.Playback/Interpretation/MinimalPlaybackProfile.cs):
  - 7-step diatonic scale in 12-TET (`DiatonicSemitones = [0, 2, 4, 5, 7, 9, 11]`)
  - Anchored at `Ke = A4 (440 Hz)`
- The document model already carries a `ScaleProfileRef` on each `MusicSection` and `MusicContextNode` ([`src/ByzWrite.Core/Documents/MusicSection.cs`](src/ByzWrite.Core/Documents/MusicSection.cs)).
- `TwoVoicePcmSynthesizer` and `SoundFlowAudioOutput` already consume resolved frequencies (Hz) from `PerformanceTimeline`, so they do **not** need changes to support custom scales.

## Step 1: Define a Scale Contract

Represent each scale using step offsets from `Ni` in `double` cents (supports 12-TET, 72-moria Chrysanthine scales via `moria * 1200.0 / 72.0`, just intonation, and custom tunings):

```csharp
public sealed record ScaleDefinition(
    string ProfileId,
    string DisplayName,
    ImmutableArray<double> CentsFromNi, // 7 entries for Ni, Pa, Vu, Ga, Di, Ke, Zo
    int AnchorStepIndex = 5);           // Ke = 5
```

Frequency calculation:

```csharp
var (octave, step) = FloorDivRem(absoluteStep, 7);
var centsFromAnchor = (octave * 1200.0) + scale.CentsFromNi[step] - scale.CentsFromNi[scale.AnchorStepIndex];
var hz = referenceAnchorHz * Math.Pow(2.0, centsFromAnchor / 1200.0);
```

## Step 2: Add a Scale Registry & Update the Interpreter

In [`src/ByzWrite.Playback/Interpretation/MinimalPlaybackProfile.cs`](src/ByzWrite.Playback/Interpretation/MinimalPlaybackProfile.cs):

- Replace `IsSupportedScaleProfile(...)` with a registry lookup (`TryGetScale(ScaleProfileRef, out ScaleDefinition)`).
- Keep `ScaleProfileRef.DiatonicDefault.ProfileId` and `MinimalPlaybackProfile.ProfileId` mapped to the current 12-TET diatonic table so existing scores and tests remain unchanged.
- Update `GetFrequencyHz(...)` and `ResolveEffectiveReferenceA4Hz(...)` to accept the active `ScaleDefinition`.

In [`src/ByzWrite.Playback/Interpretation/MinimalScoreInterpreter.cs`](src/ByzWrite.Playback/Interpretation/MinimalScoreInterpreter.cs):

- Resolve the active `ScaleDefinition` when compiling a `MusicSection`.
- Switch the active `ScaleDefinition` whenever a `MusicContextNode` specifies a new `ScaleProfile`.

## Step 3: Supply Custom Scales at Runtime

- Register built-in scales in `ByzWrite.Playback` or load user-defined scales from a JSON file in `ByzWrite.Infrastructure`.
- Keep scale IDs stable so saved `.psbook` documents continue to resolve their assigned scale.

## Step 4: Per-Score Scale Selection (Future)

- Add a scale selector in the UI when creating a new score (and optionally for editing a section's scale).
- Store the selection in the section's `ScaleProfileRef`.
- If a temporary playback override is needed without mutating the document, add an optional scale override to `ScoreInterpretationOptions` in [`src/ByzWrite.Playback/Contracts/IScoreInterpreter.cs`](src/ByzWrite.Playback/Contracts/IScoreInterpreter.cs) and pass it from `PlaybackCoordinator.CompileAndStartLockedAsync`.

## Step 5: Initial Martyrias (Future)

- Define initial martyria presets/mappings that specify both:
  - the **scale** (`ScaleProfileRef` / `ProfileId`), and
  - the **starting note** (`PitchDescriptor`, e.g., `Ni`, `Pa`, `Vu`, `Ga`, `Di`, `Ke`, `Zo` + octave offset).
- Place or associate an initial martyria with every music sheet / `MusicSection` (reusing `MartyriaNode` / `MusicContextNode` where appropriate).
- When `MinimalScoreInterpreter` compiles a sheet, resolve its initial scale and starting pitch from the initial martyria before processing the first `NeumeCluster`.
- Ensure UI creation flows and playback use the same initial martyria source of truth so displayed notation and synthesized pitch always match.
