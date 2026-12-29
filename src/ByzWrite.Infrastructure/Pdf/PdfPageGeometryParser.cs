using System.Collections.Immutable;
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using ByzWrite.Application.Contracts;

namespace ByzWrite.Infrastructure.Pdf;

/// <summary>
/// Raw page geometry parsed from a PDF <c>/Pages</c> tree without rendering any page content streams.
/// </summary>
public sealed record ParsedPdfPageGeometry(
    int PageIndex,
    PdfBoxPt MediaBoxPt,
    PdfBoxPt CropBoxPt,
    int IntrinsicRotationDegrees,
    bool HasExplicitCropBox);

/// <summary>
/// Pure-managed PDF structure parser extracting <c>/MediaBox</c>, <c>/CropBox</c>, and intrinsic
/// <c>/Rotate</c> (including <c>/Pages</c> tree inheritance, classic xref tables, PDF 1.5+ xref streams,
/// and compressed object streams). Never decodes page content streams or logs raw document text.
/// </summary>
public static partial class PdfPageGeometryParser
{
    private readonly record struct XRefEntry(bool IsCompressed, long OffsetOrObjStmNum, int GenerationOrIndex);

    private readonly record struct IndirectRef(int ObjectNumber, int Generation);

    public static ImmutableArray<ParsedPdfPageGeometry>? TryParse(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        if (!stream.CanSeek)
        {
            return null;
        }

        var savedPosition = stream.Position;
        try
        {
            stream.Position = 0;
            if (stream.Length <= 0 || stream.Length > 256L * 1024 * 1024)
            {
                return null;
            }

            using var ms = new MemoryStream((int)Math.Min(stream.Length, int.MaxValue));
            stream.CopyTo(ms);
            return TryParse(ms.ToArray());
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or UnauthorizedAccessException or InvalidDataException)
        {
            return null;
        }
        finally
        {
            try
            {
                stream.Position = savedPosition;
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException)
            {
            }
        }
    }

    public static ImmutableArray<ParsedPdfPageGeometry>? TryParse(byte[] pdfBytes)
    {
        ArgumentNullException.ThrowIfNull(pdfBytes);

        if (pdfBytes.Length < 16)
        {
            return null;
        }

        try
        {
            var document = new PdfObjectReader(pdfBytes);
            return document.ExtractPageGeometries();
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or InvalidDataException or IndexOutOfRangeException or ArgumentException)
        {
            return null;
        }
    }

    public static int NormalizeRotationDegrees(int degrees)
    {
        var mod = ((degrees % 360) + 360) % 360;
        var snapped = ((int)Math.Round(mod / 90.0) * 90) % 360;
        return snapped;
    }

    private sealed class PdfObjectReader
    {
        private readonly byte[] _bytes;
        private readonly string _latin1;
        private readonly Dictionary<int, XRefEntry> _xref = [];
        private readonly Dictionary<int, string> _objectBodyCache = [];
        private readonly HashSet<int> _loadedObjStms = [];
        private readonly Dictionary<int, string> _compressedObjects = [];
        private IndirectRef? _rootRef;
        private bool _fallbackScanned;

        public PdfObjectReader(byte[] bytes)
        {
            _bytes = bytes;
            _latin1 = Encoding.Latin1.GetString(bytes);
        }

        public ImmutableArray<ParsedPdfPageGeometry>? ExtractPageGeometries()
        {
            LoadXRefChain();

            if (_rootRef is null)
            {
                TryFindRootFromFallbackScan();
            }

            if (_rootRef is not { } rootRef)
            {
                return null;
            }

            var catalogBody = GetObjectBody(rootRef.ObjectNumber);
            if (string.IsNullOrEmpty(catalogBody))
            {
                return null;
            }

            var pagesRef = FindIndirectRef(catalogBody, "Pages");
            if (pagesRef is not { } rootPagesRef)
            {
                return null;
            }

            var pages = ImmutableArray.CreateBuilder<ParsedPdfPageGeometry>();
            var visited = new HashSet<int>();
            WalkPageTree(
                rootPagesRef.ObjectNumber,
                inheritedMediaBox: null,
                inheritedCropBox: null,
                inheritedHasExplicitCropBox: false,
                inheritedRotation: 0,
                visited,
                pages);

            return pages.Count > 0 ? pages.ToImmutable() : null;
        }

