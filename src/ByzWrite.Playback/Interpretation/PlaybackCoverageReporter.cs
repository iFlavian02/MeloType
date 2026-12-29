using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using ByzWrite.Core.Catalog;
using ByzWrite.Playback.Contracts;

namespace ByzWrite.Playback.Interpretation;

/// <summary>
/// Builds and formats editing versus playback coverage reports by cross-checking a
/// <see cref="NotationCatalog"/> against the active playback rule tables.
/// </summary>
public static class PlaybackCoverageReporter
{
    public static PlaybackCoverageReport Build(NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var signsBuilder = ImmutableArray.CreateBuilder<SignCoverageEntry>(catalog.Signs.Length);

        var editableCount = 0;
        var minimalSupportedCount = 0;
        var extendedSupportedCount = 0;
        var ornamentalCount = 0;
        var notApplicableCount = 0;
        var pendingCount = 0;
        var unsupportedCount = 0;
        var editableUninterpretedMinimal = 0;
        var editableUninterpretedExtended = 0;

        foreach (var entry in catalog.Signs)
        {
            var isEditable = entry.Status.Editing == EditingSupportStatus.Supported;
            var minimalClass = ClassifyMinimal(entry);
            var extendedClass = ClassifyExtended(entry);
            var notes = BuildNotes(entry, extendedClass);

            signsBuilder.Add(new SignCoverageEntry(
                entry.SignId,
                entry.NameEn,
                entry.Tier,
                entry.Category,
                entry.Status.Editing,
                entry.Status.Playback,
                extendedClass,
                minimalClass,
                isEditable,
                IsSavableInPackage: true,
                notes));

            if (isEditable)
            {
                editableCount++;
                if (minimalClass is PlaybackCoverageClassification.PendingAuthorEvidence or PlaybackCoverageClassification.Unsupported)
                {
                    editableUninterpretedMinimal++;
                }

                if (extendedClass is PlaybackCoverageClassification.PendingAuthorEvidence or PlaybackCoverageClassification.Unsupported)
                {
                    editableUninterpretedExtended++;
                }
            }

            if (minimalClass == PlaybackCoverageClassification.Supported)
            {
                minimalSupportedCount++;
            }

            switch (extendedClass)
            {
                case PlaybackCoverageClassification.Supported:
                    extendedSupportedCount++;
                    break;
                case PlaybackCoverageClassification.OrnamentalNoOp:
                    ornamentalCount++;
                    break;
                case PlaybackCoverageClassification.NotApplicable:
                    notApplicableCount++;
                    break;
                case PlaybackCoverageClassification.PendingAuthorEvidence:
                    pendingCount++;
                    break;
                case PlaybackCoverageClassification.Unsupported:
                    unsupportedCount++;
                    break;
            }
        }

        var signs = signsBuilder.MoveToImmutable();
        var allCategories = Enum.GetValues<SignCategory>();
        var categoriesBuilder = ImmutableArray.CreateBuilder<CategoryCoverageSummary>(allCategories.Length);

        foreach (var category in allCategories)
        {
            var total = 0;
            var catEditable = 0;
            var catMinimal = 0;
            var catExtended = 0;
            var catOrnamental = 0;
            var catNa = 0;
            var catPending = 0;
            var catUnsupported = 0;

            for (var i = 0; i < signs.Length; i++)
            {
                var sign = signs[i];
                if (sign.Category != category)
                {
                    continue;
                }

                total++;
                if (sign.IsEditableInUi)
                {
                    catEditable++;
                }

                if (sign.MinimalPlayback == PlaybackCoverageClassification.Supported)
                {
                    catMinimal++;
                }

                switch (sign.ExtendedPlayback)
                {
                    case PlaybackCoverageClassification.Supported:
                        catExtended++;
                        break;
                    case PlaybackCoverageClassification.OrnamentalNoOp:
                        catOrnamental++;
                        break;
                    case PlaybackCoverageClassification.NotApplicable:
                        catNa++;
                        break;
                    case PlaybackCoverageClassification.PendingAuthorEvidence:
                        catPending++;
                        break;
                    case PlaybackCoverageClassification.Unsupported:
                        catUnsupported++;
                        break;
                }
            }

            categoriesBuilder.Add(new CategoryCoverageSummary(
                category,
                total,
                catEditable,
                catMinimal,
                catExtended,
                catOrnamental,
                catNa,
                catPending,
                catUnsupported));
        }

        return new PlaybackCoverageReport(
            catalog.CatalogId,
            catalog.CatalogVersion,
            catalog.Signs.Length,
            editableCount,
            minimalSupportedCount,
            extendedSupportedCount,
            ornamentalCount,
            notApplicableCount,
            pendingCount,
            unsupportedCount,
            editableUninterpretedMinimal,
            editableUninterpretedExtended,
            categoriesBuilder.MoveToImmutable(),
            signs);
    }

