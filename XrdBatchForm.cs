using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Xplore
{
    public sealed class XrdBatchForm : Form
    {
        private readonly TextBox _inputBox;
        private readonly TextBox _outputBox;
        private readonly CheckBox _recursiveCheck;
        private readonly CheckBox _metadataCheck;
        private readonly TextBox _logBox;
        private readonly Button _convertButton;
        private readonly Button _openOutputButton;
        private readonly Button _closeButton;
        private string _lastAutoOutput;

        public XrdBatchForm(string initialInputDir)
        {
            L.Bind(this, "Batch Convert XRD Files");
            ClientSize = new Size(680, 480);
            MinimumSize = new Size(560, 380);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 3;
            layout.RowCount = 6;
            layout.Padding = new Padding(10, 10, 10, 10);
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
            _inputBox.Dock = DockStyle.Fill;
            _inputBox.Margin = new Padding(4, 4, 4, 4);
            Button browseInput = new Button();
            L.Bind(browseInput, "Browse...");
            browseInput.AutoSize = true;
            browseInput.Click += delegate { BrowseInput(); };

            _outputBox = new TextBox();
            _outputBox.Dock = DockStyle.Fill;
            _outputBox.Margin = new Padding(4, 4, 4, 4);
            Button browseOutput = new Button();
            L.Bind(browseOutput, "Browse...");
            browseOutput.AutoSize = true;
            browseOutput.Click += delegate { BrowseOutput(); };

            _recursiveCheck = new CheckBox();
            L.Bind(_recursiveCheck, "Include subfolders");
            _recursiveCheck.AutoSize = true;
            _recursiveCheck.Margin = new Padding(4, 6, 18, 4);

            _metadataCheck = new CheckBox();
            L.Bind(_metadataCheck, "Write metadata (.metadata.json)");
            _metadataCheck.AutoSize = true;
            _metadataCheck.Margin = new Padding(4, 6, 4, 4);

            FlowLayoutPanel optionsPanel = new FlowLayoutPanel();
            optionsPanel.Dock = DockStyle.Fill;
            optionsPanel.AutoSize = true;
            optionsPanel.WrapContents = false;
            optionsPanel.Controls.Add(_recursiveCheck);
            optionsPanel.Controls.Add(_metadataCheck);

            FlowLayoutPanel buttonPanel = new FlowLayoutPanel();
            buttonPanel.Dock = DockStyle.Fill;
            buttonPanel.AutoSize = true;
            buttonPanel.FlowDirection = FlowDirection.RightToLeft;
            buttonPanel.WrapContents = false;

            _closeButton = new Button();
            L.Bind(_closeButton, "Close");
            _closeButton.AutoSize = true;
            _closeButton.MinimumSize = new Size(80, 26);
            _closeButton.Click += delegate { Close(); };

            _convertButton = new Button();
            L.Bind(_convertButton, "Convert");
            _convertButton.AutoSize = true;
            _convertButton.MinimumSize = new Size(90, 26);
            _convertButton.Click += delegate { RunConvert(); };

            _openOutputButton = new Button();
            L.Bind(_openOutputButton, "Open Output Folder");
            _openOutputButton.AutoSize = true;
            _openOutputButton.MinimumSize = new Size(130, 26);
            _openOutputButton.Click += delegate { OpenOutputFolder(); };

            buttonPanel.Controls.Add(_closeButton);
            buttonPanel.Controls.Add(_openOutputButton);
            buttonPanel.Controls.Add(_convertButton);

            _logBox = new TextBox();
            _logBox.Multiline = true;
            _logBox.ReadOnly = true;
            _logBox.ScrollBars = ScrollBars.Vertical;
            _logBox.Dock = DockStyle.Fill;
            _logBox.Font = new Font("Consolas", 9f);
            _logBox.BackColor = Color.White;

            layout.Controls.Add(MakeLabel("Input folder:"), 0, 0);
            layout.Controls.Add(_inputBox, 1, 0);
            layout.Controls.Add(browseInput, 2, 0);

            layout.Controls.Add(MakeLabel("Output folder:"), 0, 1);
            layout.Controls.Add(_outputBox, 1, 1);
            layout.Controls.Add(browseOutput, 2, 1);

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
            label.Margin = new Padding(4, 8, 6, 4);
            return label;
        }

        private void BrowseInput()
        {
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

        private void RunConvert()
        {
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

            _logBox.Clear();
            _convertButton.Enabled = false;
            _closeButton.Enabled = false;
            Cursor previousCursor = Cursor;
            Cursor = Cursors.WaitCursor;
            try
            {
                AppendLog(L.F("Converting: {0} -> {1}", input, output));
                XrdConvertSummary summary = XrdIO.ConvertDirectory(
                    input,
                    output,
                    _recursiveCheck.Checked,
                    _metadataCheck.Checked,
                    AppendLog);
                AppendLog("");
                AppendLog(L.F("Conversion done: {0} CSV file(s) written to {1}", summary.CsvCount, output));
                if (summary.Failures.Count > 0)
                {
                    AppendLog(L.F("{0} file(s) failed.", summary.Failures.Count));
                }
            }
            catch (Exception ex)
            {
                AppendLog(L.T("[error]") + " " + ex.Message);
                MessageBox.Show(this, ex.Message, L.T("Batch Convert"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = previousCursor;
                _convertButton.Enabled = true;
                _closeButton.Enabled = true;
            }
        }

        private void AppendLog(string line)
        {
            if (_logBox.TextLength > 0)
            {
                _logBox.AppendText(Environment.NewLine);
            }
            _logBox.AppendText(line);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
            Application.DoEvents();
        }

        private void OpenOutputFolder()
        {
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
                MessageBox.Show(this, ex.Message, L.T("Open Output Folder"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
