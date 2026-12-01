namespace HoyoFileClean.Desktop;

internal sealed class ManifestDetailsForm : Form
{
    private readonly FileListSnapshot snapshot;
    private readonly Button export = new() { Name = "ExportManifestJson", Text = L.Get("Desktop.ManifestDetails.ExportJson"), AutoSize = true };
    private readonly Button close = new() { Name = "CloseManifestDetails", Text = L.Get("Desktop.Wizard.Navigation.Close"), AutoSize = true, DialogResult = DialogResult.Cancel };
    private readonly Label status = new() { Name = "ExportStatus", AutoSize = true, Dock = DockStyle.Fill };
    private readonly Func<IWin32Window, string?> chooseOutput;
    private bool exporting;

    internal ManifestDetailsForm(ReferenceInput input, FileListSnapshot snapshot, string information,
        Func<IWin32Window, string?>? chooseOutput = null)
    {
        this.snapshot = snapshot;
        this.chooseOutput = chooseOutput ?? ChooseOutput;
        Name = "ManifestDetails";
        Text = L.Get("Desktop.ManifestDetails.Title");
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        MinimumSize = new Size(640, 440);
        ClientSize = new Size(900, 640);
        ManifestFile[] files = snapshot.Files.Values.ToArray();
        var content = new ContentsTable
        {
            Name = "ManifestContents", Dock = DockStyle.Fill, ReadOnly = true, VirtualMode = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        foreach (var (name, label, weight) in new[] { ("Path", "Desktop.ManifestDetails.Path", 6f), ("Size", "Desktop.ManifestDetails.Bytes", 2f), ("Hash", "Desktop.ManifestDetails.Hash", 4f) })
            content.Columns.Add(new DataGridViewTextBoxColumn { Name = name, HeaderText = L.Get(label), FillWeight = weight,
                SortMode = DataGridViewColumnSortMode.NotSortable });
        content.CellValueNeeded += (_, args) =>
        {
            ManifestFile file = files[args.RowIndex];
            args.Value = args.ColumnIndex switch { 0 => file.Path, 1 => file.Size, _ => file.Hash ?? L.Get("Desktop.Common.UnavailableValue") };
        };
        FileSizeCells.Configure(content);
        content.RowCount = files.Length;
        content.SelectionChanged += (_, _) => content.ClearSelection();
        content.ClearSelection();
        var header = new Label
        {
            Name = "ManifestInformation", AutoSize = true, Dock = DockStyle.Fill,
            UseMnemonic = false, Margin = new Padding(3, 3, 3, 12),
            Text = information + "      " + L.Format("Desktop.ManifestDetails.Summary", snapshot.FileCount,
                FileSizeText.Format(snapshot.TotalSize), snapshot.HashedFileCount)
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttons.Controls.AddRange([close, export]);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(content, 0, 1);
        layout.Controls.Add(status, 0, 2);
        layout.Controls.Add(buttons, 0, 3);
        Controls.Add(layout);
        ActiveControl = close;
        CancelButton = close;
        close.Click += (_, _) => Close();
        export.Click += async (_, _) => await ExportAsync();
        FormClosing += (_, args) => args.Cancel = exporting;
    }

    private sealed class ContentsTable : DataGridView
    {
        internal ContentsTable() => DoubleBuffered = true;
    }

    private string? ChooseOutput(IWin32Window owner)
    {
        using var dialog = new SaveFileDialog
        {
            Title = L.Get("Desktop.ManifestDetails.ExportJson"), Filter = L.Get("Desktop.Common.JsonFileFilter"),
            DefaultExt = "json", AddExtension = true, FileName = "manifest.json", OverwritePrompt = false
        };
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
    }

    private async Task ExportAsync()
    {
        if (exporting || chooseOutput(this) is not { } path) return;
        exporting = true;
        export.Enabled = close.Enabled = false;
        status.Text = L.Get("Desktop.ManifestDetails.ExportingJson");
        try
        {
            await Task.Run(() => ManifestConverter.Export(snapshot, path));
            status.Text = L.Format("Common.Output.SavedPath", path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or CoreException
            or ArgumentException or NotSupportedException or System.Security.SecurityException)
        {
            status.Text = DiagnosticText.ForDesktop(error);
        }
        finally
        {
            exporting = false;
            export.Enabled = close.Enabled = true;
        }
    }
}
