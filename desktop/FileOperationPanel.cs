namespace HoyoFileClean.Desktop;

public enum FileOperationKind { Recycle, Delete, Move }

// A UI-confirmed request, not authorization to access the filesystem without validation.
public sealed record FileOperationRequest(FileOperationKind Kind, string Root,
    IReadOnlyList<DifferenceRow> Files, string? Destination);

public sealed class FileOperationPanel : UserControl
{
    private readonly WizardSession session;
    private readonly Action<string> locateFile;
    private DifferenceRow[] displayedRows = [];
    private string displayedRoot = "";
    private FileOperationResult? operationResult;
    private FileOperationKind resultKind;
    private string? resultDestination;
    private FileListSnapshot? resultSnapshot;
    private readonly ProgressBar operationProgress = new() { Name = "FileOperationProgress", Dock = DockStyle.Fill,
        Style = ProgressBarStyle.Marquee, Visible = false };
    private readonly Label summary = new() { Name = "FileOperationSummary", AutoSize = true, Dock = DockStyle.Fill };
    private readonly DataGridView files = new() { Name = "FileOperationFiles", Dock = DockStyle.Fill, ReadOnly = true,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false, RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, MultiSelect = false,
        AllowUserToResizeRows = false, SelectionMode = DataGridViewSelectionMode.CellSelect,
        VirtualMode = true };
    private readonly RadioButton recycle = new() { Name = "RecycleFiles", Text = L.Get("Desktop.FileOperation.Recycle"), Checked = true, AutoSize = true };
    private readonly RadioButton delete = new() { Name = "DeleteFiles", Text = L.Get("Desktop.FileOperation.Delete"), AutoSize = true };
    private readonly RadioButton move = new() { Name = "MoveFiles", Text = L.Get("Desktop.FileOperation.Move"), AutoSize = true };
    private readonly TextBox destination = new() { Name = "MoveDestination", Width = 480 };
    private readonly FlowLayoutPanel address = new() { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
    private readonly Button execute = new() { Name = "ConfirmFileOperation", Text = L.Get("Desktop.FileOperation.Confirmation.Action"), AutoSize = true };
    private readonly Func<string, bool> confirm;
    private readonly Action<string> inputError;
    public event Action<FileOperationRequest>? OperationConfirmed;

    public FileOperationPanel(WizardSession session, Func<string, bool>? confirm = null, Action<string>? inputError = null,
        Action<string>? locateFile = null)
    {
        this.session = session;
        this.confirm = confirm ?? (message => MessageBox.Show(this, message, L.Get("Desktop.FileOperation.Confirmation.Title"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes);
        this.inputError = inputError ?? (message => MessageBox.Show(this, message, L.Get("Desktop.FileOperation.Errors.InvalidInputTitle")));
        this.locateFile = path => WindowsFileLocator.Locate(this, path, locateFile, inputError);
        Name = "FileOperationPanel";
        Dock = DockStyle.Fill;
        AddColumn("Category", L.Get("Desktop.FileOperation.Columns.Category"), 100, 12);
        AddColumn("Size", L.Get("Desktop.FileOperation.Columns.Size"), 110, 12);
        FileSizeCells.Configure(files);
        AddColumn("SizeDifference", L.Get("Desktop.FileOperation.Columns.SizeComparison"), 80, 8);
        AddColumn("HashDifference", L.Get("Desktop.FileOperation.Columns.HashComparison"), 100, 10);
        AddColumn("State", L.Get("Desktop.FileOperation.Columns.State"), 80, 8);
        AddColumn("Message", L.Get("Desktop.FileOperation.Columns.Message"), 120, 15);
        AddColumn("Path", L.Get("Desktop.FileOperation.Columns.Path"), 240, 35);
        files.CellValueNeeded += (_, args) =>
        {
            if (args.RowIndex < 0 || args.RowIndex >= displayedRows.Length) return;
            DifferenceRow row = displayedRows[args.RowIndex];
            args.Value = args.ColumnIndex switch
            {
                0 => DifferenceText.CategoryName(row.Category),
                1 => row.Game!.Size,
                2 => L.Get(row.Reference is null ? "Desktop.FileOperation.NoCounterpart" :
                    row.Game!.Size == row.Reference.Size ? "Desktop.FileOperation.Equal" : "Desktop.FileOperation.Unequal"),
                3 => L.Get(row.Reference is null ? "Desktop.FileOperation.NoCounterpart" :
                    row.Game!.Hash is null || row.Reference.Hash is null ? "Desktop.FileOperation.HashUnchecked" :
                        string.Equals(row.Game.Hash, row.Reference.Hash, StringComparison.OrdinalIgnoreCase) ? "Desktop.FileOperation.Equal" : "Desktop.FileOperation.Unequal"),
                4 => L.Get(operationResult is null ? "Desktop.FileOperation.Status.Pending" : operationResult.Files[args.RowIndex].State switch
                {
                    FileOperationState.Succeeded => "Desktop.FileOperation.Status.Succeeded",
                    FileOperationState.Failed => "Desktop.FileOperation.Status.Failed",
                    _ => "Desktop.FileOperation.Status.NotProcessed"
                }),
                5 => operationResult?.Files[args.RowIndex].Message ?? "",
                6 => FullPath(row),
                _ => null
            };
        };
        // Like ManifestTable, this is a display list, not another selection surface.
        files.SelectionChanged += (_, _) => files.ClearSelection();
        files.CellDoubleClick += (_, args) =>
        {
            if (session.IsBusy || args.ColumnIndex != files.Columns["Path"]?.Index
                || args.RowIndex < 0 || args.RowIndex >= displayedRows.Length) return;
            DifferenceRow row = displayedRows[args.RowIndex];
            if (operationResult?.Files[args.RowIndex].State == FileOperationState.Succeeded)
            {
                if (resultKind != FileOperationKind.Move)
                {
                    WindowsFileLocator.ReportError(this, L.Get("Desktop.Common.FileLocation.Removed"), inputError);
                    return;
                }
                this.locateFile(Path.Combine(resultDestination!, row.Path.Replace('/', Path.DirectorySeparatorChar)));
            }
            else this.locateFile(FullPath(row));
        };
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.AutoSize));
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        for (int i = 0; i < 4; i++) layout.RowStyles.Add(new(SizeType.AutoSize));
        var options = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        options.Controls.AddRange([recycle, delete, move]);
        var browse = new Button { Text = L.Get("Desktop.Common.Actions.Browse"), AutoSize = true, Name = "BrowseMoveDestination" };
        address.Controls.AddRange([new Label { Text = L.Get("Desktop.FileOperation.DestinationLabel"), AutoSize = true }, destination, browse]);
        browse.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = L.Get("Desktop.FileOperation.DestinationDialog") };
            if (dialog.ShowDialog(this) == DialogResult.OK) destination.Text = dialog.SelectedPath;
        };
        move.CheckedChanged += (_, _) => address.Visible = move.Checked;
        execute.Click += (_, _) => ConfirmOperation();
        layout.Controls.Add(summary, 0, 0);
        layout.Controls.Add(files, 0, 1);
        layout.Controls.Add(options, 0, 2);
        layout.Controls.Add(address, 0, 3);
        layout.Controls.Add(execute, 0, 4);
        layout.Controls.Add(operationProgress, 0, 5);
        Controls.Add(layout);
        Render();
    }

    public void Render()
    {
        if (operationResult is not null && session.Game is not null
            && (!ReferenceEquals(resultSnapshot, session.Game) || !displayedRows.SequenceEqual(session.SelectedRows)))
            operationResult = null;
        if (operationResult is null)
        {
            displayedRows = session.SelectedRows.ToArray();
            displayedRoot = session.Game?.Sources[0].Scan?.Root ?? "";
        }
        summary.Text = session.IsBusy ? L.Get("Desktop.FileOperation.Status.Running") : operationResult is null
            ? L.Format("Desktop.Selection.Summary", session.SelectedCount, FileSizeText.Format(session.SelectedSize)) + L.Get("Desktop.FileOperation.SafetyHint")
            : L.Format("Desktop.FileOperation.Status.Finished", operationResult.SucceededCount, operationResult.Files.Count)
                + Environment.NewLine + (operationResult.Error ?? "")
                + (operationResult.ExecutionStarted ? L.Get("Desktop.FileOperation.RescanRequired") : "");
        files.RowCount = displayedRows.Length;
        files.Invalidate();
        files.ClearSelection();
        recycle.Enabled = delete.Enabled = move.Enabled = destination.Enabled = !session.IsBusy;
        address.Visible = move.Checked;
        address.Enabled = !session.IsBusy;
        execute.Enabled = !session.IsBusy && session.Game is not null && session.SelectedCount > 0;
        operationProgress.Visible = session.IsBusy;
    }

    internal void ShowResult(FileOperationRequest request, FileOperationResult result, FileListSnapshot snapshot)
    {
        displayedRows = request.Files.ToArray();
        displayedRoot = request.Root;
        resultKind = request.Kind;
        resultDestination = request.Destination;
        resultSnapshot = snapshot;
        operationResult = result;
        Render();
    }

    private string FullPath(DifferenceRow row) => Path.Combine(displayedRoot,
        row.Path.Replace('/', Path.DirectorySeparatorChar));

    private void AddColumn(string name, string heading, int minimumWidth, float weight)
    {
        files.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = name, HeaderText = heading, MinimumWidth = minimumWidth, FillWeight = weight, ReadOnly = true
        });
    }

    internal void ConfirmOperation()
    {
        if (session.IsBusy || session.SelectedCount == 0) return;
        FileOperationKind kind = move.Checked ? FileOperationKind.Move : delete.Checked ? FileOperationKind.Delete : FileOperationKind.Recycle;
        string target = destination.Text.Trim();
        if (kind == FileOperationKind.Move)
        {
            try { target = FileOperationExecutor.ValidateMoveDestination(session.Game!.Sources[0].Scan!.Root, target); }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException
                or ArgumentException or NotSupportedException or System.ComponentModel.Win32Exception or CoreException)
            {
                inputError(DiagnosticText.ForDesktop(error));
                return;
            }
        }
        DifferenceRow[] rows = session.SelectedRows.ToArray();
        var warnings = new List<string> { L.Get("Desktop.FileOperation.Warnings.Common") };
        int sharedCount = rows.Count(row => row.Category != DifferenceCategory.GameOnly);
        if (sharedCount > 0) warnings.Add(L.Format("Desktop.FileOperation.Warnings.NonGameOnly", sharedCount));
        DifferenceRow[] hidden = rows.Where(row => session.IsResultHidden(row.Path)).ToArray();
        if (hidden.Length > 0) warnings.Add(L.Format("Desktop.FileOperation.Warnings.Hidden", hidden.Length,
            string.Join(L.Get("Desktop.Common.ListSeparator"), hidden.Take(PresentationOptions.FileOperationWarningExampleCount).Select(row => row.Path))));
        if (kind == FileOperationKind.Recycle) warnings.Add(L.Get("Desktop.FileOperation.Warnings.Recycle"));
        if (kind == FileOperationKind.Delete) warnings.Add(L.Get("Desktop.FileOperation.Warnings.Permanent"));
        if (!confirm(L.Format("Desktop.FileOperation.Warnings.Confirmation", string.Join(Environment.NewLine + Environment.NewLine, warnings)))) return;
        var hotDownloadWarnings = new List<string>();
        var hotDownloadDirectories = session.Identification is { } identification
            ? GameIdentifier.GetFilePreset(identification)?.HotDownloadDirectories ?? [] : [];
        foreach (string directory in hotDownloadDirectories)
        {
            string prefix = directory + "/";
            if (rows.Any(row => row.Path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
                hotDownloadWarnings.Add(L.Format("Desktop.FileOperation.Warnings.HotDownload", directory));
        }
        string action = L.Get(kind == FileOperationKind.Move ? "Desktop.FileOperation.Move" :
            kind == FileOperationKind.Delete ? "Desktop.FileOperation.Delete" : "Desktop.FileOperation.RecycleAction");
        string message = L.Format("Desktop.FileOperation.Confirmation.Message", action, session.SelectedCount, FileSizeText.Format(session.SelectedSize),
            kind == FileOperationKind.Move ? L.Format("Desktop.FileOperation.Confirmation.Target", target) : "",
            kind == FileOperationKind.Delete ? L.Get("Desktop.FileOperation.Warnings.Permanent") : "");
        if (hotDownloadWarnings.Count > 0)
            message = string.Join(Environment.NewLine, hotDownloadWarnings) + Environment.NewLine + Environment.NewLine + message;
        if (!confirm(message)) return;
        OperationConfirmed?.Invoke(new FileOperationRequest(kind, session.Game!.Sources[0].Scan!.Root,
            Array.AsReadOnly(rows), kind == FileOperationKind.Move ? target : null));
    }
}
