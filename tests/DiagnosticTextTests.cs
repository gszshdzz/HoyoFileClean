using System.Security.Cryptography;
using System.Text.Json;
using HoyoFileClean.Presentation;
using Xunit;

namespace HoyoFileClean.Tests;

public sealed class DiagnosticTextTests
{
    private readonly string directory = Directory.CreateDirectory(Path.Combine(TestTemporaryFiles.Root, Guid.NewGuid().ToString("N"))).FullName;

    [Theory]
    [InlineData(CoreErrorCode.ListJsonInvalid, "清单 JSON 格式无效")]
    [InlineData(CoreErrorCode.OutputExists, "输出已存在，不能覆盖")]
    [InlineData(CoreErrorCode.RelativePathInvalid, "文件路径不是安全的相对路径")]
    [InlineData(CoreErrorCode.InputConflict, "同一侧的清单存在相互矛盾")]
    [InlineData(CoreErrorCode.OutputInsideScanRoot, "输出必须放在扫描根目录之外")]
    [InlineData(CoreErrorCode.ManifestEncodingInvalid, "清单损坏或不是支持的 manifest")]
    public void CoreErrorsKeepDiagnosticFactsSeparateFromDisplayText(CoreErrorCode expected, string message)
    {
        string output = Path.Combine(directory, "output.json");
        string a = WriteList("a", expected == CoreErrorCode.RelativePathInvalid ? "../escape" : "file", 3);
        string b = WriteList("b", "FILE", 4);
        if (expected == CoreErrorCode.ListJsonInvalid) File.WriteAllText(a, "{");
        if (expected == CoreErrorCode.OutputExists) File.WriteAllText(output, "keep");
        if (expected == CoreErrorCode.ManifestEncodingInvalid) File.WriteAllBytes(a, [0x0a, 0xff]);
        var error = Assert.Throws<CoreException>(() =>
        {
            switch (expected)
            {
                case CoreErrorCode.InputConflict: FileComparer.Compare([a, b], [b], output); break;
                case CoreErrorCode.OutputInsideScanRoot: DirectoryScanner.Scan(directory, output, cancellationToken: TestContext.Current.CancellationToken); break;
                case CoreErrorCode.ManifestEncodingInvalid: ManifestConverter.Convert(a, output); break;
                default: FileComparer.Compare([a], [b], output); break;
            }
        });
        Assert.Equal(expected, error.Code);
        Assert.Equal(expected.ToString(), error.Message);
        Assert.Contains(message, DiagnosticText.DescribeCore(error.Code));
        string text = DiagnosticText.ForDesktop(error);
        Assert.DoesNotContain("CoreException", text);
        Assert.DoesNotContain("System.", text);
        Assert.DoesNotContain(directory, text);
        if (expected == CoreErrorCode.OutputExists) Assert.Equal("keep", File.ReadAllText(output));
        else Assert.False(File.Exists(output));
        if (expected == CoreErrorCode.InputConflict)
        {
            Assert.Equal("FILE", error.Path);
            Assert.Equal(b, error.Input);
            Assert.Null(error.InnerException);
        }
        if (expected == CoreErrorCode.ListJsonInvalid)
        {
            Assert.IsType<JsonException>(error.InnerException);
            Assert.Equal(a, error.Path);
        }
    }

    [Fact]
    public void MissingUnicodeFileDoesNotExposeRawSystemMessage()
    {
        string missing = Path.Combine(directory, "缺失🎮.manifest");
        var error = Assert.Throws<FileNotFoundException>(() => ManifestConverter.Read(missing, TestContext.Current.CancellationToken));
        Assert.Equal(missing, error.FileName);
        Assert.Equal(Text.Get("Diagnostics.Desktop.FileMissing"), DiagnosticText.ForDesktop(error));
    }

    [Fact]
    public void NetworkParserErrorsOmitUrlQueryParameters()
    {
        byte[] bytes = [0x0a, 0xff];
        const string url = "https://files.example/test/manifest";
        var manifest = new RemoteManifest("game", "本体", new Uri(url + "?query-marker"), bytes.Length, bytes.Length,
            Convert.ToHexString(MD5.HashData(bytes)), false);
        var error = Assert.Throws<CoreException>(() => NetworkManifestClient.Read(manifest, bytes, TestContext.Current.CancellationToken));
        Assert.NotNull(error.Path);
        Assert.Equal(url, DiagnosticText.DisplaySource(error.Path));
        Assert.DoesNotContain("query-marker", DiagnosticText.ForDesktop(error));
    }

    private string WriteList(string name, string path, long size)
    {
        string input = Path.Combine(directory, name + ".json");
        File.WriteAllText(input, JsonSerializer.Serialize(new { fileCount = 1, totalSize = size, files = new[] { new { path, size } } }));
        return input;
    }
}
