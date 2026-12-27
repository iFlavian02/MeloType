using System.Globalization;
using System.IO.Compression;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using ByzWrite.Layout.Contracts;
using PDFtoImage;
using SkiaSharp;

namespace ByzWrite.IntegrationTests.Pdf;

internal sealed record PdfImageXObjectInfo(int WidthPx, int HeightPx);

internal sealed record PdfPageContentInfo(
    int PageIndex,
    RectPt MediaBoxPt,
    string ContentStream,
    int TextBlockCount,
    int VectorPathMoveCount,
    IReadOnlyList<PointPt> TextPositionsTopLeftPt);

internal sealed record PdfInspectionReport(
    bool HasValidHeader,
    bool HasValidEof,
    IReadOnlyList<string> EmbeddedFontNames,
    int FontFile2Count,
    IReadOnlyList<PdfImageXObjectInfo> ImageXObjects,
    IReadOnlyList<PdfPageContentInfo> Pages);

/// <summary>
/// Inspects generated PDF structure directly (streams, MediaBox, embedded FontFile2, Image XObjects,
/// BT/ET text matrices, vector paths) and exposes PDFium rasterization via PDFtoImage.
/// </summary>
internal static partial class PdfStructureInspector
{
    public static PdfInspectionReport Inspect(string pdfPath)
    {
        var bytes = File.ReadAllBytes(pdfPath);
        return Inspect(bytes);
    }

    public static PdfInspectionReport Inspect(byte[] pdfBytes)
    {
        var latin1 = Encoding.Latin1.GetString(pdfBytes);
        var hasHeader = latin1.StartsWith("%PDF-", StringComparison.Ordinal);
        var hasEof = latin1.TrimEnd().EndsWith("%%EOF", StringComparison.Ordinal);

        var fontNames = FontNameRegex().Matches(latin1)
            .Select(static m => m.Groups[1].Value)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var fontFile2Count = FontFile2Regex().Count(latin1);

        var imageObjects = ImageObjectRegex().Matches(latin1)
            .Select(static m =>
            {
                var w = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[3].Value;
                var h = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[4].Value;
                return new PdfImageXObjectInfo(
                    int.Parse(w, CultureInfo.InvariantCulture),
                    int.Parse(h, CultureInfo.InvariantCulture));
            })
            .ToList();

        var mediaBoxes = MediaBoxRegex().Matches(latin1)
            .Select(static m =>
            {
                var x0 = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                var y0 = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                var x1 = double.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                var y1 = double.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                return new RectPt(x0, y0, x1 - x0, y1 - y0);
            })
            .ToList();

        var pageContents = new List<PdfPageContentInfo>();
        var streams = ExtractDecompressedStreams(pdfBytes);
        var pageIndex = 0;

        foreach (var streamText in streams)
        {
            // Skia emits page content streams starting with the PDF->Skia top-left Y-flip matrix "1 0 0 -1 0 <height> cm".
            var flipMatch = YFlipMatrixRegex().Match(streamText);
            if (!flipMatch.Success)
            {
                continue;
            }

            var pageBox = pageIndex < mediaBoxes.Count
                ? mediaBoxes[pageIndex]
                : new RectPt(0, 0, 595, 842);

            var textBlocks = TextBlockRegex().Count(streamText);
            var pathMoves = PathMoveRegex().Count(streamText);
            var positions = new List<PointPt>();

            foreach (Match btMatch in TextBlockRegex().Matches(streamText))
            {
                var blockText = btMatch.Value;
                var curX = 0.0;
                var curY = 0.0;

                foreach (Match op in TextPositionOpRegex().Matches(blockText))
                {
                    if (op.Groups[1].Success)
                    {
                        curX = double.Parse(op.Groups[1].Value, CultureInfo.InvariantCulture);
                        curY = double.Parse(op.Groups[2].Value, CultureInfo.InvariantCulture);
                        if (Math.Abs(curX) > 1e-6 || Math.Abs(curY) > 1e-6)
                        {
                            positions.Add(new PointPt(curX, -curY));
                        }
                    }
                    else if (op.Groups[3].Success)
                    {
                        curX += double.Parse(op.Groups[3].Value, CultureInfo.InvariantCulture);
                        curY += double.Parse(op.Groups[4].Value, CultureInfo.InvariantCulture);
                        // Skia emits "1 0 0 -1 0 <h> cm" on page and "1 0 0 -1 0 0 Tm" in BT,
                        // so PDF text-space (x, y) corresponds to top-left page coordinates (x, -y).
                        positions.Add(new PointPt(curX, -curY));
                    }
                }
            }

            pageContents.Add(new PdfPageContentInfo(
                pageIndex,
                pageBox,
                streamText,
                textBlocks,
                pathMoves,
                positions));
            pageIndex++;
        }

        return new PdfInspectionReport(
            hasHeader,
            hasEof,
            fontNames,
            fontFile2Count,
            imageObjects,
            pageContents);
    }

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public static int GetPdfiumPageCount(byte[] pdfBytes)
    {
        using var ms = new MemoryStream(pdfBytes, writable: false);
        return Conversion.GetPageCount(ms);
    }

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public static SizePt GetPdfiumPageSizePt(byte[] pdfBytes, int pageIndex)
    {
        using var ms = new MemoryStream(pdfBytes, writable: false);
        var size = Conversion.GetPageSize(ms, page: pageIndex);
        return new SizePt(size.Width, size.Height);
    }

