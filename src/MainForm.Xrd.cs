using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Xplore
{
    internal sealed partial class MainForm
    {
        private ToolStripMenuItem _xrdMenu;
        private ToolStripMenuItem _xrdRefineItem;
        private ToolStripMenuItem _xrdSaveRawItem;
        private ToolStripMenuItem _xrdSaveCorrectedItem;
        private ToolStripMenuItem _xrdSavePlotItem;
        private ToolStripMenuItem _xrdSavePlotEmfItem;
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
        private ThemeButton _processButton;
        private Label _xrdInfoLabel;
        private ToolStripButton _xrdSaveRawButton;
        private ToolStripButton _xrdSaveCorrectedButton;
        private ToolStripButton _xrdSavePlotButton;
        private ToolStripButton _xrdRefineButton;

        private readonly List<XrdScan> _xrdScans = new List<XrdScan>();
        private readonly Dictionary<XrdScan, XrdScan> _xrdKa2OriginalScans = new Dictionary<XrdScan, XrdScan>();
        private XrdScan _currentXrdScan;
        private XrdScan _xrdResultScan;
        private string _xrdFilePath;
        private string _xrdLastDir;
        private BaselineResult _xrdResult;
        private string _xrdHoverText = "";
        private bool _xrdUpdatingControls;
        private System.Windows.Forms.Timer _xrdPreviewTimer;
        private long _xrdRequestVersion;
        private long _xrdActiveOpenVersion;
        private XrdProcessRequest _xrdPendingProcess;
        private Task _xrdProcessLoopTask;
        private bool _batchRefineRunning;
        private bool _batchRefineCloseRequested;
        private Task _batchRefineTask;
        private CancellationTokenSource _batchRefineCts;

        private sealed class XrdProcessRequest
        {
            public readonly long Version;
            public readonly XrdScan Scan;
            public readonly BaselineOptions Options;
            public readonly bool ShowMessageBox;
            public readonly TaskCompletionSource<bool> Completion = new TaskCompletionSource<bool>();

            public XrdProcessRequest(long version, XrdScan scan, BaselineOptions options, bool showMessageBox)
            {
                Version = version;
                Scan = scan;
                Options = options;
                ShowMessageBox = showMessageBox;
            }
        }

        // ------------------------------------------------------------------
        // Menu and tab construction
        // ------------------------------------------------------------------

        private ToolStripMenuItem BuildXrdMenu()
        {
            _xrdMenu = MakeMenuItem("&XRD", null);
            _xrdRefineItem = MakeMenuItem("&Refine (Rietveld)...", Keys.Control | Keys.Shift | Keys.R, delegate { ShowRefineDialog(); });
            _xrdSaveRawItem = MakeMenuItem("Save &Current CSV...", delegate { SaveXrdCsv(false); });
            _xrdSaveCorrectedItem = MakeMenuItem("Save &Corrected CSV...", delegate { SaveXrdCsv(true); });
            _xrdSavePlotItem = MakeMenuItem("Save Plot &PNG...", delegate { SaveXrdPlot(); });
            _xrdSavePlotEmfItem = MakeMenuItem("Save Plot &EMF (vector)...", delegate { SaveXrdPlotEmf(); });
            _xrdResetViewItem = MakeMenuItem("&Reset Plot View", delegate { if (_curvePlot != null) _curvePlot.ResetView(); });
            ToolStripMenuItem batchItem = MakeMenuItem("&Batch Convert Files to CSV...", delegate { ShowBatchConvert(); });
ToolStripMenuItem batchRefineItem = MakeMenuItem("Batch &Refine Files...", delegate { BatchRefineXrd(); });

            _xrdMenu.DropDownItems.Add(_xrdRefineItem);
            _xrdMenu.DropDownItems.Add(new ToolStripSeparator());
            _xrdMenu.DropDownItems.Add(_xrdSaveRawItem);
            _xrdMenu.DropDownItems.Add(_xrdSaveCorrectedItem);
            _xrdMenu.DropDownItems.Add(_xrdSavePlotItem);
_xrdMenu.DropDownItems.Add(_xrdSavePlotEmfItem);
ToolStripMenuItem overlayItem = MakeMenuItem("Overlay &Reference...", delegate { OverlayXrdReference(); });
ToolStripMenuItem clearOverlayItem = MakeMenuItem("Clear O&verlay", delegate { if (_curvePlot != null) _curvePlot.ClearOverlay(); });
_xrdMenu.DropDownItems.Add(overlayItem);
_xrdMenu.DropDownItems.Add(clearOverlayItem);
            _xrdMenu.DropDownItems.Add(new ToolStripSeparator());
            _xrdMenu.DropDownItems.Add(_xrdResetViewItem);
            _xrdMenu.DropDownItems.Add(new ToolStripSeparator());
_xrdMenu.DropDownItems.Add(batchItem);
_xrdMenu.DropDownItems.Add(batchRefineItem);
_xrdMenu.DropDownItems.Add(new ToolStripSeparator());
ToolStripMenuItem crystItem = MakeMenuItem("Crystallinity Analysis", delegate { ShowCrystallinity(); });
ToolStripMenuItem ka2Item = MakeMenuItem("Kα2 Stripping", delegate { StripKa2(); });
ToolStripMenuItem dcalcItem = MakeMenuItem("d-spacing Calculator", delegate { XrdDspacing.ShowCalculator(this); });
_xrdMenu.DropDownItems.Add(crystItem);
_xrdMenu.DropDownItems.Add(ka2Item);
_xrdMenu.DropDownItems.Add(dcalcItem);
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

            Panel plotArea = new Panel();
            plotArea.Dock = DockStyle.Fill;
            plotArea.BackColor = Theme.Background;
            plotArea.Padding = new Padding(12, 10, 12, 12);
            plotArea.AllowDrop = true;
            plotArea.DragEnter += OnXrdDragEnter;
            plotArea.DragDrop += OnXrdDragDrop;

            Panel plotFrame = new Panel();
            plotFrame.Dock = DockStyle.Fill;
            plotFrame.BackColor = Theme.Border;
            plotFrame.Padding = new Padding(1);
            plotFrame.Controls.Add(_curvePlot);
            plotArea.Controls.Add(plotFrame);

            _xrdToolStrip = new ToolStrip();
            _xrdToolStrip.Dock = DockStyle.Top;
            _xrdToolStrip.GripStyle = ToolStripGripStyle.Hidden;
            _xrdToolStrip.BackColor = Theme.Surface;
            _xrdToolStrip.ForeColor = Theme.Text;
            _xrdToolStrip.Renderer = Theme.CreateRenderer();
            _xrdToolStrip.Padding = new Padding(10, 6, 10, 6);

            ToolStripButton openButton = MakeButton(
                "Open XRD", "Open .brml/.raw/.xrdml/.csv XRD data (Ctrl+Shift+O)",
                delegate { OpenXrdDialog(); }, true);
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
            _xrdRefineButton = MakeButton(
                "Refine", "Rietveld refinement using a CIF structure (Ctrl+Shift+R)",
                delegate { ShowRefineDialog(); });

            _xrdToolStrip.Items.Add(openButton);
            _xrdToolStrip.Items.Add(batchButton);
            _xrdToolStrip.Items.Add(new ToolStripSeparator());
            _xrdToolStrip.Items.Add(_xrdRefineButton);
            _xrdToolStrip.Items.Add(new ToolStripSeparator());
            _xrdToolStrip.Items.Add(_xrdSaveRawButton);
            _xrdToolStrip.Items.Add(_xrdSaveCorrectedButton);
            _xrdToolStrip.Items.Add(_xrdSavePlotButton);

            _scanCombo = new ComboBox();
            _scanCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_scanCombo);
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
            Theme.StyleComboBox(_methodCombo);
            _methodCombo.Items.AddRange(new object[] { "ARPLS", "AirPLS", "AsLS", "iModPoly", "ModPoly", "Polynomial", "None" });
            _methodCombo.SelectedIndex = 0;

            _diffOrderCombo = new ComboBox();
            _diffOrderCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_diffOrderCombo);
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
            Theme.StyleCheckBox(_smoothCheck);
            _smoothCheck.AutoSize = true;
            _smoothCheck.Checked = true;
            _smoothCheck.Margin = new Padding(0, 8, 0, 2);

            _showBaselineCheck = new CheckBox();
            L.Bind(_showBaselineCheck, "Show baseline");
            Theme.StyleCheckBox(_showBaselineCheck);
            _showBaselineCheck.AutoSize = true;
            _showBaselineCheck.Checked = true;
            _showBaselineCheck.Margin = new Padding(0, 6, 0, 2);

            _showSmoothedCheck = new CheckBox();
            L.Bind(_showSmoothedCheck, "Show smoothed");
            Theme.StyleCheckBox(_showSmoothedCheck);
            _showSmoothedCheck.AutoSize = true;
            _showSmoothedCheck.Checked = true;
            _showSmoothedCheck.Margin = new Padding(0, 2, 0, 4);

            _processButton = new ThemeButton();
            _processButton.Primary = true;
            L.Bind(_processButton, "Process (Baseline + Smooth)");
            _processButton.AutoSize = true;
            _processButton.MinimumSize = new Size(0, 36);
            _processButton.Margin = new Padding(0, 8, 0, 6);
            _processButton.Click += async delegate { await ProcessCurrentXrd(true); };

            _xrdInfoLabel = new Label();
            _xrdInfoLabel.AutoSize = false;
            _xrdInfoLabel.Height = 78;
            _xrdInfoLabel.Dock = DockStyle.Fill;
            _xrdInfoLabel.BorderStyle = BorderStyle.None;
            _xrdInfoLabel.BackColor = Theme.SurfaceAlt;
            _xrdInfoLabel.ForeColor = Theme.Text;
            _xrdInfoLabel.Font = Theme.UiFont;
            _xrdInfoLabel.TextAlign = ContentAlignment.TopLeft;
            _xrdInfoLabel.Padding = new Padding(8, 6, 8, 6);
            _xrdInfoLabel.Text = L.T("No XRD data loaded.");

            TableLayoutPanel baselineTable = CreateFieldTable(8);
            AddSectionHeader(baselineTable, "Data & baseline", 0);
            int row = 1;
            AddXrdRow(baselineTable, "Data", _scanCombo, row++);
            AddXrdRow(baselineTable, "Method", _methodCombo, row++);
            AddXrdRow(baselineTable, "Lambda", _lambdaBox, row++);
            AddXrdRow(baselineTable, "Diff order", _diffOrderCombo, row++);
            AddXrdRow(baselineTable, "Max iter", _maxIterBox, row++);
            AddXrdRow(baselineTable, "Tolerance", _tolBox, row++);
            AddXrdRow(baselineTable, "Poly order", _polyOrderBox, row++);

            TableLayoutPanel smoothTable = CreateFieldTable(6);
            AddSectionHeader(smoothTable, "Smoothing & display", 0);
            row = 1;
            smoothTable.Controls.Add(_smoothCheck, 0, row);
            smoothTable.SetColumnSpan(_smoothCheck, 2);
            row++;
            AddXrdRow(smoothTable, "Smooth window", _smoothWindowBox, row++);
            AddXrdRow(smoothTable, "Smooth order", _smoothOrderBox, row++);
            smoothTable.Controls.Add(_showBaselineCheck, 0, row);
            smoothTable.SetColumnSpan(_showBaselineCheck, 2);
            row++;
            smoothTable.Controls.Add(_showSmoothedCheck, 0, row);
            smoothTable.SetColumnSpan(_showSmoothedCheck, 2);
            row++;

            TableLayoutPanel resultTable = CreateFieldTable(3);
            AddSectionHeader(resultTable, "Result", 0);
            _processButton.Dock = DockStyle.Fill;
            resultTable.Controls.Add(_processButton, 0, 1);
            resultTable.SetColumnSpan(_processButton, 2);
            _xrdInfoLabel.Dock = DockStyle.Fill;
            _xrdInfoLabel.Margin = new Padding(0, 0, 0, 2);
            resultTable.Controls.Add(_xrdInfoLabel, 0, 2);
            resultTable.SetColumnSpan(_xrdInfoLabel, 2);

            Panel side = new Panel();
            side.Dock = DockStyle.Right;
            side.Width = 320;
            side.Padding = new Padding(12, 10, 12, 12);
            side.AutoScroll = true;
            side.BackColor = Theme.SurfaceAlt;
            side.AllowDrop = true;
            side.DragEnter += OnXrdDragEnter;
            side.DragDrop += OnXrdDragDrop;

            TableLayoutPanel sideRoot = new TableLayoutPanel();
            sideRoot.ColumnCount = 1;
            sideRoot.RowCount = 3;
            sideRoot.Dock = DockStyle.Top;
            sideRoot.AutoSize = true;
            sideRoot.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            sideRoot.BackColor = Theme.SurfaceAlt;
            sideRoot.Padding = new Padding(0);
            sideRoot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            sideRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            sideRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            sideRoot.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            sideRoot.Controls.Add(CreateSideCard(baselineTable), 0, 0);
            sideRoot.Controls.Add(CreateSideCard(smoothTable), 0, 1);
            sideRoot.Controls.Add(CreateSideCard(resultTable), 0, 2);
            side.Controls.Add(sideRoot);
            side.Resize += delegate
            {
                int width = side.ClientSize.Width - side.Padding.Horizontal;
                if (width > 120) sideRoot.Width = width;
            };
            sideRoot.Width = side.ClientSize.Width - side.Padding.Horizontal;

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

            _xrdPreviewTimer = new System.Windows.Forms.Timer();
            _xrdPreviewTimer.Interval = 150;
            _xrdPreviewTimer.Tick += async delegate
            {
                System.Windows.Forms.Timer timer = _xrdPreviewTimer;
                if (timer != null) timer.Stop();
                if (!IsDisposed) await ProcessCurrentXrd(false);
            };

            host.AllowDrop = true;
            host.DragEnter += OnXrdDragEnter;
            host.DragDrop += OnXrdDragDrop;

            host.Controls.Add(plotArea);
            host.Controls.Add(side);
            host.Controls.Add(_xrdToolStrip);

            UpdateXrdUiState();
        }

        private void OnXrdOptionChanged(object sender, EventArgs e)
        {
            if (_xrdUpdatingControls || IsDisposed) return;
            InvalidateXrdRequests();
            _xrdResult = null;
            _xrdResultScan = null;
            if (_xrdInfoLabel != null && _currentXrdScan != null)
            {
                _xrdInfoLabel.ForeColor = Theme.Text;
                _xrdInfoLabel.Text = L.T("Processing...");
            }
            UpdateXrdUiState();
            UpdateStatus();
            if (_currentXrdScan == null || _xrdPreviewTimer == null) return;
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
            label.Margin = new Padding(0, 7, 10, 5);
            Theme.StyleLabel(label);
            return label;
        }

        private static TextBox MakeXrdTextBox(string text)
        {
            TextBox box = new TextBox();
            box.Text = text;
            Theme.StyleTextBox(box);
            return box;
        }

        private static void AddXrdRow(TableLayoutPanel table, string labelText, Control control, int row)
        {
            table.Controls.Add(MakeXrdLabel(labelText), 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 4);
            control.AccessibleName = L.T(labelText);
            table.Controls.Add(control, 1, row);
        }

        private static TableLayoutPanel CreateFieldTable(int rowCount)
        {
            TableLayoutPanel table = new TableLayoutPanel();
            table.ColumnCount = 2;
            table.RowCount = rowCount;
            table.AutoSize = true;
            table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            table.Padding = new Padding(0);
            table.BackColor = Theme.Surface;
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < rowCount; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            return table;
        }

        private static void AddSectionHeader(TableLayoutPanel table, string headerKey, int row)
        {
            Label header = Theme.CreateSectionHeader(headerKey);
            header.AutoSize = true;
            header.Anchor = AnchorStyles.Left;
            header.Margin = new Padding(0, 8, 0, 4);
            table.Controls.Add(header, 0, row);
            table.SetColumnSpan(header, 2);
        }

        private static CardPanel CreateSideCard(TableLayoutPanel table)
        {
            CardPanel card = new CardPanel();
            card.Padding = new Padding(14, 8, 14, 12);
            card.AutoSize = true;
            card.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            card.Dock = DockStyle.Fill;
            card.Margin = new Padding(0, 0, 0, 10);
            table.Dock = DockStyle.Top;
            table.Width = 120;
            card.Controls.Add(table);
            card.Resize += delegate
            {
                int width = card.ClientSize.Width - card.Padding.Horizontal;
                if (width > 80 && table.Width != width) table.Width = width;
            };
            return card;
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
                    "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|" +
                    "Bruker brml (*.brml)|*.brml|" +
                    "Bruker RAW (*.raw)|*.raw|" +
                    "PANalytical XRDML (*.xrdml)|*.xrdml|" +
                    "CSV / XY / XYE / RAS / TXT (*.csv;*.xy;*.xye;*.ras;*.txt)|*.csv;*.xy;*.xye;*.ras;*.txt|" +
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

        private async void OpenXrdFile(string path)
        {
            await OpenXrdFileAsync(path);
        }

        private async Task OpenXrdFileAsync(string path)
        {
            if (IsDisposed || string.IsNullOrEmpty(path)) return;
            long requestVersion = InvalidateXrdRequests();
            _xrdActiveOpenVersion = requestVersion;
            Cursor = Cursors.WaitCursor;
            UpdateXrdUiState();
            UpdateTitle();
            UpdateStatus();

            List<XrdScan> scans = null;
            Exception readError = null;
            try
            {
                scans = await Task.Run(() => XrdIO.ReadScans(path));
            }
            catch (Exception ex)
            {
                readError = ex;
            }

            if (IsDisposed || requestVersion != _xrdRequestVersion)
            {
                if (_xrdActiveOpenVersion == requestVersion)
                {
                    _xrdActiveOpenVersion = 0;
                    if (!IsDisposed) Cursor = Cursors.Default;
                }
                return;
            }
            _xrdActiveOpenVersion = 0;
            Cursor = Cursors.Default;
            if (readError != null)
            {
                // Keep the previously loaded data intact when opening the new
                // file fails; only report the error.
                MessageBox.Show(
                    this,
                    L.T("Failed to open XRD data:") + "\n" + readError.Message,
                    L.T("Open XRD data failed"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                UpdateXrdUiState();
                UpdateTitle();
                UpdateStatus();
                return;
            }
            if (scans == null)
            {
                MessageBox.Show(this, L.T("No data found."), L.T("Open XRD data failed"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                UpdateXrdUiState();
                UpdateTitle();
                UpdateStatus();
                return;
            }

            ClearXrdDataState();
            _xrdFilePath = path;
            _xrdLastDir = Path.GetDirectoryName(path);
            TrackRecentFile(path);
            _xrdScans.AddRange(scans);
            PopulateScanCombo();

            if (_xrdScans.Count > 0)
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
            try
            {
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
            }
            finally
            {
                _xrdUpdatingControls = false;
            }
        }

        private async void LoadXrdScanIntoPlot(int index)
        {
            if (IsDisposed || index < 0 || index >= _xrdScans.Count) return;
            long requestVersion = InvalidateXrdRequests();
            XrdScan scan = _xrdScans[index];
            _currentXrdScan = scan;
            _xrdResult = null;
            _xrdResultScan = null;
            _xrdHoverText = "";
            if (_curvePlot != null) _curvePlot.ClearData();
            if (_xrdInfoLabel != null)
            {
                _xrdInfoLabel.ForeColor = Theme.Text;
                _xrdInfoLabel.Text = L.T("Processing...");
            }
            UpdateXrdUiState();
            UpdateTitle();
            UpdateStatus();

            BaselineOptions options;
            string error;
            if (!TryReadOptions(out options, out error))
            {
                ShowXrdError(error, false);
                return;
            }
            bool processed = await QueueXrdProcess(requestVersion, scan, options, false);
            if (IsDisposed || requestVersion != _xrdRequestVersion || !ReferenceEquals(scan, _currentXrdScan)) return;
            if (processed && HasCurrentXrdResult() && _curvePlot != null)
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

        private Task<bool> ProcessCurrentXrd(bool showMessageBox)
        {
            if (IsDisposed || _currentXrdScan == null) return Task.FromResult(false);
            long requestVersion = ++_xrdRequestVersion;
            if (_xrdPreviewTimer != null) _xrdPreviewTimer.Stop();

            BaselineOptions options;
            string error;
            if (!TryReadOptions(out options, out error))
            {
                ShowXrdError(error, showMessageBox);
                return Task.FromResult(false);
            }
            return QueueXrdProcess(requestVersion, _currentXrdScan, options, showMessageBox);
        }

        private Task<bool> QueueXrdProcess(long requestVersion, XrdScan scan, BaselineOptions options, bool showMessageBox)
        {
            if (IsDisposed || requestVersion != _xrdRequestVersion || !ReferenceEquals(scan, _currentXrdScan))
            {
                return Task.FromResult(false);
            }
            if (_xrdPendingProcess != null) _xrdPendingProcess.Completion.TrySetResult(false);
            XrdProcessRequest request = new XrdProcessRequest(requestVersion, scan, options, showMessageBox);
            _xrdPendingProcess = request;
            if (_xrdProcessLoopTask == null || _xrdProcessLoopTask.IsCompleted)
            {
                _xrdProcessLoopTask = RunXrdProcessLoopAsync();
            }
            return request.Completion.Task;
        }

        private async Task RunXrdProcessLoopAsync()
        {
            try
            {
                while (!IsDisposed)
                {
                    XrdProcessRequest request = _xrdPendingProcess;
                    if (request == null) break;
                    _xrdPendingProcess = null;

                    BaselineResult result = null;
                    Exception error = null;
                    try
                    {
                        result = await Task.Run(() => XrdBaseline.Process(request.Scan.Y, request.Options));
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }

                    if (IsDisposed || request.Version != _xrdRequestVersion || !ReferenceEquals(request.Scan, _currentXrdScan))
                    {
                        request.Completion.TrySetResult(false);
                        continue;
                    }
                    if (error != null)
                    {
                        ShowXrdError(error.Message, request.ShowMessageBox);
                        request.Completion.TrySetResult(false);
                        continue;
                    }
                    if (result == null || !BaselineResultMatchesScan(request.Scan, result))
                    {
                        ShowXrdError(L.T("The processing result is not valid for the current scan."), request.ShowMessageBox);
                        request.Completion.TrySetResult(false);
                        continue;
                    }

                    _xrdResult = result;
                    _xrdResultScan = request.Scan;
                    if (_curvePlot != null)
                    {
                        try
                        {
                            _curvePlot.ShowBaseline = _showBaselineCheck.Checked;
                            _curvePlot.ShowSmoothed = _showSmoothedCheck.Checked;
                            _curvePlot.SetData(request.Scan.X, result);
                        }
                        catch (ArgumentException ex)
                        {
                            _xrdResult = null;
                            _xrdResultScan = null;
                            ShowXrdError(ex.Message, request.ShowMessageBox);
                            request.Completion.TrySetResult(false);
                            continue;
                        }
                    }
                    UpdateXrdInfo(result);
                    UpdateXrdUiState();
                    UpdateStatus();
                    request.Completion.TrySetResult(true);
                }
            }
            finally
            {
                _xrdProcessLoopTask = null;
                if (_xrdPendingProcess != null && !IsDisposed)
                {
                    _xrdProcessLoopTask = RunXrdProcessLoopAsync();
                }
            }
        }

        private long InvalidateXrdRequests()
        {
            _xrdRequestVersion++;
            if (_xrdPreviewTimer != null) _xrdPreviewTimer.Stop();
            if (_xrdPendingProcess != null)
            {
                _xrdPendingProcess.Completion.TrySetResult(false);
                _xrdPendingProcess = null;
            }
            return _xrdRequestVersion;
        }

        private void DisposeXrdResources()
        {
            InvalidateXrdRequests();
            if (_batchRefineCts != null)
            {
                try { _batchRefineCts.Cancel(); } catch { }
            }
            if (_xrdPreviewTimer != null)
            {
                _xrdPreviewTimer.Stop();
                _xrdPreviewTimer.Dispose();
                _xrdPreviewTimer = null;
            }
        }

        private static bool BaselineResultMatchesScan(XrdScan scan, BaselineResult result)
        {
            if (scan == null || result == null || scan.X == null) return false;
            int length = scan.X.Length;
            return length > 0 &&
                   result.Original != null && result.Original.Length == length &&
                   result.Baseline != null && result.Baseline.Length == length &&
                   result.Corrected != null && result.Corrected.Length == length &&
                   result.Smoothed != null && result.Smoothed.Length == length;
        }

        private bool HasCurrentXrdResult()
        {
            return _currentXrdScan != null &&
                   ReferenceEquals(_xrdResultScan, _currentXrdScan) &&
                   BaselineResultMatchesScan(_currentXrdScan, _xrdResult);
        }

        private void ShowXrdError(string message, bool showMessageBox)
        {
            if (IsDisposed || _xrdInfoLabel == null) return;
            _xrdInfoLabel.ForeColor = Theme.Error;
            _xrdInfoLabel.Text = message;
            UpdateXrdUiState();
            if (showMessageBox)
            {
                MessageBox.Show(this, message, L.T("XRD processing"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateXrdInfo(BaselineResult result)
        {
            if (IsDisposed || result == null || _currentXrdScan == null) return;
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

            _xrdInfoLabel.ForeColor = Theme.Text;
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
            bool hasData = HasCurrentXrdResult() && _curvePlot != null && _curvePlot.HasData;
            bool hasScan = _currentXrdScan != null;
            if (_xrdRefineItem != null) _xrdRefineItem.Enabled = hasData;
            if (_xrdRefineButton != null) _xrdRefineButton.Enabled = hasData;
            if (_xrdSaveRawItem != null) _xrdSaveRawItem.Enabled = hasData;
            if (_xrdSaveCorrectedItem != null) _xrdSaveCorrectedItem.Enabled = hasData;
            if (_xrdSavePlotItem != null) _xrdSavePlotItem.Enabled = hasData;
            if (_xrdSavePlotEmfItem != null) _xrdSavePlotEmfItem.Enabled = hasData;
            if (_xrdResetViewItem != null) _xrdResetViewItem.Enabled = hasData;
            if (_xrdSaveRawButton != null) _xrdSaveRawButton.Enabled = hasData;
            if (_xrdSaveCorrectedButton != null) _xrdSaveCorrectedButton.Enabled = hasData;
            if (_xrdSavePlotButton != null) _xrdSavePlotButton.Enabled = hasData;
            if (_processButton != null) _processButton.Enabled = hasScan;
            if (_scanCombo != null) _scanCombo.Enabled = _xrdScans.Count > 0;
        }

        private void CloseXrd()
        {
            InvalidateXrdRequests();
            ClearXrdDataState();
        }

        private void ClearXrdDataState()
        {
            _xrdActiveOpenVersion = 0;
            if (!IsDisposed) Cursor = Cursors.Default;
            _xrdScans.Clear();
            _xrdKa2OriginalScans.Clear();
            _currentXrdScan = null;
            _xrdResult = null;
            _xrdResultScan = null;
            _xrdFilePath = null;
            _xrdHoverText = "";
            _xrdUpdatingControls = true;
            try
            {
                if (_scanCombo != null) _scanCombo.Items.Clear();
            }
            finally
            {
                _xrdUpdatingControls = false;
            }
            if (_curvePlot != null) _curvePlot.ClearData();
            if (_xrdInfoLabel != null)
            {
                _xrdInfoLabel.ForeColor = Theme.Text;
                _xrdInfoLabel.Text = L.T("No XRD data loaded.");
            }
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
            string method = HasCurrentXrdResult() ? "  |  " + _xrdResult.Method : "";
            string smoothing = "";
            if (HasCurrentXrdResult() && _xrdResult.SmoothingApplied)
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
            XrdScan scan = _currentXrdScan;
            BaselineResult result = _xrdResult;
            if (scan == null)
            {
                MessageBox.Show(this, L.T("No XRD data loaded."), L.T("Save CSV"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (corrected && (!ReferenceEquals(_xrdResultScan, scan) || !BaselineResultMatchesScan(scan, result)))
            {
                MessageBox.Show(this, L.T("Please process the current scan first."), L.T("Save CSV"),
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
                    if (!ReferenceEquals(scan, _currentXrdScan))
                    {
                        throw new InvalidOperationException(L.T("The current scan changed while saving."));
                    }
                    if (corrected)
                    {
                        if (!BaselineResultMatchesScan(scan, result) || !ReferenceEquals(result, _xrdResult))
                        {
                            throw new InvalidOperationException(L.T("The processing result is not valid for the current scan."));
                        }
                        XrdIO.WriteCorrectedCsv(dialog.FileName, scan.X, result);
                    }
                    else
                    {
                        XrdScan rawScan;
                        if (!_xrdKa2OriginalScans.TryGetValue(scan, out rawScan)) rawScan = scan;
                        XrdIO.WriteTwoColumnCsv(dialog.FileName, rawScan.X, rawScan.Y);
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
            XrdScan scan = _currentXrdScan;
            BaselineResult result = _xrdResult;
            if (scan == null || !ReferenceEquals(_xrdResultScan, scan) ||
                !BaselineResultMatchesScan(scan, result) || _curvePlot == null || !_curvePlot.HasData)
            {
                MessageBox.Show(this, L.T("Please process the current scan first."), L.T("Save Plot"),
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
                    if (!ReferenceEquals(scan, _currentXrdScan) || !ReferenceEquals(result, _xrdResult) ||
                        !HasCurrentXrdResult())
                    {
                        throw new InvalidOperationException(L.T("The current scan or processing result changed while saving."));
                    }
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

        private void SaveXrdPlotEmf()
{
    XrdScan scan = _currentXrdScan;
    BaselineResult result = _xrdResult;
    if (scan == null || !ReferenceEquals(_xrdResultScan, scan) ||
        !BaselineResultMatchesScan(scan, result) || _curvePlot == null || !_curvePlot.HasData)
    {
        MessageBox.Show(this, L.T("Please process the current scan first."), L.T("Save Plot"),
            MessageBoxButtons.OK, MessageBoxIcon.Information);
        return;
    }
    using (SaveFileDialog dialog = new SaveFileDialog())
    {
        dialog.Title = L.T("Save Plot EMF (vector)");
        dialog.Filter = L.T("Enhanced Metafile (*.emf)|*.emf");
        dialog.FileName = GetCurrentBaseName() + "_baseline_corrected.emf";
        dialog.OverwritePrompt = true;
        SetSaveInitialDirectory(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (!ReferenceEquals(scan, _currentXrdScan) || !ReferenceEquals(result, _xrdResult) ||
                !HasCurrentXrdResult())
            {
                throw new InvalidOperationException(L.T("The current scan or processing result changed while saving."));
            }
            _curvePlot.SavePlotEmf(dialog.FileName, 1400, 900);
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
private async void OverlayXrdReference()
{
    if (_curvePlot == null)
    {
        return;
    }
    using (OpenFileDialog dialog = new OpenFileDialog())
    {
        dialog.Title = L.T("Open Reference XRD Data");
        dialog.Filter = L.T(
            "XRD data|*.brml;*.raw;*.xrdml;*.csv;*.xy;*.xye;*.ras;*.txt|" +
            "All files (*.*)|*.*");
        if (!string.IsNullOrEmpty(_xrdLastDir))
        {
            dialog.InitialDirectory = _xrdLastDir;
        }
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        long requestVersion = _xrdRequestVersion;
        try
        {
            List<XrdScan> scans = await System.Threading.Tasks.Task.Run(() => XrdIO.ReadScans(dialog.FileName));
            if (IsDisposed || requestVersion != _xrdRequestVersion) return;
            if (scans == null || scans.Count == 0)
            {
                MessageBox.Show(this, L.T("No data found."), L.T("Overlay Reference"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            XrdScan scan = scans[0];
            _curvePlot.SetOverlay(scan.X, scan.Y, Path.GetFileNameWithoutExtension(dialog.FileName));
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            MessageBox.Show(this, ex.Message, L.T("Overlay Reference"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
private async void BatchRefineXrd()
{
    if (_batchRefineRunning || IsDisposed) return;
    _batchRefineRunning = true;
    _batchRefineCloseRequested = false;
    CancellationTokenSource cts = null;
    try
    {
        using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
        {
            folderDialog.Description = L.T("Select folder containing XRD files");
            if (folderDialog.ShowDialog(this) != DialogResult.OK) return;
            string inputDir = folderDialog.SelectedPath;

            using (OpenFileDialog cifDialog = new OpenFileDialog())
            {
                cifDialog.Title = L.T("Select CIF structure");
                cifDialog.Filter = L.T("CIF (*.cif)|*.cif|All files (*.*)|*.*");
                if (cifDialog.ShowDialog(this) != DialogResult.OK) return;
                string cifPath = cifDialog.FileName;

                using (SaveFileDialog outDialog = new SaveFileDialog())
                {
                    outDialog.Title = L.T("Save batch refinement summary");
                    outDialog.Filter = L.T("CSV (*.csv)|*.csv");
                    outDialog.FileName = "batch_refinement.csv";
                    outDialog.OverwritePrompt = true;
                    if (outDialog.ShowDialog(this) != DialogResult.OK) return;
                    string outPath = outDialog.FileName;

                    cts = new CancellationTokenSource();
                    _batchRefineCts = cts;
                    UseWaitCursor = true;
                    _batchRefineTask = RunBatchRefineAsync(inputDir, cifPath, outPath, cts.Token);
                    await _batchRefineTask;
                    if (!IsDisposed && !_batchRefineCloseRequested)
                    {
                        MessageBox.Show(this, L.F("Saved:\n{0}", outPath), L.T("Batch Refine"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
        }
    }
    catch (OperationCanceledException)
    {
        if (!IsDisposed && !_batchRefineCloseRequested)
        {
            MessageBox.Show(this, L.T("Batch refinement cancelled."), L.T("Batch Refine"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
    catch (Exception ex)
    {
        if (!IsDisposed && !_batchRefineCloseRequested)
        {
            MessageBox.Show(this, ex.Message, L.T("Batch Refine"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
    finally
    {
        if (!IsDisposed) UseWaitCursor = false;
        _batchRefineTask = null;
        _batchRefineCts = null;
        _batchRefineRunning = false;
        if (cts != null) cts.Dispose();
    }
}

private static Task RunBatchRefineAsync(string inputDir, string cifPath, string outPath, CancellationToken token)
{
    return Task.Run(() =>
    {
        token.ThrowIfCancellationRequested();
        CrystalPhase phase = CifReader.Load(cifPath);
        List<string> files = XrdIO.FindInputFiles(inputDir, true);
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("file,points,Rwp,Rp,Rexp,Chi2,GoF,a,b,c,alpha,beta,gamma,volume,status");
        foreach (string file in files)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                List<XrdScan> scans = XrdIO.ReadScans(file);
                token.ThrowIfCancellationRequested();
                if (scans == null || scans.Count == 0) continue;
                XrdScan scan = scans[0];
                RefineOptions opts = new RefineOptions();
                string wl;
                if (scan.Metadata.TryGetValue("kalpha1_angstrom", out wl) && wl.Length > 0)
                {
                    double w;
                    if (double.TryParse(wl, NumberStyles.Float, CultureInfo.InvariantCulture, out w) && w > 0)
                        opts.Wavelength = w;
                }
                RefineResult res = XrdRefiner.Refine(phase, scan.X, scan.Y, opts, token);
                token.ThrowIfCancellationRequested();
                sb.AppendLine(
                    QuoteCsv(Path.GetFileName(file)) + "," +
                    res.Points.ToString(CultureInfo.InvariantCulture) + "," +
                    res.Rwp.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Rp.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Rexp.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Chi2.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Gof.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.A.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.B.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.C.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Alpha.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Beta.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Gamma.ToString("R", CultureInfo.InvariantCulture) + "," +
                    res.Volume.ToString("R", CultureInfo.InvariantCulture) + "," +
                    "\"" + res.Message.Replace("\"", "\"\"") + "\"");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                sb.AppendLine(QuoteCsv(Path.GetFileName(file)) + ",,,,,,,,,," + ",,,,\"" + ex.Message.Replace("\"", "\"\"") + "\"");
            }
        }
        token.ThrowIfCancellationRequested();
        AtomicFileUtility.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(true));
    }, token);
}

private static string QuoteCsv(string value)
{
    if (value == null) return "";
    if (value.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) < 0) return value;
    return "\"" + value.Replace("\"", "\"\"") + "\"";
}

private async void OnMainFormClosing(object sender, FormClosingEventArgs e)
{
    if (_batchRefineRunning && _batchRefineTask != null && !_batchRefineTask.IsCompleted)
    {
        e.Cancel = true;
        if (_batchRefineCloseRequested) return;
        _batchRefineCloseRequested = true;
        if (_batchRefineCts != null)
        {
            try { _batchRefineCts.Cancel(); } catch { }
        }
        Task task = _batchRefineTask;
        try
        {
            await task;
        }
        catch
        {
            // The batch owner reports errors unless the form is closing.
        }
        if (!IsDisposed)
        {
            _batchRefineCloseRequested = false;
            Close();
        }
        return;
    }
    InvalidateXrdRequests();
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

        private void ShowRefineDialog()
        {
            if (_currentXrdScan == null)
            {
                MessageBox.Show(this, L.T("Please open XRD data first."), L.T("XRD Refinement"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            RefineInputData input = new RefineInputData();
            XrdScan scan = _currentXrdScan;
            input.X = scan.X;
            input.RawY = scan.Y;
            if (HasCurrentXrdResult())
            {
                BaselineResult result = _xrdResult;
                input.CorrectedY = result.Corrected;
                input.SmoothedY = result.Smoothed;
                input.HasCorrected = true;
                input.HasSmoothed = result.SmoothingApplied;
            }
            string wavelength = GetMeta("kalpha1_angstrom");
            if (wavelength.Length == 0) wavelength = GetMeta("wavelength_angstrom");
            input.WavelengthText = wavelength;
            input.Wavelength2Text = GetMeta("kalpha2_angstrom");
            input.Ka2RatioText = GetMeta("kalpha2_kalpha1_ratio");
            input.Ka2Stripped = IsKa2Stripped(scan);
            if (!string.IsNullOrEmpty(_xrdFilePath))
            {
                input.SuggestedDirectory = Path.GetDirectoryName(_xrdFilePath);
                string candidate = Path.ChangeExtension(_xrdFilePath, ".cif");
                if (!File.Exists(candidate))
                {
                    string folder = Path.GetDirectoryName(_xrdFilePath);
                    if (!string.IsNullOrEmpty(folder))
                    {
                        string sibling = Path.Combine(
                            Path.Combine(folder, ".."),
                            Path.Combine("cif", Path.GetFileNameWithoutExtension(_xrdFilePath) + ".cif"));
                        if (File.Exists(sibling)) candidate = Path.GetFullPath(sibling);
                    }
                }
                if (File.Exists(candidate)) input.SuggestedCifPath = candidate;
            }
            using (XrdRefineForm form = new XrdRefineForm(input))
            {
                form.ShowDialog(this);
            }
        }

        private void SaveXrdProject()
        {
            BaselineOptions options;
            string error;
            if (!TryReadOptions(out options, out error))
            {
                ShowXrdError(error, true);
                return;
            }
            SyncSettingsFromUi();
            XrdProject.Save(this, _xrdFilePath, _settings);
        }

        private async void OpenXrdProject()
        {
            XrdProjectData project = XrdProject.LoadProject(this);
            if (project == null || IsDisposed) return;
            string path = project.DataFilePath;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                MessageBox.Show(this, L.T("Project data file does not exist.") + "\n" + path,
                    L.T("Open project"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> recentFiles = _settings == null
                ? new List<string>()
                : new List<string>(_settings.RecentFiles ?? new List<string>());
            int maxRecent = _settings == null ? 10 : _settings.MaxRecent;
            string language = _settings == null ? "zh" : _settings.Language;

            await OpenXrdFileAsync(path);
            if (IsDisposed || !string.Equals(_xrdFilePath, path, StringComparison.OrdinalIgnoreCase)) return;
            if (project.Settings != null) _settings = project.Settings;
            if (_settings != null)
            {
                _settings.RecentFiles = recentFiles;
                _settings.MaxRecent = maxRecent;
                _settings.Language = language;
            }
            ApplySettingsToUi();
            if (_currentXrdScan != null) await ProcessCurrentXrd(false);
            if (_settings != null) _settings.AddRecent(path);
            RebuildRecentFilesMenu();
        }

        private void RebuildRecentFilesMenu()
        {
            if (_recentFilesMenu == null) return;
            _recentFilesMenu.DropDownItems.Clear();
            if (_settings == null || _settings.RecentFiles.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("(none)");
                empty.Enabled = false;
                _recentFilesMenu.DropDownItems.Add(empty);
                return;
            }
            foreach (string path in _settings.RecentFiles)
            {
                if (!File.Exists(path)) continue;
                ToolStripMenuItem item = new ToolStripMenuItem(Path.GetFileName(path));
                item.Tag = path;
                item.Click += delegate { OpenXrdFile(path); };
                _recentFilesMenu.DropDownItems.Add(item);
            }
            if (_recentFilesMenu.DropDownItems.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem("(none)");
                empty.Enabled = false;
                _recentFilesMenu.DropDownItems.Add(empty);
            }
        }

        private void TrackRecentFile(string path)
        {
            if (_settings == null) return;
            _settings.AddRecent(path);
            RebuildRecentFilesMenu();
        }

        private void ApplySettingsToUi()
        {
            if (_settings == null) return;
            bool wasUpdating = _xrdUpdatingControls;
            _xrdUpdatingControls = true;
            try
            {
                if (_methodCombo != null)
                {
                    int idx = FindComboIndexIgnoreCase(_methodCombo, _settings.Method);
                    if (idx >= 0) _methodCombo.SelectedIndex = idx;
                }
                if (_lambdaBox != null) _lambdaBox.Text = _settings.Lambda.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                if (_maxIterBox != null) _maxIterBox.Text = _settings.MaxIter.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (_tolBox != null) _tolBox.Text = _settings.Tol.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
                if (_polyOrderBox != null) _polyOrderBox.Text = _settings.PolyOrder.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (_smoothCheck != null) _smoothCheck.Checked = _settings.Smooth;
                if (_smoothWindowBox != null) _smoothWindowBox.Text = _settings.SmoothWindow.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (_smoothOrderBox != null) _smoothOrderBox.Text = _settings.SmoothOrder.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (_diffOrderCombo != null)
                {
                    int idx = _diffOrderCombo.Items.IndexOf(_settings.DiffOrder.ToString());
                    if (idx >= 0) _diffOrderCombo.SelectedIndex = idx;
                }
            }
            finally
            {
                _xrdUpdatingControls = wasUpdating;
            }
        }

        private static int FindComboIndexIgnoreCase(ComboBox combo, string value)
        {
            if (combo == null || value == null) return -1;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                string item = combo.Items[i] as string;
                if (item != null && string.Equals(item, value, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return -1;
        }

        private void SyncSettingsFromUi()
        {
            if (_settings == null) return;
            try
            {
                if (_methodCombo != null && _methodCombo.SelectedItem != null) _settings.Method = _methodCombo.SelectedItem.ToString();
                double v;
                if (_lambdaBox != null && double.TryParse(_lambdaBox.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) _settings.Lambda = v;
                int iv;
                if (_maxIterBox != null && int.TryParse(_maxIterBox.Text, out iv)) _settings.MaxIter = iv;
                if (_tolBox != null && double.TryParse(_tolBox.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v)) _settings.Tol = v;
                if (_polyOrderBox != null && int.TryParse(_polyOrderBox.Text, out iv)) _settings.PolyOrder = iv;
                if (_smoothCheck != null) _settings.Smooth = _smoothCheck.Checked;
                if (_smoothCheck == null || _smoothCheck.Checked)
                {
                    if (_smoothWindowBox != null && int.TryParse(_smoothWindowBox.Text, out iv)) _settings.SmoothWindow = iv;
                    if (_smoothOrderBox != null && int.TryParse(_smoothOrderBox.Text, out iv)) _settings.SmoothOrder = iv;
                }
                if (_diffOrderCombo != null && _diffOrderCombo.SelectedItem != null)
                {
                    int d;
                    if (int.TryParse(_diffOrderCombo.SelectedItem.ToString(), out d)) _settings.DiffOrder = d;
                }
            }
            catch { }
        }

        private void ShowCrystallinity()
        {
            XrdScan scan = _currentXrdScan;
            if (!HasCurrentXrdResult() || scan == null)
            {
                MessageBox.Show(this, L.T("Open and process XRD data first."), L.T("Crystallinity Analysis"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            BaselineResult result = _xrdResult;
            if (!BaselineResultMatchesScan(scan, result))
            {
                MessageBox.Show(this, L.T("Please process the current scan first."), L.T("Crystallinity Analysis"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string report;
            try
            {
                report = XrdCrystallinity.BuildReport(scan.X, result.Corrected, 0.05);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, L.T("Crystallinity analysis failed:") + "\n" + ex.Message,
                    L.T("Crystallinity Analysis"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            using (Form dlg = new Form())
            {
                dlg.Text = L.T("Crystallinity analysis");
                dlg.ClientSize = new System.Drawing.Size(580, 420);
                dlg.MinimumSize = new System.Drawing.Size(460, 320);
                dlg.StartPosition = FormStartPosition.CenterParent;
                Theme.ApplyForm(dlg);
                dlg.Padding = new Padding(12);
                TextBox box = new TextBox();
                box.Multiline = true;
                box.ReadOnly = true;
                box.ScrollBars = ScrollBars.Vertical;
                box.Dock = DockStyle.Fill;
                box.WordWrap = false;
                box.Text = report;
                Theme.StyleReadOnlyTextBox(box, true);
                dlg.Controls.Add(box);
                dlg.ShowDialog(this);
            }
        }

        private const string Ka2StrippedKey = "ka2_stripped";
        private const string Ka2Lambda2OriginalKey = "kalpha2_angstrom_before_stripping";
        private const string Ka2RatioOriginalKey = "kalpha2_kalpha1_ratio_before_stripping";

        private void StripKa2()
        {
            XrdScan originalScan = _currentXrdScan;
            if (originalScan == null)
            {
                MessageBox.Show(this, L.T("Open XRD data first."), L.T("Kα2 Stripping"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (IsKa2Stripped(originalScan))
            {
                MessageBox.Show(this, L.T("Kα2 stripping has already been applied to this scan."), L.T("Kα2 Stripping"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            double lambda1;
            double lambda2;
            double ratio;
            if (!TryReadKa2Metadata(originalScan, out lambda1, out lambda2, out ratio))
            {
                string lambda1Text = GetScanMetadata(originalScan, "kalpha1_angstrom");
                string lambda2Text = GetScanMetadata(originalScan, "kalpha2_angstrom");
                string ratioText = GetScanMetadata(originalScan, "kalpha2_kalpha1_ratio");
                if (!PromptKa2Parameters(lambda1Text, lambda2Text, ratioText, out lambda1, out lambda2, out ratio)) return;
            }

            int scanIndex = _scanCombo != null ? _scanCombo.SelectedIndex : _xrdScans.IndexOf(originalScan);
            if (scanIndex < 0 || scanIndex >= _xrdScans.Count || !ReferenceEquals(_xrdScans[scanIndex], originalScan))
            {
                MessageBox.Show(this, L.T("The current scan changed before Kα2 stripping."), L.T("Kα2 Stripping"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                XrdScan strippedScan = CloneXrdScan(originalScan);
                double[] strippedX;
                double[] strippedY;
                XrdKa2Strip.Strip(strippedScan.X, strippedScan.Y, lambda1, lambda2, ratio, out strippedX, out strippedY);
                strippedScan.X = strippedX;
                strippedScan.Y = strippedY;
                strippedScan.Metadata[Ka2StrippedKey] = "1";
                strippedScan.Metadata[Ka2Lambda2OriginalKey] = lambda2.ToString("G17", CultureInfo.InvariantCulture);
                strippedScan.Metadata[Ka2RatioOriginalKey] = ratio.ToString("G17", CultureInfo.InvariantCulture);
                strippedScan.Metadata.Remove("kalpha2_angstrom");
                strippedScan.Metadata.Remove("kalpha2_kalpha1_ratio");

                _xrdKa2OriginalScans[strippedScan] = originalScan;
                _xrdScans[scanIndex] = strippedScan;
                _currentXrdScan = strippedScan;
                LoadXrdScanIntoPlot(scanIndex);
                MessageBox.Show(this, L.T("Kα2 stripping applied."), L.T("Kα2 Stripping"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, L.T("Kα2 Stripping"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, L.T("Kα2 Stripping"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static string GetScanMetadata(XrdScan scan, string key)
        {
            string value;
            if (scan == null || scan.Metadata == null || !scan.Metadata.TryGetValue(key, out value)) return "";
            return value ?? "";
        }

        private static bool IsKa2Stripped(XrdScan scan)
        {
            string value = GetScanMetadata(scan, Ka2StrippedKey).Trim();
            if (value.Length == 0) return false;
            bool flag;
            if (bool.TryParse(value, out flag)) return flag;
            double number;
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return number != 0.0;
            return !value.Equals("no", StringComparison.OrdinalIgnoreCase) &&
                   !value.Equals("off", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool TryReadKa2Metadata(XrdScan scan, out double lambda1, out double lambda2, out double ratio)
        {
            return XrdKa2Strip.TryReadMetadata(scan, out lambda1, out lambda2, out ratio);
        }

        private bool PromptKa2Parameters(string lambda1Text, string lambda2Text, string ratioText,
            out double lambda1, out double lambda2, out double ratio)
        {
            lambda1 = 0.0;
            lambda2 = 0.0;
            ratio = 0.0;
            while (!IsDisposed)
            {
                using (Form dialog = new Form())
                {
                    dialog.Text = L.T("Kα2 Stripping");
                    dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                    dialog.StartPosition = FormStartPosition.CenterParent;
                    dialog.ShowInTaskbar = false;
                    dialog.MaximizeBox = false;
                    dialog.MinimizeBox = false;
                    dialog.AutoSize = true;
                    dialog.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    Theme.ApplyForm(dialog);
                    dialog.Padding = new Padding(16);

                    TableLayoutPanel table = new TableLayoutPanel();
                    table.AutoSize = true;
                    table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                    table.BackColor = Theme.Background;
                    table.ColumnCount = 2;
                    table.RowCount = 5;
                    table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                    table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                    for (int i = 0; i < table.RowCount; i++) table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

                    Label prompt = new Label();
                    L.Bind(prompt, "Please confirm the Kα1 wavelength, Kα2 wavelength and Kα2/Kα1 ratio.");
                    prompt.AutoSize = true;
                    prompt.Margin = new Padding(0, 0, 0, 12);
                    Theme.StyleLabel(prompt);
                    prompt.ForeColor = Theme.MutedText;
                    table.Controls.Add(prompt, 0, 0);
                    table.SetColumnSpan(prompt, 2);

                    TextBox lambda1Box = MakeXrdTextBox(lambda1Text ?? "");
                    TextBox lambda2Box = MakeXrdTextBox(lambda2Text ?? "");
                    TextBox ratioBox = MakeXrdTextBox(ratioText ?? "");
                    lambda1Box.Width = 180;
                    lambda2Box.Width = 180;
                    ratioBox.Width = 180;
                    table.Controls.Add(MakeXrdLabel("Wavelength (Å)"), 0, 1);
                    table.Controls.Add(lambda1Box, 1, 1);
                    table.Controls.Add(MakeXrdLabel("Kα2 wavelength (Å)"), 0, 2);
                    table.Controls.Add(lambda2Box, 1, 2);
                    table.Controls.Add(MakeXrdLabel("Kα2 ratio I2/I1"), 0, 3);
                    table.Controls.Add(ratioBox, 1, 3);

                    FlowLayoutPanel buttons = new FlowLayoutPanel();
                    buttons.AutoSize = true;
                    buttons.FlowDirection = FlowDirection.RightToLeft;
                    buttons.WrapContents = false;
                    buttons.BackColor = Theme.Background;
                    buttons.Margin = new Padding(0, 12, 0, 0);
                    ThemeButton okButton = new ThemeButton();
                    L.Bind(okButton, "OK");
                    okButton.Primary = true;
                    okButton.DialogResult = DialogResult.OK;
                    okButton.AutoSize = true;
                    okButton.MinimumSize = new Size(88, 32);
                    okButton.Margin = new Padding(8, 0, 0, 0);
                    ThemeButton cancelButton = new ThemeButton();
                    L.Bind(cancelButton, "Cancel");
                    cancelButton.DialogResult = DialogResult.Cancel;
                    cancelButton.AutoSize = true;
                    cancelButton.MinimumSize = new Size(88, 32);
                    cancelButton.Margin = new Padding(0);
                    buttons.Controls.Add(okButton);
                    buttons.Controls.Add(cancelButton);
                    table.Controls.Add(buttons, 0, 4);
                    table.SetColumnSpan(buttons, 2);

                    dialog.Controls.Add(table);
                    dialog.AcceptButton = okButton;
                    dialog.CancelButton = cancelButton;
                    if (dialog.ShowDialog(this) != DialogResult.OK) return false;
                    try
                    {
                        lambda1 = ParseBoxDouble(lambda1Box, L.T("Wavelength (Å)"));
                        lambda2 = ParseBoxDouble(lambda2Box, L.T("Kα2 wavelength (Å)"));
                        ratio = ParseBoxDouble(ratioBox, L.T("Kα2 ratio I2/I1"));
                        if (lambda1 <= 0.0) throw new ArgumentException(L.T("Wavelength must be a positive number."));
                        if (lambda2 <= lambda1) throw new ArgumentException(L.T("Kα2 wavelength must be larger than Kα1 wavelength."));
                        if (ratio <= 0.0 || ratio > 1.0) throw new ArgumentException(L.T("Kα2 ratio must be between 0 and 1."));
                        return true;
                    }
                    catch (ArgumentException ex)
                    {
                        MessageBox.Show(this, ex.Message, L.T("Kα2 Stripping"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            return false;
        }

        private static XrdScan CloneXrdScan(XrdScan scan)
        {
            XrdScan clone = new XrdScan();
            clone.Label = scan.Label;
            clone.SourceFile = scan.SourceFile;
            clone.X = scan.X == null ? null : (double[])scan.X.Clone();
            clone.Y = scan.Y == null ? null : (double[])scan.Y.Clone();
            if (scan.Metadata != null)
            {
                foreach (KeyValuePair<string, string> pair in scan.Metadata) clone.Metadata[pair.Key] = pair.Value;
            }
            return clone;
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
