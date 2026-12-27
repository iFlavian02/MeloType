using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Editing;

public abstract record EditOperation
{
    private protected EditOperation()
    {
    }
}

public sealed record InsertTextOperation(
    BlockId BlockId,
    InlineId? TargetTextRunId,
    int InsertAtInlineIndex,
    int GraphemeOffset,
    string Text,
    StyleId? NewTextStyleId = null) : EditOperation;

public sealed record DeleteTextOperation(
    BlockId BlockId,
    InlineId TextRunId,
    int StartGrapheme,
    int GraphemeCount) : EditOperation;

public sealed record ReplaceTextOperation(
    BlockId BlockId,
    InlineId TextRunId,
    int StartGrapheme,
    int GraphemeCount,
    string ReplacementText) : EditOperation;

public sealed record InsertClusterOperation(
    BlockId BlockId,
    int InsertAtInlineIndex,
    NeumeCluster Cluster) : EditOperation;

public sealed record InsertInlineOperation(
    BlockId BlockId,
    int InsertAtInlineIndex,
    InlineNode Inline) : EditOperation;

public sealed record DeleteInlineOperation(
    BlockId BlockId,
    InlineId InlineId) : EditOperation;

public sealed record InsertInlinesAtCaretOperation : EditOperation
{
    public InsertInlinesAtCaretOperation(
        CaretPosition caret,
        ImmutableArray<InlineNode> inlines,
        bool remapMusicalSectionToContext = true)
    {
        ArgumentNullException.ThrowIfNull(caret);
        Caret = caret;
        Inlines = ImmutableArrayEquality.Normalize(inlines);
        RemapMusicalSectionToContext = remapMusicalSectionToContext;
    }

    public CaretPosition Caret { get; init; }

    public ImmutableArray<InlineNode> Inlines { get; init; }

    public bool RemapMusicalSectionToContext { get; init; }

    public bool Equals(InsertInlinesAtCaretOperation? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return base.Equals(other)
            && Equals(Caret, other.Caret)
            && ImmutableArrayEquality.SequenceEqual(Inlines, other.Inlines)
            && RemapMusicalSectionToContext == other.RemapMusicalSectionToContext;
    }

    public override int GetHashCode()
        => HashCode.Combine(
            base.GetHashCode(),
            Caret,
            ImmutableArrayEquality.GetHashCode(Inlines),
            RemapMusicalSectionToContext);
}

public sealed record SetLyricsOperation(
    BlockId BlockId,
    InlineId ClusterId,
    LyricsAttachment? Lyrics) : EditOperation;

public sealed record SetIsonOperation(
    BlockId BlockId,
    InlineId ClusterId,
    IsonChange? IsonChange) : EditOperation;

public enum ComponentUpdateKind
{
    Add = 0,
    Replace = 1,
    Remove = 2,
    UpdateVisualOverrides = 3,
}

public sealed record UpdateComponentOperation(
    BlockId BlockId,
    InlineId ClusterId,
    ComponentUpdateKind Kind,
    SignComponent? Component = null,
    ComponentId? TargetComponentId = null,
    VisualOverrides? VisualOverrides = null) : EditOperation;

public sealed record SetParagraphStyleOperation(
    BlockId BlockId,
    StyleId ParagraphStyleId,
    int? HeadingLevel = null,
    bool UpdateHeadingLevel = false,
    bool? KeepWithNext = null,
    ParagraphAlignment? Alignment = null,
    bool UpdateAlignment = false) : EditOperation;

public sealed record UpdateChapterBreakOperation(
    BlockId BlockId,
    string? Title = null,
    bool UpdateTitle = false,
    ChapterPagePolicy? PagePolicy = null) : EditOperation;

public sealed record UpdateTocBlockOperation(
    BlockId BlockId,
    string? Title = null,
    int? MaxHeadingLevel = null,
    bool? IncludePageNumbers = null) : EditOperation;

public sealed record SetTextStyleOperation(
    BlockId BlockId,
    InlineId TextRunId,
    StyleId TextStyleId) : EditOperation;

public sealed record SetMusicStyleOperation(
    BlockId BlockId,
    InlineId MusicalNodeId,
    StyleId MusicStyleId,
    FontProfileId? MusicFontProfileId = null) : EditOperation;

public sealed record UpdateDocumentStylesOperation(
    DocumentStyles Styles) : EditOperation;

public sealed record UpdatePageSettingsOperation(
    PageSettings PageSettings) : EditOperation;

public sealed record UpdateDecorationBlockOperation(
    BlockId BlockId,
    double? WidthPt = null,
    double? HeightPt = null,
    ParagraphAlignment? Alignment = null,
    string? AltText = null,
    bool UpdateAltText = false) : EditOperation;

public sealed record SplitParagraphOperation(
    BlockId BlockId,
    CaretPosition SplitCaret,
    BlockId? NewParagraphId = null,
    StyleId? NewParagraphStyleId = null) : EditOperation;

public sealed record MergeParagraphOperation(
    BlockId TargetParagraphId,
    BlockId SourceParagraphId) : EditOperation;

public sealed record StartNewChantOperation(
    BlockId BlockId,
    CaretPosition Caret,
    MusicSection NewSection,
    bool InsertContextNode = true,
    InlineId? ContextNodeId = null) : EditOperation;

public sealed record InsertBlockOperation(
    int InsertAtIndex,
    DocumentBlock Block) : EditOperation;

public sealed record DeleteBlockOperation(
    BlockId BlockId) : EditOperation;

public sealed record ImportAssetsOperation : EditOperation
{
    public ImportAssetsOperation(ImmutableArray<AssetReference> assets)
    {
        Assets = ImmutableArrayEquality.Normalize(assets);
    }

    public ImmutableArray<AssetReference> Assets { get; init; }

    public bool Equals(ImportAssetsOperation? other)
        => other is not null
           && (ReferenceEquals(this, other) || (base.Equals(other) && ImmutableArrayEquality.SequenceEqual(Assets, other.Assets)));

    public override int GetHashCode()
        => HashCode.Combine(base.GetHashCode(), ImmutableArrayEquality.GetHashCode(Assets));
}

public sealed record DeleteBackwardOperation(
    CaretPosition Caret) : EditOperation;

public sealed record DeleteForwardOperation(
    CaretPosition Caret) : EditOperation;

public sealed record DeleteSelectionOperation(
    DocumentSelection Selection) : EditOperation;
