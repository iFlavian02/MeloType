using System.Buffers.Binary;
using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Avalonia.Fonts.Inter;
using ByzWrite.Core.Contracts;
using ByzWrite.Core.Documents;
using ByzWrite.Infrastructure.Fonts;
using ByzWrite.Layout.Contracts;

namespace ByzWrite.IntegrationTests.Pdf;

/// <summary>
/// Extracts OFL-1.1 licensed Inter TTF files from <c>Avalonia.Fonts.Inter</c> and builds
/// temporary notation font profiles for deterministic, cross-platform PDF export testing.
/// </summary>
internal sealed class LicensedFixtureFontHarness : IDisposable
{
    public static readonly FontProfileId LicensedProfileId = new("licensed-fixture-chant");
    public static readonly FontProfileId OutlineProfileId = new("outline-authorized-chant");
    public static readonly FontProfileId ForbiddenProfileId = new("forbidden-chant");
    public static readonly FontProfileId Os2RestrictedProfileId = new("os2-restricted-chant");
    public const string LicensedTextFamily = "Inter";

    private readonly string _rootDir;

    private LicensedFixtureFontHarness(
        string rootDir,
        string profilesDir,
        string fontsDir,
        string regularFontPath,
        string boldFontPath,
        string restrictedFontPath)
    {
        _rootDir = rootDir;
        ProfilesDirectory = profilesDir;
        FontsDirectory = fontsDir;
        RegularFontPath = regularFontPath;
        BoldFontPath = boldFontPath;
        RestrictedFontPath = restrictedFontPath;
    }

    public string ProfilesDirectory { get; }

    public string FontsDirectory { get; }

    public string RegularFontPath { get; }

    public string BoldFontPath { get; }

    public string RestrictedFontPath { get; }

    public static LicensedFixtureFontHarness Create(
        bool includeOs2RestrictedTextFont = false)
    {
        var rootDir = Path.Combine(Path.GetTempPath(), $"byzwrite-s074-fonts-{Guid.NewGuid():N}");
        var profilesDir = Path.Combine(rootDir, "profiles");
        var fontsDir = Path.Combine(rootDir, "fonts");
        Directory.CreateDirectory(profilesDir);
        Directory.CreateDirectory(fontsDir);

        var regularBytes = ExtractAvaloniaResourceBytes("/Assets/Inter-Regular.ttf");
        var boldBytes = ExtractAvaloniaResourceBytes("/Assets/Inter-Bold.ttf");
        var restrictedBytes = PatchOs2FsType(regularBytes, 0x0002);

        var regularPath = Path.Combine(fontsDir, "Inter-Regular.ttf");
        var boldPath = Path.Combine(fontsDir, "Inter-Bold.ttf");
        var restrictedPath = Path.Combine(fontsDir, "Inter-Regular-Restricted.ttf");

        File.WriteAllBytes(regularPath, includeOs2RestrictedTextFont ? restrictedBytes : regularBytes);
        File.WriteAllBytes(boldPath, boldBytes);
        File.WriteAllBytes(restrictedPath, restrictedBytes);

        var regularSha = Convert.ToHexStringLower(SHA256.HashData(regularBytes));
        var boldSha = Convert.ToHexStringLower(SHA256.HashData(boldBytes));
        var restrictedSha = Convert.ToHexStringLower(SHA256.HashData(restrictedBytes));

        WriteProfile(
            Path.Combine(profilesDir, "licensed-fixture-chant.json"),
            LicensedProfileId.Value,
            "Licensed Fixture Chant (Inter Regular, OFL-1.1)",
            subFontId: "lic_main",
            fileName: "Inter-Regular.ttf",
            familyName: LicensedTextFamily,
            sha256: includeOs2RestrictedTextFont ? restrictedSha : regularSha,
            allowRedistribution: true,
            allowDocumentEmbedding: true,
            allowPdfEmbedding: true,
            allowPdfOutlines: false);

        WriteProfile(
            Path.Combine(profilesDir, "outline-authorized-chant.json"),
            OutlineProfileId.Value,
            "Outline Authorized Chant (Inter Bold, Outlines Only)",
            subFontId: "out_main",
            fileName: "Inter-Bold.ttf",
            familyName: LicensedTextFamily,
            sha256: boldSha,
            allowRedistribution: true,
            allowDocumentEmbedding: true,
            allowPdfEmbedding: false,
            allowPdfOutlines: true);

        WriteProfile(
            Path.Combine(profilesDir, "forbidden-chant.json"),
            ForbiddenProfileId.Value,
            "Forbidden Chant Fixture",
            subFontId: "forb_main",
            fileName: "Inter-Regular.ttf",
            familyName: LicensedTextFamily,
            sha256: includeOs2RestrictedTextFont ? restrictedSha : regularSha,
            allowRedistribution: false,
            allowDocumentEmbedding: false,
            allowPdfEmbedding: false,
            allowPdfOutlines: false);

        WriteProfile(
            Path.Combine(profilesDir, "os2-restricted-chant.json"),
            Os2RestrictedProfileId.Value,
            "OS/2 Restricted Chant Fixture",
            subFontId: "os2_main",
            fileName: "Inter-Regular-Restricted.ttf",
            familyName: LicensedTextFamily,
            sha256: restrictedSha,
            allowRedistribution: true,
            allowDocumentEmbedding: true,
            allowPdfEmbedding: true,
            allowPdfOutlines: false);

        return new LicensedFixtureFontHarness(
            rootDir,
            profilesDir,
            fontsDir,
            regularPath,
            boldPath,
            restrictedPath);
    }

