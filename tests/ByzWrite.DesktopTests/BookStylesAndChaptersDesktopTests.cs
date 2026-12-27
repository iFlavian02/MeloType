using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using ByzWrite.Core.Documents;
using ByzWrite.Desktop.Composition;
using ByzWrite.Desktop.ViewModels;
using ByzWrite.Desktop.Views;
using ByzWrite.DesktopTests.Stubs;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ByzWrite.DesktopTests;

public sealed class BookStylesAndChaptersDesktopTests
{
    [AvaloniaFact]
    public void Editing_heading_style_and_alignment_updates_controls_and_preserves_logical_ids()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            Assert.NotEmpty(vm.BookParagraphStyles);
            Assert.NotEmpty(vm.BookMusicStyles);

            // Create Heading 1 and Heading 2 paragraphs
            vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading1ParagraphStyleId);
            var h1Id = vm.ActiveSession!.ActiveParagraph!.Id;
            Assert.True(vm.ActiveSession.InsertText("Main Title").IsSuccess);

            Assert.True(vm.ActiveSession.InsertParagraphBreak().IsSuccess);
            vm.ApplyParagraphStyleCommand.Execute(DocumentStyles.BuiltinHeading2ParagraphStyleId);
            var h2Id = vm.ActiveSession.ActiveParagraph!.Id;
            Assert.True(vm.ActiveSession.InsertText("Sub Title").IsSuccess);

            // Edit base para.heading style alignment -> Center
            var updateRes = vm.UpdateParagraphStyleDefinition(
                DocumentStyles.BuiltinHeadingParagraphStyleId,
                alignment: ParagraphAlignment.Center);
            Assert.True(updateRes.IsSuccess);

            // Both inherited headings reflect Center alignment with unchanged IDs and text
            Assert.Equal(ParagraphAlignment.Center, vm.ActiveParagraphAlignment);
            var centerToggle = window.FindControl<ToggleButton>("AlignCenterButton");
            Assert.NotNull(centerToggle);
            Assert.True(centerToggle.IsChecked);

            var blocks = vm.ActiveSession.CurrentSnapshot.Document.Blocks;
            Assert.Equal(h1Id, blocks[0].Id);
            Assert.Equal(h2Id, blocks[1].Id);
            Assert.Equal("Main Title", ((TextRun)((FlowParagraph)blocks[0]).Inlines[0]).Text);
            Assert.Equal("Sub Title", ((TextRun)((FlowParagraph)blocks[1]).Inlines[0]).Text);

            // Switch paragraph alignment to Justify
            vm.SetParagraphAlignmentCommand.Execute(ParagraphAlignment.Justify);
            Assert.True(vm.IsAlignJustify);
            var justifyToggle = window.FindControl<ToggleButton>("AlignJustifyButton");
            Assert.NotNull(justifyToggle);
            Assert.True(justifyToggle.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Chapter_and_page_breaks_preserve_ison_and_StartNewChant_creates_separate_section()
    {
        using var provider = CompositionRoot.BuildServiceProvider(StubServiceOverrides.ApplyAll);
        var window = provider.GetRequiredService<MainWindow>();
        var vm = Assert.IsType<MainViewModel>(window.DataContext);
        window.Show();

        try
        {
            vm.NewDocumentCommand.Execute(null);
            var sec1Id = vm.ActiveSession!.CurrentSnapshot.Document.MusicSections[0].Id;

            Assert.True(vm.ActiveSession.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
            Assert.True(vm.ActiveSession.SetIsonOnActiveCluster(PitchDescriptor.Pa, new SignId("ison.pa")).IsSuccess);
            Assert.Equal(PitchDescriptor.Pa, vm.ActiveSession.ActiveIsonStatus.EffectivePitch);

            vm.InsertPageBreakCommand.Execute(null);
            vm.NewChapterTitle = "Second Chapter";
            vm.InsertChapterBreakCommand.Execute(null);
            Assert.Equal(string.Empty, vm.NewChapterTitle);

            Assert.Single(vm.ChantSections);
            Assert.True(vm.HasChapterOutline);
            Assert.Equal("Second Chapter", vm.ChapterOutline[0].Title);

            // Navigating to an outline entry moves caret without mutating revision or undo state
            var revBeforeNav = vm.DocumentRevision;
            var canUndoBeforeNav = vm.CanUndo;
            vm.NavigateToOutlineEntryCommand.Execute(vm.ChapterOutline[0].BlockId);
            Assert.Equal(revBeforeNav, vm.DocumentRevision);
            Assert.Equal(canUndoBeforeNav, vm.CanUndo);

            // Cluster after chapter/page break stays in Chant 1 and keeps ison Pa
            Assert.True(vm.ActiveSession.InsertNeumeCluster(new SignId("neume.petaste")).IsSuccess);
            Assert.Equal(sec1Id, vm.ActiveSession.ActiveCluster!.MusicSectionId);
            Assert.Equal(PitchDescriptor.Pa, vm.ActiveSession.ActiveIsonStatus.EffectivePitch);

            // Explicit StartNewChant creates a second chant section
            vm.NewChantName = "Doxastikon";
            vm.StartNewChantCommand.Execute(null);
            Assert.Equal(2, vm.ActiveChantCount);
            Assert.Equal("Doxastikon", vm.ActiveChantName);
            var sec2Id = vm.ActiveSession.CurrentSnapshot.Document.MusicSections[1].Id;
            Assert.NotEqual(sec1Id, sec2Id);

            Assert.True(vm.ActiveSession.InsertNeumeCluster(new SignId("neume.oligon")).IsSuccess);
            Assert.Equal(sec2Id, vm.ActiveSession.ActiveCluster!.MusicSectionId);
        }
        finally
        {
            window.Close();
        }
    }
}
