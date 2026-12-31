using ByzWrite.Application.Contracts;
using ByzWrite.Core.Catalog;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Core.Validation;
using ByzWrite.UnitTests.Catalog;
using ByzWrite.UnitTests.Fixtures;
using Xunit;

namespace ByzWrite.UnitTests.Contracts;

public sealed class ContractValidationTests
{
    private static readonly NotationCatalog Catalog = NotationCatalogLoaderTests.LoadProductionCatalog();

    private static string ReadContractFixture(string fileName)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Contracts", fileName));

    [Fact]
    public void Valid_book_document_fixture_passes_and_round_trips()
    {
        var json = ReadContractFixture("valid-book-document-v1.json");
        var result = DocumentContractValidator.ParseAndValidate(json, Catalog);

        Assert.True(result.IsSuccess, result.IsFailure ? string.Join("; ", result.Error.Select(d => d.Message)) : string.Empty);

        var reserialized = BookDocumentJsonCodec.Serialize(result.Value);
        var reparsed = DocumentContractValidator.ParseAndValidate(reserialized, Catalog);
        Assert.True(reparsed.IsSuccess);
        Assert.Equal(result.Value, reparsed.Value);
    }

    [Fact]
    public void Mixed_document_fixture_round_trips_through_json_codec()
    {
        var original = MixedDocumentFixture.Create();
        var json = BookDocumentJsonCodec.Serialize(original);
        var reparsed = DocumentContractValidator.ParseAndValidate(json, Catalog);

        Assert.True(reparsed.IsSuccess, reparsed.IsFailure ? string.Join("; ", reparsed.Error.Select(d => d.Message)) : string.Empty);
        Assert.Equal(original, reparsed.Value);
    }