        private void WalkPageTree(
            int objNum,
            PdfBoxPt? inheritedMediaBox,
            PdfBoxPt? inheritedCropBox,
            bool inheritedHasExplicitCropBox,
            int inheritedRotation,
            HashSet<int> visited,
            ImmutableArray<ParsedPdfPageGeometry>.Builder output)
        {
            if (!visited.Add(objNum))
            {
                return;
            }

            var body = GetObjectBody(objNum);
            if (string.IsNullOrEmpty(body))
            {
                return;
            }

            var mediaBox = ResolveBox(body, "MediaBox") ?? inheritedMediaBox;

            var explicitCrop = ResolveBox(body, "CropBox");
            PdfBoxPt? cropBox;
            bool hasExplicitCrop;
            if (explicitCrop is not null)
            {
                cropBox = explicitCrop;
                hasExplicitCrop = true;
            }
            else
            {
                cropBox = inheritedCropBox;
                hasExplicitCrop = inheritedHasExplicitCropBox;
            }

            var rotation = ResolveRotation(body) ?? inheritedRotation;
            var nodeType = FindNameValue(body, "Type");

            if (string.Equals(nodeType, "Pages", StringComparison.Ordinal) ||
                (!string.Equals(nodeType, "Page", StringComparison.Ordinal) && ContainsKey(body, "Kids")))
            {
                var kids = ResolveKids(body);
                foreach (var kid in kids)
                {
                    WalkPageTree(kid.ObjectNumber, mediaBox, cropBox, hasExplicitCrop, rotation, visited, output);
                }

                return;
            }

            if (string.Equals(nodeType, "Page", StringComparison.Ordinal) || mediaBox is not null)
            {
                var effectiveMediaBox = (mediaBox ?? new PdfBoxPt(0.0, 0.0, 612.0, 792.0)).Normalized();
                PdfBoxPt effectiveCropBox;
                if (hasExplicitCrop && cropBox is not null)
                {
                    var clipped = cropBox.Normalized().Intersect(effectiveMediaBox);
                    effectiveCropBox = clipped.WidthPt > 0.0 && clipped.HeightPt > 0.0
                        ? clipped
                        : effectiveMediaBox;
                }
                else
                {
                    effectiveCropBox = effectiveMediaBox;
                }

                output.Add(new ParsedPdfPageGeometry(
                    output.Count,
                    effectiveMediaBox,
                    effectiveCropBox,
                    NormalizeRotationDegrees(rotation),
                    hasExplicitCrop));
            }
        }

        private void LoadXRefChain()
        {
            var startXRef = FindStartXRef();
            if (startXRef is null)
            {
                return;
            }

            var visitedOffsets = new HashSet<long>();
            long? nextOffset = startXRef;

            while (nextOffset is { } offset && offset >= 0 && offset < _bytes.Length && visitedOffsets.Add(offset))
            {
                if (StartsWithAt(offset, "xref"))
                {
                    nextOffset = ParseClassicXRef(offset);
                }
                else
                {
                    nextOffset = ParseXRefStream(offset);
                }
            }
        }

        private long? FindStartXRef()
        {
            var searchStart = Math.Max(0, _latin1.Length - 2048);
            var tail = _latin1[searchStart..];
            var match = StartXRefRegex().Match(tail);
            if (!match.Success)
            {
                match = StartXRefRegex().Match(_latin1);
            }

            if (match.Success && long.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var offset))
            {
                return offset;
            }

            return null;
        }

