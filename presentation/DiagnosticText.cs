namespace HoyoFileClean.Presentation;

// Shared interpretation; the front ends still own output layout and interaction.
public static class DiagnosticText
{
    public static string ForCli(Exception error) => error switch
    {
        CoreException core => DescribeCore(core.Code),
        FileNotFoundException => Text.Get("Diagnostics.Cli.InputFileMissing"),
        DirectoryNotFoundException => Text.Get("Diagnostics.Cli.InputDirectoryMissing"),
        UnauthorizedAccessException or System.Security.SecurityException => Text.Get("Diagnostics.Cli.FilePermissionDenied"),
        ArgumentException => Text.Get("Diagnostics.Cli.InvalidPathOrArgument"),
        NotSupportedException => Text.Get("Diagnostics.Cli.UnsupportedPathOrOperation"),
        System.Security.Cryptography.CryptographicException => Text.Get("Diagnostics.Cli.HashCalculationFailed"),
        InvalidDataException => Text.Get("Diagnostics.Cli.InputDataInvalid"),
        HttpRequestException => Text.Get("Diagnostics.Shared.OfficialRequestFailed"),
        OperationCanceledException => Text.Get("Diagnostics.Cli.NetworkCancelledOrTimedOut"),
        IOException => Text.Get("Diagnostics.Cli.FilePublicationFailed"),
        _ => Text.Get("Diagnostics.Cli.ProcessingFailed")
    };

    public static string ForDesktop(Exception error) => error switch
    {
        CoreException { Code: CoreErrorCode.OutputExists } core => DescribeCore(core.Code),
        CoreException { Code: CoreErrorCode.InputConflict } => Text.Get("Diagnostics.Desktop.InputConflict"),
        CoreException { Code: CoreErrorCode.OutputInsideScanRoot } => Text.Get("Diagnostics.Desktop.OutputInsideRoot"),
        CoreException { Code: CoreErrorCode.ManifestChannelUnavailable or CoreErrorCode.ManifestVersionUnavailable } => Text.Get("Diagnostics.Desktop.VersionUnavailable"),
        CoreException { Code: CoreErrorCode.ManifestGameAmbiguous } => Text.Get("Diagnostics.Desktop.GameAmbiguous"),
        CoreException { Code: CoreErrorCode.ManifestDownloadMismatch } => Text.Get("Diagnostics.Desktop.DownloadMismatch"),
        CoreException { Code: CoreErrorCode.ManifestNetworkSizeLimit } core => DescribeCore(core.Code),
        CoreException { Code: CoreErrorCode.NetworkConfigurationInvalid } => Text.Format("Diagnostics.Desktop.ConfigurationInvalid", Maintenance.NetworkServicesRelativePath),
        CoreException { Code: CoreErrorCode.IdentificationConfigurationInvalid or CoreErrorCode.GameIdentificationConfigurationInvalid or CoreErrorCode.GameIdentificationFailed
            or CoreErrorCode.GameDetectionInvalid or CoreErrorCode.GameDetectionConflict } core => DescribeCore(core.Code),
        CoreException { Code: CoreErrorCode.ManifestNetworkMetadataInvalid or CoreErrorCode.ManifestNetworkUnsupported } => Text.Get("Diagnostics.Desktop.NetworkMetadataInvalid"),
        CoreException => Text.Get("Diagnostics.Desktop.ListInvalid"),
        FileNotFoundException => Text.Get("Diagnostics.Desktop.FileMissing"),
        DirectoryNotFoundException => Text.Get("Diagnostics.Desktop.DirectoryMissing"),
        UnauthorizedAccessException or System.Security.SecurityException => Text.Get("Diagnostics.Desktop.PermissionDenied"),
        InvalidDataException => Text.Get("Diagnostics.Desktop.BatchInvalid"),
        HttpRequestException => ForCli(error),
        OperationCanceledException => Text.Get("Diagnostics.Desktop.NetworkCancelled"),
        IOException => Text.Get("Diagnostics.Desktop.IoFailed"),
        ArgumentException or NotSupportedException => Text.Get("Diagnostics.Desktop.ArgumentInvalid"),
        _ => Text.Get("Diagnostics.Desktop.OperationFailed")
    };

    public static string DisplaySource(string source)
        => Uri.TryCreate(source, UriKind.Absolute, out var url) && url.Scheme is "https" or "http"
            ? new UriBuilder(url) { UserName = "", Password = "", Query = "", Fragment = "" }.Uri.AbsoluteUri
            : source;

