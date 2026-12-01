namespace HoyoFileClean.Cli;

internal static class CliOutput
{
    public static void Conversion(ConversionSummary value)
        => Console.WriteLine(L.Format("Cli.Output.ConversionCompleted", value.FileCount, value.TotalSize));

    public static void Scan(ScanSummary value, bool hashes)
        => Console.WriteLine(L.Format("Cli.Output.ScanCompleted", hashes ? L.Get("Cli.Output.HeavyScanPrefix") : L.Get("Cli.Output.LightScanPrefix"), value.FileCount, value.TotalSize, value.SkippedLinks.Count));

    public static void SkippedLink(string path)
        => Console.Error.WriteLine(L.Format("Cli.Output.SkippedLinkWarning", path));

    public static void Comparison(ComparisonSummary value)
    {
        Console.WriteLine(L.Format("Cli.Output.ComparisonCounts", value.OnlyA, value.OnlyB, value.Different));
        Console.WriteLine(L.Format("Cli.Output.ComparisonVerificationCounts", value.MatchedWithHash, value.MatchedSizeOnly, value.OutsideScope));
    }

    public static void Saved(string path) => Console.WriteLine(L.Format("Common.Output.SavedPath", Path.GetFullPath(path)));

    public static void ArgumentError(string message) => Console.Error.WriteLine(L.Get("Cli.Diagnostics.ArgumentErrorPrefix") + message);

    public static void Error(Exception error)
    {
        string message = DiagnosticText.ForCli(error);
        Console.Error.WriteLine(L.Get("Cli.Diagnostics.ErrorPrefix") + message);
        if (error is CoreException details)
        {
            Console.Error.WriteLine(L.Get("Cli.Diagnostics.ErrorCodePrefix") + details.Code);
            if (details.Path is not null) Console.Error.WriteLine(L.Get("Cli.Diagnostics.PathPrefix") + DiagnosticText.DisplaySource(details.Path));
            if (details.Input is not null) Console.Error.WriteLine(L.Get("Cli.Diagnostics.InputPrefix") + DiagnosticText.DisplaySource(details.Input));
        }
        else
        {
            if (error is FileNotFoundException { FileName: { } path }) Console.Error.WriteLine(L.Get("Cli.Diagnostics.PathPrefix") + path);
            Console.Error.WriteLine(L.Format("Cli.Diagnostics.DiagnosticCode", error.HResult));
        }
    }

    public static void Usage()
    {
        foreach (string id in new[] { "Cli.Help.LocalConvert", "Cli.Help.NetworkConvert", "Cli.Help.Scan",
            "Cli.Help.Compare", "Cli.Help.ManifestFormat", "Cli.Help.ScanMode", "Cli.Help.Exclusions",
            "Cli.Help.ReadOnlySafety", "Cli.Help.NetworkSelection", "Cli.Help.OfficialIdentifiers", "Cli.Help.NetworkExample", "Cli.Help.ComparisonRules" })
            Console.WriteLine(L.Get(id));
    }
}