        private long? ParseClassicXRef(long startOffset)
        {
            var pos = (int)startOffset;
            if (pos + 4 > _latin1.Length)
            {
                return null;
            }

            pos += 4; // skip "xref"
            SkipWhitespace(ref pos);

            while (pos < _latin1.Length)
            {
                if (StartsWithAt(pos, "trailer"))
                {
                    pos += 7;
                    SkipWhitespace(ref pos);
                    var trailerDict = ReadDictionary(pos, out _);
                    if (trailerDict is null)
                    {
                        return null;
                    }

                    _rootRef ??= FindIndirectRef(trailerDict, "Root");

                    if (FindInteger(trailerDict, "Prev") is { } prev && prev >= 0)
                    {
                        return prev;
                    }

                    return null;
                }

                var firstObj = ReadIntToken(ref pos);
                if (firstObj is null)
                {
                    return null;
                }

                var count = ReadIntToken(ref pos);
                if (count is null || count < 0 || count > 2_000_000)
                {
                    return null;
                }

                for (var i = 0; i < count.Value; i++)
                {
                    SkipWhitespace(ref pos);
                    if (pos + 18 > _latin1.Length)
                    {
                        return null;
                    }

                    var offsetVal = ReadLongToken(ref pos);
                    var genVal = ReadIntToken(ref pos);
                    SkipWhitespace(ref pos);
                    if (pos >= _latin1.Length)
                    {
                        return null;
                    }

                    var flag = _latin1[pos++];
                    if (offsetVal is not null && genVal is not null && flag == 'n')
                    {
                        var objNum = firstObj.Value + i;
                        _xref.TryAdd(objNum, new XRefEntry(IsCompressed: false, offsetVal.Value, genVal.Value));
                    }
                }

                SkipWhitespace(ref pos);
            }

            return null;
        }

        private long? ParseXRefStream(long startOffset)
        {
            var pos = (int)startOffset;
            var objHeader = IndirectObjectHeaderRegex().Match(_latin1, pos);
            if (!objHeader.Success || objHeader.Index > pos + 64)
            {
                return null;
            }

            var dictStart = objHeader.Index + objHeader.Length;
            var dict = ReadDictionary(dictStart, out var dictEnd);
            if (dict is null)
            {
                return null;
            }

            _rootRef ??= FindIndirectRef(dict, "Root");

            var streamData = ExtractStreamBytes(dict, dictEnd);
            if (streamData is not null)
            {
                var wArray = FindIntArray(dict, "W");
                if (wArray is { Length: 3 } && wArray[0] >= 0 && wArray[1] >= 0 && wArray[2] >= 0)
                {
                    var w0 = wArray[0];
                    var w1 = wArray[1];
                    var w2 = wArray[2];
                    var entrySize = w0 + w1 + w2;
                    if (entrySize > 0 && entrySize <= 32)
                    {
                        var indexArray = FindIntArray(dict, "Index");
                        if (indexArray is null || indexArray.Length < 2 || indexArray.Length % 2 != 0)
                        {
                            var sizeVal = FindInteger(dict, "Size") ?? 0;
                            indexArray = [0, (int)Math.Max(0, sizeVal)];
                        }

                        var dataPos = 0;
                        for (var s = 0; s < indexArray.Length; s += 2)
                        {
                            var startObj = indexArray[s];
                            var count = indexArray[s + 1];
                            for (var i = 0; i < count && dataPos + entrySize <= streamData.Length; i++)
                            {
                                var type = w0 == 0 ? 1L : ReadBigEndianUInt(streamData, dataPos, w0);
                                var field1 = w1 == 0 ? 0L : ReadBigEndianUInt(streamData, dataPos + w0, w1);
                                var field2 = w2 == 0 ? 0L : ReadBigEndianUInt(streamData, dataPos + w0 + w1, w2);
                                dataPos += entrySize;

                                var objNum = startObj + i;
                                if (type == 1)
                                {
                                    _xref.TryAdd(objNum, new XRefEntry(IsCompressed: false, field1, (int)field2));
                                }
                                else if (type == 2)
                                {
                                    _xref.TryAdd(objNum, new XRefEntry(IsCompressed: true, field1, (int)field2));
                                }
                            }
                        }
                    }
                }
            }

            if (FindInteger(dict, "Prev") is { } prev && prev >= 0)
            {
                return prev;
            }

            return null;
        }

