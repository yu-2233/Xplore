using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Xplore
{
    internal sealed partial class MainForm
    {
        private ToolStripMenuItem _xrdMenu;
        private ToolStripMenuItem _xrdSaveRawItem;
        private ToolStripMenuItem _xrdSaveCorrectedItem;
        private ToolStripMenuItem _xrdSavePlotItem;
        private ToolStripMenuItem _xrdResetViewItem;

        private ToolStrip _xrdToolStrip;
        private CurvePlotPanel _curvePlot;
        private ComboBox _scanCombo;
        private ComboBox _methodCombo;
        private ComboBox _diffOrderCombo;
        private TextBox _lambdaBox;
        private TextBox _maxIterBox;
        private TextBox _tolBox;
        private TextBox _polyOrderBox;
        private TextBox _smoothWindowBox;
        private TextBox _smoothOrderBox;
        private CheckBox _smoothCheck;
        private CheckBox _showBaselineCheck;
        private CheckBox _showSmoothedCheck;
        private Button _processButton;
        private Label _xrdInfoLabel;
        private ToolStripButton _xrdSaveRawButton;
        private ToolStripButton _xrdSaveCorrectedButton;
        private ToolStripButton _xrdSavePlotButton;

        private readonly List<XrdScan> _xrdScans = new List<XrdScan>();
        private XrdScan _currentXrdScan;
        private string _xrdFilePath;
        private string _xrdLastDir;
        private BaselineResult _xrdResult;
        private string _xrdHoverText = "";
        private bool _xrdUpdatingControls;
        private Timer _xrdPreviewTimer;

        // ------------------------------------------------------------------
        // Menu and tab construction
        // ------------------------------------------------------------------

        private ToolStripMenuItem BuildXrdMenu()
        {
            _xrdMenu = MakeMenuItem("&XRD", null);
            _xrdSaveRawItem = MakeMenuItem("Save &Current CSV...", delegate { SaveXrdCsv(false); });
            _xrdSaveCorrectedItem = MakeMenuItem("Save &Corrected CSV...", delegate { SaveXrdCsv(true); });
            _xrdSavePlotItem = MakeMenuItem("Save Plot &PNG...", delegate { SaveXrdPlot(); });
            _xrdResetViewItem = MakeMenuItem("&Reset Plot View", delegate { if (_curvePlot != null) _curvePlot.ResetView(); });
            ToolStripMenuItem batchItem = MakeMenuItem("&Batch Convert Files to CSV...", delegate { ShowBatchConvert(); });

            _xrdMenu.DropDownItems.Add(_xrdSaveRawItem);
            _xrdMenu.DropDownItems.Add(_xrdSaveCorrectedItem);
            _xrdMenu.DropDownItems.Add(_xrdSavePlotItem);
            _xrdMenu.DropDownItems.Add(new ToolStripSeparator());
            _xrdMenu.DropDownItems.Add(_xrdResetViewItem);
            _xrdMenu.DropDownItems.Add(new ToolStripSeparator());
            _xrdMenu.DropDownItems.Add(batchItem);
            return _xrdMenu;
        }

        private void BuildXrdTab(Control host)
        {
            _curvePlot = new CurvePlotPanel();
            _curvePlot.Dock = DockStyle.Fill;
            _curvePlot.AllowDrop = true;
            _curvePlot.DragEnter += OnXrdDragEnter;
            _curvePlot.DragDrop += OnXrdDragDrop;
            _curvePlot.HoverTextChanged += delegate(string text)
            {
                _xrdHoverText = text == null ? "" : text;
                UpdateXrdStatus();
            };

            _xrdToolStrip = new ToolStrip();
            _xrdToolStrip.Dock = DockStyle.Top;
            _xrdToolStrip.GripStyle = ToolStripGripStyle.Hidden;

            ToolStripButton openButton = MakeButton(
                "Open XRD", "Open .brml/.raw/.xrdml/.csv XRD data (Ctrl+Shift+O)",
                delegate { OpenXrdDialog(); });
            ToolStripButton batchButton = MakeButton(
                "Batch Convert", "Convert a folder of XRD files to CSV",
                delegate { ShowBatchConvert(); });
            _xrdSaveRawButton = MakeButton(
                "Save CSV", "Save current scan as two-column CSV",
                delegate { SaveXrdCsv(false); });
            _xrdSaveCorrectedButton = MakeButton(
                "Save Corrected", "Save processed data as five-column CSV",
                delegate { SaveXrdCsv(true); });
            _xrdSavePlotButton = MakeButton(
                "Save Plot", "Export current plot as PNG",
                delegate { SaveXrdPlot(); });

            _xrdToolStrip.Items.Add(openButton);
            _xrdToolStrip.Items.Add(batchButton);
            _xrdToolStrip.Items.Add(new ToolStripSeparator());
            _xrdToolStrip.Items.Add(_xrdSaveRawButton);
            _xrdToolStrip.Items.Add(_xrdSaveCorrectedButton);
            _xrdToolStrip.Items.Add(_xrdSavePlotButton);

            _scanCombo = new ComboBox();
            _scanCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _scanCombo.SelectedIndexChanged += delegate
            {
                if (_xrdUpdatingControls) return;
                if (_scanCombo.SelectedIndex >= 0 && _scanCombo.SelectedIndex < _xrdScans.Count)
                {
                    LoadXrdScanIntoPlot(_scanCombo.SelectedIndex);
                }
            };

            _methodCombo = new ComboBox();
            _methodCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _methodCombo.Items.AddRange(new object[] { "ARPLS", "AirPLS", "AsLS", "iModPoly", "ModPoly", "Polynomial", "None" });
            _methodCombo.SelectedIndex = 0;

            _diffOrderCombo = new ComboBox();
            _diffOrderCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _diffOrderCombo.Items.AddRange(new object[] { "1", "2", "3" });
            _diffOrderCombo.SelectedIndex = 2;

            _lambdaBox = MakeXrdTextBox("1e8");
            _maxIterBox = MakeXrdTextBox("100");
            _tolBox = MakeXrdTextBox("1E-6");
            _polyOrderBox = MakeXrdTextBox("3");
            _smoothWindowBox = MakeXrdTextBox("11");
            _smoothOrderBox = MakeXrdTextBox("3");

            _smoothCheck = new CheckBox();
            L.Bind(_smoothCheck, "Savitzky-Golay smoothing");
            _smoothCheck.AutoSize = true;
            _smoothCheck.Checked = true;
            _smoothCheck.Margin = new Padding(0, 8, 0, 2);

            _showBaselineCheck = new CheckBox();
            L.Bind(_showBaselineCheck, "Show baseline");
            _showBaselineCheck.AutoSize = true;
            _showBaselineCheck.Checked = true;
            _showBaselineCheck.Margin = new Padding(0, 6, 0, 2);

            _showSmoothedCheck = new CheckBox();
            L.Bind(_showSmoothedCheck, "Show smoothed");
            _showSmoothedCheck.AutoSize = true;
            _showSmoothedCheck.Checked = true;
            _showSmoothedCheck.Margin = new Padding(0, 2, 0, 4);

            _processButton = new Button();
            L.Bind(_processButton, "Process (Baseline + Smooth)");
            _processButton.AutoSize = true;
            _processButton.MinimumSize = new Size(0, 30);
            _processButton.Margin = new Padding(0, 8, 0, 6);
            _processButton.Click += delegate { ProcessCurrentXrd(true); };

            _xrdInfoLabel = new Label();
            _xrdInfoLabel.AutoSize = false;
            _xrdInfoLabel.Height = 66;
            _xrdInfoLabel.Dock = DockStyle.Fill;
            _xrdInfoLabel.BorderStyle = BorderStyle.FixedSingle;
            _xrdInfoLabel.BackColor = Color.White;
            _xrdInfoLabel.TextAlign = ContentAlignment.TopLeft;
            _xrdInfoLabel.Padding = new Padding(4);
            _xrdInfoLabel.Text = L.T("No XRD data loaded.");

            TableLayoutPanel table = new TableLayoutPanel();
            table.ColumnCount = 2;
            table.RowCount = 14;
            table.AutoSize = true;
            table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            table.Dock = DockStyle.Top;
            table.Padding = new Padding(0, 2, 0, 2);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 14; i++)
            {
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            int row = 0;
            AddXrdRow(table, "Data", _scanCombo, row++);
            AddXrdRow(table, "Method", _methodCombo, row++);
            AddXrdRow(table, "Lambda", _lambdaBox, row++);
            AddXrdRow(table, "Diff order", _diffOrderCombo, row++);
            AddXrdRow(table, "Max iter", _maxIterBox, row++);
            AddXrdRow(table, "Tolerance", _tolBox, row++);
            AddXrdRow(table, "Poly order", _polyOrderBox, row++);

            table.Controls.Add(_smoothCheck, 0, row);
            table.SetColumnSpan(_smoothCheck, 2);
            row++;
            AddXrdRow(table, "Smooth window", _smoothWindowBox, row++);
            AddXrdRow(table, "Smooth order", _smoothOrderBox, row++);

            table.Controls.Add(_showBaselineCheck, 0, row);
            table.SetColumnSpan(_showBaselineCheck, 2);
            row++;
            table.Controls.Add(_showSmoothedCheck, 0, row);
            table.SetColumnSpan(_showSmoothedCheck, 2);
            row++;

            _processButton.Dock = DockStyle.Fill;
            table.Controls.Add(_processButton, 0, row);
            table.SetColumnSpan(_processButton, 2);
            row++;

            table.Controls.Add(_xrdInfoLabel, 0, row);
            table.SetColumnSpan(_xrdInfoLabel, 2);
            row++;

            Panel side = new Panel();
            side.Dock = DockStyle.Right;
            side.Width = 300;
            side.Padding = new Padding(8, 6, 8, 6);
            side.AutoScroll = true;
            side.BackColor = SystemColors.Control;
            side.AllowDrop = true;
            side.DragEnter += OnXrdDragEnter;
            side.DragDrop += OnXrdDragDrop;
            side.Controls.Add(table);
            side.Resize += delegate
            {
                int width = side.ClientSize.Width - side.Padding.Horizontal;
                if (width > 100)
                {
                    table.Width = width;
                }
            };
            table.Width = side.ClientSize.Width - side.Padding.Horizontal;

            _smoothCheck.CheckedChanged += delegate
            {
                bool enabled = _smoothCheck.Checked;
                _smoothWindowBox.Enabled = enabled;
                _smoothOrderBox.Enabled = enabled;
                OnXrdOptionChanged();
            };
            _showBaselineCheck.CheckedChanged += delegate
            {
                if (_curvePlot != null) _curvePlot.ShowBaseline = _showBaselineCheck.Checked;
            };
            _showSmoothedCheck.CheckedChanged += delegate
            {
                if (_curvePlot != null) _curvePlot.ShowSmoothed = _showSmoothedCheck.Checked;
            };

            _methodCombo.SelectedIndexChanged += OnXrdOptionChanged;
            _diffOrderCombo.SelectedIndexChanged += OnXrdOptionChanged;
            _lambdaBox.TextChanged += OnXrdOptionChanged;
            _maxIterBox.TextChanged += OnXrdOptionChanged;
            _tolBox.TextChanged += OnXrdOptionChanged;
            _polyOrderBox.TextChanged += OnXrdOptionChanged;
            _smoothWindowBox.TextChanged += OnXrdOptionChanged;
            _smoothOrderBox.TextChanged += OnXrdOptionChanged;

            _xrdPreviewTimer = new Timer();
            _xrdPreviewTimer.Interval = 150;
            _xrdPreviewTimer.Tick += delegate
            {
                _xrdPreviewTimer.Stop();
                ProcessCurrentXrd(false);
            };

            host.AllowDrop = true;
            host.DragEnter += OnXrdDragEnter;
            host.DragDrop += OnXrdDragDrop;

            host.Controls.Add(_curvePlot);
            host.Controls.Add(side);
            host.Controls.Add(_xrdToolStrip);

            UpdateXrdUiState();
        }

        private void OnXrdOptionChanged(object sender, EventArgs e)
        {
            if (_xrdUpdatingControls) return;
            if (_currentXrdScan == null || _xrdPreviewTimer == null) return;
            _xrdPreviewTimer.Stop();
            _xrdPreviewTimer.Start();
        }

        private void OnXrdOptionChanged()
        {
            OnXrdOptionChanged(null, EventArgs.Empty);
        }

        private static Label MakeXrdLabel(string text)
        {
            Label label = new Label();
            L.Bind(label, text);
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0, 5, 8, 4);
            return label;
        }

        private static TextBox MakeXrdTextBox(string text)
        {
            TextBox box = new TextBox();
            box.Text = text;
            return box;
        }

        private static void AddXrdRow(TableLayoutPanel table, string labelText, Control control, int row)
        {
            table.Controls.Add(MakeXrdLabel(labelText), 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 3, 0, 3);
            table.Controls.Add(control, 1, row);
        }

        private void OnXrdDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
        }

        private void OnXrdDragDrop(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null && files.Length > 0) OpenAnyFile(files[0]);
        }

        // ------------------------------------------------------------------
        // Opening and processing XRD data
        // ------------------------------------------------------------------

        private void OpenAnyFile(string path)
        {
            if (!XrdIO.IsXrdPath(path))
            {
                MessageBox.Show(this,
                    L.F("Unsupported file type: {0}", Path.GetExtension(path)),
                    L.T("Open XRD data failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }
            OpenXrdFile(path);
        }

        private void OpenXrdDialog()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = L.T("Open XRD Data");
                dialog.Filter = L.T(
                    "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy|" +
                    "Bruker brml (*.brml)|*.brml|" +
                    "Bruker RAW (*.raw)|*.raw|" +
                    "PANalytical XRDML (*.xrdml)|*.xrdml|" +
                    "CSV / XY (*.csv;*.xy)|*.csv;*.xy|" +
                    "All files (*.*)|*.*");
                if (!string.IsNullOrEmpty(_xrdLastDir))
                {
                    dialog.InitialDirectory = _xrdLastDir;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    OpenXrdFile(dialog.FileName);
                }
            }
        }

        private void OpenXrdFile(string path)
        {
            List<XrdScan> scans;
            Cursor previousCursor = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                scans = XrdIO.ReadScans(path);
            }
            catch (Exception ex)
            {
                Cursor = previousCursor;
                MessageBox.Show(
                    this,
                    L.T("Failed to open XRD data:") + "\n" + ex.Message,
                    L.T("Open XRD data failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }
            Cursor = previousCursor;

            _xrdFilePath = path;
            _xrdLastDir = Path.GetDirectoryName(path);
            _xrdScans.Clear();
            _xrdScans.AddRange(scans);
            _currentXrdScan = null;
            _xrdResult = null;
            _xrdHoverText = "";

            PopulateScanCombo();

            if (scans.Count > 0)
            {
                LoadXrdScanIntoPlot(0);
            }
            else
            {
                _curvePlot.ClearData();
                UpdateXrdUiState();
            }
            UpdateXrdUiState();
            UpdateTitle();
            UpdateStatus();
        }

        private void PopulateScanCombo()
        {
            if (_scanCombo == null) return;
            string fileName = Path.GetFileName(_xrdFilePath ?? "");
            int previous = _scanCombo.SelectedIndex;
            _xrdUpdatingControls = true;
            _scanCombo.Items.Clear();
            for (int i = 0; i < _xrdScans.Count; i++)
            {
                int points = _xrdScans[i].X.Length;
                string label = _xrdScans.Count == 1
                    ? L.F("{0}   ({1} pts)", fileName, points)
                    : L.F("{0}  [{1}/{2}]   ({3} pts)", fileName, i + 1, _xrdScans.Count, points);
                _scanCombo.Items.Add(label);
            }
            if (_scanCombo.Items.Count > 0)
            {
                int target = previous >= 0 && previous < _scanCombo.Items.Count ? previous : 0;
                _scanCombo.SelectedIndex = target;
            }
            _xrdUpdatingControls = false;
        }

        private void LoadXrdScanIntoPlot(int index)
        {
            if (index < 0 || index >= _xrdScans.Count) return;
            _currentXrdScan = _xrdScans[index];
            _xrdHoverText = "";
            ProcessCurrentXrd(false);
            if (_curvePlot != null)
            {
                _curvePlot.ResetView();
            }
            UpdateTitle();
            UpdateStatus();
        }

        private bool TryReadOptions(out BaselineOptions options, out string error)
        {
            options = new BaselineOptions();
            error = "";
            try
            {
                object methodItem = _methodCombo.SelectedItem;
                if (methodItem == null) throw new ArgumentException(L.T("Please choose a baseline method."));
                options.Method = methodItem.ToString();
                options.DiffOrder = int.Parse(
                    _diffOrderCombo.SelectedItem.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture);
                options.Lambda = ParseBoxDouble(_lambdaBox, L.T("Lambda"));
                options.MaxIter = ParseBoxInt(_maxIterBox, L.T("Max iter"));
                options.Tol = ParseBoxDouble(_tolBox, L.T("Tolerance"));
                options.PolyOrder = ParseBoxInt(_polyOrderBox, L.T("Poly order"));
                options.Smooth = _smoothCheck.Checked;
                if (options.Smooth)
                {
                    options.SmoothWindow = ParseBoxInt(_smoothWindowBox, L.T("Smooth window"));
                    options.SmoothOrder = ParseBoxInt(_smoothOrderBox, L.T("Smooth order"));
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static double ParseBoxDouble(TextBox box, string name)
        {
            double value;
            if (!double.TryParse(box.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException(L.F("{0} must be a valid number.", name));
            }
            return value;
        }

        private static int ParseBoxInt(TextBox box, string name)
        {
            int value;
            if (!int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                throw new ArgumentException(L.F("{0} must be an integer.", name));
            }
            return value;
        }

        private bool ProcessCurrentXrd(bool showMessageBox)
        {
            if (_currentXrdScan == null) return false;
            BaselineOptions options;
            string error;
            if (!TryReadOptions(out options, out error))
            {
                ShowXrdError(error, showMessageBox);
                return false;
            }

            BaselineResult result;
            Cursor previousCursor = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                result = XrdBaseline.Process(_currentXrdScan.Y, options);
            }
            catch (Exception ex)
            {
                Cursor = previousCursor;
                ShowXrdError(ex.Message, showMessageBox);
                return false;
            }
            Cursor = previousCursor;

            _xrdResult = result;
            _curvePlot.ShowBaseline = _showBaselineCheck.Checked;
            _curvePlot.ShowSmoothed = _showSmoothedCheck.Checked;
            _curvePlot.SetData(_currentXrdScan.X, result);
            UpdateXrdInfo(result);
            UpdateXrdUiState();
            UpdateStatus();
            return true;
        }

        private void ShowXrdError(string message, bool showMessageBox)
        {
            _xrdInfoLabel.ForeColor = Color.Firebrick;
            _xrdInfoLabel.Text = message;
            UpdateXrdUiState();
            if (showMessageBox)
            {
                MessageBox.Show(this, message, L.T("XRD processing"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateXrdInfo(BaselineResult result)
        {
            string smoothing = result.SmoothingApplied
                ? L.F("smooth {0}/{1}", result.SmoothWindowUsed, result.SmoothOrderUsed)
                : L.T("no smoothing");
            string text = L.F("{0} pts  |  {1}  |  {2}",
                _currentXrdScan.X.Length, result.Method, smoothing);

            string sample = GetMeta("sample_name");
            if (sample.Length == 0) sample = GetMeta("sample_id");
            string source = "";
            string material = GetMeta("anode_material");
            string kalpha1 = GetMeta("kalpha1_angstrom");
            string voltage = GetMeta("voltage_kv");
            string current = GetMeta("current_ma");
            if (material.Length > 0 || kalpha1.Length > 0)
            {
                source = L.T("Source: ") + material;
                if (kalpha1.Length > 0) source += " Kα1 " + kalpha1 + " Å";
                if (voltage.Length > 0) source += "  " + voltage + " kV";
                if (current.Length > 0) source += " / " + current + " mA";
            }
            if (sample.Length > 0)
            {
                text += Environment.NewLine + L.T("Sample: ") + sample;
                if (source.Length > 0) text += "   |   " + source;
            }
            else if (source.Length > 0)
            {
                text += Environment.NewLine + source;
            }

            _xrdInfoLabel.ForeColor = SystemColors.ControlText;
            _xrdInfoLabel.Text = text;
        }

        private string GetMeta(string key)
        {
            if (_currentXrdScan == null) return "";
            string value;
            if (_currentXrdScan.Metadata.TryGetValue(key, out value)) return value ?? "";
            return "";
        }

        private void UpdateXrdUiState()
        {
            bool hasData = _currentXrdScan != null && _xrdResult != null &&
                           _curvePlot != null && _curvePlot.HasData;
            if (_xrdSaveRawItem != null) _xrdSaveRawItem.Enabled = hasData;
            if (_xrdSaveCorrectedItem != null) _xrdSaveCorrectedItem.Enabled = hasData;
            if (_xrdSavePlotItem != null) _xrdSavePlotItem.Enabled = hasData;
            if (_xrdResetViewItem != null) _xrdResetViewItem.Enabled = hasData;
            if (_xrdSaveRawButton != null) _xrdSaveRawButton.Enabled = hasData;
            if (_xrdSaveCorrectedButton != null) _xrdSaveCorrectedButton.Enabled = hasData;
            if (_xrdSavePlotButton != null) _xrdSavePlotButton.Enabled = hasData;
            if (_processButton != null) _processButton.Enabled = _currentXrdScan != null;
            if (_scanCombo != null) _scanCombo.Enabled = _xrdScans.Count > 0;
        }

        private void CloseXrd()
        {
            _xrdScans.Clear();
            _currentXrdScan = null;
            _xrdResult = null;
            _xrdFilePath = null;
            _xrdHoverText = "";
            _xrdUpdatingControls = true;
            _scanCombo.Items.Clear();
            _xrdUpdatingControls = false;
            _curvePlot.ClearData();
            _xrdInfoLabel.ForeColor = SystemColors.ControlText;
            _xrdInfoLabel.Text = L.T("No XRD data loaded.");
            UpdateXrdUiState();
            UpdateTitle();
            UpdateStatus();
        }

        private string GetXrdTitleText()
        {
            if (_xrdScans.Count == 0 || string.IsNullOrEmpty(_xrdFilePath))
            {
                return L.T("Xplore - XRD Data");
            }
            string extra = "";
            if (_xrdScans.Count > 1 && _scanCombo != null && _scanCombo.SelectedIndex >= 0)
            {
                extra = " [" + (_scanCombo.SelectedIndex + 1) + "/" + _xrdScans.Count + "]";
            }
            return "Xplore - " + Path.GetFileName(_xrdFilePath) + extra + " (XRD)";
        }

        private void UpdateXrdStatus()
        {
            if (_curvePlot == null || !_curvePlot.HasData || _currentXrdScan == null)
            {
                _statusLabel.Text = L.T("No XRD data");
                return;
            }
            if (!string.IsNullOrEmpty(_xrdHoverText))
            {
                _statusLabel.Text = _xrdHoverText;
                return;
            }
            string method = _xrdResult == null ? "" : "  |  " + _xrdResult.Method;
            string smoothing = "";
            if (_xrdResult != null && _xrdResult.SmoothingApplied)
            {
                smoothing = L.F(" + smooth {0}/{1}",
                    _xrdResult.SmoothWindowUsed, _xrdResult.SmoothOrderUsed);
            }
            _statusLabel.Text = L.F(
                "{0}  |  {1} pts{2}{3}",
                Path.GetFileName(_xrdFilePath ?? ""),
                _currentXrdScan.X.Length,
                method,
                smoothing);
        }

        // ------------------------------------------------------------------
        // Saving and batch conversion
        // ------------------------------------------------------------------

        private string GetCurrentBaseName()
        {
            if (_currentXrdScan == null) return "xrd";
            string source = _currentXrdScan.SourceFile ?? _xrdFilePath;
            string name = string.IsNullOrEmpty(source) ? "xrd" : Path.GetFileNameWithoutExtension(source);
            int index = _scanCombo != null ? _scanCombo.SelectedIndex : 0;
            if (_xrdScans.Count > 1 && index >= 0)
            {
                name += "_scan" + (index + 1).ToString(CultureInfo.InvariantCulture);
            }
            return name;
        }

        private void SaveXrdCsv(bool corrected)
        {
            if (_currentXrdScan == null)
            {
                MessageBox.Show(this, L.T("No XRD data loaded."), L.T("Save CSV"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (corrected && _xrdResult == null)
            {
                MessageBox.Show(this, L.T("Please process the data first."), L.T("Save CSV"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string baseName = GetCurrentBaseName();
            string defaultName = corrected ? baseName + "_baseline_corrected.csv" : baseName + ".csv";
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = corrected ? L.T("Save Corrected CSV") : L.T("Save CSV");
                dialog.Filter = L.T("CSV files (*.csv)|*.csv|All files (*.*)|*.*");
                dialog.FileName = defaultName;
                dialog.OverwritePrompt = true;
                SetSaveInitialDirectory(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    if (corrected)
                    {
                        XrdIO.WriteCorrectedCsv(dialog.FileName, _currentXrdScan.X, _xrdResult);
                    }
                    else
                    {
                        XrdIO.WriteTwoColumnCsv(dialog.FileName, _currentXrdScan.X, _currentXrdScan.Y);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, L.T("Save CSV"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                MessageBox.Show(this, L.F("Saved:\n{0}", dialog.FileName), L.T("Save CSV"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void SaveXrdPlot()
        {
            if (_currentXrdScan == null || _xrdResult == null || _curvePlot == null || !_curvePlot.HasData)
            {
                MessageBox.Show(this, L.T("Please process the data first."), L.T("Save Plot"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = L.T("Save Plot PNG");
                dialog.Filter = L.T("PNG image (*.png)|*.png");
                dialog.FileName = GetCurrentBaseName() + "_baseline_corrected.png";
                dialog.OverwritePrompt = true;
                SetSaveInitialDirectory(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    _curvePlot.SavePlotPng(dialog.FileName, 1400, 900);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, L.T("Save Plot"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                MessageBox.Show(this, L.F("Saved:\n{0}", dialog.FileName), L.T("Save Plot"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void SetSaveInitialDirectory(SaveFileDialog dialog)
        {
            string directory = _xrdLastDir;
            if (string.IsNullOrEmpty(directory) && _currentXrdScan != null && _currentXrdScan.SourceFile != null)
            {
                directory = Path.GetDirectoryName(_currentXrdScan.SourceFile);
            }
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
            {
                dialog.InitialDirectory = directory;
            }
        }

        private void ShowBatchConvert()
        {
            string initialDir = _xrdLastDir;
            if (string.IsNullOrEmpty(initialDir) && !string.IsNullOrEmpty(_xrdFilePath))
            {
                initialDir = Path.GetDirectoryName(_xrdFilePath);
            }
            using (XrdBatchForm form = new XrdBatchForm(initialDir))
            {
                form.ShowDialog(this);
            }
        }
    }
}
