using System.Collections.Immutable;
using System.Text;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Editing;

public static class ClipboardPlanner
{
    public static Result<ClipboardPayload, Diagnostic> ExtractFragment(
        BookDocument document,
        DocumentSelection selection)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(selection);

        if (selection.IsCollapsed)
        {
            return Result.Fail<ClipboardPayload>(DiagnosticCodes.ClipEmptySelection, "Cannot copy an empty selection.");
        }

        if (!TryGetCaretOrderKey(document, selection.Anchor, out var anchorKey) ||
            !TryGetCaretOrderKey(document, selection.Active, out var activeKey))
        {
            return Result.Fail<ClipboardPayload>(DiagnosticCodes.EditInvalidCaret, "Selection endpoints could not be resolved in document.");
        }

        var (startCaret, endCaret) = anchorKey.CompareTo(activeKey) <= 0
            ? (selection.Anchor, selection.Active)
            : (selection.Active, selection.Anchor);

        var startBlockIdx = IndexOfBlock(document, startCaret.BlockId);
        var endBlockIdx = IndexOfBlock(document, endCaret.BlockId);

        var extractedBlocks = ImmutableArray.CreateBuilder<DocumentBlock>();
        for (var b = startBlockIdx; b <= endBlockIdx; b++)
        {
            var block = document.Blocks[b];
            if (block is not FlowParagraph para)
            {
                extractedBlocks.Add(block);
                continue;
            }

            var slice = SliceParagraph(
                para,
                b == startBlockIdx ? startCaret : null,
                b == endBlockIdx ? endCaret : null);
            extractedBlocks.Add(slice);
        }

        var blocks = extractedBlocks.ToImmutable();
        var plainText = BuildPlainTextFallback(blocks);

        var paraStyleIds = new HashSet<StyleId>();
        var textStyleIds = new HashSet<StyleId>();
        var musicStyleIds = new HashSet<StyleId>();
        var assetIds = new HashSet<AssetId>();
        var sectionIds = new HashSet<MusicSectionId>();

        foreach (var block in blocks)
        {
            switch (block)
            {
                case FlowParagraph fp:
                    paraStyleIds.Add(fp.ParagraphStyleId);
                    foreach (var inline in fp.Inlines)
                    {
                        switch (inline)
                        {
                            case TextRun tr:
                                textStyleIds.Add(tr.TextStyleId);
                                break;
                            case NeumeCluster nc:
                                sectionIds.Add(nc.MusicSectionId);
                                if (nc.MusicStyleId is { } nms)
                                {
                                    musicStyleIds.Add(nms);
                                }

                                if (nc.Lyrics?.TextStyleId is { } lts)
                                {
                                    textStyleIds.Add(lts);
                                }

                                break;
                            case MartyriaNode m:
                                sectionIds.Add(m.MusicSectionId);
                                musicStyleIds.Add(m.MusicStyleId);
                                break;
                            case MusicContextNode mc:
                                sectionIds.Add(mc.MusicSectionId);
                                break;
                            case InlineImage img:
                                assetIds.Add(img.AssetId);
                                break;
                        }
                    }

                    break;

                case DecorationBlock dec:
                    assetIds.Add(dec.AssetId);
                    break;
            }
        }

        var refParaStyles = document.Styles.ParagraphStyles.Where(s => paraStyleIds.Contains(s.Id)).ToImmutableArray();
        var refTextStyles = document.Styles.TextStyles.Where(s => textStyleIds.Contains(s.Id)).ToImmutableArray();
        var refMusicStyles = document.Styles.MusicStyles.Where(s => musicStyleIds.Contains(s.Id)).ToImmutableArray();
        var refAssets = document.Assets.Where(a => assetIds.Contains(a.Id)).ToImmutableArray();
        var refSections = document.MusicSections.Where(s => sectionIds.Contains(s.Id)).ToImmutableArray();

        var fragment = new ClipboardFragment(
            ClipboardFragment.CurrentFormatVersion,
            blocks,
            refParaStyles,
            refTextStyles,
            refMusicStyles,
            refAssets,
            refSections,
            plainText);