        private void EnsureFallbackScan()
        {
            if (_fallbackScanned)
            {
                return;
            }

            _fallbackScanned = true;
            foreach (Match match in IndirectObjectHeaderRegex().Matches(_latin1))
            {
                if (int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var objNum) &&
                    int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var gen))
                {
                    _xref.TryAdd(objNum, new XRefEntry(IsCompressed: false, match.Index, gen));
                }
            }
        }

        private void TryFindRootFromFallbackScan()
        {
            EnsureFallbackScan();
            foreach (var objNum in _xref.Keys)
            {
                var body = GetObjectBody(objNum);
                if (body is not null && string.Equals(FindNameValue(body, "Type"), "Catalog", StringComparison.Ordinal))
                {
                    _rootRef = new IndirectRef(objNum, 0);
                    return;
                }
            }
        }

        private string? GetObjectBody(int objNum)
        {
            if (_objectBodyCache.TryGetValue(objNum, out var cached))
            {
                return cached;
            }

            if (!_xref.TryGetValue(objNum, out var entry))
            {
                EnsureFallbackScan();
                if (!_xref.TryGetValue(objNum, out entry))
                {
                    return null;
                }
            }

            string? body;
            if (entry.IsCompressed)
            {
                LoadObjectStream((int)entry.OffsetOrObjStmNum);
                _compressedObjects.TryGetValue(objNum, out body);
            }
            else
            {
                body = ReadIndirectObjectBody(entry.OffsetOrObjStmNum);
            }

            if (body is not null)
            {
                _objectBodyCache[objNum] = body;
            }

            return body;
        }

        private string? ReadIndirectObjectBody(long offset)
        {
            if (offset < 0 || offset >= _latin1.Length)
            {
                return null;
            }

            var pos = (int)offset;
            var header = IndirectObjectHeaderRegex().Match(_latin1, pos);
            if (!header.Success || header.Index > pos + 16)
            {
                return null;
            }

            var bodyStart = header.Index + header.Length;
            var endObjIndex = _latin1.IndexOf("endobj", bodyStart, StringComparison.Ordinal);
            if (endObjIndex < 0)
            {
                return null;
            }

            return _latin1[bodyStart..endObjIndex];
        }

        private void LoadObjectStream(int objStmNum)
        {
            if (!_loadedObjStms.Add(objStmNum))
            {
                return;
            }

            if (!_xref.TryGetValue(objStmNum, out var entry) || entry.IsCompressed)
            {
                return;
            }

            var pos = (int)entry.OffsetOrObjStmNum;
            var header = IndirectObjectHeaderRegex().Match(_latin1, pos);
            if (!header.Success || header.Index > pos + 16)
            {
                return;
            }

            var dictStart = header.Index + header.Length;
            var dict = ReadDictionary(dictStart, out var dictEnd);
            if (dict is null)
            {
                return;
            }

            var n = FindInteger(dict, "N");
            var first = FindInteger(dict, "First");
            if (n is null || first is null || n <= 0 || first < 0)
            {
                return;
            }

            var decompressed = ExtractStreamBytes(dict, dictEnd);
            if (decompressed is null || first.Value > decompressed.Length)
            {
                return;
            }

            var text = Encoding.Latin1.GetString(decompressed);
            var indexPos = 0;
            var entries = new List<(int ObjNum, int RelativeOffset)>((int)Math.Min(n.Value, 100_000));
            for (var i = 0; i < n.Value; i++)
            {
                var oNum = ReadIntTokenFrom(text, ref indexPos);
                var relOffset = ReadIntTokenFrom(text, ref indexPos);
                if (oNum is null || relOffset is null)
                {
                    break;
                }

                entries.Add((oNum.Value, relOffset.Value));
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var start = (int)first.Value + entries[i].RelativeOffset;
                var end = i + 1 < entries.Count
                    ? (int)first.Value + entries[i + 1].RelativeOffset
                    : decompressed.Length;

                if (start >= 0 && end >= start && end <= text.Length)
                {
                    _compressedObjects.TryAdd(entries[i].ObjNum, text[start..end]);
                }
            }
        }

        private byte[]? ExtractStreamBytes(string dict, int afterDictPos)
        {
            var pos = afterDictPos;
            SkipWhitespace(ref pos);
            if (!StartsWithAt(pos, "stream"))
            {
                return null;
            }

            var dataStart = pos + 6;
            if (dataStart < _bytes.Length && _bytes[dataStart] == (byte)'\r')
            {
                dataStart++;
            }

            if (dataStart < _bytes.Length && _bytes[dataStart] == (byte)'\n')
            {
                dataStart++;
            }

            var endStreamIdx = _latin1.IndexOf("endstream", dataStart, StringComparison.Ordinal);
            if (endStreamIdx < 0)
            {
                return null;
            }

            var dataEnd = endStreamIdx;
            if (FindInteger(dict, "Length") is { } length && length >= 0 && dataStart + length <= _bytes.Length)
            {
                dataEnd = dataStart + (int)length;
            }
            else
            {
                while (dataEnd > dataStart && (_bytes[dataEnd - 1] == (byte)'\n' || _bytes[dataEnd - 1] == (byte)'\r'))
                {
                    dataEnd--;
                }
            }

            if (dataEnd < dataStart)
            {
                return null;
            }

            var raw = _bytes.AsSpan(dataStart, dataEnd - dataStart).ToArray();
            var filter = FindNameValue(dict, "Filter");

            if (string.IsNullOrEmpty(filter))
            {
                return raw;
            }

            if (!string.Equals(filter, "FlateDecode", StringComparison.Ordinal))
            {
                return null;
            }

            var inflated = DecompressZlib(raw);
            if (inflated is null)
            {
                return null;
            }

            var predictor = FindNestedInteger(dict, "DecodeParms", "Predictor") ?? 1;
            if (predictor >= 10)
            {
                var columns = FindNestedInteger(dict, "DecodeParms", "Columns") ?? 1;
                if (columns > 0 && columns <= 1024)
                {
                    return ApplyPngPredictor(inflated, (int)columns);
                }
            }

            return inflated;
        }

        private PdfBoxPt? ResolveBox(string dictBody, string key)
        {
            var inline = FindDoubleArray(dictBody, key);
            if (inline is { Length: >= 4 })
            {
                return new PdfBoxPt(inline[0], inline[1], inline[2], inline[3]).Normalized();
            }

            var indirect = FindIndirectRef(dictBody, key);
            if (indirect is { } r)
            {
                var target = GetObjectBody(r.ObjectNumber);
                if (target is not null)
                {
                    var match = BracketArrayRegex().Match(target);
                    if (match.Success)
                    {
                        var values = ParseDoubleList(match.Groups[1].Value);
                        if (values.Length >= 4)
                        {
                            return new PdfBoxPt(values[0], values[1], values[2], values[3]).Normalized();
                        }
                    }
                }
            }

            return null;
        }

        private int? ResolveRotation(string dictBody)
        {
            var inline = FindInteger(dictBody, "Rotate");
            if (inline is { } val)
            {
                return (int)val;
            }

            var indirect = FindIndirectRef(dictBody, "Rotate");
            if (indirect is { } r)
            {
                var target = GetObjectBody(r.ObjectNumber);
                if (target is not null && int.TryParse(target.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    return parsed;
                }
            }

            return null;
        }

        private List<IndirectRef> ResolveKids(string dictBody)
        {
            string? kidsContent = null;

            var match = Regex.Match(dictBody, @"/Kids\s*\[([^\]]*)\]", RegexOptions.CultureInvariant | RegexOptions.Singleline);
            if (match.Success)
            {
                kidsContent = match.Groups[1].Value;
            }
            else
            {
                var kidsRef = FindIndirectRef(dictBody, "Kids");
                if (kidsRef is { } r)
                {
                    var target = GetObjectBody(r.ObjectNumber);
                    if (target is not null)
                    {
                        var arrayMatch = BracketArrayRegex().Match(target);
                        if (arrayMatch.Success)
                        {
                            kidsContent = arrayMatch.Groups[1].Value;
                        }
                    }
                }
            }

            var result = new List<IndirectRef>();
            if (kidsContent is null)
            {
                return result;
            }

            foreach (Match refMatch in IndirectRefTokenRegex().Matches(kidsContent))
            {
                if (int.TryParse(refMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var objNum) &&
                    int.TryParse(refMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var gen))
                {
                    result.Add(new IndirectRef(objNum, gen));
                }
            }

            return result;
        }

        private string? ReadDictionary(int startPos, out int endPos)
        {
            endPos = startPos;
            var pos = startPos;
            SkipWhitespace(ref pos);
            if (!StartsWithAt(pos, "<<"))
            {
                return null;
            }

            var dictStart = pos;
            var depth = 0;
            while (pos < _latin1.Length - 1)
            {
                if (_latin1[pos] == '<' && _latin1[pos + 1] == '<')
                {
                    depth++;
                    pos += 2;
                }
                else if (_latin1[pos] == '>' && _latin1[pos + 1] == '>')
                {
                    depth--;
                    pos += 2;
                    if (depth == 0)
                    {
                        endPos = pos;
                        return _latin1[dictStart..pos];
                    }
                }
                else if (_latin1[pos] == '(')
                {
                    pos++;
                    while (pos < _latin1.Length)
                    {
                        if (_latin1[pos] == '\\')
                        {
                            pos += 2;
                        }
                        else if (_latin1[pos++] == ')')
                        {
                            break;
                        }
                    }
                }
                else
                {
                    pos++;
                }
            }

            return null;
        }

        private bool StartsWithAt(long pos, string token)
        {
            if (pos < 0 || pos + token.Length > _latin1.Length)
            {
                return false;
            }

            return string.CompareOrdinal(_latin1, (int)pos, token, 0, token.Length) == 0;
        }

        private void SkipWhitespace(ref int pos)
        {
            while (pos < _latin1.Length)
            {
                var ch = _latin1[pos];
                if (ch is ' ' or '\t' or '\r' or '\n' or '\f' or '\0')
                {
                    pos++;
                }
                else if (ch == '%')
                {
                    while (pos < _latin1.Length && _latin1[pos] is not '\r' and not '\n')
                    {
                        pos++;
                    }
                }
                else
                {
                    break;
                }
            }
        }

        private int? ReadIntToken(ref int pos) => ReadIntTokenFrom(_latin1, ref pos);

        private long? ReadLongToken(ref int pos)
        {
            SkipWhitespace(ref pos);
            var start = pos;
            if (pos < _latin1.Length && _latin1[pos] is '-' or '+')
            {
                pos++;
            }

            while (pos < _latin1.Length && char.IsAsciiDigit(_latin1[pos]))
            {
                pos++;
            }

            if (pos == start)
            {
                return null;
            }

            return long.TryParse(_latin1.AsSpan(start, pos - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }

        private static int? ReadIntTokenFrom(string text, ref int pos)
        {
            while (pos < text.Length && text[pos] is ' ' or '\t' or '\r' or '\n' or '\f' or '\0')
            {
                pos++;
            }

            var start = pos;
            if (pos < text.Length && text[pos] is '-' or '+')
            {
                pos++;
            }

            while (pos < text.Length && char.IsAsciiDigit(text[pos]))
            {
                pos++;
            }

            if (pos == start)
            {
                return null;
            }

            return int.TryParse(text.AsSpan(start, pos - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
        }

        private static bool ContainsKey(string dict, string key)
            => Regex.IsMatch(dict, $@"/{Regex.Escape(key)}(?![A-Za-z0-9_])", RegexOptions.CultureInvariant);

        private static IndirectRef? FindIndirectRef(string dict, string key)
        {
            var match = Regex.Match(
                dict,
                $@"/{Regex.Escape(key)}(?![A-Za-z0-9_])\s+(\d+)\s+(\d+)\s+R\b",
                RegexOptions.CultureInvariant);

            if (match.Success &&
                int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var objNum) &&
                int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var gen))
            {
                return new IndirectRef(objNum, gen);
            }

            return null;
        }

        private static string? FindNameValue(string dict, string key)
        {
            var match = Regex.Match(
                dict,
                $@"/{Regex.Escape(key)}(?![A-Za-z0-9_])\s*/([A-Za-z0-9_#.+-]+)",
                RegexOptions.CultureInvariant);

            return match.Success ? match.Groups[1].Value : null;
        }

        private static long? FindInteger(string dict, string key)
        {
            var match = Regex.Match(
                dict,
                $@"/{Regex.Escape(key)}(?![A-Za-z0-9_])\s+([+-]?\d+)(?!\s+\d+\s+R\b)(?!\.)",
                RegexOptions.CultureInvariant);

            if (match.Success &&
                long.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }

            return null;
        }

        private static long? FindNestedInteger(string dict, string outerKey, string innerKey)
        {
            var match = Regex.Match(
                dict,
                $@"/{Regex.Escape(outerKey)}(?![A-Za-z0-9_])\s*<<([^>]*)>>",
                RegexOptions.CultureInvariant | RegexOptions.Singleline);

            return match.Success ? FindInteger(match.Groups[1].Value, innerKey) : null;
        }

        private static int[]? FindIntArray(string dict, string key)
        {
            var doubles = FindDoubleArray(dict, key);
            if (doubles is null)
            {
                return null;
            }

            var result = new int[doubles.Length];
            for (var i = 0; i < doubles.Length; i++)
            {
                result[i] = (int)Math.Round(doubles[i]);
            }

            return result;
        }

        private static double[]? FindDoubleArray(string dict, string key)
        {
            var match = Regex.Match(
                dict,
                $@"/{Regex.Escape(key)}(?![A-Za-z0-9_])\s*\[([^\]]*)\]",
                RegexOptions.CultureInvariant | RegexOptions.Singleline);

            return match.Success ? ParseDoubleList(match.Groups[1].Value) : null;
        }

        private static double[] ParseDoubleList(string content)
        {
            var list = new List<double>();
            foreach (Match token in NumberTokenRegex().Matches(content))
            {
                if (double.TryParse(token.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var val) &&
                    double.IsFinite(val))
                {
                    list.Add(val);
                }
            }

            return [.. list];
        }

        private static long ReadBigEndianUInt(byte[] data, int offset, int width)
        {
            long value = 0;
            for (var i = 0; i < width; i++)
            {
                value = (value << 8) | data[offset + i];
            }

            return value;
        }

        private static byte[]? DecompressZlib(byte[] compressed)
        {
            try
            {
                using var input = new MemoryStream(compressed, writable: false);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlib.CopyTo(output);
                return output.ToArray();
            }
            catch (InvalidDataException)
            {
                return null;
            }
        }

        private static byte[]? ApplyPngPredictor(byte[] data, int columns)
        {
            var rowSize = columns + 1;
            if (rowSize <= 1 || data.Length % rowSize != 0)
            {
                return null;
            }

            var rowCount = data.Length / rowSize;
            var output = new byte[rowCount * columns];
            var prevRow = new byte[columns];

            for (var r = 0; r < rowCount; r++)
            {
                var filterType = data[r * rowSize];
                var srcOffset = (r * rowSize) + 1;
                var dstOffset = r * columns;

                for (var c = 0; c < columns; c++)
                {
                    var raw = data[srcOffset + c];
                    var left = c > 0 ? output[dstOffset + c - 1] : (byte)0;
                    var up = prevRow[c];
                    var upLeft = c > 0 ? prevRow[c - 1] : (byte)0;

                    var decoded = filterType switch
                    {
                        0 => raw,
                        1 => (byte)(raw + left),
                        2 => (byte)(raw + up),
                        3 => (byte)(raw + ((left + up) / 2)),
                        4 => (byte)(raw + PaethPredictor(left, up, upLeft)),
                        _ => raw,
                    };

                    output[dstOffset + c] = decoded;
                }

                Array.Copy(output, dstOffset, prevRow, 0, columns);
            }

            return output;
        }

        private static byte PaethPredictor(byte a, byte b, byte c)
        {
            var p = a + b - c;
            var pa = Math.Abs(p - a);
            var pb = Math.Abs(p - b);
            var pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc)
            {
                return a;
            }

            return pb <= pc ? b : c;
        }
    }

    [GeneratedRegex(@"startxref\s+(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex StartXRefRegex();

    [GeneratedRegex(@"(\d+)\s+(\d+)\s+obj\b", RegexOptions.CultureInvariant)]
    private static partial Regex IndirectObjectHeaderRegex();

    [GeneratedRegex(@"\[([^\]]*)\]", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex BracketArrayRegex();

    [GeneratedRegex(@"(\d+)\s+(\d+)\s+R\b", RegexOptions.CultureInvariant)]
    private static partial Regex IndirectRefTokenRegex();

    [GeneratedRegex(@"[+-]?(?:\d+\.?\d*|\.\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex NumberTokenRegex();
}