    public FontResolverOptions CreateResolverOptions(
        FontProfileId? defaultFallbackProfileId = null,
        bool useRestrictedTextFont = false)
        => new()
        {
            ProfilesDirectory = ProfilesDirectory,
            FontsDirectory = FontsDirectory,
            DefaultFallbackNotationProfileId = defaultFallbackProfileId ?? LicensedProfileId,
            ExplicitTextFontFiles = useRestrictedTextFont
                ? ImmutableArray.Create(RestrictedFontPath, BoldFontPath)
                : ImmutableArray.Create(RegularFontPath, BoldFontPath),
            FallbackTextFontFamilies = ImmutableArray.Create(LicensedTextFamily),
        };

    public DefaultFontResolver CreateResolver(
        FontProfileId? defaultFallbackProfileId = null,
        bool useRestrictedTextFont = false)
        => new(CreateResolverOptions(defaultFallbackProfileId, useRestrictedTextFont));

    private static byte[] ExtractAvaloniaResourceBytes(string targetPath)
    {
        var assembly = typeof(InterFontCollection).Assembly;
        using var resourceStream = assembly.GetManifestResourceStream("!AvaloniaResources")
            ?? throw new InvalidOperationException("Avalonia.Fonts.Inter does not contain !AvaloniaResources.");

        using var reader = new BinaryReader(resourceStream, Encoding.UTF8, leaveOpen: true);
        var indexLength = reader.ReadInt32();
        var version = reader.ReadInt32();
        if (version != 2)
        {
            throw new InvalidOperationException($"Unexpected AvaloniaResources version {version}.");
        }

        var entryCount = reader.ReadInt32();
        var payloadBase = 4L + indexLength;

        for (var i = 0; i < entryCount; i++)
        {
            var path = reader.ReadString();
            var offset = reader.ReadInt32();
            var size = reader.ReadInt32();
            if (string.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase))
            {
                resourceStream.Seek(payloadBase + offset, SeekOrigin.Begin);
                var data = new byte[size];
                var read = 0;
                while (read < size)
                {
                    var n = resourceStream.Read(data, read, size - read);
                    if (n <= 0)
                    {
                        throw new EndOfStreamException($"Unexpected EOF extracting '{targetPath}'.");
                    }

                    read += n;
                }

                return data;
            }
        }

