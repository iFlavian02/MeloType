using System.Collections.Immutable;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Results;
using ByzWrite.Core.Validation;

namespace ByzWrite.Core.Contracts;

public static class DocumentContractValidator
{
    public static Result<BookDocument, ImmutableArray<Diagnostic>> ParseAndValidate(
        string json,
        NotationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        var parsed = BookDocumentJsonCodec.Deserialize(json);
        if (parsed.IsFailure)
        {
            return parsed;
        }

        var semanticDiagnostics = DocumentValidator.Validate(parsed.Value, catalog);
        if (semanticDiagnostics.Any(static d => d.Severity == DiagnosticSeverity.Error))
        {
            return Result.FailMulti<BookDocument>(semanticDiagnostics);
        }

        return Result.OkMulti(parsed.Value);
    }
}