    [Theory]
    [InlineData("invalid-book-document-unsupported-version.json", DiagnosticCodes.ContractUnsupportedVersion)]
    [InlineData("invalid-book-document-missing-field.json", DiagnosticCodes.ContractMissingRequiredField)]
    [InlineData("invalid-book-document-unknown-sign.json", DiagnosticCodes.CatUnknownSignId)]
    public void Invalid_book_document_fixtures_return_expected_diagnostic_code(string fileName, string expectedCode)
    {
        var json = ReadContractFixture(fileName);
        var result = DocumentContractValidator.ParseAndValidate(json, Catalog);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, d => d.Code == expectedCode);
    }

    [Fact]
    public void Valid_transcription_request_and_proposal_fixtures_pass_and_round_trip()
    {
        var reqJson = ReadContractFixture("valid-transcription-request-v1.json");
        var reqResult = TranscriptionContractValidator.ParseAndValidateRequest(reqJson);
        Assert.True(reqResult.IsSuccess);

        var reqRoundTrip = TranscriptionContractValidator.ParseAndValidateRequest(
            TranscriptionJsonCodec.SerializeRequest(reqResult.Value));
        Assert.True(reqRoundTrip.IsSuccess);
        Assert.Equal(reqResult.Value, reqRoundTrip.Value);

        var propJson = ReadContractFixture("valid-transcription-proposal-v1.json");
        var propResult = TranscriptionContractValidator.ParseAndValidateProposal(propJson, Catalog);
        Assert.True(propResult.IsSuccess, propResult.IsFailure ? string.Join("; ", propResult.Error.Select(d => d.Message)) : string.Empty);

        var propRoundTrip = TranscriptionContractValidator.ParseAndValidateProposal(
            TranscriptionJsonCodec.SerializeProposal(propResult.Value),
            Catalog);
        Assert.True(propRoundTrip.IsSuccess);
        Assert.Equal(propResult.Value, propRoundTrip.Value);
    }

    [Theory]
    [InlineData("invalid-transcription-proposal-unsupported-version.json", DiagnosticCodes.ContractUnsupportedVersion)]
    [InlineData("invalid-transcription-proposal-missing-field.json", DiagnosticCodes.ContractMissingRequiredField)]
    [InlineData("invalid-transcription-proposal-unknown-sign.json", DiagnosticCodes.CatUnknownSignId)]
    public void Invalid_transcription_proposal_fixtures_return_expected_diagnostic_code(string fileName, string expectedCode)
    {
        var json = ReadContractFixture(fileName);
        var result = TranscriptionContractValidator.ParseAndValidateProposal(json, Catalog);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Error, d => d.Code == expectedCode);
    }

    [Fact]
    public void Project_and_ai_schemas_are_separated_and_independently_versioned()
    {
        Assert.Equal("1.0.0", ContractVersions.BookDocumentSchemaVersion);
        Assert.Equal("1.0.0", ContractVersions.TranscriptionContractVersion);
        Assert.NotEqual(
            typeof(BookDocumentJsonCodec).Name,
            typeof(TranscriptionJsonCodec).Name);

        var docWithAiFieldName = """
        {
          "contractVersion": "1.0.0",
          "documentId": "doc_1"
        }
        """;
        var docResult = DocumentContractValidator.ParseAndValidate(docWithAiFieldName, Catalog);
        Assert.True(docResult.IsFailure);
        Assert.Contains(docResult.Error, d => d.Code == DiagnosticCodes.ContractMissingRequiredField);
    }

    [Fact]
    public void TranscriptionImporter_generates_fresh_ids_and_preserves_unknowns_and_missing_context_flag()
    {
        var propJson = ReadContractFixture("valid-transcription-proposal-v1.json");
        var proposal = TranscriptionContractValidator.ParseAndValidateProposal(propJson, Catalog).Value;

        var importer = new TranscriptionImporter();
        var bookmark = new InsertionBookmark(new DocumentId("doc_1"), DocumentRevision.Initial, new BlockId("blk_1"));
        var targetSection = new MusicSectionId("sec_target");

        var import1 = importer.PrepareImport(proposal, bookmark, targetSection, Catalog);
        var import2 = importer.PrepareImport(proposal, bookmark, targetSection, Catalog);

        Assert.True(import1.IsSuccess);
        Assert.True(import2.IsSuccess);
        Assert.True(import1.Value.RequiresDestinationContext);
        Assert.Single(import1.Value.Unknowns);
        Assert.Equal(2, import1.Value.ImportedNodes.Length);
        Assert.IsType<MartyriaNode>(import1.Value.ImportedNodes[0]);
        Assert.IsType<NeumeCluster>(import1.Value.ImportedNodes[1]);
        Assert.NotEqual(import1.Value.ImportedNodes[1].Id, import2.Value.ImportedNodes[1].Id);
    }

    [Fact]
    public void TranscriptionContractValidator_enforces_order_compatibility_ison_martyria_lyrics_and_bounds()
    {
        var duplicateOrder = new TranscriptionProposal(
            "req_dup",
            ContractVersions.TranscriptionContractVersion,
            Catalog.CatalogVersion,
            "test-provider",
            "test-model",
            hasLeadingContext: false,
            lines:
            [
                new TranscriptionLineProposal(
                    0,
                    clusters:
                    [
                        new TranscriptionClusterProposal(
                            0,
                            new SignId("martyria.pa_note"), // invalid cluster base (MartyriaBase)
                            components:
                            [
                                new TranscriptionComponentProposal(new SignId("time.klasma"), SemanticRole.BaseNeume, AnchorRole.Right),
                                new TranscriptionComponentProposal(new SignId("time.hapli"), SemanticRole.AttachedComponent, AnchorRole.Below),
                            ],
                            lyrics: "   ",
                            isonChange: IsonChange.Stop(new SignId("ison.pa")),
                            bounds: new BoundingBox(-1, 0, 10, 10),
                            confidence: 1.5),
                    ],
                    martyrias:
                    [
                        new TranscriptionMartyriaProposal(
                            0, // duplicate orderIndex with cluster
                            new SignId("neume.oligon"),
                            new SignId("time.klasma"),
                            PitchDescriptor.Pa,
                            MartyriaRole.SectionOpening),
                    ]),
            ]);

        var diagnostics = TranscriptionContractValidator.ValidateProposalAgainstCatalog(duplicateOrder, Catalog);

        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.ContractInvalidFieldValue);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatInvalidClusterBase);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatRoleMismatch);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatDisallowedAnchorRole);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatMutuallyExclusiveComponents);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.DocWhitespaceLyrics);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatInvalidIsonChange);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.CatInvalidMartyriaSign);
    }
}
