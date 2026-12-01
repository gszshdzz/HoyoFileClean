using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Resources;
using HoyoFileClean.Presentation;
using Xunit;

namespace HoyoFileClean.Tests;

public sealed class LocalizationTests
{
    [Fact]
    public void LanguageHasSortedUniqueHierarchicalKeysAndValidTemplates()
    {
        string name = $"HoyoFileClean.Presentation.Languages.{PresentationOptions.DefaultLanguage}.json";
        using Stream input = typeof(Text).Assembly.GetManifestResourceStream(name)!;
        using JsonDocument fallback = JsonDocument.Parse(input);
        string[] resources = typeof(Text).Assembly.GetManifestResourceNames()
            .Where(resource => resource.StartsWith("HoyoFileClean.Presentation.Languages.", StringComparison.Ordinal)
                && resource.EndsWith(".json", StringComparison.Ordinal)).ToArray();
        Assert.Contains(name, resources);
        foreach (string resource in resources)
        {
            using Stream localizedInput = typeof(Text).Assembly.GetManifestResourceStream(resource)!;
            using JsonDocument language = JsonDocument.Parse(localizedInput);
            JsonProperty[] entries = language.RootElement.EnumerateObject().ToArray();
            string[] ids = entries.Select(entry => entry.Name).ToArray();
            Assert.Equal(ids.Length, ids.Distinct(StringComparer.Ordinal).Count());
            Assert.Equal(ids.Order(StringComparer.Ordinal).ToArray(), ids);
            foreach (JsonProperty entry in entries)
            {
                Assert.Matches(@"\A[A-Z][A-Za-z0-9]*(\.[A-Z][A-Za-z0-9]*){2,}\z", entry.Name);
                Assert.True(fallback.RootElement.TryGetProperty(entry.Name, out JsonElement original), $"{resource}: {entry.Name}");
                string template = entry.Value.GetString()!;
                Assert.False(string.IsNullOrWhiteSpace(template), $"{resource}: {entry.Name}");
                CompositeFormat format = CompositeFormat.Parse(template);
                Assert.Equal(CompositeFormat.Parse(original.GetString()!).MinimumArgumentCount, format.MinimumArgumentCount);
                object[] values = Enumerable.Repeat<object>(123, format.MinimumArgumentCount).ToArray();
                Assert.NotNull(string.Format(CultureInfo.InvariantCulture, format, values));
            }
        }
    }

    [Fact]
    public void LiteralCallSiteKeysExistWithoutSeparateIdList()
    {
        string root = RepositoryRoot();
        int checkedCalls = 0;
        foreach (string directory in new[] { "cli", "desktop", "presentation" })
        foreach (string file in Directory.EnumerateFiles(Path.Combine(root, directory), "*.cs"))
        {
            string source = File.ReadAllText(file);
            foreach (Match call in Regex.Matches(source, "\\b(?:L|Text)\\.(?:Get|Format|FormatInvariant)\\(\\s*\"(?<id>[^\"]+)\""))
            {
                string id = call.Groups["id"].Value;
                Assert.True(Text.Contains(id), $"{file}: {id}");
                checkedCalls++;
            }
        }
        Assert.True(checkedCalls > 0);
    }

    private static string RepositoryRoot([System.Runtime.CompilerServices.CallerFilePath] string path = "")
        => Path.GetDirectoryName(Path.GetDirectoryName(path))!;

    [Fact]
    public void MissingKeyFailsExplicitlyInsteadOfShowingId()
        => Assert.Throws<MissingManifestResourceException>(() => Text.Get("not-a-real-resource-key"));

    [Theory]
    [InlineData("file", "Diagnostics.Cli.InputFileMissing", "Diagnostics.Desktop.FileMissing")]
    [InlineData("directory", "Diagnostics.Cli.InputDirectoryMissing", "Diagnostics.Desktop.DirectoryMissing")]
    [InlineData("permission", "Diagnostics.Cli.FilePermissionDenied", "Diagnostics.Desktop.PermissionDenied")]
    [InlineData("data", "Diagnostics.Cli.InputDataInvalid", "Diagnostics.Desktop.BatchInvalid")]
    [InlineData("network", "Diagnostics.Shared.OfficialRequestFailed", "Diagnostics.Shared.OfficialRequestFailed")]
    [InlineData("cancel", "Diagnostics.Cli.NetworkCancelledOrTimedOut", "Diagnostics.Desktop.NetworkCancelled")]
    [InlineData("io", "Diagnostics.Cli.FilePublicationFailed", "Diagnostics.Desktop.IoFailed")]
    [InlineData("argument", "Diagnostics.Cli.InvalidPathOrArgument", "Diagnostics.Desktop.ArgumentInvalid")]
    [InlineData("unsupported", "Diagnostics.Cli.UnsupportedPathOrOperation", "Diagnostics.Desktop.ArgumentInvalid")]
    [InlineData("unknown", "Diagnostics.Cli.ProcessingFailed", "Diagnostics.Desktop.OperationFailed")]
    public void ErrorPresentationKeepsFrontendSpecificWording(string kind, string cliId, string desktopId)
    {
        Exception error = kind switch
        {
            "file" => new FileNotFoundException(),
            "directory" => new DirectoryNotFoundException(),
            "permission" => new UnauthorizedAccessException(),
            "data" => new InvalidDataException(),
            "network" => new HttpRequestException(),
            "cancel" => new OperationCanceledException(),
            "io" => new IOException(),
            "argument" => new ArgumentException(),
            "unsupported" => new NotSupportedException(),
            _ => new Exception()
        };
        Assert.Equal(Text.Get(cliId), DiagnosticText.ForCli(error));
        Assert.Equal(Text.Get(desktopId), DiagnosticText.ForDesktop(error));
    }

