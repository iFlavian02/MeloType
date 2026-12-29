using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Interpretation;

/// <summary>
/// Compiles a single <see cref="MusicSection"/> from an immutable <see cref="DocumentSnapshot"/>
/// into a revision-bound <see cref="PerformanceTimeline"/> using the simplified minimal profile.
/// </summary>
public sealed class MinimalScoreInterpreter : IScoreInterpreter
{
    private const double FrequencyEpsilonHz = 1e-9;

    private static readonly long[] CommonRationalDenominators = [2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64];

    private readonly NotationCatalog _catalog;

    public MinimalScoreInterpreter(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
    }

    public Result<PerformanceTimeline, Diagnostic> Compile(
        DocumentSnapshot snapshot,
        MusicSectionId sectionId,
        ScoreInterpretationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var opts = options ?? new ScoreInterpretationOptions();
        if (!opts.UseMinimalProfile)
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackUnsupportedProfile,
                "Only the simplified minimal playback profile is supported in S08.1.",
                sectionId.Value);
        }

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
        if (!MinimalPlaybackProfile.TryToAbsoluteStep(initialPitch, out var currentStepIndex))
        {
            return Result.Fail<PerformanceTimeline>(
                DiagnosticCodes.PlaybackInvalidPitch,
                $"Initial pitch '{initialPitch.StepName}' is not recognized by the simplified minimal profile.",
                sectionId.Value);
        }

        var refA4Result = MinimalPlaybackProfile.ResolveEffectiveReferenceA4Hz(
            initialPitch,
            opts.ReferenceA4Hz,
            sectionId.Value);
        if (refA4Result.IsFailure)
        {
            return Result.Fail<PerformanceTimeline>(refA4Result.Error);
        }

        var effectiveReferenceA4Hz = refA4Result.Value;
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (!MinimalPlaybackProfile.IsSupportedScaleProfile(section.ScaleProfile))
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackSimplifiedScaleFallback,
                $"Scale profile '{section.ScaleProfile.ProfileId}' is not yet modeled; falling back to '{MinimalPlaybackProfile.ProfileId}'.",
                section.Id.Value));
        }

        var cursorBeat = RationalBeat.Zero;
        var rawEvents = new List<IndexedEvent>();
        var insertionOrder = 0;

        double? activeIsonFrequencyHz = null;
        var activeIsonStartBeat = RationalBeat.Zero;
        InlineId? activeIsonSourceNodeId = null;
        var activeIsonTempoBpm = currentTempoBpm;

        if (section.IsonPolicy.IsEnabled)
        {
            var initialIsonPitch = section.IsonPolicy.InitialIsonPitch
                ?? (section.IsonPolicy.AllowImplicitStart ? initialPitch : null);

            if (initialIsonPitch is not null)
            {
                if (MinimalPlaybackProfile.TryGetFrequencyHz(initialIsonPitch, effectiveReferenceA4Hz, out var isonHz))
                {
                    activeIsonFrequencyHz = isonHz;
                    activeIsonStartBeat = RationalBeat.Zero;
                    activeIsonSourceNodeId = null;
                    activeIsonTempoBpm = currentTempoBpm;
                }
                else
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Initial ison pitch '{initialIsonPitch.StepName}' is not valid in the simplified minimal profile.",
                        section.Id.Value));
                }
            }
        }

        void FlushActiveIson(RationalBeat endBeat, InlineId? fallbackSourceId)
        {
            if (activeIsonFrequencyHz is { } hz && endBeat > activeIsonStartBeat)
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
                activeIsonFrequencyHz = null;
                activeIsonSourceNodeId = null;
                activeIsonStartBeat = atBeat;
                return;
            }

            if (change.Kind == IsonChangeKind.Set)
            {
                if (change.Pitch is null || !MinimalPlaybackProfile.TryGetFrequencyHz(change.Pitch, effectiveReferenceA4Hz, out var nextHz))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"IsonChange.Set on '{sourceNodeId.Value}' does not specify a valid pitch.",
                        sourceNodeId.Value));
                    return;
                }

                if (activeIsonFrequencyHz is { } currentHz)
                {
                    if (Math.Abs(currentHz - nextHz) <= FrequencyEpsilonHz)
                    {
                        if (atBeat == activeIsonStartBeat)
                        {
                            activeIsonSourceNodeId = sourceNodeId;
                        }

                        return;
                    }

                    FlushActiveIson(atBeat, sourceNodeId);
                }

                activeIsonFrequencyHz = nextHz;
                activeIsonStartBeat = atBeat;
                activeIsonSourceNodeId = sourceNodeId;
                activeIsonTempoBpm = currentTempoBpm;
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
                            ref cursorBeat,
                            ref currentTempoBpm,
                            ref currentStepIndex,
                            ref effectiveReferenceA4Hz,
                            ref activeIsonTempoBpm,
                            FlushActiveIson,
                            ApplyIsonChange,
                            diagnostics);
                        break;

                    case MartyriaNode martyria when martyria.MusicSectionId == sectionId:
                        ReportMartyriaDiagnostics(martyria, diagnostics);
                        break;

                    case NeumeCluster cluster when cluster.MusicSectionId == sectionId:
                        ProcessNeumeCluster(
                            cluster,
                            sectionId,
                            ref cursorBeat,
                            currentTempoBpm,
                            ref currentStepIndex,
                            effectiveReferenceA4Hz,
                            ref activeIsonFrequencyHz,
                            ref activeIsonSourceNodeId,
                            ApplyIsonChange,
                            rawEvents,
                            ref insertionOrder,
                            diagnostics);
                        break;
                }
            }
        }

        if (activeIsonFrequencyHz.HasValue && cursorBeat > activeIsonStartBeat && activeIsonSourceNodeId is not null)
        {
            FlushActiveIson(cursorBeat, activeIsonSourceNodeId);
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
        ref RationalBeat cursorBeat,
        ref double currentTempoBpm,
        ref int currentStepIndex,
        ref double effectiveReferenceA4Hz,
        ref double activeIsonTempoBpm,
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
                diagnostics.Add(Diagnostic.Warning(
                    DiagnosticCodes.PlaybackUnsupportedSign,
                    $"Visible sign '{visibleSignId.Value}' is not supported in the minimal playback profile ({visibleEntry.Status.Playback}).",
                    ctx.Id.Value));
            }
        }

        if (ctx.ScaleProfile is { } scaleProfile && !MinimalPlaybackProfile.IsSupportedScaleProfile(scaleProfile))
        {
            diagnostics.Add(Diagnostic.Warning(
                DiagnosticCodes.PlaybackSimplifiedScaleFallback,
                $"Scale profile '{scaleProfile.ProfileId}' is not yet modeled; continuing with '{MinimalPlaybackProfile.ProfileId}'.",
                ctx.Id.Value));
        }

        if (ctx.TempoBpm is { } nextTempo)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && cursorBeat == RationalBeat.Zero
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
                else if (Math.Abs(nextTempo - currentTempoBpm) > FrequencyEpsilonHz)
                {
                    flushActiveIson(cursorBeat, ctx.Id);
                    currentTempoBpm = nextTempo;
                    activeIsonTempoBpm = nextTempo;
                }
            }
        }

        if (ctx.Pitch is { } nextPitch)
        {
            var isOverriddenSectionStart = ctx.ChangeKind == MusicContextChangeKind.SectionStart
                && cursorBeat == RationalBeat.Zero
                && opts.InitialPitchOverride is not null;

            if (!isOverriddenSectionStart)
            {
                if (!MinimalPlaybackProfile.TryToAbsoluteStep(nextPitch, out var nextStepIndex))
                {
                    diagnostics.Add(Diagnostic.Warning(
                        DiagnosticCodes.PlaybackInvalidPitch,
                        $"Pitch '{nextPitch.StepName}' in MusicContextNode '{ctx.Id.Value}' is not valid in the simplified minimal profile.",
                        ctx.Id.Value));
                }
                else
                {
                    var nextRefResult = MinimalPlaybackProfile.ResolveEffectiveReferenceA4Hz(
                        nextPitch,
                        effectiveReferenceA4Hz,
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
                        currentStepIndex = nextStepIndex;
                        effectiveReferenceA4Hz = nextRefResult.Value;
                    }
                }
            }
        }

        if (ctx.IsonChange is { } isonChange)
        {
            applyIsonChange(isonChange, ctx.Id, cursorBeat);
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
        ref RationalBeat cursorBeat,
        double currentTempoBpm,
        ref int currentStepIndex,
        double effectiveReferenceA4Hz,
        ref double? activeIsonFrequencyHz,
        ref InlineId? activeIsonSourceNodeId,
        Action<IsonChange, InlineId, RationalBeat> applyIsonChange,
        List<IndexedEvent> rawEvents,
        ref int insertionOrder,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (cluster.IsonChange is { } explicitIsonChange)
        {
            applyIsonChange(explicitIsonChange, cluster.Id, cursorBeat);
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
                    applyIsonChange(IsonChange.Stop(component.SignId), cluster.Id, cursorBeat);
                }
                else if (MinimalPlaybackProfile.TryParseStepIndex(isonPitchName, out _))
                {
                    applyIsonChange(
                        IsonChange.Set(new PitchDescriptor(isonPitchName), component.SignId),
                        cluster.Id,
                        cursorBeat);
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

        if (activeIsonFrequencyHz.HasValue && activeIsonSourceNodeId is null)
        {
            activeIsonSourceNodeId = cluster.Id;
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

            currentStepIndex = checked(currentStepIndex + steps[i]);
            var frequencyHz = MinimalPlaybackProfile.GetFrequencyHz(currentStepIndex, effectiveReferenceA4Hz);

            rawEvents.Add(new IndexedEvent(
                new PerformanceEvent(
                    cluster.Id,
                    0,
                    PerformanceVoice.Melody,
                    cursorBeat,
                    stepDuration,
                    frequencyHz,
                    MinimalPlaybackProfile.DefaultMelodyIntensity,
                    sectionId,
                    currentTempoBpm),
                insertionOrder++));

            cursorBeat += stepDuration;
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

    private readonly record struct IndexedEvent(PerformanceEvent Event, int Order);
}