        throw new FileNotFoundException($"Resource '{targetPath}' not found inside Avalonia.Fonts.Inter.");
    }

    /// <summary>
    /// Clones a TrueType binary and patches its OS/2 table fsType field while updating the table checksum.
    /// </summary>
    private static byte[] PatchOs2FsType(byte[] sourceFont, ushort newFsType)
    {
        var clone = (byte[])sourceFont.Clone();
        var span = clone.AsSpan();
        var numTables = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(4, 2));

        for (var i = 0; i < numTables; i++)
        {
            var recordOffset = 12 + (i * 16);
            var tag = Encoding.ASCII.GetString(span.Slice(recordOffset, 4));
            if (!string.Equals(tag, "OS/2", StringComparison.Ordinal))
            {
                continue;
            }

            var tableOffset = (int)BinaryPrimitives.ReadUInt32BigEndian(span.Slice(recordOffset + 8, 4));
            var tableLength = (int)BinaryPrimitives.ReadUInt32BigEndian(span.Slice(recordOffset + 12, 4));
            BinaryPrimitives.WriteUInt16BigEndian(span.Slice(tableOffset + 8, 2), newFsType);

            var checksum = ComputeOpenTypeTableChecksum(span.Slice(tableOffset, tableLength));
            BinaryPrimitives.WriteUInt32BigEndian(span.Slice(recordOffset + 4, 4), checksum);
            return clone;
        }

        throw new InvalidOperationException("Font binary does not contain an OS/2 table.");
    }

    private static uint ComputeOpenTypeTableChecksum(ReadOnlySpan<byte> table)
    {
        uint sum = 0;
        var i = 0;
        for (; i + 4 <= table.Length; i += 4)
        {
            sum += BinaryPrimitives.ReadUInt32BigEndian(table.Slice(i, 4));
        }

        if (i < table.Length)
        {
            Span<byte> tail = stackalloc byte[4];
            tail.Clear();
            table[i..].CopyTo(tail);
            sum += BinaryPrimitives.ReadUInt32BigEndian(tail);
        }

        return sum;
    }

    private static readonly JsonSerializerOptions IndentedJsonOptions = new() { WriteIndented = true };

    private static void WriteProfile(
        string outputPath,
        string profileId,
        string displayName,
        string subFontId,
        string fileName,
        string familyName,
        string sha256,
        bool allowRedistribution,
        bool allowDocumentEmbedding,
        bool allowPdfEmbedding,
        bool allowPdfOutlines)
    {
        var profile = new
        {
            schemaVersion = "1.0.0",
            profileId,
            profileVersion = "1.0.0",
            displayName,
            compositionStrategy = "GeometricAnchors",
            licensing = new
            {
                licenseName = "SIL Open Font License 1.1 (Fixture)",
                allowRedistribution,
                allowDocumentEmbedding,
                allowPdfEmbedding,
                allowPdfOutlines,
            },
            subFonts = new[]
            {
                new
                {
                    subFontId,
                    fileName,
                    familyName,
                    role = "PrimaryNotation",
                    unitsPerEm = 2048,
                    ascenderUnits = 1984,
                    descenderUnits = -494,
                    cmapMode = "Unicode",
                    scaleFactor = 1.0,
                    baselineShiftEm = 0.0,
                    sha256,
                },
            },
            metrics = new
            {
                defaultFontSizePt = 18.0,
                defaultClusterGapEm = 0.25,
                lyricsBaselineOffsetEm = -0.35,
                isonBaselineOffsetEm = 0.0,
                martyriaBaselineOffsetEm = 0.0,
            },
            signs = new Dictionary<string, object>
            {
                ["neume.ison"] = new { defaultGlyph = new { subFontId, charCode = 0x0399 }, placementMode = "Advance", widthClass = "Medium" },
                ["neume.oligon"] = new { defaultGlyph = new { subFontId, charCode = 0x039F }, placementMode = "Advance", widthClass = "Wide" },
                ["neume.petaste"] = new { defaultGlyph = new { subFontId, charCode = 0x03A0 }, placementMode = "Advance", widthClass = "Medium" },
                ["neume.kentemata"] = new { defaultGlyph = new { subFontId, charCode = 0x039A }, placementMode = "Advance", widthClass = "Narrow" },
                ["neume.apostrophos"] = new { defaultGlyph = new { subFontId, charCode = 0x0391 }, placementMode = "Advance", widthClass = "Narrow" },
                ["time.klasma"] = new { defaultGlyph = new { subFontId, charCode = 0x0027 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance" },
                ["ison.ni"] = new { defaultGlyph = new { subFontId, charCode = 0x039D }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance", defaultColorRole = "RubricRed" },
                ["ison.stop"] = new { defaultGlyph = new { subFontId, charCode = 0x00D7 }, placementMode = "BackstrikeFromBaseEnd", advancePolicy = "ZeroAdvance", defaultColorRole = "RubricRed" },
            },
        };

        var json = JsonSerializer.Serialize(profile, IndentedJsonOptions);
        File.WriteAllText(outputPath, json, Encoding.UTF8);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDir))
            {
                Directory.Delete(_rootDir, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
