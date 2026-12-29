using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Interpretation;

/// <summary>
/// Compiles a single <see cref="MusicSection"/> from an immutable <see cref="DocumentSnapshot"/>
/// into a revision-bound <see cref="PerformanceTimeline"/> using configurable scale profiles
/// (<see cref="ScaleProfileRegistry"/>) and <see cref="MusicalInterpretationState"/>.
/// Supports both the preserved S08.1 minimal profile (<c>UseMinimalProfile = true</c>) and
/// the S09.2 extended scale profiles (<c>UseMinimalProfile = false</c>).
/// </summary>
public sealed class ExtendedScoreInterpreter : IScoreInterpreter
{
    private const double FrequencyEpsilonHz = 1e-9;

    private static readonly long[] CommonRationalDenominators = [2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64];

    private readonly NotationCatalog _catalog;
    private readonly ScaleProfileRegistry _scaleRegistry;

    public ExtendedScoreInterpreter(
        NotationCatalog catalog,
        ScaleProfileRegistry? scaleRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
        _scaleRegistry = scaleRegistry ?? ScaleProfileRegistry.Default;
    }

    public ScaleProfileRegistry ScaleRegistry => _scaleRegistry;

    public Result<PerformanceTimeline, Diagnostic> Compile(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        ScoreInterpretationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var opts = options ?? new ScoreInterpretationOptions();
        if (!double.IsFinite(opts.ReferenceA4Hz) || opts.ReferenceA4Hz <= 0.0)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackInvalidOptions,
                "ReferenceA4Hz must be a finite positive number.",
                sectionId.Value);
        }

        if (opts.TempoBpmOverride is { } tempoOverride && (!double.IsFinite(tempoOverride) || tempoOverride <= 0.0))
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackInvalidOptions,
                "TempoBpmOverride must be a finite positive number.",
                sectionId.Value);
        }

        var section = FindSection(snapshot.Document, sectionId);
        if (section is null)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.RefMissingMusicSection,
                $"MusicSection '{sectionId.Value}' was not found in the document.",
                sectionId.Value);
        }

        var currentTempoBpm = opts.TempoBpmOverride ?? section.TempoBpm;
        if (!double.IsFinite(currentTempoBpm) || currentTempoBpm <= 0.0)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.DocInvalidTempo,
                $"MusicSection '{sectionId.Value}' TempoBpm must be a finite positive number.",
                sectionId.Value);
        }

        var initialPitch = opts.InitialPitchOverride ?? section.InitialPitch;
        if (!ScaleDefinition.TryToAbsoluteStep(initialPitch, out var initialStepIndex))
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackInvalidPitch,
                $"Initial pitch '{initialPitch.StepName}' is not recognized by the playback scale profile.",
                sectionId.Value);
        }

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();
        var requestedScale = opts.ScaleProfileOverride ?? section.ScaleProfile;
        var fallbackScale = ScaleProfileRegistry.GetFallbackScale(opts.UseMinimalProfile);
        ScaleDefinition initialScale;

        if (_scaleRegistry.TryResolve(requestedScale, opts.UseMinimalProfile, out var resolvedScale)
            && resolvedScale is not null)
        {
            initialScale = resolvedScale;
        }
        else
        {
            initialScale = fallbackScale;
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackSimplifiedScaleFallback,
                $"Scale profile '{requestedScale.ProfileId}' is not yet modeled; falling back to '{fallbackScale.ProfileId}'.",
                section.Id.Value));
        }

        var refA4Result = initialScale.ResolveEffectiveReferenceA4Hz(
            initialPitch,
            opts.ReferenceA4Hz,
            sectionId.Value);
        if (refA4Result.IsFailure)
        {
            return Result.Fail<PerformanceTimeline>(refA4Result.Error);
        }

        var baseReferenceA4Hz = refA4Result.Value;

        if (!opts.UseMinimalProfile)
        {
            return CompileExtended(
                snapshot,
                section,
                sectionId,
                opts,
                initialPitch,
                initialStepIndex,
                initialScale,
                baseReferenceA4Hz,
                currentTempoBpm,
                fallbackScale,
                diagnostics);
        }

        var state = new MusicalInterpretationState(
            baseScale: initialScale,
            activeScale: initialScale,
            currentAbsoluteStep: initialStepIndex,
            effectiveReferenceA4Hz: refA4Result.Value,
            currentTempoBpm: currentTempoBpm,
            cursorBeat: RationalBeat.Zero);

        var rawEvents = new List<IndexedEvent>();
        var insertionOrder = 0;

        if (section.IsonPolicy.IsEnabled)
        {
            var initialIsonPitch = section.IsonPolicy.InitialIsonPitch
                ?? (section.IsonPolicy.AllowImplicitStart ? initialPitch : null);

            if (initialIsonPitch is not null)
            {
                if (state.ActiveScale.TryGetFrequencyHz(initialIsonPitch, state.EffectiveReferenceA4Hz, out var isonHz))
                {
                    state = state with
                    {
                        ActiveIsonFrequencyHz = isonHz,
                        ActiveIsonStartBeat = RationalBeat.Zero,
                        ActiveIsonSourceNodeId = null,
                        ActiveIsonTempoBpm = state.CurrentTempoBpm,
                    };
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Initial ison pitch '{initialIsonPitch.StepName}' is not valid in scale profile '{state.ActiveScale.ProfileId}'.",
                        section.Id.Value));
                }
            }
        }

        void FlushActiveIson(RationalBeat endBeat, InlineId? fallbackSourceId)
        {
            if (state.ActiveIsonFrequencyHz is { } hz && endBeat > state.ActiveIsonStartBeat)
            {
                var sourceId = state.ActiveIsonSourceNodeId ?? fallbackSourceId;
                if (sourceId is { } resolvedSourceId)
                {
                    rawEvents.Add(new IndexedEvent(
                        new PerformanceEvent(
                            resolvedSourceId,
                            0,
                            PerformanceVoice.Ison,
                            state.ActiveIsonStartBeat,
                            endBeat - state.ActiveIsonStartBeat,
                            hz,
                            MinimalPlaybackProfile.DefaultIsonIntensity,
                            sectionId,
                            state.ActiveIsonTempoBpm),
                        insertionOrder++));
                }
            }

            state = state with { ActiveIsonStartBeat = endBeat };
        }

        void ApplyIsonChange(IsonChange change, InlineId sourceNodeId, RationalBeat atBeat)
        {
            if (change.SignId is { } isonSignId)
            {
                if (!_catalog.TryGetSign(isonSignId, out var isonEntry) || isonEntry is null)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Unknown ison sign '{isonSignId.Value}' cannot be interpreted for playback.",
                        sourceNodeId.Value));
                }
                else if (isonEntry.Status.Playback is not (PlaybackSupportStatus.MinimalProfile or PlaybackSupportStatus.NotApplicable))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Ison sign '{isonSignId.Value}' is not supported in the minimal playback profile ({isonEntry.Status.Playback}).",
                        sourceNodeId.Value));
                }
            }

            if (change.Kind == IsonChangeKind.Stop)
            {
                FlushActiveIson(atBeat, sourceNodeId);
                state = state with
                {
                    ActiveIsonFrequencyHz = null,
                    ActiveIsonSourceNodeId = null,
                    ActiveIsonStartBeat = atBeat,
                };
                return;
            }

            if (change.Kind == IsonChangeKind.Set)
            {
                if (change.Pitch is null
                    || !state.ActiveScale.TryGetFrequencyHz(change.Pitch, state.EffectiveReferenceA4Hz, out var nextHz))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"IsonChange.Set on '{sourceNodeId.Value}' does not specify a valid pitch.",
                        sourceNodeId.Value));
                    return;
                }

                if (state.ActiveIsonFrequencyHz is { } currentHz)
                {
                    if (Math.Abs(currentHz - nextHz) <= FrequencyEpsilonHz)
                    {
                        if (atBeat == state.ActiveIsonStartBeat)
                        {
                            state = state with { ActiveIsonSourceNodeId = sourceNodeId };
                        }

                        return;
                    }

                    FlushActiveIson(atBeat, sourceNodeId);
                }

                state = state with
                {
                    ActiveIsonFrequencyHz = nextHz,
                    ActiveIsonStartBeat = atBeat,
                    ActiveIsonSourceNodeId = sourceNodeId,
                    ActiveIsonTempoBpm = state.CurrentTempoBpm,
                };
            }
        }

        foreach (var block in snapshot.Document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case MusicContextNode ctx when ctx.MusicSectionId == sectionId:
                        ProcessMusicContextNode(
                            ctx,
                            opts,
                            fallbackScale,
                            ref baseReferenceA4Hz,
                            ref state,
                            FlushActiveIson,
                            ApplyIsonChange,
                            diagnostics);
                        break;

                    case MartyriaNode martyria when martyria.MusicSectionId == sectionId:
                        if (opts.UseMinimalProfile)
                        {
                            ReportMartyriaDiagnostics(martyria, diagnostics);
                        }
                        else
                        {
                            ProcessMartyriaNode(
                                martyria,
                                section,
                                opts,
                                ref baseReferenceA4Hz,
                                ref state,
                                diagnostics);
                        }
                        break;

                    case NeumeCluster cluster when cluster.MusicSectionId == sectionId:
                        ProcessNeumeCluster(
                            cluster,
                            sectionId,
                            opts.UseMinimalProfile,
                            ref state,
                            ApplyIsonChange,
                            rawEvents,
                            ref insertionOrder,
                            diagnostics);
                        break;
                }
            }
        }

        if (state.ActiveIsonFrequencyHz.HasValue
            && state.CursorBeat > state.ActiveIsonStartBeat
            && state.ActiveIsonSourceNodeId is not null)
        {
            FlushActiveIson(state.CursorBeat, state.ActiveIsonSourceNodeId);
        }

        rawEvents.Sort(static (a, b) =>
        {
            var beatCmp = a.Event.StartBeat.CompareTo(b.Event.StartBeat);
            if (beatCmp != 0)
            {
                return beatCmp;
            }

            var voiceCmp = a.Event.Voice.CompareTo(b.Event.Voice);
            if (voiceCmp != 0)
            {
                return voiceCmp;
            }

            return a.Order.CompareTo(b.Order);
        });

        var orderedEvents = ImmutableArray.CreateBuilder<PerformanceEvent>(rawEvents.Count);
        for (var i = 0; i < rawEvents.Count; i++)
        {
            orderedEvents.Add(rawEvents[i].Event with { EventIndex = i });
        }

        return Result.Ok(new PerformanceTimeline(
            snapshot.Revision,
            sectionId,
            orderedEvents.MoveToImmutable(),
            diagnostics.ToImmutable()));
    }

    private void ProcessMusicContextNode(
        MusicContextNode ctx,
        ScoreInterpretationOptions opts,
        ScaleDefinition fallbackScale,
        ref double baseReferenceA4Hz,
        ref MusicalInterpretationState state,
        Action<RationalBeat, InlineId?> flushActiveIson,
        Action<IsonChange, InlineId, RationalBeat> applyIsonChange,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (ctx.VisibleSignId is { } visibleSignId)
        {
            if (!_catalog.TryGetSign(visibleSignId, out var visibleEntry) || visibleEntry is null)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Unknown visible sign '{visibleSignId.Value}' in MusicContextNode '{ctx.Id.Value}'.",
                    ctx.Id.Value));
            }
            else if (visibleEntry.Status.Playback is not (PlaybackSupportStatus.MinimalProfile or PlaybackSupportStatus.NotApplicable))
            {
                var supportedInExtended = !opts.UseMinimalProfile
                    && ((visibleEntry.Category == SignCategory.Martyria && visibleEntry.Status.Playback != PlaybackSupportStatus.PendingSpec)
                        || ExtendedContextRules.TryGetFthoraRule(visibleSignId, out _)
                        || ExtendedContextRules.TryGetAccidentalRule(visibleSignId, out _));

                if (!supportedInExtended)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        opts.UseMinimalProfile
                            ? $"Visible sign '{visibleSignId.Value}' is not supported in the minimal playback profile ({visibleEntry.Status.Playback})."
                            : $"Visible sign '{visibleSignId.Value}' is not supported in the extended playback profile ({visibleEntry.Status.Playback}).",
                        ctx.Id.Value));
                }
            }
        }

        if (ctx.ScaleProfile is { } nextScaleRef)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && state.CursorBeat == RationalBeat.Zero
                && opts.ScaleProfileOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (_scaleRegistry.TryResolve(nextScaleRef, opts.UseMinimalProfile, out var nextScale)
                    && nextScale is not null)
                {
                    // Per SEM-ISON (HoldPhysicalFrequency), changing ActiveScale leaves ActiveIsonFrequencyHz untouched.
                    state = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                        && state.CursorBeat == RationalBeat.Zero
                        ? state.WithBaseAndActiveScale(nextScale)
                        : state.WithActiveScale(nextScale);
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackSimplifiedScaleFallback,
                        $"Scale profile '{nextScaleRef.ProfileId}' is not yet modeled; continuing with '{fallbackScale.ProfileId}'.",
                        ctx.Id.Value));
                }
            }
        }

        if (ctx.TempoBpm is { } nextTempo)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && state.CursorBeat == RationalBeat.Zero
                && opts.TempoBpmOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (!double.IsFinite(nextTempo) || nextTempo <= 0.0)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.DocInvalidTempo,
                        $"MusicContextNode '{ctx.Id.Value}' specifies an invalid TempoBpm.",
                        ctx.Id.Value));
                }
                else if (Math.Abs(nextTempo - state.CurrentTempoBpm) > FrequencyEpsilonHz)
                {
                    flushActiveIson(state.CursorBeat, ctx.Id);
                    state = state.WithTempo(nextTempo);
                }
            }
        }

        if (ctx.Pitch is { } nextPitch)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && state.CursorBeat == RationalBeat.Zero
                && opts.InitialPitchOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (!ScaleDefinition.TryToAbsoluteStep(nextPitch, out var nextStepIndex))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Pitch '{nextPitch.StepName}' in MusicContextNode '{ctx.Id.Value}' is not valid in scale profile '{state.ActiveScale.ProfileId}'.",
                        ctx.Id.Value));
                }
                else
                {
                    var fallbackRef = !opts.UseMinimalProfile
                        && ctx.ChangeKind is MusicContextChangeKind.PitchReset or MusicContextChangeKind.SectionStart
                        ? baseReferenceA4Hz
                        : state.EffectiveReferenceA4Hz;

                    var nextRefResult = state.ActiveScale.ResolveEffectiveReferenceA4Hz(
                        nextPitch,
                        fallbackRef,
                        ctx.Id.Value);
                    if (nextRefResult.IsFailure)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            nextRefResult.Error.Code,
                            nextRefResult.Error.Message,
                            ctx.Id.Value));
                    }
                    else
                    {
                        state = state.WithAbsoluteStep(nextStepIndex, nextRefResult.Value);
                        if (ctx.ChangeKind == MusicContextChangeKind.SectionStart
                            && state.CursorBeat == RationalBeat.Zero)
                        {
                            baseReferenceA4Hz = nextRefResult.Value;
                        }
                    }
                }
            }
        }

        if (ctx.IsonChange is { } isonChange)
        {
            applyIsonChange(isonChange, ctx.Id, state.CursorBeat);
        }
    }

    private void ProcessMartyriaNode(
        MartyriaNode martyria,
        MusicSection section,
        ScoreInterpretationOptions opts,
        ref double baseReferenceA4Hz,
        ref MusicalInterpretationState state,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        ValidateExtendedMartyriaSign(martyria.NoteSignId, martyria.Id.Value, diagnostics);
        if (martyria.ModeSignId is { } modeSignId)
        {
            ValidateExtendedMartyriaSign(modeSignId, martyria.Id.Value, diagnostics);
        }

        switch (martyria.MusicalRole)
        {
            case MartyriaRole.SectionOpening:
                if (state.CursorBeat == RationalBeat.Zero)
                {
                    if (opts.ScaleProfileOverride is null
                        && ExtendedContextRules.TryGetMartyriaModeScaleProfileId(martyria.ModeSignId, out var modeScaleId)
                        && _scaleRegistry.TryResolve(modeScaleId, useMinimalProfile: false, out var openingScale)
                        && openingScale is not null)
                    {
                        state = state.WithBaseAndActiveScale(openingScale);
                    }

                    if (opts.InitialPitchOverride is null)
                    {
                        if (!ScaleDefinition.TryToAbsoluteStep(martyria.TargetPitch, out var openingStep))
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidPitch,
                                $"Opening martyria '{martyria.Id.Value}' specifies an invalid target pitch '{martyria.TargetPitch.StepName}'.",
                                martyria.Id.Value));
                        }
                        else
                        {
                            var openingRefResult = state.ActiveScale.ResolveEffectiveReferenceA4Hz(
                                martyria.TargetPitch,
                                baseReferenceA4Hz,
                                martyria.Id.Value);
                            if (openingRefResult.IsFailure)
                            {
                                diagnostics.Add(Diagnostic.Warning(
                                    openingRefResult.Error.Code,
                                    openingRefResult.Error.Message,
                                    martyria.Id.Value));
                            }
                            else
                            {
                                state = state.WithAbsoluteStep(openingStep, openingRefResult.Value);
                                baseReferenceA4Hz = openingRefResult.Value;

                                if (section.IsonPolicy.IsEnabled
                                    && section.IsonPolicy.InitialIsonPitch is null
                                    && section.IsonPolicy.AllowImplicitStart
                                    && state.ActiveIsonSourceNodeId is null)
                                {
                                    state = state with { ActiveIsonFrequencyHz = state.CurrentMelodyFrequencyHz };
                                }
                            }
                        }
                    }

                    // Do not emit PLAYBACK_MARTYRIA_MISMATCH at beat 0 (even when overridden by InitialPitchOverride).
                    return;
                }

                // Mid-section SectionOpening must never jump pitch silently.
                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;

            case MartyriaRole.Verification:
            case MartyriaRole.Cadence:
                // Check-only: never alters pitch, scale, reference anchor, or active ison.
                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;

            case MartyriaRole.ScaleReset:
            {
                var resetScale = state.BaseScale;
                if (ExtendedContextRules.TryGetMartyriaModeScaleProfileId(martyria.ModeSignId, out var resetScaleId)
                    && _scaleRegistry.TryResolve(resetScaleId, useMinimalProfile: false, out var resolvedResetScale)
                    && resolvedResetScale is not null)
                {
                    resetScale = resolvedResetScale;
                }

                // Per SEM-ISON (HoldPhysicalFrequency), resetting scale leaves ActiveIsonFrequencyHz untouched.
                // Never silently jump pitch.
                state = state.WithActiveScale(resetScale);
                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;
            }
        }
    }

    private void ValidateExtendedMartyriaSign(
        SignId signId,
        string sourceId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!_catalog.TryGetSign(signId, out var entry) || entry is null)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Unknown martyria sign '{signId.Value}' is not supported in the extended playback profile.",
                sourceId));
            return;
        }

        if (entry.Category != SignCategory.Martyria || entry.Status.Playback == PlaybackSupportStatus.PendingSpec)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Martyria sign '{signId.Value}' is not supported in the extended playback profile ({entry.Status.Playback}).",
                sourceId));
        }
    }

    private static void VerifyMartyriaPitch(
        MartyriaNode martyria,
        MusicalInterpretationState state,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!ScaleDefinition.TryToAbsoluteStep(martyria.TargetPitch, out var expectedStep))
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackInvalidPitch,
                $"Martyria '{martyria.Id.Value}' specifies an invalid target pitch '{martyria.TargetPitch.StepName}'.",
                martyria.Id.Value));
            return;
        }

        if (expectedStep != state.CurrentAbsoluteStep)
        {
            var expectedPitch = ScaleDefinition.FromAbsoluteStep(expectedStep);
            var actualPitch = state.CurrentPitch;
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackMartyriaMismatch,
                $"Martyria '{martyria.Id.Value}' ({martyria.MusicalRole}) expects {expectedPitch.StepName} ({expectedPitch.OctaveOffset}), but compiled state is {actualPitch.StepName} ({actualPitch.OctaveOffset}). Pitch was preserved.",
                martyria.Id.Value));
        }
    }

    private void ReportMartyriaDiagnostics(
        MartyriaNode martyria,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        ReportUnsupportedIfApplicable(martyria.NoteSignId, martyria.Id.Value, diagnostics);

        if (martyria.ModeSignId is { } modeSignId)
        {
            ReportUnsupportedIfApplicable(modeSignId, martyria.Id.Value, diagnostics);
        }
    }

    private void ReportUnsupportedIfApplicable(
        SignId signId,
        string sourceId,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (!_catalog.TryGetSign(signId, out var entry) || entry is null)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Unknown martyria sign '{signId.Value}' is not interpreted in the minimal playback profile.",
                sourceId));
            return;
        }

        if (entry.Status.Playback != PlaybackSupportStatus.NotApplicable)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Martyria sign '{signId.Value}' is not supported in the minimal playback profile ({entry.Status.Playback}).",
                sourceId));
        }
    }

    private void ProcessNeumeCluster(
        NeumeCluster cluster,
        MusicSectionId sectionId,
        bool useMinimalProfile,
        ref MusicalInterpretationState state,
        Action<IsonChange, InlineId, RationalBeat> applyIsonChange,
        List<IndexedEvent> rawEvents,
        ref int insertionOrder,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (useMinimalProfile)
        {
            ProcessMinimalNeumeCluster(
                cluster,
                sectionId,
                ref state,
                applyIsonChange,
                rawEvents,
                ref insertionOrder,
                diagnostics);
            return;
        }

        var beatsDeltaTotal = RationalBeat.Zero;
        long durationDivisor = 1;
        List<FthoraRule>? appliedFthoras = null;
        var accidentalMoriaOffset = 0;
        List<IsonChange>? componentIsonChanges = null;

        foreach (var component in cluster.Components)
        {
            if (!_catalog.TryGetSign(component.SignId, out var compEntry) || compEntry is null)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Unknown component sign '{component.SignId.Value}' cannot be interpreted for playback.",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
            {
                continue;
            }

            if (compEntry.Category == SignCategory.Fthora)
            {
                if (ExtendedContextRules.TryGetFthoraRule(component.SignId, out var fthoraRule) && fthoraRule is not null)
                {
                    appliedFthoras ??= [];
                    appliedFthoras.Add(fthoraRule);
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Fthora sign '{component.SignId.Value}' is pending author evidence and not yet supported for playback.",
                        cluster.Id.Value));
                }

                continue;
            }

            if (compEntry.Category == SignCategory.Accidental)
            {
                if (ExtendedContextRules.TryGetAccidentalRule(component.SignId, out var accRule) && accRule is not null)
                {
                    accidentalMoriaOffset += accRule.MoriaOffset;
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Accidental sign '{component.SignId.Value}' is not supported for playback.",
                        cluster.Id.Value));
                }

                continue;
            }

            if (compEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Component sign '{component.SignId.Value}' is not supported in the extended playback profile ({compEntry.Status.Playback}).",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Category == SignCategory.TimeSign && compEntry.MinimalPlaybackHint is { } timeHint)
            {
                if (timeHint.DurationDivisor is { } div)
                {
                    if (div <= 0)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Time sign '{component.SignId.Value}' specifies a non-positive durationDivisor ({div}).",
                            cluster.Id.Value));
                    }
                    else
                    {
                        durationDivisor = checked(durationDivisor * div);
                    }
                }

                if (timeHint.BeatsDelta is { } beatsDelta)
                {
                    if (!TryConvertBeatsDeltaToRational(beatsDelta, out var deltaBeat))
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Time sign '{component.SignId.Value}' specifies a non-finite beatsDelta.",
                            cluster.Id.Value));
                    }
                    else
                    {
                        beatsDeltaTotal += deltaBeat;
                    }
                }
            }
            else if (compEntry.Category == SignCategory.IsonIndicator
                     && cluster.IsonChange is null
                     && compEntry.MinimalPlaybackHint?.IsonPitch is { } isonPitchName)
            {
                if (string.Equals(isonPitchName, "Stop", StringComparison.OrdinalIgnoreCase))
                {
                    componentIsonChanges ??= [];
                    componentIsonChanges.Add(IsonChange.Stop(component.SignId));
                }
                else if (ScaleDefinition.TryParseStepIndex(isonPitchName, out _))
                {
                    componentIsonChanges ??= [];
                    componentIsonChanges.Add(IsonChange.Set(new PitchDescriptor(isonPitchName), component.SignId));
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Ison component '{component.SignId.Value}' specifies an unrecognized pitch '{isonPitchName}'.",
                        cluster.Id.Value));
                }
            }
        }

        void ApplyClusterIsonChanges(RationalBeat atBeat)
        {
            if (cluster.IsonChange is { } explicitIson)
            {
                applyIsonChange(explicitIson, cluster.Id, atBeat);
            }
            else if (componentIsonChanges is not null)
            {
                for (var idx = 0; idx < componentIsonChanges.Count; idx++)
                {
                    applyIsonChange(componentIsonChanges[idx], cluster.Id, atBeat);
                }
            }
        }

        if (!_catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
        {
            ApplyClusterIsonChanges(state.CursorBeat);
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Unknown base sign '{cluster.BaseSignId.Value}' cannot be interpreted for playback.",
                cluster.Id.Value));
            return;
        }

        if (baseEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
        {
            ApplyClusterIsonChanges(state.CursorBeat);
            return;
        }

        if (baseEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
        {
            ApplyClusterIsonChanges(state.CursorBeat);
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' is not supported in the extended playback profile ({baseEntry.Status.Playback}).",
                cluster.Id.Value));
            return;
        }

        var hint = baseEntry.MinimalPlaybackHint;
        if (hint is null)
        {
            ApplyClusterIsonChanges(state.CursorBeat);
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' is missing minimalPlaybackHint metadata.",
                cluster.Id.Value));
            return;
        }

        ImmutableArray<int> steps;
        if (!hint.StepSequence.IsDefaultOrEmpty)
        {
            steps = hint.StepSequence;
        }
        else if (hint.StepDelta is { } delta)
        {
            steps = [delta];
        }
        else
        {
            ApplyClusterIsonChanges(state.CursorBeat);
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' does not specify a stepDelta or stepSequence.",
                cluster.Id.Value));
            return;
        }

        var baseStepDuration = RationalBeat.One / durationDivisor;
        var accidentalCents = accidentalMoriaOffset * ScaleDefinition.CentsPerMorion;

        if (steps.Length == 1)
        {
            var stepDuration = baseStepDuration + beatsDeltaTotal;
            if (stepDuration <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Computed duration for cluster '{cluster.Id.Value}' was non-positive; clamped to 1 beat.",
                    cluster.Id.Value));
                stepDuration = RationalBeat.One;
            }

            state = state.WithStepDelta(steps[0]);

            // Apply fthora BEFORE explicit ison changes on the same cluster so that an explicit
            // IsonChange.Set computes Hz in the newly active scale and anchor, while keeping any
            // existing active ison held at its prior physical Hz (SEM-ISON).
            if (appliedFthoras is not null)
            {
                ApplyFthoras(ref state, appliedFthoras);
            }

            ApplyClusterIsonChanges(state.CursorBeat);

            if (state.ActiveIsonFrequencyHz.HasValue && state.ActiveIsonSourceNodeId is null)
            {
                state = state with { ActiveIsonSourceNodeId = cluster.Id };
            }

            var frequencyHz = state.GetMelodyFrequencyHz(accidentalCents);
            rawEvents.Add(new IndexedEvent(
                new PerformanceEvent(
                    cluster.Id,
                    0,
                    PerformanceVoice.Melody,
                    state.CursorBeat,
                    stepDuration,
                    frequencyHz,
                    MinimalPlaybackProfile.DefaultMelodyIntensity,
                    sectionId,
                    state.CurrentTempoBpm),
                insertionOrder++));

            state = state.WithCursorBeat(state.CursorBeat + stepDuration);
            return;
        }

        ApplyClusterIsonChanges(state.CursorBeat);

        if (state.ActiveIsonFrequencyHz.HasValue && state.ActiveIsonSourceNodeId is null)
        {
            state = state with { ActiveIsonSourceNodeId = cluster.Id };
        }

        for (var i = 0; i < steps.Length; i++)
        {
            var isLast = i == steps.Length - 1;
            var stepDuration = isLast
                ? baseStepDuration + beatsDeltaTotal
                : baseStepDuration;

            if (stepDuration <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Computed duration for cluster '{cluster.Id.Value}' was non-positive; clamped to 1 beat.",
                    cluster.Id.Value));
                stepDuration = RationalBeat.One;
            }

            state = state.WithStepDelta(steps[i]);

            if (isLast && appliedFthoras is not null)
            {
                ApplyFthoras(ref state, appliedFthoras);
            }

            var extraCents = isLast ? accidentalCents : 0.0;
            var frequencyHz = state.GetMelodyFrequencyHz(extraCents);

            rawEvents.Add(new IndexedEvent(
                new PerformanceEvent(
                    cluster.Id,
                    0,
                    PerformanceVoice.Melody,
                    state.CursorBeat,
                    stepDuration,
                    frequencyHz,
                    MinimalPlaybackProfile.DefaultMelodyIntensity,
                    sectionId,
                    state.CurrentTempoBpm),
                insertionOrder++));

            state = state.WithCursorBeat(state.CursorBeat + stepDuration);
        }
    }

    private void ApplyFthoras(ref MusicalInterpretationState state, List<FthoraRule> fthoras)
    {
        for (var i = 0; i < fthoras.Count; i++)
        {
            var rule = fthoras[i];
            // Capture sounding frequency BEFORE single-cluster accidental cents so accidentals
            // never permanently shift EffectiveReferenceA4Hz.
            var continuousHz = state.CurrentMelodyFrequencyHz;
            var targetScale = _scaleRegistry.TryResolve(rule.TargetScaleProfileId, useMinimalProfile: false, out var resolved)
                && resolved is not null
                ? resolved
                : ScaleProfileRegistry.DiatonicByz72;

            state = state.WithFthoraModulation(targetScale, rule.TargetStepIndex, continuousHz);
        }
    }

    private void ProcessMinimalNeumeCluster(
        NeumeCluster cluster,
        MusicSectionId sectionId,
        ref MusicalInterpretationState state,
        Action<IsonChange, InlineId, RationalBeat> applyIsonChange,
        List<IndexedEvent> rawEvents,
        ref int insertionOrder,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (cluster.IsonChange is { } explicitIsonChange)
        {
            applyIsonChange(explicitIsonChange, cluster.Id, state.CursorBeat);
        }

        var beatsDeltaTotal = RationalBeat.Zero;
        long durationDivisor = 1;

        foreach (var component in cluster.Components)
        {
            if (!_catalog.TryGetSign(component.SignId, out var compEntry) || compEntry is null)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Unknown component sign '{component.SignId.Value}' cannot be interpreted for playback.",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
            {
                continue;
            }

            if (compEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Component sign '{component.SignId.Value}' is not supported in the minimal playback profile ({compEntry.Status.Playback}).",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Category == SignCategory.TimeSign && compEntry.MinimalPlaybackHint is { } timeHint)
            {
                if (timeHint.DurationDivisor is { } div)
                {
                    if (div <= 0)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Time sign '{component.SignId.Value}' specifies a non-positive durationDivisor ({div}).",
                            cluster.Id.Value));
                    }
                    else
                    {
                        durationDivisor = checked(durationDivisor * div);
                    }
                }

                if (timeHint.BeatsDelta is { } beatsDelta)
                {
                    if (!TryConvertBeatsDeltaToRational(beatsDelta, out var deltaBeat))
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Time sign '{component.SignId.Value}' specifies a non-finite beatsDelta.",
                            cluster.Id.Value));
                    }
                    else
                    {
                        beatsDeltaTotal += deltaBeat;
                    }
                }
            }
            else if (compEntry.Category == SignCategory.IsonIndicator
                     && cluster.IsonChange is null
                     && compEntry.MinimalPlaybackHint?.IsonPitch is { } isonPitchName)
            {
                if (string.Equals(isonPitchName, "Stop", StringComparison.OrdinalIgnoreCase))
                {
                    applyIsonChange(IsonChange.Stop(component.SignId), cluster.Id, state.CursorBeat);
                }
                else if (ScaleDefinition.TryParseStepIndex(isonPitchName, out _))
                {
                    applyIsonChange(
                        IsonChange.Set(new PitchDescriptor(isonPitchName), component.SignId),
                        cluster.Id,
                        state.CursorBeat);
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Ison component '{component.SignId.Value}' specifies an unrecognized pitch '{isonPitchName}'.",
                        cluster.Id.Value));
                }
            }
        }

        if (!_catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Unknown base sign '{cluster.BaseSignId.Value}' cannot be interpreted for playback.",
                cluster.Id.Value));
            return;
        }

        if (baseEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
        {
            return;
        }

        if (baseEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' is not supported in the minimal playback profile ({baseEntry.Status.Playback}).",
                cluster.Id.Value));
            return;
        }

        var hint = baseEntry.MinimalPlaybackHint;
        if (hint is null)
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' is missing minimalPlaybackHint metadata.",
                cluster.Id.Value));
            return;
        }

        ImmutableArray<int> steps;
        if (!hint.StepSequence.IsDefaultOrEmpty)
        {
            steps = hint.StepSequence;
        }
        else if (hint.StepDelta is { } delta)
        {
            steps = [delta];
        }
        else
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' does not specify a stepDelta or stepSequence.",
                cluster.Id.Value));
            return;
        }

        if (state.ActiveIsonFrequencyHz.HasValue && state.ActiveIsonSourceNodeId is null)
        {
            state = state with { ActiveIsonSourceNodeId = cluster.Id };
        }

        var baseStepDuration = RationalBeat.One / durationDivisor;
        for (var i = 0; i < steps.Length; i++)
        {
            var stepDuration = i == steps.Length - 1
                ? baseStepDuration + beatsDeltaTotal
                : baseStepDuration;

            if (stepDuration <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Computed duration for cluster '{cluster.Id.Value}' was non-positive; clamped to 1 beat.",
                    cluster.Id.Value));
                stepDuration = RationalBeat.One;
            }

            state = state.WithStepDelta(steps[i]);
            var frequencyHz = state.CurrentMelodyFrequencyHz;

            rawEvents.Add(new IndexedEvent(
                new PerformanceEvent(
                    cluster.Id,
                    0,
                    PerformanceVoice.Melody,
                    state.CursorBeat,
                    stepDuration,
                    frequencyHz,
                    MinimalPlaybackProfile.DefaultMelodyIntensity,
                    sectionId,
                    state.CurrentTempoBpm),
                insertionOrder++));

            state = state.WithCursorBeat(state.CursorBeat + stepDuration);
        }
    }

    private static MusicSection? FindSection(BookDocument document, MusicSectionId sectionId)
    {
        for (var i = 0; i < document.MusicSections.Length; i++)
        {
            if (document.MusicSections[i].Id == sectionId)
            {
                return document.MusicSections[i];
            }
        }

        return null;
    }

    private static bool TryConvertBeatsDeltaToRational(double value, out RationalBeat result)
    {
        if (!double.IsFinite(value))
        {
            result = RationalBeat.Zero;
            return false;
        }

        var roundedInt = Math.Round(value);
        if (Math.Abs(value - roundedInt) <= 1e-9)
        {
            result = new RationalBeat((long)roundedInt, 1);
            return true;
        }

        for (var i = 0; i < CommonRationalDenominators.Length; i++)
        {
            var denom = CommonRationalDenominators[i];
            var scaled = value * denom;
            var roundedNum = Math.Round(scaled);
            if (Math.Abs(scaled - roundedNum) <= 1e-9)
            {
                result = new RationalBeat((long)roundedNum, denom);
                return true;
            }
        }

        result = new RationalBeat((long)Math.Round(value * 1000.0), 1000);
        return true;
    }

    private Result<PerformanceTimeline, Diagnostic> CompileExtended(
        DocumentSnapshot snapshot,
        MusicSection section,
        MusicSectionId sectionId,
        ScoreInterpretationOptions opts,
        PitchDescriptor initialPitch,
        int initialStepIndex,
        ScaleDefinition initialScale,
        double baseReferenceA4Hz,
        double currentTempoBpm,
        ScaleDefinition fallbackScale,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var state = new MusicalInterpretationState(
            baseScale: initialScale,
            activeScale: initialScale,
            currentAbsoluteStep: initialStepIndex,
            effectiveReferenceA4Hz: baseReferenceA4Hz,
            currentTempoBpm: currentTempoBpm,
            cursorBeat: RationalBeat.Zero);

        if (section.IsonPolicy.IsEnabled)
        {
            var initialIsonPitch = section.IsonPolicy.InitialIsonPitch
                ?? (section.IsonPolicy.AllowImplicitStart ? initialPitch : null);

            if (initialIsonPitch is not null)
            {
                if (state.ActiveScale.TryGetFrequencyHz(initialIsonPitch, state.EffectiveReferenceA4Hz, out var isonHz))
                {
                    state = state with
                    {
                        ActiveIsonFrequencyHz = isonHz,
                        ActiveIsonStartBeat = RationalBeat.Zero,
                        ActiveIsonSourceNodeId = null,
                        ActiveIsonTempoBpm = state.CurrentTempoBpm,
                    };
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Initial ison pitch '{initialIsonPitch.StepName}' is not valid in scale profile '{state.ActiveScale.ProfileId}'.",
                        section.Id.Value));
                }
            }
        }

        var openingTempoBpm = state.CurrentTempoBpm;
        var ops = new List<ExtendedTimelineOp>();
        var noteDrafts = new List<MelodyNoteDraft>();
        var hasEmittedNotes = false;

        void RecordIsonChange(IsonChange change, InlineId sourceNodeId)
        {
            if (change.SignId is { } isonSignId)
            {
                if (!_catalog.TryGetSign(isonSignId, out var isonEntry) || isonEntry is null)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Unknown ison sign '{isonSignId.Value}' cannot be interpreted for playback.",
                        sourceNodeId.Value));
                }
                else if (isonEntry.Status.Playback is PlaybackSupportStatus.PlannedS09 or PlaybackSupportStatus.PendingSpec
                    || (isonEntry.Status.Playback is not (PlaybackSupportStatus.MinimalProfile or PlaybackSupportStatus.ExtendedProfile or PlaybackSupportStatus.NotApplicable)
                        && !ExtendedContextRules.TryGetExtendedIsonPitch(isonSignId, out _)))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Ison sign '{isonSignId.Value}' is not supported in the extended playback profile ({isonEntry.Status.Playback}).",
                        sourceNodeId.Value));
                }
            }

            if (change.Kind == IsonChangeKind.Stop)
            {
                ops.Add(ExtendedTimelineOp.IsonStop(sourceNodeId));
                return;
            }

            if (change.Kind == IsonChangeKind.Set)
            {
                if (change.Pitch is null
                    || !state.ActiveScale.TryGetFrequencyHz(change.Pitch, state.EffectiveReferenceA4Hz, out var nextHz))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"IsonChange.Set on '{sourceNodeId.Value}' does not specify a valid pitch.",
                        sourceNodeId.Value));
                    return;
                }

                ops.Add(ExtendedTimelineOp.IsonSet(sourceNodeId, nextHz));
            }
        }

        // Pass 1: Semantic, pitch, scale, martyria, fthora, accidental, and cluster decoding.
        foreach (var block in snapshot.Document.Blocks)
        {
            if (block is not FlowParagraph paragraph)
            {
                continue;
            }

            foreach (var inline in paragraph.Inlines)
            {
                switch (inline)
                {
                    case MusicContextNode ctx when ctx.MusicSectionId == sectionId:
                        ProcessExtendedMusicContextNode(
                            ctx,
                            opts,
                            fallbackScale,
                            hasEmittedNotes,
                            ref baseReferenceA4Hz,
                            ref state,
                            ops,
                            RecordIsonChange,
                            diagnostics);
                        break;

                    case MartyriaNode martyria when martyria.MusicSectionId == sectionId:
                        ProcessExtendedMartyriaNode(
                            martyria,
                            section,
                            opts,
                            hasEmittedNotes,
                            ref baseReferenceA4Hz,
                            ref state,
                            diagnostics);
                        break;

                    case NeumeCluster cluster when cluster.MusicSectionId == sectionId:
                        ProcessExtendedNeumeCluster(
                            cluster,
                            opts.QualityPolicy,
                            ref state,
                            RecordIsonChange,
                            ops,
                            noteDrafts,
                            ref hasEmittedNotes,
                            diagnostics);
                        break;
                }
            }
        }

        // Pass 2: Neighbor-affecting & compound temporal resolution over exact RationalBeats.
        ResolveExtendedTemporalModifiers(noteDrafts, diagnostics);

        // Pass 3: Exact cumulative beat assignment & ison span materialization.
        var rawEvents = new List<IndexedEvent>(noteDrafts.Count + 4);
        var insertionOrder = 0;
        var cursorBeat = RationalBeat.Zero;
        var activeTempoBpm = openingTempoBpm;
        var activeIsonHz = state.ActiveIsonFrequencyHz;
        var activeIsonStartBeat = RationalBeat.Zero;
        InlineId? activeIsonSourceNodeId = null;
        var activeIsonTempoBpm = openingTempoBpm;

        void FlushExtendedIson(RationalBeat endBeat, InlineId? fallbackSourceId)
        {
            if (activeIsonHz is { } hz && endBeat > activeIsonStartBeat)
            {
                var sourceId = activeIsonSourceNodeId ?? fallbackSourceId;
                if (sourceId is { } resolvedSourceId)
                {
                    rawEvents.Add(new IndexedEvent(
                        new PerformanceEvent(
                            resolvedSourceId,
                            0,
                            PerformanceVoice.Ison,
                            activeIsonStartBeat,
                            endBeat - activeIsonStartBeat,
                            hz,
                            MinimalPlaybackProfile.DefaultIsonIntensity,
                            sectionId,
                            activeIsonTempoBpm),
                        insertionOrder++));
                }
            }

            activeIsonStartBeat = endBeat;
        }

        for (var i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            switch (op.Kind)
            {
                case ExtendedOpKind.TempoChange:
                    FlushExtendedIson(cursorBeat, op.SourceNodeId);
                    activeTempoBpm = op.DoubleValue;
                    activeIsonTempoBpm = op.DoubleValue;
                    break;

                case ExtendedOpKind.IsonStop:
                    FlushExtendedIson(cursorBeat, op.SourceNodeId);
                    activeIsonHz = null;
                    activeIsonSourceNodeId = null;
                    activeIsonStartBeat = cursorBeat;
                    break;

                case ExtendedOpKind.IsonSet:
                    var nextHz = op.DoubleValue;
                    if (activeIsonHz is { } currentHz)
                    {
                        if (Math.Abs(currentHz - nextHz) <= FrequencyEpsilonHz)
                        {
                            if (cursorBeat == activeIsonStartBeat)
                            {
                                activeIsonSourceNodeId = op.SourceNodeId;
                            }

                            break;
                        }

                        FlushExtendedIson(cursorBeat, op.SourceNodeId);
                    }

                    activeIsonHz = nextHz;
                    activeIsonStartBeat = cursorBeat;
                    activeIsonSourceNodeId = op.SourceNodeId;
                    activeIsonTempoBpm = activeTempoBpm;
                    break;

                case ExtendedOpKind.MelodyNote:
                    var note = noteDrafts[op.NoteIndex];
                    if (activeIsonHz.HasValue && activeIsonSourceNodeId is null)
                    {
                        activeIsonSourceNodeId = note.SourceNodeId;
                    }

                    rawEvents.Add(new IndexedEvent(
                        new PerformanceEvent(
                            note.SourceNodeId,
                            0,
                            PerformanceVoice.Melody,
                            cursorBeat,
                            note.DurationBeats,
                            note.FrequencyHz,
                            MinimalPlaybackProfile.DefaultMelodyIntensity,
                            sectionId,
                            note.TempoBpm),
                        insertionOrder++));

                    cursorBeat += note.DurationBeats;
                    break;
            }
        }

        if (activeIsonHz.HasValue
            && cursorBeat > activeIsonStartBeat
            && activeIsonSourceNodeId is not null)
        {
            FlushExtendedIson(cursorBeat, activeIsonSourceNodeId);
        }

        rawEvents.Sort(static (a, b) =>
        {
            var beatCmp = a.Event.StartBeat.CompareTo(b.Event.StartBeat);
            if (beatCmp != 0)
            {
                return beatCmp;
            }

            var voiceCmp = a.Event.Voice.CompareTo(b.Event.Voice);
            if (voiceCmp != 0)
            {
                return voiceCmp;
            }

            return a.Order.CompareTo(b.Order);
        });

        var orderedEvents = ImmutableArray.CreateBuilder<PerformanceEvent>(rawEvents.Count);
        for (var i = 0; i < rawEvents.Count; i++)
        {
            orderedEvents.Add(rawEvents[i].Event with { EventIndex = i });
        }

        return Result.Ok(new PerformanceTimeline(
            snapshot.Revision,
            sectionId,
            orderedEvents.MoveToImmutable(),
            diagnostics.ToImmutable()));
    }

    private void ProcessExtendedMusicContextNode(
        MusicContextNode ctx,
        ScoreInterpretationOptions opts,
        ScaleDefinition fallbackScale,
        bool hasEmittedNotes,
        ref double baseReferenceA4Hz,
        ref MusicalInterpretationState state,
        List<ExtendedTimelineOp> ops,
        Action<IsonChange, InlineId> recordIsonChange,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (ctx.VisibleSignId is { } visibleSignId)
        {
            if (!_catalog.TryGetSign(visibleSignId, out var visibleEntry) || visibleEntry is null)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Unknown visible sign '{visibleSignId.Value}' in MusicContextNode '{ctx.Id.Value}'.",
                    ctx.Id.Value));
            }
            else if (visibleEntry.Status.Playback == PlaybackSupportStatus.OrnamentalNoOp)
            {
                if (opts.QualityPolicy != QualityPlaybackPolicy.OrnamentalNoOp)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Ornamental quality sign '{visibleSignId.Value}' is reported as unsupported under QualityPlaybackPolicy.ReportUnsupported.",
                        ctx.Id.Value));
                }
            }
            else if (visibleEntry.Status.Playback is PlaybackSupportStatus.PlannedS09 or PlaybackSupportStatus.PendingSpec or PlaybackSupportStatus.ExtendedProfile)
            {
                var supportedInExtended =
                    (visibleEntry.Category == SignCategory.Martyria && visibleEntry.Status.Playback != PlaybackSupportStatus.PendingSpec)
                    || ExtendedContextRules.TryGetFthoraRule(visibleSignId, out _)
                    || ExtendedContextRules.TryGetAccidentalRule(visibleSignId, out _)
                    || ExtendedContextRules.TryGetExtendedIsonPitch(visibleSignId, out _)
                    || ExtendedTemporalRules.TryGetProlongationRule(visibleSignId, out _)
                    || ExtendedTemporalRules.IsKorona(visibleSignId)
                    || ExtendedTemporalRules.TryGetTemporalModifierRule(visibleSignId, out _)
                    || ExtendedTemporalRules.TryGetExtendedCompoundRule(visibleSignId, out _);

                if (!supportedInExtended)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Visible sign '{visibleSignId.Value}' is not supported in the extended playback profile ({visibleEntry.Status.Playback}).",
                        ctx.Id.Value));
                }
            }
        }

        if (ctx.ScaleProfile is { } nextScaleRef)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && !hasEmittedNotes
                && opts.ScaleProfileOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (_scaleRegistry.TryResolve(nextScaleRef, useMinimalProfile: false, out var nextScale)
                    && nextScale is not null)
                {
                    // Per SEM-ISON (HoldPhysicalFrequency), changing ActiveScale leaves ActiveIsonFrequencyHz untouched.
                    state = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                        && !hasEmittedNotes
                        ? state.WithBaseAndActiveScale(nextScale)
                        : state.WithActiveScale(nextScale);
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackSimplifiedScaleFallback,
                        $"Scale profile '{nextScaleRef.ProfileId}' is not yet modeled; continuing with '{fallbackScale.ProfileId}'.",
                        ctx.Id.Value));
                }
            }
        }

        if (ctx.TempoBpm is { } nextTempo)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && !hasEmittedNotes
                && opts.TempoBpmOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (!double.IsFinite(nextTempo) || nextTempo <= 0.0)
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.DocInvalidTempo,
                        $"MusicContextNode '{ctx.Id.Value}' specifies an invalid TempoBpm.",
                        ctx.Id.Value));
                }
                else if (Math.Abs(nextTempo - state.CurrentTempoBpm) > FrequencyEpsilonHz)
                {
                    ops.Add(ExtendedTimelineOp.TempoChange(ctx.Id, nextTempo));
                    state = state.WithTempo(nextTempo);
                }
            }
        }

        if (ctx.Pitch is { } nextPitch)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && !hasEmittedNotes
                && opts.InitialPitchOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (!ScaleDefinition.TryToAbsoluteStep(nextPitch, out var nextStepIndex))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Pitch '{nextPitch.StepName}' in MusicContextNode '{ctx.Id.Value}' is not valid in scale profile '{state.ActiveScale.ProfileId}'.",
                        ctx.Id.Value));
                }
                else
                {
                    var fallbackRef = ctx.ChangeKind is MusicContextChangeKind.PitchReset or MusicContextChangeKind.SectionStart
                        ? baseReferenceA4Hz
                        : state.EffectiveReferenceA4Hz;

                    var nextRefResult = state.ActiveScale.ResolveEffectiveReferenceA4Hz(
                        nextPitch,
                        fallbackRef,
                        ctx.Id.Value);
                    if (nextRefResult.IsFailure)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            nextRefResult.Error.Code,
                            nextRefResult.Error.Message,
                            ctx.Id.Value));
                    }
                    else
                    {
                        state = state.WithAbsoluteStep(nextStepIndex, nextRefResult.Value);
                        if (ctx.ChangeKind == MusicContextChangeKind.SectionStart && !hasEmittedNotes)
                        {
                            baseReferenceA4Hz = nextRefResult.Value;
                        }
                    }
                }
            }
        }

        if (ctx.IsonChange is { } isonChange)
        {
            recordIsonChange(isonChange, ctx.Id);
        }
    }

    private void ProcessExtendedMartyriaNode(
        MartyriaNode martyria,
        MusicSection section,
        ScoreInterpretationOptions opts,
        bool hasEmittedNotes,
        ref double baseReferenceA4Hz,
        ref MusicalInterpretationState state,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        ValidateExtendedMartyriaSign(martyria.NoteSignId, martyria.Id.Value, diagnostics);
        if (martyria.ModeSignId is { } modeSignId)
        {
            ValidateExtendedMartyriaSign(modeSignId, martyria.Id.Value, diagnostics);
        }

        switch (martyria.MusicalRole)
        {
            case MartyriaRole.SectionOpening:
                if (!hasEmittedNotes)
                {
                    if (opts.ScaleProfileOverride is null
                        && ExtendedContextRules.TryGetMartyriaModeScaleProfileId(martyria.ModeSignId, out var modeScaleId)
                        && _scaleRegistry.TryResolve(modeScaleId, useMinimalProfile: false, out var openingScale)
                        && openingScale is not null)
                    {
                        state = state.WithBaseAndActiveScale(openingScale);
                    }

                    if (opts.InitialPitchOverride is null)
                    {
                        if (!ScaleDefinition.TryToAbsoluteStep(martyria.TargetPitch, out var openingStep))
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidPitch,
                                $"Opening martyria '{martyria.Id.Value}' specifies an invalid target pitch '{martyria.TargetPitch.StepName}'.",
                                martyria.Id.Value));
                        }
                        else
                        {
                            var openingRefResult = state.ActiveScale.ResolveEffectiveReferenceA4Hz(
                                martyria.TargetPitch,
                                baseReferenceA4Hz,
                                martyria.Id.Value);
                            if (openingRefResult.IsFailure)
                            {
                                diagnostics.Add(Diagnostic.Warning(
                                    openingRefResult.Error.Code,
                                    openingRefResult.Error.Message,
                                    martyria.Id.Value));
                            }
                            else
                            {
                                state = state.WithAbsoluteStep(openingStep, openingRefResult.Value);
                                baseReferenceA4Hz = openingRefResult.Value;

                                if (section.IsonPolicy.IsEnabled
                                    && section.IsonPolicy.InitialIsonPitch is null
                                    && section.IsonPolicy.AllowImplicitStart
                                    && state.ActiveIsonSourceNodeId is null)
                                {
                                    state = state with { ActiveIsonFrequencyHz = state.CurrentMelodyFrequencyHz };
                                }
                            }
                        }
                    }

                    return;
                }

                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;

            case MartyriaRole.Verification:
            case MartyriaRole.Cadence:
                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;

            case MartyriaRole.ScaleReset:
            {
                var resetScale = state.BaseScale;
                if (ExtendedContextRules.TryGetMartyriaModeScaleProfileId(martyria.ModeSignId, out var resetScaleId)
                    && _scaleRegistry.TryResolve(resetScaleId, useMinimalProfile: false, out var resolvedResetScale)
                    && resolvedResetScale is not null)
                {
                    resetScale = resolvedResetScale;
                }

                state = state.WithActiveScale(resetScale);
                VerifyMartyriaPitch(martyria, state, diagnostics);
                return;
            }
        }
    }

    private void ProcessExtendedNeumeCluster(
        NeumeCluster cluster,
        QualityPlaybackPolicy qualityPolicy,
        ref MusicalInterpretationState state,
        Action<IsonChange, InlineId> recordIsonChange,
        List<ExtendedTimelineOp> ops,
        List<MelodyNoteDraft> noteDrafts,
        ref bool hasEmittedNotes,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var prolongationBeats = RationalBeat.Zero;
        long durationDivisor = 1;
        var temporalModifier = TemporalModifierKind.None;
        List<FthoraRule>? appliedFthoras = null;
        var accidentalMoriaOffset = 0;
        List<IsonChange>? componentIsonChanges = null;

        foreach (var component in cluster.Components)
        {
            if (!_catalog.TryGetSign(component.SignId, out var compEntry) || compEntry is null)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Unknown component sign '{component.SignId.Value}' cannot be interpreted for playback.",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
            {
                continue;
            }

            if (compEntry.Category == SignCategory.Fthora)
            {
                if (ExtendedContextRules.TryGetFthoraRule(component.SignId, out var fthoraRule) && fthoraRule is not null)
                {
                    appliedFthoras ??= [];
                    appliedFthoras.Add(fthoraRule);
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Fthora sign '{component.SignId.Value}' is pending author evidence and not yet supported for playback.",
                        cluster.Id.Value));
                }

                continue;
            }

            if (compEntry.Category == SignCategory.Accidental)
            {
                if (ExtendedContextRules.TryGetAccidentalRule(component.SignId, out var accRule) && accRule is not null)
                {
                    accidentalMoriaOffset += accRule.MoriaOffset;
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Accidental sign '{component.SignId.Value}' is not supported for playback.",
                        cluster.Id.Value));
                }

                continue;
            }

            if (compEntry.Category == SignCategory.TimeSign)
            {
                if (ExtendedTemporalRules.TryGetProlongationRule(component.SignId, out var prolRule) && prolRule is not null)
                {
                    prolongationBeats += new RationalBeat(prolRule.AddedBeats, 1);
                    continue;
                }

                if (ExtendedTemporalRules.IsKorona(component.SignId))
                {
                    if (component.AddedBeats is { } explicitBeats)
                    {
                        if (explicitBeats < KoronaSemantics.MinimumAddedBeats)
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidDuration,
                                $"Korona component '{component.SignId.Value}' on cluster '{cluster.Id.Value}' specifies invalid addedBeats ({explicitBeats}); defaulting to {KoronaSemantics.DefaultAddedBeats}.",
                                cluster.Id.Value));
                            prolongationBeats += new RationalBeat(KoronaSemantics.DefaultAddedBeats, 1);
                        }
                        else
                        {
                            prolongationBeats += new RationalBeat(explicitBeats, 1);
                        }
                    }
                    else
                    {
                        prolongationBeats += new RationalBeat(KoronaSemantics.DefaultAddedBeats, 1);
                    }

                    continue;
                }

                if (ExtendedTemporalRules.TryGetTemporalModifierRule(component.SignId, out var modRule) && modRule is not null)
                {
                    if (temporalModifier != TemporalModifierKind.None)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Conflicting temporal modifier '{component.SignId.Value}' on cluster '{cluster.Id.Value}'; keeping '{temporalModifier}'.",
                            cluster.Id.Value));
                    }
                    else
                    {
                        temporalModifier = modRule.Kind;
                    }

                    continue;
                }

                if (ExtendedTemporalRules.IsPendingTemporalSign(component.SignId))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Time sign '{component.SignId.Value}' is pending author evidence and not yet supported for playback.",
                        cluster.Id.Value));
                    continue;
                }

                if (compEntry.Status.Playback == PlaybackSupportStatus.MinimalProfile
                    && compEntry.MinimalPlaybackHint is { } timeHint)
                {
                    if (timeHint.DurationDivisor is { } div)
                    {
                        if (div <= 0)
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidDuration,
                                $"Time sign '{component.SignId.Value}' specifies a non-positive durationDivisor ({div}).",
                                cluster.Id.Value));
                        }
                        else
                        {
                            durationDivisor = checked(durationDivisor * div);
                        }
                    }

                    if (timeHint.BeatsDelta is { } beatsDelta)
                    {
                        if (!TryConvertBeatsDeltaToRational(beatsDelta, out var deltaBeat))
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidDuration,
                                $"Time sign '{component.SignId.Value}' specifies a non-finite beatsDelta.",
                                cluster.Id.Value));
                        }
                        else
                        {
                            prolongationBeats += deltaBeat;
                        }
                    }

                    continue;
                }

                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Time sign '{component.SignId.Value}' is not supported in the extended playback profile ({compEntry.Status.Playback}).",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Category == SignCategory.TempoSign
                || ExtendedTemporalRules.IsPendingTemporalSign(component.SignId))
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Tempo sign '{component.SignId.Value}' is pending author evidence and not yet supported for playback.",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Category == SignCategory.QualitySign)
            {
                if (ExtendedContextRules.IsApprovedQualitySign(component.SignId))
                {
                    if (qualityPolicy == QualityPlaybackPolicy.ReportUnsupported)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackUnsupportedSign,
                            $"Quality sign '{component.SignId.Value}' is reported as unsupported under QualityPlaybackPolicy.ReportUnsupported.",
                            cluster.Id.Value));
                    }
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackUnsupportedSign,
                        $"Quality sign '{component.SignId.Value}' is not supported in the extended playback profile ({compEntry.Status.Playback}).",
                        cluster.Id.Value));
                }

                continue;
            }

            if (compEntry.Category == SignCategory.IsonIndicator)
            {
                if (ExtendedContextRules.TryGetExtendedIsonPitch(component.SignId, out var extIsonPitch)
                    && extIsonPitch is not null)
                {
                    if (cluster.IsonChange is null)
                    {
                        componentIsonChanges ??= [];
                        componentIsonChanges.Add(IsonChange.Set(extIsonPitch, component.SignId));
                    }

                    continue;
                }

                if (compEntry.Status.Playback == PlaybackSupportStatus.MinimalProfile
                    && compEntry.MinimalPlaybackHint?.IsonPitch is { } isonPitchName)
                {
                    if (cluster.IsonChange is null)
                    {
                        if (string.Equals(isonPitchName, "Stop", StringComparison.OrdinalIgnoreCase))
                        {
                            componentIsonChanges ??= [];
                            componentIsonChanges.Add(IsonChange.Stop(component.SignId));
                        }
                        else if (ScaleDefinition.TryParseStepIndex(isonPitchName, out _))
                        {
                            componentIsonChanges ??= [];
                            componentIsonChanges.Add(IsonChange.Set(new PitchDescriptor(isonPitchName), component.SignId));
                        }
                        else
                        {
                            diagnostics.Add(Diagnostic.Warning(
                                DiagnosticCodes.PlaybackInvalidPitch,
                                $"Ison component '{component.SignId.Value}' specifies an unrecognized pitch '{isonPitchName}'.",
                                cluster.Id.Value));
                        }
                    }

                    continue;
                }

                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Ison component '{component.SignId.Value}' is not supported in the extended playback profile ({compEntry.Status.Playback}).",
                    cluster.Id.Value));
                continue;
            }

            if (compEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Component sign '{component.SignId.Value}' is not supported in the extended playback profile ({compEntry.Status.Playback}).",
                    cluster.Id.Value));
                continue;
            }
        }

        void RecordClusterIsonChanges()
        {
            if (cluster.IsonChange is { } explicitIson)
            {
                recordIsonChange(explicitIson, cluster.Id);
            }
            else if (componentIsonChanges is not null)
            {
                for (var idx = 0; idx < componentIsonChanges.Count; idx++)
                {
                    recordIsonChange(componentIsonChanges[idx], cluster.Id);
                }
            }
        }

        if (!_catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
        {
            RecordClusterIsonChanges();
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Unknown base sign '{cluster.BaseSignId.Value}' cannot be interpreted for playback.",
                cluster.Id.Value));
            return;
        }

        if (baseEntry.Status.Playback == PlaybackSupportStatus.NotApplicable)
        {
            RecordClusterIsonChanges();
            return;
        }

        if (ExtendedTemporalRules.IsPendingCompoundSign(cluster.BaseSignId)
            || ExtendedTemporalRules.IsPendingTemporalSign(cluster.BaseSignId))
        {
            RecordClusterIsonChanges();
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackUnsupportedSign,
                $"Base sign '{cluster.BaseSignId.Value}' is pending author evidence and not yet supported for playback.",
                cluster.Id.Value));
            return;
        }

        ImmutableArray<int> steps;
        if (ExtendedTemporalRules.TryGetExtendedCompoundRule(cluster.BaseSignId, out var compoundRule)
            && compoundRule is not null)
        {
            steps = compoundRule.StepSequence;
        }
        else
        {
            if (baseEntry.Status.Playback != PlaybackSupportStatus.MinimalProfile)
            {
                RecordClusterIsonChanges();
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Base sign '{cluster.BaseSignId.Value}' is not supported in the extended playback profile ({baseEntry.Status.Playback}).",
                    cluster.Id.Value));
                return;
            }

            var hint = baseEntry.MinimalPlaybackHint;
            if (hint is null)
            {
                RecordClusterIsonChanges();
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Base sign '{cluster.BaseSignId.Value}' is missing minimalPlaybackHint metadata.",
                    cluster.Id.Value));
                return;
            }

            if (!hint.StepSequence.IsDefaultOrEmpty)
            {
                steps = hint.StepSequence;
            }
            else if (hint.StepDelta is { } delta)
            {
                steps = [delta];
            }
            else
            {
                RecordClusterIsonChanges();
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Base sign '{cluster.BaseSignId.Value}' does not specify a stepDelta or stepSequence.",
                    cluster.Id.Value));
                return;
            }
        }

        var baseStepDuration = RationalBeat.One / durationDivisor;
        var accidentalCents = accidentalMoriaOffset * ScaleDefinition.CentsPerMorion;

        if (steps.Length == 1)
        {
            var stepDuration = baseStepDuration + prolongationBeats;
            if (stepDuration <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Computed duration for cluster '{cluster.Id.Value}' was non-positive; clamped to 1 beat.",
                    cluster.Id.Value));
                stepDuration = RationalBeat.One;
            }

            state = state.WithStepDelta(steps[0]);

            // Apply fthora BEFORE explicit ison changes on the same cluster so that an explicit
            // IsonChange.Set computes Hz in the newly active scale and anchor, while keeping any
            // existing active ison held at its prior physical Hz (SEM-ISON).
            if (appliedFthoras is not null)
            {
                ApplyFthoras(ref state, appliedFthoras);
            }

            RecordClusterIsonChanges();

            var frequencyHz = state.GetMelodyFrequencyHz(accidentalCents);
            var noteIndex = noteDrafts.Count;
            noteDrafts.Add(new MelodyNoteDraft(
                cluster.Id,
                frequencyHz,
                state.CurrentTempoBpm,
                stepDuration,
                prolongationBeats,
                temporalModifier));
            ops.Add(ExtendedTimelineOp.MelodyNote(noteIndex));
            hasEmittedNotes = true;
            return;
        }

        RecordClusterIsonChanges();

        for (var i = 0; i < steps.Length; i++)
        {
            var isFirst = i == 0;
            var isLast = i == steps.Length - 1;
            var isOligonKentemataHypsiliWithGorgon =
                cluster.BaseSignId == new SignId("neume.oligon_kentemata_hypsili")
                && temporalModifier == TemporalModifierKind.Gorgon
                && steps.Length == 2;
            var noteBaseDuration = isOligonKentemataHypsiliWithGorgon
                ? new RationalBeat(1, 2)
                : baseStepDuration;
            var noteProlongation = isLast ? prolongationBeats : RationalBeat.Zero;
            var noteModifier = isFirst && !isOligonKentemataHypsiliWithGorgon
                ? temporalModifier
                : TemporalModifierKind.None;
            var stepDuration = noteBaseDuration + noteProlongation;

            if (stepDuration <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Computed duration for cluster '{cluster.Id.Value}' was non-positive; clamped to 1 beat.",
                    cluster.Id.Value));
                stepDuration = RationalBeat.One;
            }

            state = state.WithStepDelta(steps[i]);

            if (isLast && appliedFthoras is not null)
            {
                ApplyFthoras(ref state, appliedFthoras);
            }

            var extraCents = isLast ? accidentalCents : 0.0;
            var frequencyHz = state.GetMelodyFrequencyHz(extraCents);
            var noteIndex = noteDrafts.Count;
            noteDrafts.Add(new MelodyNoteDraft(
                cluster.Id,
                frequencyHz,
                state.CurrentTempoBpm,
                stepDuration,
                noteProlongation,
                noteModifier));
            ops.Add(ExtendedTimelineOp.MelodyNote(noteIndex));
            hasEmittedNotes = true;
        }
    }

    private static void ResolveExtendedTemporalModifiers(
        List<MelodyNoteDraft> noteDrafts,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        var oneHalf = new RationalBeat(1, 2);
        var oneThird = new RationalBeat(1, 3);
        var twoThirds = new RationalBeat(2, 3);
        var oneQuarter = new RationalBeat(1, 4);
        var threeQuarters = new RationalBeat(3, 4);
        var twoBeats = new RationalBeat(2, 1);

        for (var i = 0; i < noteDrafts.Count; i++)
        {
            var draft = noteDrafts[i];
            switch (draft.TemporalModifier)
            {
                case TemporalModifierKind.None:
                    break;

                case TemporalModifierKind.Gorgon:
                    if (i == 0 || noteDrafts[i - 1].DurationBeats <= oneHalf)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Gorgon on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 1/2 beat.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= oneHalf;
                    draft.DurationBeats = oneHalf + draft.ProlongationBeats;
                    break;

                case TemporalModifierKind.Digorgon:
                    if (i == 0 || i + 1 >= noteDrafts.Count || noteDrafts[i - 1].DurationBeats <= twoThirds)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Digorgon on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 2/3 beat and a following note.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= twoThirds;
                    draft.DurationBeats = oneThird + draft.ProlongationBeats;
                    noteDrafts[i + 1].DurationBeats = oneThird + noteDrafts[i + 1].ProlongationBeats;
                    break;

                case TemporalModifierKind.Trigorgon:
                    if (i == 0 || i + 2 >= noteDrafts.Count || noteDrafts[i - 1].DurationBeats <= threeQuarters)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Trigorgon on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 3/4 beat and two following notes.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= threeQuarters;
                    draft.DurationBeats = oneQuarter + draft.ProlongationBeats;
                    noteDrafts[i + 1].DurationBeats = oneQuarter + noteDrafts[i + 1].ProlongationBeats;
                    noteDrafts[i + 2].DurationBeats = oneQuarter + noteDrafts[i + 2].ProlongationBeats;
                    break;

                case TemporalModifierKind.GorgonDottedLeft:
                    if (i == 0 || noteDrafts[i - 1].DurationBeats <= oneQuarter)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Dotted gorgon (left) on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 1/4 beat.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= oneQuarter;
                    draft.DurationBeats = oneQuarter + draft.ProlongationBeats;
                    break;

                case TemporalModifierKind.DigorgonDotted:
                    if (i == 0 || i + 1 >= noteDrafts.Count || noteDrafts[i - 1].DurationBeats <= oneHalf)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Dotted digorgon on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 1/2 beat and a following note.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= oneHalf;
                    draft.DurationBeats = oneQuarter + draft.ProlongationBeats;
                    noteDrafts[i + 1].DurationBeats = oneQuarter + noteDrafts[i + 1].ProlongationBeats;
                    break;

                case TemporalModifierKind.Argon:
                    if (i == 0 || i + 1 >= noteDrafts.Count || noteDrafts[i - 1].DurationBeats <= oneHalf)
                    {
                        diagnostics.Add(Diagnostic.Warning(
                            DiagnosticCodes.PlaybackInvalidDuration,
                            $"Argon on cluster '{draft.SourceNodeId.Value}' requires a preceding note longer than 1/2 beat and a following note.",
                            draft.SourceNodeId.Value));
                        break;
                    }

                    noteDrafts[i - 1].DurationBeats -= oneHalf;
                    draft.DurationBeats = oneHalf + draft.ProlongationBeats;
                    noteDrafts[i + 1].DurationBeats = twoBeats + noteDrafts[i + 1].ProlongationBeats;
                    break;
            }
        }

        // Post-pass invariant guard: every emitted melody event must have strictly positive duration.
        for (var i = 0; i < noteDrafts.Count; i++)
        {
            if (noteDrafts[i].DurationBeats <= RationalBeat.Zero)
            {
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackInvalidDuration,
                    $"Resolved duration for cluster '{noteDrafts[i].SourceNodeId.Value}' was non-positive; clamped to 1 beat.",
                    noteDrafts[i].SourceNodeId.Value));
                noteDrafts[i].DurationBeats = RationalBeat.One;
            }
        }
    }

    private enum ExtendedOpKind
    {
        TempoChange = 0,
        IsonSet = 1,
        IsonStop = 2,
        MelodyNote = 3,
    }

    private readonly record struct ExtendedTimelineOp(
        ExtendedOpKind Kind,
        InlineId SourceNodeId,
        double DoubleValue,
        int NoteIndex)
    {
        public static ExtendedTimelineOp TempoChange(InlineId sourceNodeId, double nextTempoBpm)
            => new(ExtendedOpKind.TempoChange, sourceNodeId, nextTempoBpm, -1);

        public static ExtendedTimelineOp IsonSet(InlineId sourceNodeId, double frequencyHz)
            => new(ExtendedOpKind.IsonSet, sourceNodeId, frequencyHz, -1);

        public static ExtendedTimelineOp IsonStop(InlineId sourceNodeId)
            => new(ExtendedOpKind.IsonStop, sourceNodeId, 0.0, -1);

        public static ExtendedTimelineOp MelodyNote(int noteIndex)
            => new(ExtendedOpKind.MelodyNote, default, 0.0, noteIndex);
    }

    private sealed class MelodyNoteDraft
    {
        public MelodyNoteDraft(
            InlineId sourceNodeId,
            double frequencyHz,
            double tempoBpm,
            RationalBeat durationBeats,
            RationalBeat prolongationBeats,
            TemporalModifierKind temporalModifier)
        {
            SourceNodeId = sourceNodeId;
            FrequencyHz = frequencyHz;
            TempoBpm = tempoBpm;
            DurationBeats = durationBeats;
            ProlongationBeats = prolongationBeats;
            TemporalModifier = temporalModifier;
        }

        public InlineId SourceNodeId { get; }

        public double FrequencyHz { get; }

        public double TempoBpm { get; }

        public RationalBeat DurationBeats { get; set; }

        public RationalBeat ProlongationBeats { get; }

        public TemporalModifierKind TemporalModifier { get; }
    }

    private readonly record struct IndexedEvent(PerformanceEvent Event, int Order);
}