    [Fact]
    public void SourcePresentationRedactsOnlyWebCredentialsAndKeepsIdentityUntouched()
    {
        const string source = "https://example.invalid/manifest?signature=private-value#fragment";
        Assert.Equal("https://example.invalid/manifest", DiagnosticText.DisplaySource(source));
        Assert.Equal("https://example.invalid/manifest", DiagnosticText.DisplaySource("https://user:pass@example.invalid/manifest"));
        Assert.Equal(@"C:\manifests\local", DiagnosticText.DisplaySource(@"C:\manifests\local"));
        Assert.Equal("https://example.invalid/manifest?signature=private-value#fragment", source);
    }

    [Fact]
    public void ErrorLimitsAndConfigurationPathComeFromMaintenance()
    {
        Assert.Equal(Text.Format("Diagnostics.Core.ManifestCompressedSizeLimit", Maintenance.CompressedLimit / 1048576),
            DiagnosticText.ForCli(new CoreException(CoreErrorCode.ManifestCompressedSizeLimit)));
        Assert.Equal(Text.Format("Diagnostics.Core.ManifestDecodedSizeLimit", Maintenance.DecodedLimit / 1048576),
            DiagnosticText.ForCli(new CoreException(CoreErrorCode.ManifestDecodedSizeLimit)));
        var configuration = new CoreException(CoreErrorCode.NetworkConfigurationInvalid);
        Assert.Equal(Text.Format("Diagnostics.Core.NetworkConfigurationInvalid", Maintenance.NetworkServicesRelativePath), DiagnosticText.ForCli(configuration));
        Assert.Equal(Text.Format("Diagnostics.Desktop.ConfigurationInvalid", Maintenance.NetworkServicesRelativePath), DiagnosticText.ForDesktop(configuration));
    }

    [Fact]
    public void EveryCoreErrorHasTextThroughActualPresentationEntrypoints()
    {
        foreach (CoreErrorCode code in Enum.GetValues<CoreErrorCode>())
        {
            var error = new CoreException(code);
            string cli = DiagnosticText.ForCli(error), desktop = DiagnosticText.ForDesktop(error);
            Assert.NotEqual(Text.Get("Diagnostics.Core.Unknown"), cli);
            Assert.False(string.IsNullOrWhiteSpace(cli));
            Assert.False(string.IsNullOrWhiteSpace(desktop));
            Assert.DoesNotContain("{0}", cli);
            Assert.DoesNotContain("{0}", desktop);
        }
    }

    [Fact]
    public void IdentificationRuleTextIdsExistAndTemplatesAcceptExtractedValues()
    {
        var configuration = GameIdentifier.LoadConfiguration();
        foreach (IdentificationMeaning information in configuration.Detections.Values
            .SelectMany(detection => detection.Meanings?.Values ?? Enumerable.Empty<IdentificationMeaning>()))
        {
            Assert.NotNull(information.LabelTextId);
            Assert.True(Text.Contains(information.LabelTextId), information.LabelTextId);
            Assert.Equal(0, CompositeFormat.Parse(Text.Get(information.LabelTextId)).MinimumArgumentCount);
            IdentificationMeaning rule = information;
                if (rule.TextId is { } textId)
                {
                    Assert.True(Text.Contains(textId), textId);
                    Assert.Equal(0, CompositeFormat.Parse(Text.Get(textId)).MinimumArgumentCount);
                }
                if (rule.DisplayFormatTextId is { } formatId)
                {
                    Assert.True(Text.Contains(formatId), formatId);
                    Assert.InRange(CompositeFormat.Parse(Text.Get(formatId)).MinimumArgumentCount, 1, 2);
                    Assert.NotEmpty(Text.Format(formatId, "1.0.0", "dynamic-plugin"));
                }
        }
    }

    [Fact]
    public void ConfiguredDisplayNamesAreLanguageIdsAndUnknownCultureFallsBack()
    {
        foreach (NetworkService service in NetworkManifestClient.Services) Assert.True(Text.Contains(service.NameTextId));
        CultureInfo original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal("国服", Text.Get("Reference.Services.China"));
        }
        finally { CultureInfo.CurrentUICulture = original; }
    }

    [Fact]
    public void NumericFormattingStillUsesCurrentCultureAndInvariantCliProgress()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Contains("1.234", Text.Format("Cli.Output.ConversionCompleted", 1234, 0));
            Assert.Contains("1,234", Text.FormatInvariant("Cli.Progress.Hash", 1.5, 1234, 1234, 1.5, 2.5));
        }
        finally { CultureInfo.CurrentCulture = original; }
    }
}
