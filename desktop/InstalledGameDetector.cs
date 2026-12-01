using Microsoft.Win32;
using System.Security;

namespace HoyoFileClean.Desktop;

internal sealed record InstalledGame(string Biz, string Path)
{
    public override string ToString() => L.Format("Desktop.Scan.Detection.DetectedGameItem", Biz, Path);
}

internal static class InstalledGameDetector
{
    // HoYoPlay stores the actual game directory under each biz, separately from its own install path.
    private static readonly string[] launcherKeys = [@"Software\miHoYo\HYP\1_1", @"Software\Cognosphere\HYP\1_0"];

    internal static IEnumerable<(string Biz, string Path)> ReadLauncherRecords()
    {
        foreach (string key in launcherKeys)
        {
            using RegistryKey? launcher = Registry.CurrentUser.OpenSubKey(key);
            if (launcher is null) continue;
            foreach (string biz in launcher.GetSubKeyNames())
            {
                string? path;
                try
                {
                    using RegistryKey? game = launcher.OpenSubKey(biz);
                    path = game?.GetValue("GameInstallPath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
                {
                    continue;
                }
                if (path is not null) yield return (biz, path);
            }
        }
    }

    internal static InstalledGame[] Detect(IEnumerable<(string Biz, string Path)> records)
    {
        var configuration = GameIdentifier.LoadConfiguration();
        string[] executableDetections = configuration.Detections.Where(entry => !entry.Value.Prefix
            && entry.Value.Pattern is null && entry.Value.Meanings?.GetValueOrDefault("package")?.RawValue == "game")
            .Select(entry => entry.Key).ToArray();
        var games = new List<InstalledGame>();
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string biz, string path) in records)
        {
            try
            {
                // Probe only drive-qualified paths, not UNC shares or device paths from the registry.
                if (!IsDrivePath(path)) continue;
                string root = DirectoryScanner.NormalizeRootPath(path);
                if (paths.Contains(root)) continue;
                (root, GameIdentification identification) = IdentifyInstallation(root, configuration);
                if (!executableDetections.Any(identification.Detections.ContainsKey)) continue;
                string? detectedBiz = identification.Information.GetValueOrDefault("biz")?.Values.SingleOrDefault()?.RawValue;
                string? game = identification.Information.GetValueOrDefault("game")?.Values.SingleOrDefault()?.RawValue;
                if (game is null || !biz.StartsWith(game + "_", StringComparison.OrdinalIgnoreCase)) continue;
                if (detectedBiz is not null && !string.Equals(biz, detectedBiz, StringComparison.OrdinalIgnoreCase)) continue;
                if (!paths.Add(root)) continue;
                games.Add(new InstalledGame(biz, root));
            }
            catch (Exception error) when (error is CoreException or IOException or UnauthorizedAccessException
                or SecurityException or ArgumentException or NotSupportedException)
            {
                // A stale, unreadable or contradictory installation must not hide other records.
            }
        }
        return games.OrderBy(game => game.Biz, StringComparer.OrdinalIgnoreCase)
            .ThenBy(game => game.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsDrivePath(string path)
        => Path.IsPathFullyQualified(path) && Path.GetPathRoot(path)?.Length == 3;

    private static (string Root, GameIdentification Identification) IdentifyInstallation(string root,
        IdentificationConfiguration<GameDetectionDefinition> configuration)
    {
        // Resolve only the first linked component reported by the existing directory validation.
        // This keeps network or device targets out and gives the wizard a link-free root.
        for (int remaining = 63; ; remaining--)
        {
            try { return (root, GameIdentifier.Identify(root, configuration)); }
            catch (CoreException error) when (remaining > 0 && error.Code == CoreErrorCode.DirectoryIsLink
                && error.Path is not null)
            {
                string? target = Directory.ResolveLinkTarget(error.Path, returnFinalTarget: false)?.FullName;
                if (target is null || !IsDrivePath(target)) throw;
                string suffix = Path.GetRelativePath(error.Path, root);
                root = DirectoryScanner.NormalizeRootPath(Path.Combine(target, suffix));
            }
        }
    }
}
