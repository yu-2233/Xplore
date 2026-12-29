using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Xplore
{
    public sealed class XrdBatchForm : Form
    {
        private readonly TextBox _inputBox;
        private readonly TextBox _outputBox;
        private readonly ThemeButton _browseInputButton;
        private readonly ThemeButton _browseOutputButton;
        private readonly CheckBox _recursiveCheck;
        private readonly CheckBox _metadataCheck;
        private readonly ComboBox _overwriteCombo;
        private readonly TextBox _logBox;
        private readonly ThemeButton _convertButton;
        private readonly ThemeButton _openOutputButton;
        private readonly ThemeButton _closeButton;
        private string _lastAutoOutput;
        private Task _convertTask;
        private CancellationTokenSource _convertCts;
        private bool _closeAfterConvert;

        public XrdBatchForm(string initialInputDir)
        {
            L.Bind(this, "Batch Convert XRD Files");
            ClientSize = new Size(720, 520);
            MinimumSize = new Size(600, 420);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Theme.ApplyForm(this);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.BackColor = Theme.Background;
            layout.ColumnCount = 3;
            layout.RowCount = 6;
            layout.Padding = new Padding(16, 14, 16, 14);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            _inputBox = new TextBox();
            Theme.StyleTextBox(_inputBox);
            _inputBox.Dock = DockStyle.Fill;
            _inputBox.Margin = new Padding(4, 4, 4, 4);
            _inputBox.AccessibleName = L.T("Input folder:");
            _browseInputButton = new ThemeButton();
            L.Bind(_browseInputButton, "Browse...");
            _browseInputButton.AutoSize = true;
            _browseInputButton.MinimumSize = new Size(84, 30);
            _browseInputButton.Click += delegate { BrowseInput(); };

            _outputBox = new TextBox();
            Theme.StyleTextBox(_outputBox);
            _outputBox.Dock = DockStyle.Fill;
            _outputBox.Margin = new Padding(4, 4, 4, 4);
            _outputBox.AccessibleName = L.T("Output folder:");
            _browseOutputButton = new ThemeButton();
            L.Bind(_browseOutputButton, "Browse...");
            _browseOutputButton.AutoSize = true;
            _browseOutputButton.MinimumSize = new Size(84, 30);
            _browseOutputButton.Click += delegate { BrowseOutput(); };

            _recursiveCheck = new CheckBox();
            L.Bind(_recursiveCheck, "Include subfolders");
            Theme.StyleCheckBox(_recursiveCheck);
            _recursiveCheck.AutoSize = true;
            _recursiveCheck.Margin = new Padding(4, 8, 18, 4);

            _metadataCheck = new CheckBox();
            L.Bind(_metadataCheck, "Write metadata (.metadata.json)");
            Theme.StyleCheckBox(_metadataCheck);
            _metadataCheck.AutoSize = true;
            _metadataCheck.Margin = new Padding(4, 8, 4, 4);

            _overwriteCombo = new ComboBox();
            _overwriteCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_overwriteCombo);
            _overwriteCombo.Items.AddRange(new object[]
            {
                L.T("Skip existing files"),
                L.T("Overwrite existing files")
            });
            _overwriteCombo.SelectedIndex = 0;
            _overwriteCombo.Width = 190;

            FlowLayoutPanel optionsPanel = new FlowLayoutPanel();
            optionsPanel.Dock = DockStyle.Fill;
            optionsPanel.AutoSize = true;
            optionsPanel.WrapContents = false;
            optionsPanel.BackColor = Theme.Background;
            optionsPanel.Controls.Add(_recursiveCheck);
            optionsPanel.Controls.Add(_metadataCheck);
            Label overwriteLabel = MakeLabel("If output exists:");
            overwriteLabel.Margin = new Padding(12, 8, 6, 4);
            optionsPanel.Controls.Add(overwriteLabel);
            optionsPanel.Controls.Add(_overwriteCombo);

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel();
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.AutoSize = true;
            buttonPanel.FlowDirection = FlowDirection.RightToLeft;
            buttonPanel.WrapContents = false;
            buttonPanel.BackColor = Theme.Background;

            _closeButton = new ThemeButton();
            L.Bind(_closeButton, "Close");
            _closeButton.AutoSize = true;
            _closeButton.MinimumSize = new Size(88, 32);
            _closeButton.Click += delegate { Close(); };

            _convertButton = new ThemeButton();
            L.Bind(_convertButton, "Convert");
            _convertButton.Primary = true;
            _convertButton.AutoSize = true;
            _convertButton.MinimumSize = new Size(108, 32);
            _convertButton.Margin = new Padding(8, 0, 0, 0);
            _convertButton.Click += delegate { RunConvert(); };

            _openOutputButton = new ThemeButton();
            L.Bind(_openOutputButton, "Open Output Folder");
            _openOutputButton.AutoSize = true;
            _openOutputButton.MinimumSize = new Size(140, 32);
            _openOutputButton.Margin = new Padding(0);
            _openOutputButton.Click += delegate { OpenOutputFolder(); };

            buttonPanel.Controls.Add(_closeButton);
            buttonPanel.Controls.Add(_openOutputButton);
            buttonPanel.Controls.Add(_convertButton);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Dock = DockStyle.Fill;
            _logBox.Margin = new Padding(4, 8, 4, 6);
            Theme.StyleReadOnlyTextBox(_logBox, true);
            _logBox.BackColor = Color.FromArgb(248, 250, 252);

            layout.Controls.Add(MakeLabel("Input folder:"), 0, 0);
            layout.Controls.Add(_inputBox, 1, 0);
            layout.Controls.Add(_browseInputButton, 2, 0);

            layout.Controls.Add(MakeLabel("Output folder:"), 0, 1);
            layout.Controls.Add(_outputBox, 1, 1);
            layout.Controls.Add(_browseOutputButton, 2, 1);

            layout.Controls.Add(optionsPanel, 0, 2);
            layout.SetColumnSpan(optionsPanel, 3);

            layout.Controls.Add(buttonPanel, 0, 3);
            layout.SetColumnSpan(buttonPanel, 3);

            layout.Controls.Add(_logBox, 0, 4);
            layout.SetColumnSpan(_logBox, 3);

            layout.Controls.Add(
                MakeLabel("Supported inputs: .brml, .raw (RAW2 / RAW4.00 / RAW1.01), .xrdml. Output: two-column CSV."),
                0, 5);
            layout.SetColumnSpan(layout.GetControlFromPosition(0, 5), 3);

            Controls.Add(layout);

            if (!string.IsNullOrEmpty(initialInputDir) && Directory.Exists(initialInputDir))
            {
                _inputBox.Text = initialInputDir;
                _lastAutoOutput = Path.Combine(initialInputDir, "csv_results");
                _outputBox.Text = _lastAutoOutput;
            }
        }

        private static Label MakeLabel(string text)
        {
            Label label = new Label();
            L.Bind(label, text);
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(4, 9, 8, 4);
            Theme.StyleLabel(label);
            return label;
        }

        private void BrowseInput()
        {
            if (_convertTask != null && !_convertTask.IsCompleted) return;
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.T("Select folder containing .brml / .raw / .xrdml files");
                if (!string.IsNullOrEmpty(_inputBox.Text) && Directory.Exists(_inputBox.Text))
                {
                    dialog.SelectedPath = _inputBox.Text;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _inputBox.Text = dialog.SelectedPath;
                    if (string.IsNullOrEmpty(_outputBox.Text) || _outputBox.Text == _lastAutoOutput)
                    {
                        _lastAutoOutput = Path.Combine(dialog.SelectedPath, "csv_results");
                        _outputBox.Text = _lastAutoOutput;
                    }
                }
            }
        }

        private void BrowseOutput()
        {
            if (_convertTask != null && !_convertTask.IsCompleted) return;
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.T("Select output folder for CSV files");
                if (!string.IsNullOrEmpty(_outputBox.Text) && Directory.Exists(_outputBox.Text))
                {
                    dialog.SelectedPath = _outputBox.Text;
                }
                else if (!string.IsNullOrEmpty(_inputBox.Text) && Directory.Exists(_inputBox.Text))
                {
                    dialog.SelectedPath = _inputBox.Text;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _outputBox.Text = dialog.SelectedPath;
                }
            }
        }

        private async void RunConvert()
        {
            if (IsDisposed || (_convertTask != null && !_convertTask.IsCompleted)) return;
            string input = _inputBox.Text.Trim();
            string output = _outputBox.Text.Trim();
            if (input.Length == 0 || !Directory.Exists(input))
            {
                MessageBox.Show(this, L.T("Please choose an existing input folder."), L.T("Batch Convert"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (output.Length == 0)
            {
                MessageBox.Show(this, L.T("Please choose an output folder."), L.T("Batch Convert"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool recursive = _recursiveCheck.Checked;
            bool writeMetadata = _metadataCheck.Checked;
            bool overwriteExisting = _overwriteCombo.SelectedIndex == 1;
            _logBox.Clear();
            SetBusy(true);
            _closeAfterConvert = false;
            CancellationTokenSource cts = new CancellationTokenSource();
            _convertCts = cts;
            IProgress<string> progress = new UiProgress<string>(AppendLog);
            try
            {
                AppendLog(L.F("Converting: {0} -> {1}", input, output));
                Task<XrdConvertSummary> convertTask = Task.Run<XrdConvertSummary>(() => XrdIO.ConvertDirectory(
                    input, output, recursive, writeMetadata, value => progress.Report(value), overwriteExisting, cts.Token));
                _convertTask = convertTask;
                XrdConvertSummary summary = await convertTask;
                if (IsDisposed) return;
                AppendLog("");
                AppendLog(L.F("Conversion done: {0} CSV file(s) written to {1}", summary.CsvCount, output));
                if (summary.Failures.Count > 0)
                {
                    AppendLog(L.F("{0} file(s) failed.", summary.Failures.Count));
                }
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) AppendLog(L.T("Conversion cancelled."));
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !_closeAfterConvert)
                {
                    AppendLog(L.T("[error]") + " " + ex.Message);
                    MessageBox.Show(this, ex.Message, L.T("Batch Convert"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (ReferenceEquals(_convertCts, cts)) _convertCts = null;
                _convertTask = null;
                cts.Dispose();
                if (!IsDisposed) SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            _inputBox.Enabled = !busy;
            _outputBox.Enabled = !busy;
            _browseInputButton.Enabled = !busy;
            _browseOutputButton.Enabled = !busy;
            _recursiveCheck.Enabled = !busy;
            _metadataCheck.Enabled = !busy;
            _overwriteCombo.Enabled = !busy;
            _convertButton.Enabled = !busy;
            _openOutputButton.Enabled = !busy;
            _closeButton.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void AppendLog(string line)
        {
            if (IsDisposed || !IsHandleCreated || _logBox == null) return;
            if (_logBox.TextLength > 0) _logBox.AppendText(Environment.NewLine);
            _logBox.AppendText(line ?? "");
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            if (_convertTask != null && !_convertTask.IsCompleted)
            {
                e.Cancel = true;
                if (_closeAfterConvert) return;
                _closeAfterConvert = true;
                if (_convertCts != null)
                {
                    try { _convertCts.Cancel(); } catch { }
                }
                AppendLog(L.T("Close requested; waiting for the current conversion to finish..."));
                Task task = _convertTask;
                try
                {
                    await task;
                }
                catch
                {
                    // RunConvert reports failures unless closing.
                }
                if (!IsDisposed) Close();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_convertCts != null)
            {
                try { _convertCts.Cancel(); } catch { }
                _convertCts.Dispose();
                _convertCts = null;
            }
            base.OnFormClosed(e);
        }

        private sealed class UiProgress<T> : IProgress<T>
        {
            private readonly SynchronizationContext _context;
            private readonly Action<T> _action;

            public UiProgress(Action<T> action)
            {
                _context = SynchronizationContext.Current;
                _action = action;
            }

            public void Report(T value)
            {
                if (_action == null) return;
                if (_context == null)
                {
                    _action(value);
                    return;
                }
                _context.Post(state => _action((T)state), value);
            }
        }

        private void OpenOutputFolder()
        {
            if (_convertTask != null && !_convertTask.IsCompleted) return;
            string output = _outputBox.Text.Trim();
            if (output.Length == 0 || !Directory.Exists(output))
            {
                MessageBox.Show(this, L.T("The output folder does not exist yet."), L.T("Open Output Folder"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Process.Start("explorer.exe", "\"" + output + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, L.T("Open Output Folder"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
