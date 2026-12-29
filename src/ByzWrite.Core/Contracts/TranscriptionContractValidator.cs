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

        foreach (var line in proposal.Lines)
        {
            foreach (var cluster in line.Clusters)
            {
                if (!catalog.TryGetSign(cluster.BaseSignId, out var baseEntry) || baseEntry is null)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown BaseSignId '{cluster.BaseSignId.Value}' in proposal line {line.LineIndex}.",
                        cluster.BaseSignId.Value));
                }
                else if (!baseEntry.Compatibility.CanBeClusterBase)
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatInvalidClusterBase,
                        $"Proposed BaseSignId '{cluster.BaseSignId.Value}' cannot be a cluster base.",
                        cluster.BaseSignId.Value));
                }

                foreach (var comp in cluster.Components)
                {
                    if (!catalog.TryGetSign(comp.SignId, out var compEntry) || compEntry is null)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatUnknownSignId,
                            $"Unknown component SignId '{comp.SignId.Value}' in proposal line {line.LineIndex}.",
                            comp.SignId.Value));
                    }
                    else if (!compEntry.Compatibility.CanBeComponent)
                    {
                        diagnostics.Add(Diagnostic.Error(
                            DiagnosticCodes.CatInvalidComponentSign,
                            $"Proposed component SignId '{comp.SignId.Value}' cannot be a component.",
                            comp.SignId.Value));
                    }
                }

                if (cluster.IsonChange?.SignId is { } isonSign && !catalog.ContainsSign(isonSign))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown Ison SignId '{isonSign.Value}' in proposal line {line.LineIndex}.",
                        isonSign.Value));
                }
            }

            foreach (var martyria in line.Martyrias)
            {
                if (!catalog.ContainsSign(martyria.NoteSignId))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown martyria NoteSignId '{martyria.NoteSignId.Value}' in proposal line {line.LineIndex}.",
                        martyria.NoteSignId.Value));
                }

                if (martyria.ModeSignId is { } modeSign && !catalog.ContainsSign(modeSign))
                {
                    diagnostics.Add(Diagnostic.Error(
                        DiagnosticCodes.CatUnknownSignId,
                        $"Unknown martyria ModeSignId '{modeSign.Value}' in proposal line {line.LineIndex}.",
                        modeSign.Value));
                }
            }
        }

        return diagnostics.ToImmutable();
    }
}
