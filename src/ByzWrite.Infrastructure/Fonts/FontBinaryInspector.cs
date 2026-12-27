using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using ByzWrite.Layout.Contracts;
using SkiaSharp;

namespace ByzWrite.Infrastructure.Fonts;

/// <summary>
/// Inspects font binary bytes and OpenType tables to extract deterministic identity, version, and metrics.
/// </summary>
public static class FontBinaryInspector
{
    private const uint TagGpos = 0x47504F53; // 'GPOS'
    private const uint TagGsub = 0x47535542; // 'GSUB'
    private const uint TagName = 0x6E616D65; // 'name'
    private const uint TagHhea = 0x68686561; // 'hhea'
    private const uint TagOs2 = 0x4F532F32; // 'OS/2'

    public static string ComputeSha256Hex(ReadOnlySpan<byte> fontBytes)
        => Convert.ToHexStringLower(SHA256.HashData(fontBytes));

    public static FontIdentity Inspect(
        ReadOnlySpan<byte> fontBytes,
        SKTypeface typeface,
        string? filePath)
    {
        ArgumentNullException.ThrowIfNull(typeface);

        var sha256Hex = ComputeSha256Hex(fontBytes);
        var tableTags = typeface.GetTableTags();
        var hasGpos = false;
        var hasGsub = false;
        foreach (var tag in tableTags)
        {
            if (tag == TagGpos)
            {
                hasGpos = true;
            }
            else if (tag == TagGsub)
            {
                hasGsub = true;
            }
        }

        var unitsPerEm = typeface.UnitsPerEm > 0 ? typeface.UnitsPerEm : 1000;
        var versionString = ReadNameId5Version(typeface);
        var (ascender, descender) = ReadHheaAscenderDescender(typeface, unitsPerEm);
        var os2FsType = ReadOs2FsType(typeface);

        return new FontIdentity(
            FamilyName: typeface.FamilyName,
            VersionString: versionString,
            Sha256Hex: sha256Hex,
            FilePath: filePath,
            UnitsPerEm: unitsPerEm,
            AscenderUnits: ascender,
            DescenderUnits: descender,
            HasGpos: hasGpos,
            HasGsub: hasGsub,
            Os2FsType: os2FsType);
    }

    private static ushort? ReadOs2FsType(SKTypeface typeface)
    {
        var os2Data = typeface.GetTableData(TagOs2);
        if (os2Data is not { Length: >= 10 })
        {
            return null;
        }

        return BinaryPrimitives.ReadUInt16BigEndian(os2Data.AsSpan(8, 2));
    }

    private static (int AscenderUnits, int DescenderUnits) ReadHheaAscenderDescender(
        SKTypeface typeface,
        int unitsPerEm)
    {
        var hheaData = typeface.GetTableData(TagHhea);
        if (hheaData is { Length: >= 8 })
        {
            var ascender = BinaryPrimitives.ReadInt16BigEndian(hheaData.AsSpan(4, 2));
            var descender = BinaryPrimitives.ReadInt16BigEndian(hheaData.AsSpan(6, 2));
            return (ascender, descender);
        }

        using var skFont = new SKFont(typeface, unitsPerEm);
        var metrics = skFont.Metrics;
        var fallbackAscender = (int)Math.Round(-metrics.Ascent, MidpointRounding.AwayFromZero);
        var fallbackDescender = (int)Math.Round(-metrics.Descent, MidpointRounding.AwayFromZero);
        return (fallbackAscender, fallbackDescender);
    }

    private static string? ReadNameId5Version(SKTypeface typeface)
    {
        var nameData = typeface.GetTableData(TagName);
        if (nameData is null || nameData.Length < 6)
        {
            return null;
        }

        var span = nameData.AsSpan();
        var count = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(2, 2));
        var stringOffset = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(4, 2));

        if (6 + count * 12 > span.Length || stringOffset > span.Length)
        {
            return null;
        }

        string? macFallback = null;
        for (var i = 0; i < count; i++)
        {
            var recordOffset = 6 + i * 12;
            var platformId = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(recordOffset, 2));
            var nameId = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(recordOffset + 6, 2));
            if (nameId != 5)
            {
                continue;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(recordOffset + 8, 2));
            var offset = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(recordOffset + 10, 2));
            var start = stringOffset + offset;
            if (length == 0 || start < 0 || start + length > span.Length)
            {
                continue;
            }

            var rawSlice = span.Slice(start, length);
            if (platformId == 3)
            {
                var decoded = Encoding.BigEndianUnicode.GetString(rawSlice).Trim();
                if (!string.IsNullOrWhiteSpace(decoded))
                {
                    return decoded;
                }
            }
            else if (platformId == 1 && macFallback is null)
            {
                var decoded = Encoding.Latin1.GetString(rawSlice).Trim();
                if (!string.IsNullOrWhiteSpace(decoded))
                {
                    macFallback = decoded;
                }
            }
        }

        return macFallback;
    }
}
