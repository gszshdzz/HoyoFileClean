namespace HoyoFileClean.Desktop;

internal static class ResultText
{
    internal static string IdentityField<T>(IReadOnlyDictionary<string, T>? information)
        => information?.ContainsKey("biz") == true ? "biz" : "game";

    internal static string DescribeGameIdentity(GameIdentification? identification)
    {
        string? Values(string field) => identification?.Information.GetValueOrDefault(field) is { Values.Count: > 0 } info
            ? string.Join(L.Get("Desktop.Common.ListSeparator"), info.Values.Select(value => value.RawValue)) : null;
        string identity = Values(IdentityField(identification?.Information)) ?? L.Get("Desktop.Common.UnavailableValue");
        return Values("channel") is { } channel ? identity + " / " + channel : identity;
    }

    internal static string DescribeIdentification(GameIdentification identification)
    {
        string DescribeValue(IdentifiedValue value) => value.TextId is { } textId
            ? L.Get(textId) : value.DisplayFormatTextId is { } formatId
                ? L.Format(formatId, value.RawValue!, value.Item ?? "") : value.RawValue!;
        string Describe(IdentifiedInformation info) =>
            L.Format("Identification.Display.Field", L.Get(info.LabelTextId), info.Values.Count == 0
                ? L.Get("Identification.Display.NotDetected")
                : string.Join(L.Get("Desktop.Common.ListSeparator"), info.Values.Select(DescribeValue)));
        string identity = IdentityField(identification.Information);
        string[] primary = [identity, "version", "channel"];
        string header = string.Join(L.Get("Desktop.Common.ListSeparator"), primary.Where(identification.Information.ContainsKey)
            .Select(id => Describe(identification.Information[id])));
        return string.Join(Environment.NewLine, new[] { header }.Where(value => value.Length > 0)
            .Concat(identification.Information.Where(pair => !primary.Contains(pair.Key)
                && pair.Key != "game").Select(pair => Describe(pair.Value))));
    }

    internal static string DescribeGameStatus(FileListSnapshot snapshot, bool imported)
    {
        ScanScope scan = snapshot.Sources[0].Scan!;
        string mode = scan.Mode == FileValues.HeavyScan ? L.Get("Desktop.Scan.HeavyScanLabel") : L.Get("Desktop.Scan.LightScanDescription");
        string text = imported ? L.Format("Desktop.Scan.Import.HistoricalScanCompleted", mode) : L.Format("Desktop.Scan.MemoryScanCompleted", mode);
        int excluded = scan.ExcludedDirectories.Count + scan.ExcludedFiles.Count;
        if (excluded > 0) text += L.Format("Desktop.Comparison.Report.ExcludedItemCount", excluded);
        if (scan.SkippedLinks.Count > 0) text += L.Format("Desktop.Comparison.Report.SkippedLinkCount", scan.SkippedLinks.Count);
        if (excluded > 0 || scan.SkippedLinks.Count > 0) text += L.Get("Desktop.Comparison.Report.ScopeNotScanned");
        return text;
    }

    public static string Describe(ComparisonResult? result)
    {
        if (result is null) return L.Get("Desktop.Comparison.Report.ComparisonNotStarted");
        ComparisonSummary summary = result.Summary;
        return L.Format("Desktop.Comparison.Report.DifferenceCounts", summary.OnlyA, summary.OnlyB, summary.Different, summary.OutsideScope)
            + L.Format("Desktop.Comparison.Report.VerificationCounts", summary.MatchedWithHash, summary.MatchedSizeOnly)
            + L.Get("Desktop.Comparison.Report.DifferenceMeaningWarning");
    }
}