    [SupportedOSPlatform("windows")]
    [SupportedOSPlatform("macos")]
    [SupportedOSPlatform("linux")]
    public static byte[] RasterizePageToPngBytes(byte[] pdfBytes, int pageIndex, int dpi = 144)
    {
        using var ms = new MemoryStream(pdfBytes, writable: false);
        using SKBitmap bmp = Conversion.ToImage(ms, page: pageIndex, options: new RenderOptions(Dpi: dpi));
        using var image = SKImage.FromBitmap(bmp);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private static List<string> ExtractDecompressedStreams(byte[] pdfBytes)
    {
        var results = new List<string>();
        var markerStart = "stream"u8;
        var markerEnd = "endstream"u8;
        var span = pdfBytes.AsSpan();
        var cursor = 0;

        while (cursor < span.Length)
        {
            var relStart = span[cursor..].IndexOf(markerStart);
            if (relStart < 0)
            {
                break;
            }

            var dataStart = cursor + relStart + markerStart.Length;
            if (dataStart < span.Length && span[dataStart] == (byte)'\r')
            {
                dataStart++;
            }

            if (dataStart < span.Length && span[dataStart] == (byte)'\n')
            {
                dataStart++;
            }

            var relEnd = span[dataStart..].IndexOf(markerEnd);
            if (relEnd < 0)
            {
                break;
            }

            var dataEnd = dataStart + relEnd;
            while (dataEnd > dataStart && (span[dataEnd - 1] == (byte)'\n' || span[dataEnd - 1] == (byte)'\r'))
            {
                dataEnd--;
            }

            var raw = pdfBytes.AsMemory(dataStart, dataEnd - dataStart);
            if (raw.Length >= 2 && raw.Span[0] == 0x78)
            {
                try
                {
                    using var input = new MemoryStream(raw.ToArray(), writable: false);
                    using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                    using var output = new MemoryStream();
                    zlib.CopyTo(output);
                    results.Add(Encoding.Latin1.GetString(output.ToArray()));
                }
                catch (InvalidDataException)
                {
                }
            }
            else if (raw.Length > 0 && raw.Length < 1024 * 1024)
            {
                results.Add(Encoding.Latin1.GetString(raw.Span));
            }

            cursor = dataStart + relEnd + markerEnd.Length;
        }

        return results;
    }

    [GeneratedRegex(@"/FontName\s+/([^\s/>]+)", RegexOptions.CultureInvariant)]
    private static partial Regex FontNameRegex();

    [GeneratedRegex(@"/FontFile2\s+\d+\s+\d+\s+R", RegexOptions.CultureInvariant)]
    private static partial Regex FontFile2Regex();

    [GeneratedRegex(@"<<[^>]*?/Subtype\s+/Image[^>]*?/Width\s+(\d+)[^>]*?/Height\s+(\d+)[^>]*?>>|<<[^>]*?/Width\s+(\d+)[^>]*?/Height\s+(\d+)[^>]*?/Subtype\s+/Image[^>]*?>>", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex ImageObjectRegex();

    [GeneratedRegex(@"/MediaBox\s+\[\s*([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s+([-\d.]+)\s*\]", RegexOptions.CultureInvariant)]
    private static partial Regex MediaBoxRegex();

    [GeneratedRegex(@"^1\s+0\s+0\s+-1\s+0\s+[\d.]+\s+cm\b", RegexOptions.CultureInvariant)]
    private static partial Regex YFlipMatrixRegex();

    [GeneratedRegex(@"\bBT\b[\s\S]*?\bET\b", RegexOptions.CultureInvariant)]
    private static partial Regex TextBlockRegex();

    [GeneratedRegex(@"\b([-\d.]+)\s+([-\d.]+)\s+m\b", RegexOptions.CultureInvariant)]
    private static partial Regex PathMoveRegex();

    [GeneratedRegex(@"\b1\s+0\s+0\s+-1\s+([-\d.]+)\s+([-\d.]+)\s+Tm\b|\b([-\d.]+)\s+([-\d.]+)\s+Td\b", RegexOptions.CultureInvariant)]
    private static partial Regex TextPositionOpRegex();
}
