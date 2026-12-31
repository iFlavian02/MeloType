using System.Collections.Immutable;
using ByzWrite.Core.Documents;

namespace ByzWrite.Core.Contracts;

/// <summary>
/// Evaluates a predicted <see cref="TranscriptionProposal"/> against reviewed ground truth
/// while keeping schema/catalog validity strictly distinct from musical and textual correctness.
/// </summary>
public static class RecognitionProposalEvaluator
{
    public static SampleCorrectnessMetrics Evaluate(
        TranscriptionProposal predicted,
        TranscriptionProposal reference)
    {
        ArgumentNullException.ThrowIfNull(predicted);
        ArgumentNullException.ThrowIfNull(reference);

        var refLines = reference.Lines.OrderBy(static l => l.LineIndex).ToList();
        var hypLines = predicted.Lines.OrderBy(static l => l.LineIndex).ToList();

        var refClusters = refLines
            .SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex))
            .ToList();
        var hypClusters = hypLines
            .SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex))
            .ToList();

        var refBaseSigns = refClusters.Select(static c => c.BaseSignId.Value).ToList();
        var hypBaseSigns = hypClusters.Select(static c => c.BaseSignId.Value).ToList();

        var (baseSeqMetrics, alignedPairs) = AlignAndScoreSequence(refBaseSigns, hypBaseSigns);

        var componentMetrics = ScoreAlignedComponents(refClusters, hypClusters, alignedPairs, fthorasOnly: false);
        var fthoraMetrics = ScoreAlignedComponents(refClusters, hypClusters, alignedPairs, fthorasOnly: true);

        var refMartyrias = refLines
            .SelectMany(static l => l.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => (l.LineIndex, m)))
            .Select(static x => BuildMartyriaKey(x.LineIndex, x.m))
            .ToList();
        var hypMartyrias = hypLines
            .SelectMany(static l => l.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => (l.LineIndex, m)))
            .Select(static x => BuildMartyriaKey(x.LineIndex, x.m))
            .ToList();
        var martyriaMetrics = ScoreMultiset(refMartyrias, hypMartyrias);

        var refIsons = refLines
            .SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex)
                .Where(static c => c.IsonChange is not null)
                .Select(c => BuildIsonKey(l.LineIndex, c.IsonChange!)))
            .ToList();
        var hypIsons = hypLines
            .SelectMany(static l => l.Clusters.OrderBy(static c => c.OrderIndex)
                .Where(static c => c.IsonChange is not null)
                .Select(c => BuildIsonKey(l.LineIndex, c.IsonChange!)))
            .ToList();
        var isonMetrics = ScoreMultiset(refIsons, hypIsons);

        var lyricMetrics = ScoreLyrics(refClusters, hypClusters, alignedPairs);

        var exactMatch = IsFragmentExactMatch(refLines, hypLines, reference.Unknowns.Length, predicted.Unknowns.Length);

        return new SampleCorrectnessMetrics(
            GroundTruthAvailable: true,
            BaseNeumeSequence: baseSeqMetrics,
            ComponentAttachments: componentMetrics,
            Fthoras: fthoraMetrics,
            Martyrias: martyriaMetrics,
            IsonChanges: isonMetrics,
            Lyrics: lyricMetrics,
            FragmentExactMatch: exactMatch);
    }

    public static BaselineRunSummary ComputeSummary(
        ImmutableArray<BaselineSampleResult> samples,
        double totalElapsedMs)
    {
        var normalized = samples.IsDefault ? ImmutableArray<BaselineSampleResult>.Empty : samples;

        var targetCount = normalized.Length;
        var attempted = normalized.Where(static s => s.TransferAttempted).ToList();
        var blockedCount = normalized.Count(static s => IsBlockedStatus(s.Status));
        var failedCount = normalized.Count(static s => IsFailedStatus(s.Status));
        var transportSuccessCount = normalized.Count(static s =>
            s.TransferAttempted
            && s.Status is BaselineSampleStatus.Succeeded
                or BaselineSampleStatus.FailedCatalogValidation
                or BaselineSampleStatus.FailedSchemaValidation);

        var schemaValidCount = normalized.Count(static s => s.IsSchemaValid);
        var catalogValidCount = normalized.Count(static s => s.IsCatalogValid);

        var gtSamples = normalized.Where(static s => s.Correctness.GroundTruthAvailable).ToList();
        var exactMatchCount = gtSamples.Count(static s => s.Correctness.FragmentExactMatch == true);

        var schemaRate = attempted.Count > 0 ? schemaValidCount / (double)attempted.Count : 0.0;
        var catalogRate = attempted.Count > 0 ? catalogValidCount / (double)attempted.Count : 0.0;
        var exactRate = gtSamples.Count > 0 ? exactMatchCount / (double)gtSamples.Count : 0.0;

        SequenceErrorMetrics? aggBase = null;
        PrecisionRecallF1Metrics? aggComp = null;
        PrecisionRecallF1Metrics? aggFthora = null;
        PrecisionRecallF1Metrics? aggMartyria = null;
        PrecisionRecallF1Metrics? aggIson = null;
        LyricErrorMetrics? aggLyrics = null;

        if (gtSamples.Count > 0)
        {
            aggBase = AggregateSequence(gtSamples.Select(static s => s.Correctness.BaseNeumeSequence));
            aggComp = AggregateF1(gtSamples.Select(static s => s.Correctness.ComponentAttachments));
            aggFthora = AggregateF1(gtSamples.Select(static s => s.Correctness.Fthoras));
            aggMartyria = AggregateF1(gtSamples.Select(static s => s.Correctness.Martyrias));
            aggIson = AggregateF1(gtSamples.Select(static s => s.Correctness.IsonChanges));
            aggLyrics = AggregateLyrics(gtSamples.Select(static s => s.Correctness.Lyrics));
        }

        double? meanLatency = null;
        double? medianLatency = null;
        double? p95Latency = null;
        if (attempted.Count > 0)
        {
            var sortedLatencies = attempted.Select(static s => s.ElapsedMs).OrderBy(static x => x).ToList();
            meanLatency = sortedLatencies.Average();
            medianLatency = ComputePercentile(sortedLatencies, 0.50);
            p95Latency = ComputePercentile(sortedLatencies, 0.95);
        }

        long promptTokens = 0;
        long outputTokens = 0;
        long thinkingTokens = 0;
        long cachedTokens = 0;
        long totalTokens = 0;
        var pricedCosts = new List<decimal>();

        foreach (var sample in attempted)
        {
            if (sample.TokenUsage is { } usage)
            {
                promptTokens += usage.PromptTokens ?? 0;
                outputTokens += usage.OutputTokens ?? 0;
                thinkingTokens += usage.ThinkingTokens ?? 0;
                cachedTokens += usage.CachedInputTokens ?? 0;
                totalTokens += usage.TotalTokens ?? ((usage.PromptTokens ?? 0) + (usage.OutputTokens ?? 0) + (usage.ThinkingTokens ?? 0));
            }

            if (sample.EstimatedCostUsd is { } cost)
            {
                pricedCosts.Add(cost);
            }
        }

        decimal? totalCost = pricedCosts.Count > 0 ? pricedCosts.Sum() : null;
        decimal? meanCost = pricedCosts.Count > 0 ? pricedCosts.Sum() / pricedCosts.Count : null;

        return new BaselineRunSummary(
            TargetRegionCount: targetCount,
            AttemptedCount: attempted.Count,
            BlockedCount: blockedCount,
            FailedCount: failedCount,
            TransportSuccessCount: transportSuccessCount,
            SchemaValidCount: schemaValidCount,
            CatalogValidCount: catalogValidCount,
            GroundTruthEvaluatedCount: gtSamples.Count,
            FragmentExactMatchCount: exactMatchCount,
            SchemaValidityRate: schemaRate,
            CatalogValidityRate: catalogRate,
            FragmentExactMatchRate: exactRate,
            AggregateBaseNeumeSequence: aggBase,
            AggregateComponentAttachments: aggComp,
            AggregateFthoras: aggFthora,
            AggregateMartyrias: aggMartyria,
            AggregateIsonChanges: aggIson,
            AggregateLyrics: aggLyrics,
            TotalElapsedMs: totalElapsedMs,
            MeanLatencyMs: meanLatency,
            MedianLatencyMs: medianLatency,
            P95LatencyMs: p95Latency,
            TotalPromptTokens: promptTokens,
            TotalOutputTokens: outputTokens,
            TotalThinkingTokens: thinkingTokens,
            TotalCachedInputTokens: cachedTokens,
            TotalTokens: totalTokens,
            TotalEstimatedCostUsd: totalCost,
            MeanEstimatedCostUsdPerAttempt: meanCost);
    }

    public static bool IsBlockedStatus(BaselineSampleStatus status)
        => status is BaselineSampleStatus.BlockedNotEligible
            or BaselineSampleStatus.BlockedMissingAuthorization
            or BaselineSampleStatus.BlockedMissingCredentials
            or BaselineSampleStatus.BlockedBudgetExceeded
            or BaselineSampleStatus.BlockedAuditFailed;

    public static bool IsFailedStatus(BaselineSampleStatus status)
        => status is BaselineSampleStatus.FailedInvalidRequest
            or BaselineSampleStatus.FailedTransport
            or BaselineSampleStatus.FailedTimeout
            or BaselineSampleStatus.FailedCancelled
            or BaselineSampleStatus.FailedHttpError
            or BaselineSampleStatus.FailedRateLimited
            or BaselineSampleStatus.FailedResponseFormat
            or BaselineSampleStatus.FailedSchemaValidation
            or BaselineSampleStatus.FailedCatalogValidation;

    private static (SequenceErrorMetrics Metrics, List<(int RefIdx, int HypIdx)> AlignedPairs) AlignAndScoreSequence(
        List<string> reference,
        List<string> hypothesis)
    {
        var n = reference.Count;
        var m = hypothesis.Count;
        var dp = new int[n + 1, m + 1];

        for (var i = 0; i <= n; i++)
        {
            dp[i, 0] = i;
        }

        for (var j = 0; j <= m; j++)
        {
            dp[0, j] = j;
        }

        for (var i = 1; i <= n; i++)
        {
            for (var j = 1; j <= m; j++)
            {
                var cost = string.Equals(reference[i - 1], hypothesis[j - 1], StringComparison.Ordinal) ? 0 : 1;
                var sub = dp[i - 1, j - 1] + cost;
                var del = dp[i - 1, j] + 1;
                var ins = dp[i, j - 1] + 1;
                dp[i, j] = Math.Min(sub, Math.Min(del, ins));
            }
        }

        var substitutions = 0;
        var insertions = 0;
        var deletions = 0;
        var pairs = new List<(int RefIdx, int HypIdx)>();

        var r = n;
        var c = m;
        while (r > 0 || c > 0)
        {
            if (r > 0 && c > 0)
            {
                var cost = string.Equals(reference[r - 1], hypothesis[c - 1], StringComparison.Ordinal) ? 0 : 1;
                if (dp[r, c] == dp[r - 1, c - 1] + cost)
                {
                    if (cost == 1)
                    {
                        substitutions++;
                    }

                    pairs.Add((r - 1, c - 1));
                    r--;
                    c--;
                    continue;
                }
            }

            if (r > 0 && dp[r, c] == dp[r - 1, c] + 1)
            {
                deletions++;
                r--;
            }
            else
            {
                insertions++;
                c--;
            }
        }

        pairs.Reverse();

        var totalEdits = substitutions + insertions + deletions;
        var errorRate = n == 0
            ? (m == 0 ? 0.0 : 1.0)
            : totalEdits / (double)n;

        return (
            new SequenceErrorMetrics(
                ReferenceCount: n,
                HypothesisCount: m,
                Substitutions: substitutions,
                Insertions: insertions,
                Deletions: deletions,
                ErrorRate: errorRate,
                ExactMatch: totalEdits == 0),
            pairs);
    }

    private static PrecisionRecallF1Metrics ScoreAlignedComponents(
        List<TranscriptionClusterProposal> refClusters,
        List<TranscriptionClusterProposal> hypClusters,
        List<(int RefIdx, int HypIdx)> alignedPairs,
        bool fthorasOnly)
    {
        var refCount = 0;
        var hypCount = 0;
        var tp = 0;

        foreach (var cluster in refClusters)
        {
            refCount += cluster.Components.Count(c => MatchesFilter(c, fthorasOnly));
        }

        foreach (var cluster in hypClusters)
        {
            hypCount += cluster.Components.Count(c => MatchesFilter(c, fthorasOnly));
        }

        foreach (var (refIdx, hypIdx) in alignedPairs)
        {
            var refKeys = refClusters[refIdx].Components
                .Where(c => MatchesFilter(c, fthorasOnly))
                .Select(static c => BuildComponentKey(c))
                .ToList();
            var hypKeys = hypClusters[hypIdx].Components
                .Where(c => MatchesFilter(c, fthorasOnly))
                .Select(static c => BuildComponentKey(c))
                .ToList();

            tp += CountMultisetIntersection(refKeys, hypKeys);
        }

        return BuildF1Metrics(refCount, hypCount, tp);
    }

    private static bool MatchesFilter(TranscriptionComponentProposal component, bool fthorasOnly)
        => !fthorasOnly || component.SignId.Value.StartsWith("fthora.", StringComparison.Ordinal);

    private static PrecisionRecallF1Metrics ScoreMultiset(List<string> reference, List<string> hypothesis)
        => BuildF1Metrics(reference.Count, hypothesis.Count, CountMultisetIntersection(reference, hypothesis));

    private static int CountMultisetIntersection(List<string> reference, List<string> hypothesis)
    {
        if (reference.Count == 0 || hypothesis.Count == 0)
        {
            return 0;
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in reference)
        {
            counts[item] = counts.GetValueOrDefault(item) + 1;
        }

        var matches = 0;
        foreach (var item in hypothesis)
        {
            if (counts.TryGetValue(item, out var remaining) && remaining > 0)
            {
                matches++;
                counts[item] = remaining - 1;
            }
        }

        return matches;
    }

    private static PrecisionRecallF1Metrics BuildF1Metrics(int refCount, int hypCount, int tp)
    {
        if (refCount == 0 && hypCount == 0)
        {
            return new PrecisionRecallF1Metrics(0, 0, 0, 1.0, 1.0, 1.0);
        }

        var precision = hypCount == 0 ? 0.0 : tp / (double)hypCount;
        var recall = refCount == 0 ? 0.0 : tp / (double)refCount;
        var f1 = (precision + recall) == 0.0 ? 0.0 : (2.0 * precision * recall) / (precision + recall);

        return new PrecisionRecallF1Metrics(refCount, hypCount, tp, precision, recall, f1);
    }

    private static LyricErrorMetrics ScoreLyrics(
        List<TranscriptionClusterProposal> refClusters,
        List<TranscriptionClusterProposal> hypClusters,
        List<(int RefIdx, int HypIdx)> alignedPairs)
    {
        var refSyllables = refClusters
            .Where(static c => c.Lyrics is not null)
            .Select(static c => c.Lyrics!)
            .ToList();
        var hypSyllables = hypClusters
            .Where(static c => c.Lyrics is not null)
            .Select(static c => c.Lyrics!)
            .ToList();

        var refPrimary = RecognitionTextNormalizer.NormalizePrimary(string.Join(" ", refSyllables));
        var hypPrimary = RecognitionTextNormalizer.NormalizePrimary(string.Join(" ", hypSyllables));
        var primaryDist = ComputeStringEditDistance(refPrimary, hypPrimary);
        var primaryCer = refPrimary.Length == 0
            ? (hypPrimary.Length == 0 ? 0.0 : 1.0)
            : primaryDist / (double)refPrimary.Length;

        var refFolded = RecognitionTextNormalizer.NormalizeDiagnosticFolded(string.Join(" ", refSyllables));
        var hypFolded = RecognitionTextNormalizer.NormalizeDiagnosticFolded(string.Join(" ", hypSyllables));
        var foldedDist = ComputeStringEditDistance(refFolded, hypFolded);
        var foldedCer = refFolded.Length == 0
            ? (hypFolded.Length == 0 ? 0.0 : 1.0)
            : foldedDist / (double)refFolded.Length;

        var exactPrimaryMatches = 0;
        var diacriticOrCaseOnly = 0;

        foreach (var (refIdx, hypIdx) in alignedPairs)
        {
            var rLyric = refClusters[refIdx].Lyrics;
            var hLyric = hypClusters[hypIdx].Lyrics;
            if (rLyric is null && hLyric is null)
            {
                continue;
            }

            if (rLyric is not null && hLyric is not null)
            {
                if (RecognitionTextNormalizer.ArePrimaryEquivalent(rLyric, hLyric))
                {
                    exactPrimaryMatches++;
                }
                else if (RecognitionTextNormalizer.DiffersOnlyByDiacriticsOrCase(rLyric, hLyric))
                {
                    diacriticOrCaseOnly++;
                }
            }
        }

        return new LyricErrorMetrics(
            ReferenceCharCount: refPrimary.Length,
            HypothesisCharCount: hypPrimary.Length,
            PrimaryEditDistance: primaryDist,
            PrimaryCer: primaryCer,
            DiagnosticFoldedEditDistance: foldedDist,
            DiagnosticFoldedCer: foldedCer,
            ReferenceSyllableCount: refSyllables.Count,
            HypothesisSyllableCount: hypSyllables.Count,
            ExactPrimarySyllableMatches: exactPrimaryMatches,
            DiacriticOrCaseOnlySyllableDiffs: diacriticOrCaseOnly);
    }

    private static bool IsFragmentExactMatch(
        List<TranscriptionLineProposal> refLines,
        List<TranscriptionLineProposal> hypLines,
        int refUnknownCount,
        int hypUnknownCount)
    {
        if (refUnknownCount != hypUnknownCount || refLines.Count != hypLines.Count)
        {
            return false;
        }

        for (var i = 0; i < refLines.Count; i++)
        {
            var rl = refLines[i];
            var hl = hypLines[i];
            var rc = rl.Clusters.OrderBy(static c => c.OrderIndex).ToList();
            var hc = hl.Clusters.OrderBy(static c => c.OrderIndex).ToList();
            if (rc.Count != hc.Count)
            {
                return false;
            }

            for (var j = 0; j < rc.Count; j++)
            {
                if (!string.Equals(rc[j].BaseSignId.Value, hc[j].BaseSignId.Value, StringComparison.Ordinal))
                {
                    return false;
                }

                var rComps = rc[j].Components.Select(static c => BuildComponentKey(c)).OrderBy(static s => s, StringComparer.Ordinal).ToList();
                var hComps = hc[j].Components.Select(static c => BuildComponentKey(c)).OrderBy(static s => s, StringComparer.Ordinal).ToList();
                if (!rComps.SequenceEqual(hComps, StringComparer.Ordinal))
                {
                    return false;
                }

                var rLyric = rc[j].Lyrics is null ? null : RecognitionTextNormalizer.NormalizePrimary(rc[j].Lyrics);
                var hLyric = hc[j].Lyrics is null ? null : RecognitionTextNormalizer.NormalizePrimary(hc[j].Lyrics);
                if (!string.Equals(rLyric, hLyric, StringComparison.Ordinal))
                {
                    return false;
                }

                var rIson = rc[j].IsonChange is null ? null : BuildIsonKey(rl.LineIndex, rc[j].IsonChange!);
                var hIson = hc[j].IsonChange is null ? null : BuildIsonKey(hl.LineIndex, hc[j].IsonChange!);
                if (!string.Equals(rIson, hIson, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            var rm = rl.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => BuildMartyriaKey(rl.LineIndex, m)).ToList();
            var hm = hl.Martyrias.OrderBy(static m => m.OrderIndex).Select(m => BuildMartyriaKey(hl.LineIndex, m)).ToList();
            if (!rm.SequenceEqual(hm, StringComparer.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static SequenceErrorMetrics AggregateSequence(IEnumerable<SequenceErrorMetrics?> items)
    {
        int refCount = 0, hypCount = 0, subs = 0, ins = 0, del = 0;
        var allExact = true;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refCount += item.ReferenceCount;
            hypCount += item.HypothesisCount;
            subs += item.Substitutions;
            ins += item.Insertions;
            del += item.Deletions;
            allExact &= item.ExactMatch;
        }

        var totalEdits = subs + ins + del;
        var er = refCount == 0 ? (hypCount == 0 ? 0.0 : 1.0) : totalEdits / (double)refCount;
        return new SequenceErrorMetrics(refCount, hypCount, subs, ins, del, er, allExact && totalEdits == 0);
    }

    private static PrecisionRecallF1Metrics AggregateF1(IEnumerable<PrecisionRecallF1Metrics?> items)
    {
        int refCount = 0, hypCount = 0, tp = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refCount += item.ReferenceCount;
            hypCount += item.HypothesisCount;
            tp += item.TruePositives;
        }

        return BuildF1Metrics(refCount, hypCount, tp);
    }

    private static LyricErrorMetrics AggregateLyrics(IEnumerable<LyricErrorMetrics?> items)
    {
        int refChars = 0, hypChars = 0, pDist = 0, fDist = 0;
        int refSyll = 0, hypSyll = 0, exact = 0, diacOnly = 0;
        foreach (var item in items)
        {
            if (item is null)
            {
                continue;
            }

            refChars += item.ReferenceCharCount;
            hypChars += item.HypothesisCharCount;
            pDist += item.PrimaryEditDistance;
            fDist += item.DiagnosticFoldedEditDistance;
            refSyll += item.ReferenceSyllableCount;
            hypSyll += item.HypothesisSyllableCount;
            exact += item.ExactPrimarySyllableMatches;
            diacOnly += item.DiacriticOrCaseOnlySyllableDiffs;
        }

        var pCer = refChars == 0 ? (hypChars == 0 ? 0.0 : 1.0) : pDist / (double)refChars;
        var fCer = refChars == 0 ? (hypChars == 0 ? 0.0 : 1.0) : fDist / (double)refChars;
        return new LyricErrorMetrics(refChars, hypChars, pDist, pCer, fDist, fCer, refSyll, hypSyll, exact, diacOnly);
    }

    private static int ComputeStringEditDistance(string source, string target)
    {
        var n = source.Length;
        var m = target.Length;
        if (n == 0)
        {
            return m;
        }

        if (m == 0)
        {
            return n;
        }

        var prev = new int[m + 1];
        var curr = new int[m + 1];
        for (var j = 0; j <= m; j++)
        {
            prev[j] = j;
        }

        for (var i = 1; i <= n; i++)
        {
            curr[0] = i;
            for (var j = 1; j <= m; j++)
            {
                var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                curr[j] = Math.Min(
                    prev[j - 1] + cost,
                    Math.Min(prev[j] + 1, curr[j - 1] + 1));
            }

            (prev, curr) = (curr, prev);
        }

        return prev[m];
    }

    private static double ComputePercentile(List<double> sortedValues, double percentile)
    {
        if (sortedValues.Count == 0)
        {
            return 0.0;
        }

        if (sortedValues.Count == 1)
        {
            return sortedValues[0];
        }

        var index = (int)Math.Ceiling(percentile * sortedValues.Count) - 1;
        return sortedValues[Math.Clamp(index, 0, sortedValues.Count - 1)];
    }

    private static string BuildComponentKey(TranscriptionComponentProposal c)
        => $"{c.SignId.Value}|{c.SemanticRole}|{c.AnchorRole}";

    private static string BuildMartyriaKey(int lineIndex, TranscriptionMartyriaProposal m)
        => $"{lineIndex}|{m.NoteSignId.Value}|{m.ModeSignId?.Value ?? string.Empty}|{m.TargetPitch.StepName}|{m.TargetPitch.OctaveOffset}|{m.MusicalRole}";

    private static string BuildIsonKey(int lineIndex, IsonChange ison)
        => $"{lineIndex}|{ison.Kind}|{ison.Pitch?.StepName ?? string.Empty}|{ison.Pitch?.OctaveOffset ?? 0}|{ison.SignId?.Value ?? string.Empty}";
}
