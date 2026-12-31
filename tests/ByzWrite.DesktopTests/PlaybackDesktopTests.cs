using System.Buffers.Binary;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.Controls;
using ByzWrite.Desktop.Services;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using ByzWrite.Playback.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class PlaybackDesktopTests
{
    [AvaloniaFact]
    public async Task Playback_follows_sample_clock_across_delayed_ui_dispatch_pause_resume_and_stop()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        var surface = window.FindControl<EditorSurfaceControl>("EditorSurface");
        Assert.NotNull(surface);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            var c1 = InsertCluster(session, "neume.oligon");
            var c2 = InsertCluster(session, "neume.petaste");
            var c3 = InsertCluster(session, "neume.ison");

            // Let background paged layout finish before testing delayed UI dispatch coalescing.
            if (vm.ActivePagedLayoutCoordinator is not null)
            {
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync();
            }

            // At 60 BPM, 1 beat = 1.0 s = 48,000 frames.
            vm.PlaybackTempoBpm = 60;
            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Pa");

            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.True(vm.IsPlaybackPlaying);
            Assert.True(vm.CanPausePlayback);
            Assert.True(vm.CanStopPlayback);
            Assert.False(vm.CanPlayOrResumePlayback);
            Assert.Equal(c1, vm.PlaybackHighlightNodeId);
            Assert.Equal(c1, surface.PlaybackHighlightNodeId);
            Assert.NotNull(surface.PlaybackHighlightRectDip);
            Assert.Equal(0, vm.PlaybackSamplePosition);

            // Delay UI dispatch while the sample clock advances past c1 into c2.
            uiDispatcher.IsDelayed = true;
            var coordinator = vm.ActivePlaybackCoordinator!;

            fakeOutput.PumpFrames(24000);
            coordinator.RequestClockSync();
            fakeOutput.PumpFrames(30000); // Total = 54,000 frames -> inside c2 (beat 1..2)
            coordinator.RequestClockSync();
            coordinator.RequestClockSync();

            // Coalesced to a single pending UI dispatch while delayed.
            Assert.Equal(1, uiDispatcher.PendingCount);
            Assert.Equal(c1, vm.PlaybackHighlightNodeId);

            // Flushing reads the LIVE sample clock position (54,000), not stale timer ticks.
            uiDispatcher.Flush();
            Assert.Equal(54000, vm.PlaybackSamplePosition);
            Assert.Equal(c2, vm.PlaybackHighlightNodeId);
            Assert.Equal(c2, surface.PlaybackHighlightNodeId);
            var rectOnC2 = surface.PlaybackHighlightRectDip;
            Assert.NotNull(rectOnC2);

            // Advance further into c3 while delayed, then flush.
            fakeOutput.PumpFrames(48000); // Total = 102,000 frames -> inside c3 (beat 2..3)
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            Assert.Equal(102000, vm.PlaybackSamplePosition);
            Assert.Equal(c3, vm.PlaybackHighlightNodeId);
            Assert.Equal(c3, surface.PlaybackHighlightNodeId);
            Assert.NotEqual(rectOnC2, surface.PlaybackHighlightRectDip);

            // Pause retains sample position and highlight context.
            uiDispatcher.IsDelayed = false;
            await vm.PauseChantAsync();
            Assert.Equal(PlaybackState.Paused, vm.PlaybackState);
            Assert.True(vm.IsPlaybackPaused);
            Assert.Equal(102000, vm.PlaybackSamplePosition);
            Assert.Equal(c3, vm.PlaybackHighlightNodeId);
            Assert.True(vm.CanPlayOrResumePlayback);
            Assert.False(vm.CanPausePlayback);
            Assert.True(vm.CanStopPlayback);

            // Resume continues seamlessly from 102,000 frames and emits non-silent audio.
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(102000, vm.PlaybackSamplePosition);
            Assert.Equal(c3, vm.PlaybackHighlightNodeId);

            fakeOutput.PumpFrames(12000); // Absolute = 114,000 frames
            Assert.Contains(fakeOutput.CapturedSamples, static s => Math.Abs(s) > 1e-4f);
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            Assert.Equal(114000, vm.PlaybackSamplePosition);
            Assert.Equal(c3, vm.PlaybackHighlightNodeId);

            // Stop clears highlight and resets position to 0.
            await vm.StopChantAsync();
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Equal(0, vm.PlaybackSamplePosition);
            Assert.Null(vm.PlaybackHighlightNodeId);
            Assert.Null(surface.PlaybackHighlightNodeId);
            Assert.Null(surface.PlaybackHighlightRectDip);
            Assert.True(vm.CanPlayOrResumePlayback);
            Assert.False(vm.CanPausePlayback);
            Assert.False(vm.CanStopPlayback);

            // Replay from start.
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(0, vm.PlaybackSamplePosition);
            Assert.Equal(c1, vm.PlaybackHighlightNodeId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Independent_volumes_tempo_and_initial_pitch_overrides_drive_synthesis()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            InsertCluster(session, "neume.ison");
            InsertCluster(session, "neume.oligon");

            // Tempo 120 BPM => 2 beats = 1.0 s = 48,000 frames.
            vm.PlaybackTempoBpm = 120;
            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Pa");
            vm.PlaybackMelodyVolume = 0.0;
            vm.PlaybackIsonVolume = 0.0;

            await vm.PlayChantAsync();
            var paFreq = vm.ActivePlaybackCoordinator!.CurrentPosition.ActiveMelodyFrequencyHz;
            Assert.NotNull(paFreq);
            await vm.StopChantAsync();

            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Ga");
            await vm.PlayChantAsync();
            var gaFreq = vm.ActivePlaybackCoordinator!.CurrentPosition.ActiveMelodyFrequencyHz;
            Assert.NotNull(gaFreq);
            Assert.True(gaFreq > paFreq);
            Assert.Equal(48000, vm.PlaybackTotalSamples);
            Assert.Equal(1.0, vm.PlaybackTotalDurationSeconds, 3);

            // Both voices muted => silent PCM.
            fakeOutput.PumpFrames(2048);
            Assert.All(fakeOutput.CapturedSamples, static s => Assert.Equal(0f, s));

            // Raise only melody volume live => non-silent PCM.
            fakeOutput.ClearCaptured();
            vm.PlaybackMelodyVolume = 0.8;
            fakeOutput.PumpFrames(2048);
            Assert.Contains(fakeOutput.CapturedSamples, static s => Math.Abs(s) > 1e-4f);

            // Mute melody, raise only ison volume live => still non-silent (ison active).
            fakeOutput.ClearCaptured();
            vm.PlaybackMelodyVolume = 0.0;
            vm.PlaybackIsonVolume = 0.8;
            fakeOutput.PumpFrames(2048);
            Assert.Contains(fakeOutput.CapturedSamples, static s => Math.Abs(s) > 1e-4f);

            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Natural_end_of_stream_stops_playback_and_preserves_editor_caret()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            InsertCluster(session, "neume.ison");
            var caretBefore = session.Caret;

            vm.PlaybackTempoBpm = 120; // 1 beat = 24,000 frames
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);

            // Exhaust stream past end-of-stream.
            fakeOutput.PumpAllFrames(1024);
            Assert.False(fakeOutput.IsPlaying);

            vm.ActivePlaybackCoordinator!.RequestClockSync();
            uiDispatcher.Flush();
            await Task.Delay(30);
            uiDispatcher.Flush();

            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Null(vm.PlaybackHighlightNodeId);
            Assert.Equal(caretBefore, session.Caret);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Empty_document_reports_notice_and_unsupported_signs_surface_diagnostics()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.True(vm.HasFeedback);
            Assert.NotEmpty(vm.FeedbackMessage);

            // Insert a base neume with an approved ornamental quality sign.
            InsertCluster(vm.ActiveSession!, "neume.oligon");
            vm.ApplyNeumeSignCommand.Execute(new SignId("quality.psifiston"));

            // Under default Extended profile (Diatonic 72-moria), quality.psifiston is an approved ornamental no-op.
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.DoesNotContain(vm.LastPlaybackDiagnostics, static d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
            await vm.StopChantAsync();

            // Switching to Minimal Diatonic (12-TET) preserves S08.1 unsupported-sign warning for quality.psifiston.
            vm.SelectedPlaybackScale = vm.PlaybackScaleChoices.Single(s => s.UseMinimalProfile);
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Contains(vm.LastPlaybackDiagnostics, static d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
            Assert.Contains(DiagnosticCodes.PlaybackUnsupportedSign, vm.FeedbackMessage, StringComparison.Ordinal);
            await vm.StopChantAsync();

            // Back under Extended profile, pending-author-evidence fthora.zygos emits PLAYBACK_UNSUPPORTED_SIGN.
            vm.SelectedPlaybackScale = vm.PlaybackScaleChoices[0];
            Assert.True(vm.ActiveSession!.AddComponentToActiveCluster(new SignId("fthora.zygos")).IsSuccess);
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Contains(vm.LastPlaybackDiagnostics, static d => d.Code == DiagnosticCodes.PlaybackUnsupportedSign);
            Assert.Contains(DiagnosticCodes.PlaybackUnsupportedSign, vm.FeedbackMessage, StringComparison.Ordinal);

            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task PlayFromSelectedNeume_matches_full_playback_with_prior_ison_and_multi_event_cluster()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        var surface = window.FindControl<EditorSurfaceControl>("EditorSurface");
        var menuItem = window.FindControl<MenuItem>("MenuPlaybackPlayFromNeumeItem");
        var ribbonButton = window.FindControl<Button>("PlaybackPlayFromNeumeButton");
        Assert.NotNull(surface);
        Assert.NotNull(menuItem);
        Assert.NotNull(ribbonButton);
        Assert.Same(vm.PlayFromSelectedNeumeCommand, menuItem.Command);
        Assert.Same(vm.PlayFromSelectedNeumeCommand, ribbonButton.Command);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            Assert.False(vm.CanPlayFromSelectedNeume);

            var c1 = InsertCluster(session, "neume.ison");
            // Set explicit ison Ni on cluster 1 (many neumes earlier).
            var blockId = session.Caret.BlockId;
            var setIsonResult = session.SetIsonOnActiveCluster(PitchDescriptor.Ni);
            Assert.True(setIsonResult.IsSuccess);

            InsertCluster(session, "neume.oligon");
            InsertCluster(session, "neume.oligon");
            InsertCluster(session, "neume.oligon");
            InsertCluster(session, "neume.apostrophos");
            InsertCluster(session, "neume.oligon");
            InsertCluster(session, "neume.petaste");
            var c8 = InsertCluster(session, "neume.hyporrhoe"); // Multi-event cluster (2 consecutive notes)
            var gResult = session.AddComponentToActiveCluster(new SignId("time.gorgon"));
            Assert.True(gResult.IsSuccess);
            var c9 = InsertCluster(session, "neume.oligon");
            var c10 = InsertCluster(session, "neume.ison");

            if (vm.ActivePagedLayoutCoordinator is not null)
            {
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync();
            }

            // At 60 BPM, 1 beat = 48,000 frames. Under Extended profile (SEM-RHY), hyporrhoe+gorgon
            // steals 1/2 beat from c7: c1..c6 = 6 beats, c7 = 1/2 beat, c8 = 1/2 + 1 beats, c9 = 1 beat, c10 = 1 beat.
            vm.PlaybackTempoBpm = 60;
            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Pa");

            // Full playback reference frequencies at c8 (first and second sub-events) and c9.
            await vm.PlayChantAsync();
            var coordinator = vm.ActivePlaybackCoordinator!;
            fakeOutput.PumpFrames(312000); // 6.5 beats -> inside c8[0]
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            var fullC8FirstPos = coordinator.CurrentPosition;
            Assert.Equal(c8, fullC8FirstPos.ActiveSourceNodeId);

            fakeOutput.PumpFrames(24000); // 7.0 beats -> inside c8[1] (duration 1 beat)
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            var fullC8SecondPos = coordinator.CurrentPosition;
            Assert.Equal(c8, fullC8SecondPos.ActiveSourceNodeId);

            fakeOutput.PumpFrames(48000); // 8.0 beats -> inside c9
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            var fullC9Pos = coordinator.CurrentPosition;
            Assert.Equal(c9, fullC9Pos.ActiveSourceNodeId);
            await vm.StopChantAsync();

            // Backward range selection c10..c8 still anchors deterministically at c8.
            session.SetSelection(new DocumentSelection(
                CaretPosition.AfterInline(blockId, c10),
                CaretPosition.BeforeInline(blockId, c8)));
            Assert.True(vm.CanPlayFromSelectedNeume);
            Assert.Equal(c8, session.PlaybackStartCluster?.Id);

            // Mute melody so non-silent PCM proves sustained ison recovered immediately.
            vm.PlaybackMelodyVolume = 0.0;
            vm.PlaybackIsonVolume = 0.8;
            fakeOutput.ClearCaptured();

            await vm.PlayFromSelectedNeumeAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(c8, vm.PlaybackHighlightNodeId);
            Assert.Equal(c8, surface.PlaybackHighlightNodeId);
            Assert.Equal(fullC8FirstPos.ActiveMelodyFrequencyHz!.Value, coordinator.CurrentPosition.ActiveMelodyFrequencyHz!.Value, 6);
            Assert.Equal(fullC8FirstPos.ActiveIsonFrequencyHz!.Value, coordinator.CurrentPosition.ActiveIsonFrequencyHz!.Value, 6);

            // Pump 12,000 frames: non-silent sustained ison audio immediately from frame 0.
            fakeOutput.PumpFrames(12000);
            Assert.Contains(fakeOutput.CapturedSamples, static s => Math.Abs(s) > 1e-4f);

            // Advance into c8's second sub-event.
            fakeOutput.PumpFrames(12000); // Total 24,000 frames
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            Assert.Equal(c8, vm.PlaybackHighlightNodeId);
            Assert.Equal(fullC8SecondPos.ActiveMelodyFrequencyHz!.Value, coordinator.CurrentPosition.ActiveMelodyFrequencyHz!.Value, 6);
            Assert.Equal(fullC8SecondPos.ActiveIsonFrequencyHz!.Value, coordinator.CurrentPosition.ActiveIsonFrequencyHz!.Value, 6);

            // Advance into c9 (after 0.5 + 1.0 = 1.5 beats = 72,000 frames).
            fakeOutput.PumpFrames(48000); // Total 72,000 frames
            coordinator.RequestClockSync();
            uiDispatcher.Flush();
            Assert.Equal(c9, vm.PlaybackHighlightNodeId);
            Assert.Equal(fullC9Pos.ActiveMelodyFrequencyHz!.Value, coordinator.CurrentPosition.ActiveMelodyFrequencyHz!.Value, 6);

            // Pause mid-PlayFrom and resume via PlayChantAsync: must stay inside sliced stream on c9.
            await vm.PauseChantAsync();
            Assert.Equal(PlaybackState.Paused, vm.PlaybackState);
            Assert.Equal(72000, vm.PlaybackSamplePosition);
            Assert.Equal(c9, vm.PlaybackHighlightNodeId);

            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(72000, vm.PlaybackSamplePosition);
            Assert.Equal(c9, vm.PlaybackHighlightNodeId);

            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task PlayFromSelectedNeume_on_unsupported_cluster_reports_diagnostic_and_stays_stopped()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IScoreInterpreter>(new EmptyTimelineScoreInterpreter());
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            var c1 = InsertCluster(session, "neume.oligon");
            Assert.True(vm.CanPlayFromSelectedNeume);
            Assert.Equal(c1, session.PlaybackStartCluster?.Id);

            await vm.PlayFromSelectedNeumeAsync();
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.NotNull(vm.LastPlaybackError);
            Assert.Equal(DiagnosticCodes.PlaybackSourceNodeNotFound, vm.LastPlaybackError!.Code);
            Assert.Contains(DiagnosticCodes.PlaybackSourceNodeNotFound, vm.FeedbackMessage, StringComparison.Ordinal);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Semantic_edit_and_undo_stop_playback_clear_highlight_and_reject_stale_ui_ticks()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        var surface = window.FindControl<EditorSurfaceControl>("EditorSurface");
        Assert.NotNull(surface);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            InsertCluster(session, "neume.oligon");
            InsertCluster(session, "neume.petaste");
            if (vm.ActivePagedLayoutCoordinator is not null)
            {
                await vm.ActivePagedLayoutCoordinator.WaitForIdleAsync();
            }

            vm.PlaybackTempoBpm = 60;
            await vm.PlayChantAsync();
            var stream1 = fakeOutput.LastStartedStream;
            Assert.NotNull(stream1);
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.NotNull(vm.PlaybackHighlightNodeId);

            // Delay UI dispatch and queue a stale clock sync tick for rev 1.
            uiDispatcher.IsDelayed = true;
            fakeOutput.PumpFrames(24000);
            vm.ActivePlaybackCoordinator!.RequestClockSync();
            Assert.Equal(1, uiDispatcher.PendingCount);

            // Semantic edit stops playback synchronously and disposes stream.
            InsertCluster(session, "neume.ison");
            uiDispatcher.IsDelayed = false;
            uiDispatcher.Flush();

            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Null(vm.PlaybackHighlightNodeId);
            Assert.Null(surface.PlaybackHighlightNodeId);
            Assert.Null(surface.PlaybackHighlightRectDip);
            Assert.False(fakeOutput.IsPlaying);
            Assert.False(stream1.CanRead);

            // Restart playback on new revision, then Undo -> stops immediately and disposes stream.
            await vm.PlayChantAsync();
            var stream2 = fakeOutput.LastStartedStream;
            Assert.NotNull(stream2);
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);

            vm.UndoCommand.Execute(null);
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Null(vm.PlaybackHighlightNodeId);
            Assert.Null(surface.PlaybackHighlightNodeId);
            Assert.False(fakeOutput.IsPlaying);
            Assert.False(stream2.CanRead);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Scroll_zoom_caret_and_selection_preserve_active_playback()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            var blockId = session.Caret.BlockId;
            var c1 = InsertCluster(session, "neume.oligon");
            var c2 = InsertCluster(session, "neume.petaste");
            var c3 = InsertCluster(session, "neume.ison");

            vm.PlaybackTempoBpm = 60;
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(c1, vm.PlaybackHighlightNodeId);

            // Zoom, scroll, caret move, and selection change must preserve playback.
            vm.ZoomFactor = 1.25;
            var scrollViewer = window.FindControl<ScrollViewer>("DocumentScrollViewer");
            if (scrollViewer is not null)
            {
                scrollViewer.Offset = new Avalonia.Vector(0, 120);
            }

            session.MoveCaret(CaretPosition.AfterInline(blockId, c2));
            session.SetSelection(new DocumentSelection(
                CaretPosition.BeforeInline(blockId, c1),
                CaretPosition.AfterInline(blockId, c3)));

            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.True(fakeOutput.IsPlaying);

            fakeOutput.PumpFrames(50000); // Into c2
            vm.ActivePlaybackCoordinator!.RequestClockSync();
            uiDispatcher.Flush();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            Assert.Equal(c2, vm.PlaybackHighlightNodeId);

            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Unavailable_and_detached_audio_output_surface_diagnostics_and_recover()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            InsertCluster(vm.ActiveSession!, "neume.ison");

            // Absent/unavailable device on StartAsync.
            fakeOutput.StartFailureDiagnostic = Diagnostic.Error(
                DiagnosticCodes.AudioDeviceUnavailable,
                "No playback device available.");
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Equal(DiagnosticCodes.AudioDeviceUnavailable, vm.LastPlaybackError?.Code);
            Assert.Contains(DiagnosticCodes.AudioDeviceUnavailable, vm.FeedbackMessage, StringComparison.Ordinal);

            // Clear failure and start playback, then simulate mid-playback detachment.
            fakeOutput.StartFailureDiagnostic = null;
            await vm.PlayChantAsync();
            var stream = fakeOutput.LastStartedStream;
            Assert.NotNull(stream);
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);

            fakeOutput.SimulateDeviceLost();
            await vm.ActivePlaybackCoordinator!.WaitForIdleAsync();
            uiDispatcher.Flush();

            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Null(vm.PlaybackHighlightNodeId);
            Assert.Equal(DiagnosticCodes.AudioDeviceLost, vm.LastPlaybackError?.Code);
            Assert.Contains(DiagnosticCodes.AudioDeviceLost, vm.FeedbackMessage, StringComparison.Ordinal);
            Assert.False(stream.CanRead);

            // Subsequent playback recovers cleanly.
            await vm.PlayChantAsync();
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);
            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Closing_window_during_playback_stops_audio_releases_stream_and_disposes_output()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using (var provider = CompositionRoot.BuildServiceProvider(services =>
               {
                   StubServiceOverrides.ApplyAll(services);
                   services.AddSingleton<IAudioOutput>(_ => fakeOutput);
                   services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
               }))
        {
            var window = provider.GetRequiredService<MainWindow>();
            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            window.Show();

            vm.NewDocumentCommand.Execute(null);
            InsertCluster(vm.ActiveSession!, "neume.oligon");
            InsertCluster(vm.ActiveSession!, "neume.petaste");

            vm.PlaybackTempoBpm = 60;
            await vm.PlayChantAsync();
            var stream = fakeOutput.LastStartedStream;
            Assert.NotNull(stream);
            Assert.Equal(PlaybackState.Playing, vm.PlaybackState);

            uiDispatcher.IsDelayed = true;
            fakeOutput.PumpFrames(12000);
            vm.ActivePlaybackCoordinator!.RequestClockSync();

            window.Close();

            Assert.False(fakeOutput.IsPlaying);
            Assert.True(fakeOutput.StopCallCount >= 1);
            Assert.False(stream.CanRead);
            Assert.Equal(PlaybackState.Stopped, vm.PlaybackState);
            Assert.Null(vm.PlaybackHighlightNodeId);

            uiDispatcher.IsDelayed = false;
            uiDispatcher.Flush();
            Assert.Null(vm.PlaybackHighlightNodeId);
        }

        Assert.True(fakeOutput.IsDisposed);
    }

    [AvaloniaFact]
    public async Task Extended_scale_switch_fthora_PlayFrom_and_coverage_controls_work_in_desktop_ui()
    {
        var fakeOutput = new ControlledFakeAudioOutput();
        var uiDispatcher = new DeferredUiThreadDispatcher();

        using var provider = CompositionRoot.BuildServiceProvider(services =>
        {
            StubServiceOverrides.ApplyAll(services);
            services.AddSingleton<IAudioOutput>(fakeOutput);
            services.AddSingleton<IUiThreadDispatcher>(uiDispatcher);
        });

        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        var scaleCombo = window.FindControl<ComboBox>("PlaybackScaleComboBox");
        var coverageBtn = window.FindControl<Button>("PlaybackCoverageButton");
        Assert.NotNull(scaleCombo);
        Assert.NotNull(coverageBtn);
        Assert.NotNull(vm.PlaybackCoverage);
        Assert.Equal(91, vm.PlaybackCoverage!.ExtendedSupportedCount);
        Assert.Equal(10, vm.PlaybackCoverage.OrnamentalNoOpCount);
        Assert.Equal(80, vm.PlaybackCoverage.PendingAuthorEvidenceCount);
        Assert.Equal(49, vm.PlaybackCoverage.EditableCount);

        window.Show();
        try
        {
            vm.NewDocumentCommand.Execute(null);
            var session = vm.ActiveSession!;
            var blockId = session.Caret.BlockId;
            InsertCluster(session, "neume.ison");
            var revBeforeScaleSwitch = session.SemanticRevision;

            // Default extended 72-moria Vu vs 12-TET Vu differ without mutating saved notation.
            vm.PlaybackTempoBpm = 60;
            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Vu");
            vm.SelectedPlaybackScale = vm.PlaybackScaleChoices.Single(s => !s.UseMinimalProfile && s.ScaleProfile.ProfileId == ApprovedScaleProfileIds.DiatonicByz72);
            await vm.PlayChantAsync();
            var hz72 = vm.ActivePlaybackCoordinator!.CurrentPosition.ActiveMelodyFrequencyHz!.Value;
            await vm.StopChantAsync();

            vm.SelectedPlaybackScale = vm.PlaybackScaleChoices.Single(s => s.UseMinimalProfile);
            await vm.PlayChantAsync();
            var hz12 = vm.ActivePlaybackCoordinator!.CurrentPosition.ActiveMelodyFrequencyHz!.Value;
            await vm.StopChantAsync();

            Assert.NotEqual(Math.Round(hz72, 2), Math.Round(hz12, 2));
            Assert.Equal(revBeforeScaleSwitch, session.SemanticRevision);

            // Switch back to Diatonic 72-moria, add fthora + ison, verify PlayFrom matches full playback Hz.
            vm.SelectedPlaybackScale = vm.PlaybackScaleChoices[0];
            vm.SelectedPlaybackInitialPitch = vm.PlaybackInitialPitchChoices.Single(p => p.Label == "Di");
            Assert.True(session.SetIsonOnActiveCluster(PitchDescriptor.Vu).IsSuccess);
            var c2 = InsertCluster(session, "neume.ison");
            Assert.True(session.AddComponentToActiveCluster(new SignId("fthora.chromatic_hard_di")).IsSuccess);
            var c3 = InsertCluster(session, "neume.apostrophos");

            await vm.PlayChantAsync();
            fakeOutput.PumpFrames(2 * 48000); // c3
            vm.ActivePlaybackCoordinator!.RequestClockSync();
            uiDispatcher.Flush();
            var fullC3Melody = vm.ActivePlaybackCoordinator.CurrentPosition.ActiveMelodyFrequencyHz!.Value;
            var fullC3Ison = vm.ActivePlaybackCoordinator.CurrentPosition.ActiveIsonFrequencyHz!.Value;
            await vm.StopChantAsync();

            session.MoveCaret(CaretPosition.AfterInline(blockId, c3));
            await vm.PlayFromSelectedNeumeAsync();
            Assert.Equal(fullC3Melody, vm.ActivePlaybackCoordinator.CurrentPosition.ActiveMelodyFrequencyHz!.Value, 6);
            Assert.Equal(fullC3Ison, vm.ActivePlaybackCoordinator.CurrentPosition.ActiveIsonFrequencyHz!.Value, 6);
            await vm.StopChantAsync();
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class EmptyTimelineScoreInterpreter : IScoreInterpreter
    {
        public Result<PerformanceTimeline, Diagnostic> Compile(
            DocumentSnapshot snapshot,
            MusicSectionId sectionId,
            ScoreInterpretationOptions? options = null)
            => Result.Ok(new PerformanceTimeline(
                snapshot.Revision,
                sectionId,
                [],
                [Diagnostic.Warning(DiagnosticCodes.PlaybackUnsupportedSign, "Simulated unsupported sign.", sectionId.Value)]));
    }

    private static InlineId InsertCluster(ByzWrite.Application.Editing.EditorSession session, string signId)
    {
        var result = session.InsertNeumeCluster(new SignId(signId));
        Assert.True(result.IsSuccess);
        Assert.NotNull(session.ActiveCluster);
        return session.ActiveCluster!.Id;
    }

    private sealed class ControlledFakeAudioOutput : IAudioOutput
    {
        private readonly List<float> _capturedSamples = [];
        private Stream? _activeStream;
        private AudioDeviceConfig? _activeConfig;
        private long _currentSamplePosition;
        private bool _isPlaying;

        public long CurrentSamplePosition => Interlocked.Read(ref _currentSamplePosition);

        public bool IsPlaying => _isPlaying;

        public Diagnostic? LastDeviceFault { get; private set; }

        public bool IsDisposed { get; private set; }

        public int StopCallCount { get; private set; }

        public Diagnostic? StartFailureDiagnostic { get; set; }

        public Stream? LastStartedStream { get; private set; }

        public IReadOnlyList<float> CapturedSamples => _capturedSamples;

        public event EventHandler<Diagnostic>? DeviceFaulted;

        public void ClearCaptured() => _capturedSamples.Clear();

        public void SimulateDeviceLost(Diagnostic? fault = null, bool raiseEvent = true)
        {
            var diagnostic = fault ?? Diagnostic.Error(
                DiagnosticCodes.AudioDeviceLost,
                "Simulated audio device detachment.");
            _isPlaying = false;
            _activeStream = null;
            LastDeviceFault = diagnostic;
            if (raiseEvent)
            {
                DeviceFaulted?.Invoke(this, diagnostic);
            }
        }

        public Task<Result<Unit, Diagnostic>> StartAsync(
            Stream pcmStream,
            AudioDeviceConfig config,
            CancellationToken cancellationToken = default)
        {
            if (StartFailureDiagnostic is { } failure)
            {
                LastDeviceFault = failure;
                return Task.FromResult(Result.Fail<Unit>(failure));
            }

            _activeStream = pcmStream;
            LastStartedStream = pcmStream;
            LastDeviceFault = null;
            _activeConfig = config;
            Interlocked.Exchange(ref _currentSamplePosition, 0);
            _isPlaying = true;
            return Task.FromResult(Result.Ok(Unit.Value));
        }

        public Task<Result<Unit, Diagnostic>> StopAsync(CancellationToken cancellationToken = default)
        {
            _isPlaying = false;
            _activeStream = null;
            StopCallCount++;
            return Task.FromResult(Result.Ok(Unit.Value));
        }

        public int PumpFrames(int frameCount)
        {
            if (!_isPlaying || _activeStream is null || _activeConfig is null)
            {
                return 0;
            }

            var channels = _activeConfig.Channels;
            var bytesPerFrame = AudioPcmFormat.GetBytesPerFrame(channels);
            var bytesNeeded = checked(frameCount * bytesPerFrame);
            var buffer = new byte[bytesNeeded];
            var totalRead = 0;

            while (totalRead < bytesNeeded)
            {
                var read = _activeStream.Read(buffer, totalRead, bytesNeeded - totalRead);
                if (read <= 0)
                {
                    _isPlaying = false;
                    _activeStream = null;
                    break;
                }

                totalRead += read;
            }

            var framesRead = totalRead / bytesPerFrame;
            if (framesRead > 0)
            {
                Interlocked.Add(ref _currentSamplePosition, framesRead);
                var sampleCount = framesRead * channels;
                for (var i = 0; i < sampleCount; i++)
                {
                    _capturedSamples.Add(BinaryPrimitives.ReadSingleLittleEndian(buffer.AsSpan(i * sizeof(float), sizeof(float))));
                }
            }

            return framesRead;
        }

        public void PumpAllFrames(int chunkFrames = 512)
        {
            while (_isPlaying)
            {
                if (PumpFrames(chunkFrames) == 0)
                {
                    break;
                }
            }
        }

        public void Dispose()
        {
            _isPlaying = false;
            _activeStream = null;
            IsDisposed = true;
        }
    }

    private sealed class DeferredUiThreadDispatcher : IUiThreadDispatcher
    {
        private readonly Queue<Action> _queue = [];
        private readonly Lock _sync = new();

        public bool IsDelayed { get; set; }

        public int PendingCount
        {
            get
            {
                lock (_sync)
                {
                    return _queue.Count;
                }
            }
        }

        public bool CheckAccess() => !IsDelayed;

        public void Post(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);

            if (!IsDelayed)
            {
                action();
                return;
            }

            lock (_sync)
            {
                _queue.Enqueue(action);
            }
        }

        public void Flush()
        {
            while (true)
            {
                Action next;
                lock (_sync)
                {
                    if (_queue.Count == 0)
                    {
                        return;
                    }

                    next = _queue.Dequeue();
                }

                next();
            }
        }
    }
}
