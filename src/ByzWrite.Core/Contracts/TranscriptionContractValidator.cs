using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class TranscriptionContractValidator
{
    public static Result<TranscriptionRequest, ImmutableArray<Diagnostic>> ParseAndValidateRequest(string json)
        => TranscriptionJsonCodec.DeserializeRequest(json);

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