    public static string FormatShortSummary(PlaybackCoverageReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{report.ExtendedSupportedCount}/{report.TotalSigns} playback · {report.OrnamentalNoOpCount} ornamental · {report.PendingAuthorEvidenceCount} pending · {report.EditableCount} editable");
    }

    public static string FormatMarkdown(PlaybackCoverageReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        sb.AppendLine("# ByzWrite — Editing vs. Playback Coverage Report (`S09.5`)");
        sb.AppendLine();
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Catalog:** `{report.CatalogId}` v`{report.CatalogVersion}`");
        sb.AppendLine(CultureInfo.InvariantCulture, $"- **Generated by:** `PlaybackCoverageReporter.FormatMarkdown`");
        sb.AppendLine("- **Package persistence:** All catalog signs — including pending-author-evidence and ornamental signs — remain valid and savable in `.psbook` packages.");
        sb.AppendLine();
        sb.AppendLine("## 1. Summary Totals");
        sb.AppendLine();
        sb.AppendLine("| Metric | Count |");
        sb.AppendLine("| --- | ---: |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Total catalog signs | {report.TotalSigns} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Editable in UI (`MinimalVertical`) | {report.EditableCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Minimal profile supported (`12-TET`) | {report.MinimalSupportedCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Extended profile supported (`72-moria`) | {report.ExtendedSupportedCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Ornamental (no playback effect) | {report.OrnamentalNoOpCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Not applicable (non-sounding marks) | {report.NotApplicableCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Pending author evidence | {report.PendingAuthorEvidenceCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Unsupported | {report.UnsupportedCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Editable signs uninterpreted in minimal profile | {report.EditableUninterpretedInMinimalCount} |");
        sb.AppendLine(CultureInfo.InvariantCulture, $"| Editable signs uninterpreted in extended profile | {report.EditableUninterpretedInExtendedCount} |");
        sb.AppendLine();
        sb.AppendLine("## 2. Coverage by Category");
        sb.AppendLine();
        sb.AppendLine("| Category | Total | Editable | Minimal | Extended | Ornamental | N/A | Pending | Unsupported |");
        sb.AppendLine("| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |");

        for (var i = 0; i < report.Categories.Length; i++)
        {
            var cat = report.Categories[i];
            sb.AppendLine(
                CultureInfo.InvariantCulture,
                $"| `{cat.Category}` | {cat.TotalSigns} | {cat.EditableCount} | {cat.MinimalSupportedCount} | {cat.ExtendedSupportedCount} | {cat.OrnamentalNoOpCount} | {cat.NotApplicableCount} | {cat.PendingAuthorEvidenceCount} | {cat.UnsupportedCount} |");
        }

        sb.AppendLine();
        sb.AppendLine("## 3. Ornamental Signs (No Playback Effect)");
        sb.AppendLine();
        sb.AppendLine("Approved as `QualityPlaybackPolicy.OrnamentalNoOp` (`docs/music-semantics.md` §7). Preserved visually and semantically, with zero warnings under the default extended profile.");
        sb.AppendLine();

        for (var i = 0; i < report.Signs.Length; i++)
        {
            var sign = report.Signs[i];
            if (sign.ExtendedPlayback == PlaybackCoverageClassification.OrnamentalNoOp)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"- `{sign.SignId.Value}` — {sign.NameEn} (`{sign.Tier}`)");
            }
        }

        sb.AppendLine();
        sb.AppendLine("## 4. Pending Author Evidence");
        sb.AppendLine();
        sb.AppendLine("These signs emit `PLAYBACK_UNSUPPORTED_SIGN` during compilation until author-approved semantics are recorded in `docs/music-semantics.md`. They remain savable in `.psbook` packages.");
        sb.AppendLine();
        sb.AppendLine("| `SignId` | Name | Category | Tier | Editable | Savable |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- |");

        for (var i = 0; i < report.Signs.Length; i++)
        {
            var sign = report.Signs[i];
            if (sign.ExtendedPlayback == PlaybackCoverageClassification.PendingAuthorEvidence)
            {
                sb.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"| `{sign.SignId.Value}` | {sign.NameEn} | `{sign.Category}` | `{sign.Tier}` | {(sign.IsEditableInUi ? "Yes" : "Planned")} | {(sign.IsSavableInPackage ? "Yes" : "No")} |");
            }
        }

        return sb.ToString();
    }

    private static PlaybackCoverageClassification ClassifyMinimal(CatalogSignEntry entry)
    {
        if (entry.Status.Playback == PlaybackSupportStatus.NotApplicable)
        {
            return PlaybackCoverageClassification.NotApplicable;
        }

        if (entry.Status.Playback == PlaybackSupportStatus.MinimalProfile)
        {
            return PlaybackCoverageClassification.Supported;
        }

        if (entry.Status.Playback == PlaybackSupportStatus.PendingSpec)
        {
            return PlaybackCoverageClassification.PendingAuthorEvidence;
        }

        return PlaybackCoverageClassification.Unsupported;
    }

    private static PlaybackCoverageClassification ClassifyExtended(CatalogSignEntry entry)
    {
        if (entry.Status.Playback == PlaybackSupportStatus.NotApplicable)
        {
            return PlaybackCoverageClassification.NotApplicable;
        }

        if (entry.Status.Playback == PlaybackSupportStatus.PendingSpec
            || ExtendedContextRules.IsPendingChroa(entry.SignId)
            || ExtendedTemporalRules.IsPendingTemporalSign(entry.SignId)
            || ExtendedTemporalRules.IsPendingCompoundSign(entry.SignId))
        {
            return PlaybackCoverageClassification.PendingAuthorEvidence;
        }

        if (entry.Category == SignCategory.QualitySign
            && ExtendedContextRules.IsApprovedQualitySign(entry.SignId))
        {
            return PlaybackCoverageClassification.OrnamentalNoOp;
        }

        if (entry.Status.Playback == PlaybackSupportStatus.MinimalProfile)
        {
            return PlaybackCoverageClassification.Supported;
        }

        if (entry.Category == SignCategory.Fthora)
        {
            return ExtendedContextRules.TryGetFthoraRule(entry.SignId, out _)
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        if (entry.Category == SignCategory.Accidental)
        {
            return ExtendedContextRules.TryGetAccidentalRule(entry.SignId, out _)
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        if (entry.Category == SignCategory.Martyria)
        {
            return entry.Status.Playback == PlaybackSupportStatus.ExtendedProfile
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        if (entry.Category == SignCategory.IsonIndicator)
        {
            return ExtendedContextRules.TryGetExtendedIsonPitch(entry.SignId, out _)
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        if (entry.Category == SignCategory.TimeSign)
        {
            return ExtendedTemporalRules.TryGetProlongationRule(entry.SignId, out _)
                || ExtendedTemporalRules.IsKorona(entry.SignId)
                || ExtendedTemporalRules.TryGetTemporalModifierRule(entry.SignId, out _)
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        if (entry.Category == SignCategory.IntervalCompound)
        {
            return ExtendedTemporalRules.TryGetExtendedCompoundRule(entry.SignId, out _)
                ? PlaybackCoverageClassification.Supported
                : PlaybackCoverageClassification.Unsupported;
        }

        return PlaybackCoverageClassification.Unsupported;
    }

    private static string BuildNotes(CatalogSignEntry entry, PlaybackCoverageClassification extendedClass)
        => extendedClass switch
        {
            PlaybackCoverageClassification.OrnamentalNoOp => "Ornamental (No Playback Effect)",
            PlaybackCoverageClassification.NotApplicable => "Non-sounding visual/structural mark",
            PlaybackCoverageClassification.PendingAuthorEvidence => "Pending author evidence (emits PLAYBACK_UNSUPPORTED_SIGN)",
            PlaybackCoverageClassification.Supported when entry.Status.Playback == PlaybackSupportStatus.MinimalProfile => "Supported in minimal and extended profiles",
            PlaybackCoverageClassification.Supported => "Supported in extended profile",
            _ => "Unsupported in current playback profile",
        };
}