    private static string DescribeCore(CoreErrorCode code) => code switch
    {
        CoreErrorCode.ManifestCompressedSizeLimit => Text.Format("Diagnostics.Core.ManifestCompressedSizeLimit", Maintenance.CompressedLimit / 1048576),
        CoreErrorCode.ManifestDecodedSizeLimit => Text.Format("Diagnostics.Core.ManifestDecodedSizeLimit", Maintenance.DecodedLimit / 1048576),
        CoreErrorCode.NetworkConfigurationInvalid => Text.Format("Diagnostics.Core.NetworkConfigurationInvalid", Maintenance.NetworkServicesRelativePath),
        CoreErrorCode.ManifestCompressionInvalid or CoreErrorCode.ManifestEncodingInvalid => Text.Get("Diagnostics.Core.ManifestDamagedOrUnsupported"),
        CoreErrorCode.OutputExists => Text.Get("Diagnostics.Core.OutputExists"),
        CoreErrorCode.OutputInsideScanRoot => Text.Get("Diagnostics.Core.OutputInsideScanRoot"),
        CoreErrorCode.OutputFileNameRequired => Text.Get("Diagnostics.Core.OutputFileNameRequired"),
        CoreErrorCode.ManifestEmpty => Text.Get("Diagnostics.Core.ManifestEmpty"),
        CoreErrorCode.FileMetadataInvalid => Text.Get("Diagnostics.Core.FileMetadataInvalid"),
        CoreErrorCode.TotalSizeOverflow => Text.Get("Diagnostics.Core.TotalSizeOverflow"),
        CoreErrorCode.RelativePathInvalid => Text.Get("Diagnostics.Core.RelativePathInvalid"),
        CoreErrorCode.DuplicatePath => Text.Get("Diagnostics.Core.DuplicatePath"),
        CoreErrorCode.FileDirectoryConflict => Text.Get("Diagnostics.Core.FileDirectoryConflict"),
        CoreErrorCode.InputsRequired => Text.Get("Diagnostics.Core.InputsRequired"),
        CoreErrorCode.ListJsonInvalid => Text.Get("Diagnostics.Core.ListJsonInvalid"),
        CoreErrorCode.ListHashModeInvalid => Text.Get("Diagnostics.Core.ListHashModeInvalid"),
        CoreErrorCode.ListSummaryInvalid => Text.Get("Diagnostics.Core.ListSummaryInvalid"),
        CoreErrorCode.InputConflict => Text.Get("Diagnostics.Core.InputConflict"),
        CoreErrorCode.ScopePathMissing => Text.Get("Diagnostics.Core.ScopePathMissing"),
        CoreErrorCode.ReportJsonInvalid => Text.Get("Diagnostics.Core.ReportJsonInvalid"),
        CoreErrorCode.ReportInputsMismatch => Text.Get("Diagnostics.Core.ReportInputsMismatch"),
        CoreErrorCode.ReportContentMismatch => Text.Get("Diagnostics.Core.ReportContentMismatch"),
        CoreErrorCode.ScanDirectoryIsLink => Text.Get("Diagnostics.Core.ScanDirectoryIsLink"),
        CoreErrorCode.ScanDirectoryMissing => Text.Get("Diagnostics.Core.ScanDirectoryMissing"),
        CoreErrorCode.ScanFileTypeChanged => Text.Get("Diagnostics.Core.ScanFileTypeChanged"),
        CoreErrorCode.ScanFileSizeChanged => Text.Get("Diagnostics.Core.ScanFileSizeChanged"),
        CoreErrorCode.ExclusionPathInvalid => Text.Get("Diagnostics.Core.ExclusionPathInvalid"),
        CoreErrorCode.ExclusionOutsideRoot => Text.Get("Diagnostics.Core.ExclusionOutsideRoot"),
        CoreErrorCode.DevicePathUnsupported => Text.Get("Diagnostics.Core.DevicePathUnsupported"),
        CoreErrorCode.DirectoryIsLink => Text.Get("Diagnostics.Core.DirectoryIsLink"),
        CoreErrorCode.DirectoryMissing => Text.Get("Diagnostics.Core.DirectoryMissing"),
        CoreErrorCode.ManifestNetworkMetadataInvalid => Text.Get("Diagnostics.Core.ManifestNetworkMetadataInvalid"),
        CoreErrorCode.ManifestChannelUnavailable => Text.Get("Diagnostics.Core.ManifestChannelUnavailable"),
        CoreErrorCode.ManifestGameAmbiguous => Text.Get("Diagnostics.Core.ManifestGameAmbiguous"),
        CoreErrorCode.ManifestVersionUnavailable => Text.Get("Diagnostics.Core.ManifestVersionUnavailable"),
        CoreErrorCode.ManifestPackageUnavailable => Text.Get("Diagnostics.Core.ManifestPackageUnavailable"),
        CoreErrorCode.ManifestDownloadMismatch => Text.Get("Diagnostics.Core.ManifestDownloadMismatch"),
        CoreErrorCode.ManifestNetworkSizeLimit => Text.Get("Diagnostics.Core.ManifestNetworkSizeLimit"),
        CoreErrorCode.ManifestNetworkUnsupported => Text.Get("Diagnostics.Core.ManifestNetworkUnsupported"),
        CoreErrorCode.IdentificationConfigurationInvalid => Text.Get("Diagnostics.Core.IdentificationConfigurationInvalid"),
        CoreErrorCode.GameIdentificationConfigurationInvalid => Text.Get("Diagnostics.Core.GameIdentificationConfigurationInvalid"),
        CoreErrorCode.GameIdentificationFailed => Text.Get("Diagnostics.Core.GameIdentificationFailed"),
        CoreErrorCode.GameDetectionInvalid => Text.Get("Diagnostics.Core.GameDetectionInvalid"),
        CoreErrorCode.GameDetectionConflict => Text.Get("Diagnostics.Core.GameDetectionConflict"),
        _ => Text.Get("Diagnostics.Core.Unknown")
    };
}
