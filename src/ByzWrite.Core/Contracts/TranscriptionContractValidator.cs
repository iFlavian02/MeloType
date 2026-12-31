using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class TranscriptionContractValidator
{
    public static Result<TranscriptionRequest, ImmutableArray<Diagnostic>> ParseAndValidateRequest(string json)
    {
        var parsed = TranscriptionJsonCodec.DeserializeRequest(json);
        if (parsed.IsFailure)
        {
            return parsed;
        }

        var diagnostics = ValidateRequest(parsed.Value);
        if (diagnostics.Length > 0)
        {
            return Result.FailMulti<TranscriptionRequest>(diagnostics);
        }

        return Result.OkMulti(parsed.Value);
    }

    public static ImmutableArray<Diagnostic> ValidateRequest(TranscriptionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (string.IsNullOrWhiteSpace(request.RequestId))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionRequest requestId cannot be empty."));
        }

        if (!ContractVersions.IsMajorSupported(request.ContractVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractUnsupportedVersion,
                $"Unsupported TranscriptionRequest contractVersion '{request.ContractVersion}'. Expected 1.x.y."));
        }

        if (!SemanticVersion.TryParse(request.NotationCatalogVersion, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"Invalid TranscriptionRequest notationCatalogVersion '{request.NotationCatalogVersion}'. Expected major.minor.patch."));
        }

        if (request.SourcePage < 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"TranscriptionRequest sourcePage ({request.SourcePage}) cannot be negative."));
        }

        if (request.Region is null)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractMissingRequiredField,
                "TranscriptionRequest region is required."));
        }
        else if (!double.IsFinite(request.Region.X)
                 || !double.IsFinite(request.Region.Y)
                 || !double.IsFinite(request.Region.Width)
                 || !double.IsFinite(request.Region.Height)
                 || !double.IsFinite(request.Region.RotationDegrees))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionRequest region coordinates and rotation must be finite numbers."));
        }
        else if (request.Region.Width <= 0.0 || request.Region.Height <= 0.0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionRequest region width and height must be positive."));
        }

        if (string.IsNullOrWhiteSpace(request.ImageMediaType))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionRequest imageMediaType cannot be empty."));
        }
        else
        {
            var trimmedMedia = request.ImageMediaType.Trim();
            if (!trimmedMedia.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                || trimmedMedia.Length <= "image/".Length
                || trimmedMedia.Any(char.IsWhiteSpace))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    $"Invalid TranscriptionRequest imageMediaType '{request.ImageMediaType}'. Expected 'image/<subtype>'."));
            }
        }

        if (string.IsNullOrWhiteSpace(request.ImageBase64))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                "TranscriptionRequest imageBase64 cannot be empty."));
        }
        else
        {
            try
            {
                var decoded = Convert.FromBase64String(request.ImageBase64);
                if (decoded.Length == 0)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.ContractInvalidFieldValue,
                        "TranscriptionRequest imageBase64 must decode to at least one byte."));
                }
            }
            catch (FormatException)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    "TranscriptionRequest imageBase64 is not valid base64 data."));
            }
        }

        if (request.Languages.IsDefaultOrEmpty)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractMissingRequiredField,
                "TranscriptionRequest languages array cannot be empty."));
        }
        else
        {
            foreach (var lang in request.Languages)
            {
                if (string.IsNullOrWhiteSpace(lang))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.ContractInvalidFieldValue,
                        "TranscriptionRequest languages entries must be non-empty strings."));
                    break;
                }
            }
        }

        return diagnostics.ToImmutable();
    }

    public static Result<TranscriptionProposal, ImmutableArray<Diagnostic>> ParseAndValidateProposal(
        string json,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var parsed = TranscriptionJsonCodec.DeserializeProposal(json);
        if (parsed.IsFailure)
        {
            return parsed;
        }

        var diagnostics = ValidateProposalAgainstCatalog(parsed.Value, catalog);
        if (diagnostics.Length > 0)
        {
            return Result.FailMulti<TranscriptionProposal>(diagnostics);
        }

        return Result.OkMulti(parsed.Value);
    }

    public static ImmutableArray<Diagnostic> ValidateProposalAgainstCatalog(
        TranscriptionProposal proposal,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(catalog);

        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        if (!ContractVersions.IsMajorSupported(proposal.ContractVersion, 1))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractUnsupportedVersion,
                $"Unsupported TranscriptionProposal contractVersion '{proposal.ContractVersion}'."));
        }

        if (!SemanticVersion.TryParse(proposal.NotationCatalogVersion, out _))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"Invalid TranscriptionProposal notationCatalogVersion '{proposal.NotationCatalogVersion}'. Expected major.minor.patch."));
        }

        if (proposal.Confidence is { } pConf && (!double.IsFinite(pConf) || pConf < 0.0 || pConf > 1.0))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"Proposal confidence ({pConf}) must be a finite number in [0, 1]."));
        }

        var seenLineIndices = new HashSet<int>();
        foreach (var line in proposal.Lines)
        {
            if (line.LineIndex < 0)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    $"Proposal lineIndex ({line.LineIndex}) cannot be negative."));
            }
            else if (!seenLineIndices.Add(line.LineIndex))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    $"Duplicate proposal lineIndex ({line.LineIndex})."));
            }

            var seenOrderIndices = new HashSet<int>();

            foreach (var cluster in line.Clusters)
            {
                ValidateOrderIndex(line.LineIndex, cluster.OrderIndex, seenOrderIndices, "cluster", diagnostics);

                if (!catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown BaseSignId '{cluster.BaseSignId.Value}' in proposal line {line.LineIndex}.",
                        cluster.BaseSignId.Value));
                }
                else if (!baseEntry.Compatibility.CanBeClusterBase || baseEntry.SemanticRole == SemanticRole.MartyriaBase)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidClusterBase,
                        $"Proposed BaseSignId '{cluster.BaseSignId.Value}' cannot be a cluster base.",
                        cluster.BaseSignId.Value));
                }

                var componentCounts = new Dictionary<SignId, int>();
                var presentComponentSignIds = new HashSet<SignId>();

                foreach (var comp in cluster.Components)
                {
                    presentComponentSignIds.Add(comp.SignId);
                    componentCounts[comp.SignId] = componentCounts.GetValueOrDefault(comp.SignId) + 1;

                    if (!catalog.TryGetSign(comp.SignId, out var compEntry) || compEntry is null)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatUnknownSignId,
                            $"Unknown component SignId '{comp.SignId.Value}' in proposal line {line.LineIndex}.",
                            comp.SignId.Value));
                    }
                    else
                    {
                        if (!compEntry.Compatibility.CanBeComponent)
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatInvalidComponentSign,
                                $"Proposed component SignId '{comp.SignId.Value}' cannot be a component.",
                                comp.SignId.Value));
                        }

                        if (compEntry.SemanticRole != comp.SemanticRole)
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatRoleMismatch,
                                $"Component '{comp.SignId.Value}' has role '{comp.SemanticRole}', expected '{compEntry.SemanticRole}'.",
                                comp.SignId.Value));
                        }

                        if (compEntry.AllowedAnchorRoles.Length > 0 && !compEntry.AllowedAnchorRoles.Contains(comp.AnchorRole))
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatDisallowedAnchorRole,
                                $"AnchorRole '{comp.AnchorRole}' is not allowed for component '{comp.SignId.Value}'.",
                                comp.SignId.Value));
                        }

                        if (baseEntry is not null &&
                            compEntry.Compatibility.RequiredBaseCategories.Length > 0 &&
                            !compEntry.Compatibility.RequiredBaseCategories.Contains(baseEntry.Category))
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatIncompatibleBaseCategory,
                                $"Component '{comp.SignId.Value}' is incompatible with base category '{baseEntry.Category}'.",
                                comp.SignId.Value));
                        }

                        if (componentCounts[comp.SignId] > compEntry.Compatibility.MaxPerCluster)
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatMaxPerClusterExceeded,
                                $"Component '{comp.SignId.Value}' exceeds maxPerCluster ({compEntry.Compatibility.MaxPerCluster}).",
                                comp.SignId.Value));
                        }
                    }

                    ValidateOptionalBoundingBox(comp.Bounds, $"component '{comp.SignId.Value}' in line {line.LineIndex}", diagnostics);
                }

                foreach (var comp in cluster.Components)
                {
                    if (!catalog.TryGetSign(comp.SignId, out var compEntry) || compEntry is null)
                    {
                        continue;
                    }

                    foreach (var excluded in compEntry.Compatibility.MutuallyExclusiveWith)
                    {
                        if (presentComponentSignIds.Contains(excluded))
                        {
                            diagnostics.Add(Diagnostic.Error(
                                DiagnosticCodes.CatMutuallyExclusiveComponents,
                                $"Component '{comp.SignId.Value}' cannot coexist with '{excluded.Value}' in the same cluster.",
                                comp.SignId.Value));
                        }
                    }
                }

                if (cluster.Lyrics is not null && string.IsNullOrWhiteSpace(cluster.Lyrics))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.DocWhitespaceLyrics,
                        $"Cluster orderIndex {cluster.OrderIndex} in line {line.LineIndex} has empty/whitespace lyrics; use null for absent syllables.",
                        cluster.BaseSignId.Value));
                }

                if (cluster.IsonChange is { } ison)
                {
                    ValidateProposedIsonChange(ison, catalog, $"line {line.LineIndex} cluster {cluster.OrderIndex}", diagnostics);
                }

                ValidateOptionalBoundingBox(cluster.Bounds, $"cluster {cluster.OrderIndex} in line {line.LineIndex}", diagnostics);

                if (cluster.Confidence is { } cConf && (!double.IsFinite(cConf) || cConf < 0.0 || cConf > 1.0))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.ContractInvalidFieldValue,
                        $"Cluster {cluster.OrderIndex} confidence ({cConf}) in line {line.LineIndex} must be a finite number in [0, 1]."));
                }
            }

            foreach (var martyria in line.Martyrias)
            {
                ValidateOrderIndex(line.LineIndex, martyria.OrderIndex, seenOrderIndices, "martyria", diagnostics);

                if (!catalog.TryGetSign(martyria.NoteSignId, out var noteEntry) || noteEntry is null)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown martyria NoteSignId '{martyria.NoteSignId.Value}' in proposal line {line.LineIndex}.",
                        martyria.NoteSignId.Value));
                }
                else if (noteEntry.Category != SignCategory.Martyria || noteEntry.SemanticRole != SemanticRole.MartyriaBase)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidMartyriaSign,
                        $"Sign '{martyria.NoteSignId.Value}' is not a valid MartyriaBase sign in proposal line {line.LineIndex}.",
                        martyria.NoteSignId.Value));
                }

                if (martyria.ModeSignId is { } modeSign)
                {
                    if (!catalog.TryGetSign(modeSign, out var modeEntry) || modeEntry is null)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatUnknownSignId,
                            $"Unknown martyria ModeSignId '{modeSign.Value}' in proposal line {line.LineIndex}.",
                            modeSign.Value));
                    }
                    else if (modeEntry.Category != SignCategory.Martyria || modeEntry.SemanticRole != SemanticRole.MartyriaComponent)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatInvalidMartyriaSign,
                            $"Sign '{modeSign.Value}' is not a valid MartyriaComponent sign in proposal line {line.LineIndex}.",
                            modeSign.Value));
                    }
                }

                if (martyria.TargetPitch is null || string.IsNullOrWhiteSpace(martyria.TargetPitch.StepName))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.ContractInvalidFieldValue,
                        $"Martyria orderIndex {martyria.OrderIndex} in line {line.LineIndex} requires a non-empty targetPitch stepName."));
                }

                ValidateOptionalBoundingBox(martyria.Bounds, $"martyria {martyria.OrderIndex} in line {line.LineIndex}", diagnostics);
            }
        }

        foreach (var unknown in proposal.Unknowns)
        {
            if (string.IsNullOrWhiteSpace(unknown.Reason))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractInvalidFieldValue,
                    "TranscriptionUnknown reason cannot be empty."));
            }

            if (unknown.Bounds is null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.ContractMissingRequiredField,
                    "TranscriptionUnknown requires non-null bounds."));
            }
            else
            {
                ValidateOptionalBoundingBox(unknown.Bounds, $"unknown '{unknown.Reason}'", diagnostics);
            }
        }

        return diagnostics.ToImmutable();
    }

    private static void ValidateOrderIndex(
        int lineIndex,
        int orderIndex,
        HashSet<int> seenOrderIndices,
        string itemKind,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (orderIndex < 0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"Proposal {itemKind} orderIndex ({orderIndex}) in line {lineIndex} cannot be negative."));
        }
        else if (!seenOrderIndices.Add(orderIndex))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"Duplicate proposal orderIndex ({orderIndex}) in line {lineIndex}."));
        }
    }

    private static void ValidateProposedIsonChange(
        IsonChange ison,
        NotationCatalog catalog,
        string context,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (ison.Kind == IsonChangeKind.Set)
        {
            if (ison.Pitch is null || string.IsNullOrWhiteSpace(ison.Pitch.StepName))
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidIsonChange,
                    $"IsonChange.Set in {context} requires a PitchDescriptor with non-empty stepName."));
            }

            if (ison.SignId is { } signId)
            {
                if (!catalog.TryGetSign(signId, out var entry) || entry is null)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown Ison SignId '{signId.Value}' in {context}.",
                        signId.Value));
                }
                else if (entry.Category != SignCategory.IsonIndicator || string.Equals(signId.Value, "ison.stop", StringComparison.Ordinal))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidIsonChange,
                        $"Sign '{signId.Value}' is not valid for IsonChange.Set in {context}.",
                        signId.Value));
                }
            }
        }
        else if (ison.Kind == IsonChangeKind.Stop)
        {
            if (ison.Pitch is not null)
            {
                diagnostics.Add(Diagnostic.Error(
                    DiagnosticCodes.CatInvalidIsonChange,
                    $"IsonChange.Stop in {context} must not specify a pitch."));
            }

            if (ison.SignId is { } signId)
            {
                if (!catalog.TryGetSign(signId, out _))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown Ison SignId '{signId.Value}' in {context}.",
                        signId.Value));
                }
                else if (!string.Equals(signId.Value, "ison.stop", StringComparison.Ordinal))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidIsonChange,
                        $"IsonChange.Stop in {context} only allows SignId 'ison.stop', got '{signId.Value}'.",
                        signId.Value));
                }
            }
        }
    }

    private static void ValidateOptionalBoundingBox(
        BoundingBox? bounds,
        string context,
        ImmutableArray<Diagnostic>.Builder diagnostics)
    {
        if (bounds is null)
        {
            return;
        }

        if (!double.IsFinite(bounds.X) ||
            !double.IsFinite(bounds.Y) ||
            !double.IsFinite(bounds.Width) ||
            !double.IsFinite(bounds.Height))
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"BoundingBox for {context} must contain finite coordinates."));
            return;
        }

        if (bounds.X < 0.0 || bounds.Y < 0.0 || bounds.Width <= 0.0 || bounds.Height <= 0.0)
        {
            diagnostics.Add(Diagnostic.Error(
                DiagnosticCodes.ContractInvalidFieldValue,
                $"BoundingBox for {context} must satisfy x >= 0, y >= 0, width > 0, height > 0."));
        }
    }
}