        return Result.Ok(ClipboardPayload.FromSemantic(fragment));
    }

    public static Result<EditTransaction, Diagnostic> PlanPasteTransaction(
        BookDocument targetDocument,
        DocumentSelection targetSelection,
        ClipboardPayload payload)
    {
        ArgumentNullException.ThrowIfNull(targetDocument);
        ArgumentNullException.ThrowIfNull(targetSelection);
        ArgumentNullException.ThrowIfNull(payload);

        if (payload.IsEmpty)
        {
            return Result.Fail<EditTransaction>(DiagnosticCodes.ClipEmptyPayload, "Clipboard payload is empty.");
        }

        var ops = ImmutableArray.CreateBuilder<EditOperation>();
        var insertCaret = targetSelection.Anchor;
        var postDeleteBlockIndex = IndexOfBlock(targetDocument, insertCaret.BlockId);

        if (!targetSelection.IsCollapsed)
        {
            if (!ComputePostDeleteInsertionPoint(
                    targetDocument,
                    targetSelection,
                    out insertCaret,
                    out postDeleteBlockIndex))
            {
                return Result.Fail<EditTransaction>(
                    DiagnosticCodes.EditInvalidCaret,
                    "Selection endpoints could not be resolved in document.");
            }

            ops.Add(new DeleteSelectionOperation(targetSelection));
        }

        if (payload.SemanticFragment is null)
        {
            return PlanPlainTextPaste(targetDocument, insertCaret, postDeleteBlockIndex, targetSelection, payload.PlainText, ops);
        }

        var fragment = payload.SemanticFragment;
        var destinationSectionId = ResolveDestinationSectionId(targetDocument, insertCaret);

        // Import missing styles & assets cleanly
        var existingParaStyles = targetDocument.Styles.ParagraphStyles.Select(static s => s.Id).ToHashSet();
        var existingTextStyles = targetDocument.Styles.TextStyles.Select(static s => s.Id).ToHashSet();
        var existingMusicStyles = targetDocument.Styles.MusicStyles.Select(static s => s.Id).ToHashSet();

        var missingParaStyles = fragment.ReferencedParagraphStyles.Where(s => !existingParaStyles.Contains(s.Id)).ToImmutableArray();
        var missingTextStyles = fragment.ReferencedTextStyles.Where(s => !existingTextStyles.Contains(s.Id)).ToImmutableArray();
        var missingMusicStyles = fragment.ReferencedMusicStyles.Where(s => !existingMusicStyles.Contains(s.Id)).ToImmutableArray();

        if (missingParaStyles.Length > 0 || missingTextStyles.Length > 0 || missingMusicStyles.Length > 0)
        {
            var mergedStyles = targetDocument.Styles with
            {
                ParagraphStyles = targetDocument.Styles.ParagraphStyles.AddRange(missingParaStyles),
                TextStyles = targetDocument.Styles.TextStyles.AddRange(missingTextStyles),
                MusicStyles = targetDocument.Styles.MusicStyles.AddRange(missingMusicStyles),
            };
            ops.Add(new UpdateDocumentStylesOperation(mergedStyles));
        }

        var existingAssets = targetDocument.Assets.Select(static a => a.Id).ToHashSet();
        var missingAssets = fragment.ReferencedAssets.Where(a => !existingAssets.Contains(a.Id)).ToImmutableArray();
        if (missingAssets.Length > 0)
        {
            ops.Add(new ImportAssetsOperation(missingAssets));
        }

        var remappedBlocks = fragment.Blocks
            .Select(b => RemapBlockWithFreshIds(b, destinationSectionId))
            .ToImmutableArray();

        if (remappedBlocks.Length == 1 && remappedBlocks[0] is FlowParagraph singlePara)
        {
            if (singlePara.Inlines.Length > 0)
            {
                ops.Add(new InsertInlinesAtCaretOperation(insertCaret, singlePara.Inlines, remapMusicalSectionToContext: true));
            }
        }
        else if (remappedBlocks.Length > 0)
        {
            if (postDeleteBlockIndex < 0)
            {
                return Result.Fail<EditTransaction>(DiagnosticCodes.EditTargetNotFound, $"Target block '{insertCaret.BlockId.Value}' not found.");
            }

            if (remappedBlocks[0] is FlowParagraph firstPara && firstPara.Inlines.Length > 0)
            {
                ops.Add(new InsertInlinesAtCaretOperation(insertCaret, firstPara.Inlines, remapMusicalSectionToContext: true));
                for (var i = 1; i < remappedBlocks.Length; i++)
                {
                    ops.Add(new InsertBlockOperation(postDeleteBlockIndex + i, remappedBlocks[i]));
                }
            }
            else
            {
                for (var i = 0; i < remappedBlocks.Length; i++)
                {
                    ops.Add(new InsertBlockOperation(postDeleteBlockIndex + 1 + i, remappedBlocks[i]));
                }
            }
        }

        if (ops.Count == 0)
        {
            return Result.Fail<EditTransaction>(DiagnosticCodes.ClipEmptyPayload, "Clipboard fragment produced no operations.");
        }

        return Result.Ok(new EditTransaction("Paste", ops.ToImmutable(), targetSelection));
    }

    private static Result<EditTransaction, Diagnostic> PlanPlainTextPaste(
        BookDocument targetDocument,
        CaretPosition insertCaret,
        int postDeleteBlockIndex,
        DocumentSelection originalSelection,
        string plainText,
        ImmutableArray<EditOperation>.Builder ops)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            return Result.Fail<EditTransaction>(DiagnosticCodes.ClipEmptyPayload, "Plain text clipboard is empty.");
        }

        var lines = plainText.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var styleId = targetDocument.Styles.DefaultTextStyleId;

        if (lines.Length == 1)
        {
            var run = new TextRun(InlineId.New(), lines[0], styleId);
            ops.Add(new InsertInlinesAtCaretOperation(insertCaret, [run], remapMusicalSectionToContext: false));
        }
        else
        {
            if (postDeleteBlockIndex < 0)
            {
                return Result.Fail<EditTransaction>(DiagnosticCodes.EditTargetNotFound, $"Target block '{insertCaret.BlockId.Value}' not found.");
            }

            if (lines[0].Length > 0)
            {
                ops.Add(new InsertInlinesAtCaretOperation(
                    insertCaret,
                    [new TextRun(InlineId.New(), lines[0], styleId)],
                    remapMusicalSectionToContext: false));
            }

            for (var i = 1; i < lines.Length; i++)
            {
                var inlines = lines[i].Length > 0
                    ? ImmutableArray.Create<InlineNode>(new TextRun(InlineId.New(), lines[i], styleId))
                    : ImmutableArray<InlineNode>.Empty;
                var newPara = new FlowParagraph(
                    BlockId.New(),
                    targetDocument.Styles.DefaultParagraphStyleId,
                    inlines: inlines);
                ops.Add(new InsertBlockOperation(postDeleteBlockIndex + i, newPara));
            }
        }

        return Result.Ok(new EditTransaction("Paste Plain Text", ops.ToImmutable(), originalSelection));
    }

    private static bool ComputePostDeleteInsertionPoint(
        BookDocument targetDocument,
        DocumentSelection targetSelection,
        out CaretPosition postDeleteCaret,
        out int postDeleteBlockIndex)
    {
        if (!TryGetCaretOrderKey(targetDocument, targetSelection.Anchor, out var anchorKey) ||
            !TryGetCaretOrderKey(targetDocument, targetSelection.Active, out var activeKey))
        {
            postDeleteCaret = targetSelection.Anchor;
            postDeleteBlockIndex = IndexOfBlock(targetDocument, targetSelection.Anchor.BlockId);
            return false;
        }

        var (startCaret, endCaret) = anchorKey.CompareTo(activeKey) <= 0
            ? (targetSelection.Anchor, targetSelection.Active)
            : (targetSelection.Active, targetSelection.Anchor);

        var startBlockIdx = IndexOfBlock(targetDocument, startCaret.BlockId);
        var endBlockIdx = IndexOfBlock(targetDocument, endCaret.BlockId);
        if (startBlockIdx < 0 || endBlockIdx < 0)
        {
            postDeleteCaret = startCaret;
            postDeleteBlockIndex = startBlockIdx;
            return false;
        }

        if (startBlockIdx == endBlockIdx && targetDocument.Blocks[startBlockIdx] is FlowParagraph singlePara)
        {
            if (startCaret.InlineId is { } sId &&
                endCaret.InlineId is { } eId &&
                sId == eId &&
                startCaret.Boundary == InlineBoundary.TextOffset &&
                endCaret.Boundary == InlineBoundary.TextOffset)
            {
                var runIdx = IndexOfInline(singlePara, sId);
                if (runIdx >= 0 && singlePara.Inlines[runIdx] is TextRun tr)
                {
                    var len = GraphemeHelper.GetGraphemeLength(tr.Text);
                    if (startCaret.GraphemeOffset == 0 && endCaret.GraphemeOffset == len)
                    {
                        postDeleteCaret = runIdx > 0
                            ? CaretPosition.AfterInline(singlePara.Id, singlePara.Inlines[runIdx - 1].Id)
                            : CaretPosition.AtBlockStart(singlePara.Id);
                    }
                    else
                    {
                        postDeleteCaret = CaretPosition.InText(singlePara.Id, sId, startCaret.GraphemeOffset);
                    }

                    postDeleteBlockIndex = startBlockIdx;
                    return true;
                }
            }

            var lastKeptId = ResolveLastKeptPrefixInlineId(singlePara, startCaret);
            postDeleteCaret = lastKeptId is { } pid
                ? CaretPosition.AfterInline(singlePara.Id, pid)
                : CaretPosition.AtBlockStart(singlePara.Id);
            postDeleteBlockIndex = startBlockIdx;
            return true;
        }

        if (targetDocument.Blocks[startBlockIdx] is FlowParagraph startPara)
        {
            var lastKeptId = ResolveLastKeptPrefixInlineId(startPara, startCaret);
            postDeleteCaret = lastKeptId is { } pid
                ? CaretPosition.AfterInline(startPara.Id, pid)
                : CaretPosition.AtBlockStart(startPara.Id);
            postDeleteBlockIndex = startBlockIdx;
            return true;
        }

        if (targetDocument.Blocks[endBlockIdx] is FlowParagraph endPara)
        {
            postDeleteCaret = CaretPosition.AtBlockStart(endPara.Id);
            postDeleteBlockIndex = startBlockIdx;
            return true;
        }

        postDeleteCaret = startCaret;
        postDeleteBlockIndex = startBlockIdx;
        return true;
    }

    private static InlineId? ResolveLastKeptPrefixInlineId(FlowParagraph para, CaretPosition startCaret)
    {
        if (startCaret.InlineId is null)
        {
            return startCaret.Boundary == InlineBoundary.After && para.Inlines.Length > 0
                ? para.Inlines[^1].Id
                : null;
        }

        var sIdx = IndexOfInline(para, startCaret.InlineId.Value);
        if (sIdx < 0)
        {
            return null;
        }

        if (para.Inlines[sIdx] is TextRun &&
            startCaret.Boundary == InlineBoundary.TextOffset &&
            startCaret.GraphemeOffset > 0)
        {
            return para.Inlines[sIdx].Id;
        }

        if (startCaret.Boundary == InlineBoundary.After)
        {
            return para.Inlines[sIdx].Id;
        }

        return sIdx > 0 ? para.Inlines[sIdx - 1].Id : null;
    }

    private static DocumentBlock RemapBlockWithFreshIds(DocumentBlock block, MusicSectionId destinationSectionId)
    {
        return block switch
        {
            FlowParagraph fp => fp with
            {
                Id = BlockId.New(),
                Inlines = [.. fp.Inlines.Select(i => RemapInlineWithFreshIds(i, destinationSectionId))],
            },
            DecorationBlock db => db with { Id = BlockId.New() },
            PageBreakBlock => new PageBreakBlock(BlockId.New()),
            ChapterBreakBlock cb => cb with { Id = BlockId.New() },
            TocBlock tb => tb with { Id = BlockId.New() },
            _ => block,
        };
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859:Use concrete types when possible for improved performance", Justification = "Returns polymorphic InlineNode.")]
    private static InlineNode RemapInlineWithFreshIds(InlineNode inline, MusicSectionId destinationSectionId)
    {
        switch (inline)
        {
            case TextRun tr:
                return tr with { Id = InlineId.New() };

            case NeumeCluster nc:
                var compMap = new Dictionary<ComponentId, ComponentId>();
                var newComponents = ImmutableArray.CreateBuilder<SignComponent>(nc.Components.Length);
                foreach (var comp in nc.Components)
                {
                    var freshCompId = ComponentId.New();
                    compMap[comp.Id] = freshCompId;
                    newComponents.Add(comp with { Id = freshCompId });
                }

                var newOverrides = nc.VisualOverrides.ComponentOverrides.Length == 0
                    ? nc.VisualOverrides
                    : nc.VisualOverrides with
                    {
                        ComponentOverrides =
                        [
                            .. nc.VisualOverrides.ComponentOverrides.Select(co =>
                                compMap.TryGetValue(co.ComponentId, out var mapped)
                                    ? co with { ComponentId = mapped }
                                    : co),
                        ],
                    };

                return nc with
                {
                    Id = InlineId.New(),
                    MusicSectionId = destinationSectionId,
                    Components = newComponents.ToImmutable(),
                    VisualOverrides = newOverrides,
                };

            case MartyriaNode m:
                return m with
                {
                    Id = InlineId.New(),
                    MusicSectionId = destinationSectionId,
                };

            case MusicContextNode mc:
                return mc with
                {
                    Id = InlineId.New(),
                    MusicSectionId = destinationSectionId,
                };

            case InlineImage img:
                return img with { Id = InlineId.New() };

            case SoftLineBreak:
                return new SoftLineBreak(InlineId.New());

            default:
                return inline with { Id = InlineId.New() };
        }
    }

    private static FlowParagraph SliceParagraph(
        FlowParagraph para,
        CaretPosition? startCaret,
        CaretPosition? endCaret)
    {
        var startIdx = 0;
        var startGrapheme = 0;
        if (startCaret is not null)
        {
            if (startCaret.InlineId is null)
            {
                startIdx = startCaret.Boundary == InlineBoundary.Before ? 0 : para.Inlines.Length;
            }
            else
            {
                startIdx = IndexOfInline(para, startCaret.InlineId.Value);
                if (startCaret.Boundary == InlineBoundary.After)
                {
                    startIdx++;
                }
                else if (startCaret.Boundary == InlineBoundary.TextOffset)
                {
                    startGrapheme = startCaret.GraphemeOffset;
                }
            }
        }

        var endIdx = para.Inlines.Length - 1;
        var endGrapheme = int.MaxValue;
        if (endCaret is not null)
        {
            if (endCaret.InlineId is null)
            {
                endIdx = endCaret.Boundary == InlineBoundary.Before ? -1 : para.Inlines.Length - 1;
            }
            else
            {
                endIdx = IndexOfInline(para, endCaret.InlineId.Value);
                if (endCaret.Boundary == InlineBoundary.Before)
                {
                    endIdx--;
                }
                else if (endCaret.Boundary == InlineBoundary.TextOffset)
                {
                    endGrapheme = endCaret.GraphemeOffset;
                }
            }
        }

        var sliced = ImmutableArray.CreateBuilder<InlineNode>();
        for (var i = Math.Max(0, startIdx); i <= Math.Min(para.Inlines.Length - 1, endIdx); i++)
        {
            var inline = para.Inlines[i];
            if (inline is TextRun tr)
            {
                var len = GraphemeHelper.GetGraphemeLength(tr.Text);
                var from = i == startIdx ? Math.Clamp(startGrapheme, 0, len) : 0;
                var to = i == endIdx ? Math.Clamp(endGrapheme, 0, len) : len;
                if (to > from)
                {
                    var sub = GraphemeHelper.SubstringByGraphemes(tr.Text, from, to - from);
                    sliced.Add(tr with { Text = sub });
                }
            }
            else
            {
                sliced.Add(inline);
            }
        }

        return para with { Inlines = sliced.ToImmutable() };
    }

    private static string BuildPlainTextFallback(ImmutableArray<DocumentBlock> blocks)
    {
        var sb = new StringBuilder();
        var firstPara = true;
        foreach (var block in blocks)
        {
            if (block is not FlowParagraph fp)
            {
                continue;
            }

            if (!firstPara)
            {
                sb.Append('\n');
            }

            firstPara = false;
            foreach (var inline in fp.Inlines)
            {
                switch (inline)
                {
                    case TextRun tr:
                        sb.Append(tr.Text);
                        break;
                    case NeumeCluster nc when nc.Lyrics is not null:
                        sb.Append(nc.Lyrics.Text);
                        break;
                    case SoftLineBreak:
                        sb.Append('\n');
                        break;
                }
            }
        }

        return sb.ToString();
    }

    private static MusicSectionId ResolveDestinationSectionId(BookDocument doc, CaretPosition caret)
    {
        var blockIdx = IndexOfBlock(doc, caret.BlockId);
        if (blockIdx >= 0 && doc.Blocks[blockIdx] is FlowParagraph p)
        {
            var limit = p.Inlines.Length;
            if (caret.InlineId is { } id)
            {
                var idx = IndexOfInline(p, id);
                if (idx >= 0)
                {
                    limit = caret.Boundary == InlineBoundary.Before ? idx : idx + 1;
                }
            }

            for (var i = Math.Min(limit - 1, p.Inlines.Length - 1); i >= 0; i--)
            {
                if (TryGetMusicSectionId(p.Inlines[i], out var sec))
                {
                    return sec;
                }
            }
        }

        for (var b = Math.Min(blockIdx, doc.Blocks.Length - 1); b >= 0; b--)
        {
            if (doc.Blocks[b] is FlowParagraph prevP)
            {
                for (var i = prevP.Inlines.Length - 1; i >= 0; i--)
                {
                    if (TryGetMusicSectionId(prevP.Inlines[i], out var sec))
                    {
                        return sec;
                    }
                }
            }
        }

        return doc.MusicSections.Length > 0 ? doc.MusicSections[0].Id : MusicSectionId.New();
    }

    private static bool TryGetMusicSectionId(InlineNode node, out MusicSectionId sectionId)
    {
        switch (node)
        {
            case NeumeCluster nc:
                sectionId = nc.MusicSectionId;
                return true;
            case MartyriaNode m:
                sectionId = m.MusicSectionId;
                return true;
            case MusicContextNode mc:
                sectionId = mc.MusicSectionId;
                return true;
            default:
                sectionId = default;
                return false;
        }
    }

    private static bool TryGetCaretOrderKey(BookDocument doc, CaretPosition caret, out (int Block, int Inline, int BoundaryOrder, int Grapheme) key)
    {
        var blockIdx = IndexOfBlock(doc, caret.BlockId);
        if (blockIdx < 0)
        {
            key = default;
            return false;
        }

        if (doc.Blocks[blockIdx] is not FlowParagraph para || caret.InlineId is null)
        {
            var bOrder = caret.Boundary == InlineBoundary.Before ? -1 : int.MaxValue;
            key = (blockIdx, bOrder, 0, 0);
            return true;
        }

        var inlineIdx = IndexOfInline(para, caret.InlineId.Value);
        if (inlineIdx < 0)
        {
            key = default;
            return false;
        }

        var boundaryOrder = caret.Boundary switch
        {
            InlineBoundary.Before => 0,
            InlineBoundary.TextOffset => 1,
            InlineBoundary.After => 2,
            _ => 0,
        };
        key = (blockIdx, inlineIdx, boundaryOrder, caret.GraphemeOffset);
        return true;
    }

    private static int IndexOfBlock(BookDocument doc, BlockId blockId)
    {
        for (var i = 0; i < doc.Blocks.Length; i++)
        {
            if (doc.Blocks[i].Id == blockId)
            {
                return i;
            }
        }

        return -1;
    }

    private static int IndexOfInline(FlowParagraph para, InlineId inlineId)
    {
        for (var i = 0; i < para.Inlines.Length; i++)
        {
            if (para.Inlines[i].Id == inlineId)
            {
                return i;
            }
        }

        return -1;
    }
}
