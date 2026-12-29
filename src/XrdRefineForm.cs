using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Xplore
{
    internal sealed class RefineInputData
    {
        public double[] X;
        public double[] RawY;
        public double[] CorrectedY;
        public double[] SmoothedY;
        public bool HasCorrected;
        public bool HasSmoothed;
        public bool Ka2Stripped;
        public string WavelengthText = "";
        public string Wavelength2Text = "";
        public string Ka2RatioText = "";
        public string SuggestedDirectory = "";
        public string SuggestedCifPath = "";
    }

    internal sealed class XrdRefineForm : Form
    {
        private readonly RefineInputData _input;
        private CrystalPhase _phase;
        private CrystalPhase _resultPhase;
        private RefineResult _result;
        private string _loadedCifPath = "";
        private string _resultCifPath = "";
        private string _lastDirectory = "";
        private bool _isRefining;
        private bool _isClosing;
        private bool _closeRequested;
        private double _doubletWavelength;
        private bool _doubletWasCu;
        private Task _refineTask;
        private Panel _sidePanel;

        private TextBox _cifBox;
        private Label _phaseInfoLabel;
        private ComboBox _sourceCombo;
        private readonly List<string> _sourceKeys = new List<string>();
        private TextBox _wavelengthBox;
        private CheckBox _doubletCheck;
        private TextBox _wavelength2Box;
        private TextBox _ka2RatioBox;
        private TextBox _minBox;
        private TextBox _maxBox;
        private TextBox _bgOrderBox;
        private ComboBox _systemCombo;
        private CheckBox _refineCellCheck;
        private CheckBox _refineZeroCheck;
        private CheckBox _refineProfileCheck;
        private CheckBox _refineBackgroundCheck;
        private CheckBox _refineScaleCheck;
        private CheckBox _refineBisoCheck;
        private CheckBox _refineCoordinatesCheck;
        private CheckBox _refineOccupancyCheck;
        private CheckBox _refineAnisoCheck;
        private CheckBox _anomalousCheck;
        private CheckBox _poCheck;
        private CheckBox _refinePoCheck;
        private TextBox _poAxisBox;
        private TextBox _poRBox;
        private CheckBox _useResolutionCheck;
        private TextBox _resolutionBox;
        private ThemeButton _resolutionBrowseButton;
        private TextBox _zeroBox;
        private TextBox _uBox;
        private TextBox _vBox;
        private TextBox _wBox;
        private TextBox _xBox;
        private TextBox _yBox;
        private ComboBox _weightCombo;
        private TextBox _maxIterBox;
        private ThemeButton _refineButton;
        private ThemeButton _cancelButton;
        private System.Threading.CancellationTokenSource _cts;

        private TabControl _tabs;
        private XrdRefinePlotPanel _plot;
        private Label _hoverLabel;
        private DataGridView _peaksGrid;
        private TextBox _reportBox;
private ThemeButton _exportPatternButton;
private ThemeButton _crystalliteButton;
private ThemeButton _exportPeaksButton;
private ThemeButton _exportReportButton;
private ThemeButton _savePngButton;

        public XrdRefineForm(RefineInputData input)
        {
            _input = input ?? new RefineInputData();
            L.Bind(this, "XRD Refinement (Rietveld)");
            ClientSize = new Size(1220, 800);
            MinimumSize = new Size(980, 640);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Theme.ApplyForm(this);
            BuildUi();
            PopulateDefaults();
        }

        private void BuildUi()
        {
            Panel side = new Panel();
            _sidePanel = side;
            side.Dock = DockStyle.Left;
            side.Width = 372;
            side.Padding = new Padding(12, 10, 12, 12);
            side.AutoScroll = true;
            side.BackColor = Theme.SurfaceAlt;

            TableLayoutPanel table = new TableLayoutPanel();
            table.ColumnCount = 2;
            table.RowCount = 42;
            table.AutoSize = true;
            table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            table.Dock = DockStyle.Top;
            table.BackColor = Theme.Surface;
            table.Padding = new Padding(0);
            table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 42; i++)
            {
                table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            }

            int row = 0;
            AddSection(table, "Structure", ref row);
            _cifBox = MakeTextBox("");
            _cifBox.Dock = DockStyle.Fill;
            _cifBox.Margin = new Padding(0, 3, 4, 3);
            ThemeButton browseButton = new ThemeButton();
            L.Bind(browseButton, "Browse...");
            browseButton.AutoSize = true;
            browseButton.MinimumSize = new Size(84, 30);
            browseButton.Anchor = AnchorStyles.Left;
            browseButton.Margin = new Padding(0, 2, 0, 2);
            TableLayoutPanel cifRow = new TableLayoutPanel();
            cifRow.ColumnCount = 2;
            cifRow.RowCount = 1;
            cifRow.AutoSize = true;
            cifRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            cifRow.Dock = DockStyle.Fill;
            cifRow.Margin = new Padding(0);
            cifRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            cifRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cifRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            cifRow.Controls.Add(_cifBox, 0, 0);
            cifRow.Controls.Add(browseButton, 1, 0);
            AddRow(table, "CIF file", cifRow, row++);

            _phaseInfoLabel = new Label();
            _phaseInfoLabel.AutoSize = false;
            _phaseInfoLabel.Height = 112;
            _phaseInfoLabel.Dock = DockStyle.Fill;
            _phaseInfoLabel.BorderStyle = BorderStyle.None;
            _phaseInfoLabel.BackColor = Theme.SurfaceAlt;
            _phaseInfoLabel.ForeColor = Theme.Text;
            _phaseInfoLabel.TextAlign = ContentAlignment.TopLeft;
            _phaseInfoLabel.Padding = new Padding(8, 6, 8, 6);
            _phaseInfoLabel.Margin = new Padding(0, 3, 0, 6);
            table.Controls.Add(_phaseInfoLabel, 0, row);
            table.SetColumnSpan(_phaseInfoLabel, 2);
            row++;

            AddSection(table, "Measurement", ref row);
            _sourceCombo = new ComboBox();
            _sourceCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_sourceCombo);
            AddRow(table, "Observed data", _sourceCombo, row++);

            _wavelengthBox = MakeTextBox("1.54056");
            AddRow(table, "Wavelength (Å)", _wavelengthBox, row++);

            _doubletCheck = new CheckBox();
            L.Bind(_doubletCheck, "Cu Kα1 + Kα2 doublet");
            Theme.StyleCheckBox(_doubletCheck);
            _doubletCheck.AutoSize = true;
            _doubletCheck.Margin = new Padding(0, 7, 0, 2);
            table.Controls.Add(_doubletCheck, 0, row);
            table.SetColumnSpan(_doubletCheck, 2);
            row++;

            _wavelength2Box = MakeTextBox("1.54439");
            AddRow(table, "Kα2 wavelength (Å)", _wavelength2Box, row++);
            _ka2RatioBox = MakeTextBox("0.5");
            AddRow(table, "Kα2 ratio I2/I1", _ka2RatioBox, row++);

            _minBox = MakeTextBox("10");
            AddRow(table, "2θ min (deg)", _minBox, row++);
            _maxBox = MakeTextBox("90");
            AddRow(table, "2θ max (deg)", _maxBox, row++);

            _bgOrderBox = MakeTextBox("3");
            AddRow(table, "Background order", _bgOrderBox, row++);

            _systemCombo = new ComboBox();
            _systemCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_systemCombo);
            AddRow(table, "Crystal system", _systemCombo, row++);

            AddSection(table, "Refinement", ref row);
            _refineCellCheck = MakeCheckBox("Refine lattice parameters", true);
            AddCheckRow(table, _refineCellCheck, row++);
            _refineZeroCheck = MakeCheckBox("Refine zero shift", true);
            AddCheckRow(table, _refineZeroCheck, row++);
            _refineProfileCheck = MakeCheckBox("Refine profile parameters", true);
            AddCheckRow(table, _refineProfileCheck, row++);
            _refineBackgroundCheck = MakeCheckBox("Refine background", true);
            AddCheckRow(table, _refineBackgroundCheck, row++);
            _refineScaleCheck = MakeCheckBox("Refine scale factor", true);
            AddCheckRow(table, _refineScaleCheck, row++);
            _refineBisoCheck = MakeCheckBox("Refine Biso per site", false);
            AddCheckRow(table, _refineBisoCheck, row++);
            _refineCoordinatesCheck = MakeCheckBox("Refine atomic coordinates", false);
            AddCheckRow(table, _refineCoordinatesCheck, row++);
            _refineOccupancyCheck = MakeCheckBox("Refine occupancy", false);
            AddCheckRow(table, _refineOccupancyCheck, row++);
            _refineAnisoCheck = MakeCheckBox("Refine anisotropic Uij", false);
            AddCheckRow(table, _refineAnisoCheck, row++);

            AddSection(table, "Advanced options", ref row);
            _anomalousCheck = MakeCheckBox("Use anomalous dispersion (f', f'')", false);
            AddCheckRow(table, _anomalousCheck, row++);

            _useResolutionCheck = MakeCheckBox("Use instrumental resolution file", false);
            AddCheckRow(table, _useResolutionCheck, row++);

            _resolutionBox = MakeTextBox("");
            _resolutionBox.Dock = DockStyle.Fill;
            _resolutionBox.Margin = new Padding(0, 3, 4, 3);
            _resolutionBrowseButton = new ThemeButton();
            L.Bind(_resolutionBrowseButton, "Browse...");
            _resolutionBrowseButton.AutoSize = true;
            _resolutionBrowseButton.MinimumSize = new Size(84, 30);
            _resolutionBrowseButton.Anchor = AnchorStyles.Left;
            _resolutionBrowseButton.Margin = new Padding(0, 2, 0, 2);
            TableLayoutPanel resolutionRow = new TableLayoutPanel();
            resolutionRow.ColumnCount = 2;
            resolutionRow.RowCount = 1;
            resolutionRow.AutoSize = true;
            resolutionRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            resolutionRow.Dock = DockStyle.Fill;
            resolutionRow.Margin = new Padding(0);
            resolutionRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            resolutionRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            resolutionRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            resolutionRow.Controls.Add(_resolutionBox, 0, 0);
            resolutionRow.Controls.Add(_resolutionBrowseButton, 1, 0);
            AddRow(table, "Resolution file", resolutionRow, row++);

            _poCheck = MakeCheckBox("Preferred orientation (March-Dollase)", false);
            AddCheckRow(table, _poCheck, row++);
            _poAxisBox = MakeTextBox("0 0 1");
            AddRow(table, "PO axis (h k l)", _poAxisBox, row++);
            _poRBox = MakeTextBox("1.0");
            AddRow(table, "Initial PO r", _poRBox, row++);
            _refinePoCheck = MakeCheckBox("Refine PO parameter", true);
            AddCheckRow(table, _refinePoCheck, row++);

            AddSection(table, "Profile parameters", ref row);
            _zeroBox = MakeTextBox("0.0");
            AddRow(table, "Initial zero (deg)", _zeroBox, row++);
            _uBox = MakeTextBox("0.01");
            AddRow(table, "Initial U", _uBox, row++);
            _vBox = MakeTextBox("-0.005");
            AddRow(table, "Initial V", _vBox, row++);
            _wBox = MakeTextBox("0.01");
            AddRow(table, "Initial W", _wBox, row++);
            _xBox = MakeTextBox("0.03");
            AddRow(table, "Initial X", _xBox, row++);
            _yBox = MakeTextBox("0.02");
            AddRow(table, "Initial Y", _yBox, row++);

            _weightCombo = new ComboBox();
            _weightCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            Theme.StyleComboBox(_weightCombo);
            AddRow(table, "Weighting", _weightCombo, row++);

            _maxIterBox = MakeTextBox("100");
            AddRow(table, "Max iterations", _maxIterBox, row++);

            _refineButton = new ThemeButton();
            L.Bind(_refineButton, "Refine");
            _refineButton.Primary = true;
            _refineButton.AutoSize = true;
            _refineButton.MinimumSize = new Size(0, 38);
            _refineButton.Dock = DockStyle.Fill;
            _refineButton.Margin = new Padding(0, 10, 0, 6);
            table.Controls.Add(_refineButton, 0, row);
            table.SetColumnSpan(_refineButton, 2);
            row++;

            _cancelButton = new ThemeButton();
            L.Bind(_cancelButton, "Cancel");
            _cancelButton.AutoSize = true;
            _cancelButton.MinimumSize = new Size(0, 34);
            _cancelButton.Dock = DockStyle.Fill;
            _cancelButton.Enabled = false;
            _cancelButton.Click += delegate { if (_cts != null) _cts.Cancel(); };
            table.Controls.Add(_cancelButton, 0, row);
            table.SetColumnSpan(_cancelButton, 2);
            row++;

            CardPanel sideCard = new CardPanel();
            sideCard.Padding = new Padding(14, 6, 14, 12);
            sideCard.AutoSize = true;
            sideCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            sideCard.Dock = DockStyle.Top;
            table.Width = 120;
            sideCard.Controls.Add(table);
            sideCard.Resize += delegate
            {
                int width = sideCard.ClientSize.Width - sideCard.Padding.Horizontal;
                if (width > 100) table.Width = width;
            };
            side.Controls.Add(sideCard);
            side.Resize += delegate
            {
                int width = side.ClientSize.Width - side.Padding.Horizontal;
                if (width > 120) sideCard.Width = width;
            };
            sideCard.Width = side.ClientSize.Width - side.Padding.Horizontal;

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 56;
            bottom.BackColor = Theme.Background;
            bottom.Padding = new Padding(12, 10, 12, 10);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.WrapContents = false;
            buttons.BackColor = Theme.Background;

            ThemeButton closeButton = new ThemeButton();
            L.Bind(closeButton, "Close");
            closeButton.AutoSize = true;
            closeButton.MinimumSize = new Size(88, 32);
            closeButton.Margin = new Padding(6, 0, 0, 0);
            closeButton.Click += delegate { Close(); };

            _savePngButton = new ThemeButton();
            L.Bind(_savePngButton, "Save PNG");
            _savePngButton.AutoSize = true;
            _savePngButton.MinimumSize = new Size(100, 32);
            _savePngButton.Margin = new Padding(6, 0, 0, 0);
            _savePngButton.Enabled = false;
            _savePngButton.Click += delegate { ExportPng(); };

            _exportReportButton = new ThemeButton();
            L.Bind(_exportReportButton, "Export Report");
            _exportReportButton.AutoSize = true;
            _exportReportButton.MinimumSize = new Size(116, 32);
            _exportReportButton.Margin = new Padding(6, 0, 0, 0);
            _exportReportButton.Enabled = false;
            _exportReportButton.Click += delegate { ExportReport(); };

            _exportPeaksButton = new ThemeButton();
            L.Bind(_exportPeaksButton, "Export Peaks CSV");
            _exportPeaksButton.AutoSize = true;
            _exportPeaksButton.MinimumSize = new Size(126, 32);
            _exportPeaksButton.Margin = new Padding(6, 0, 0, 0);
            _exportPeaksButton.Enabled = false;
            _exportPeaksButton.Click += delegate { ExportPeaks(); };

            _exportPatternButton = new ThemeButton();
            L.Bind(_exportPatternButton, "Export Pattern CSV");
            _exportPatternButton.AutoSize = true;
            _exportPatternButton.MinimumSize = new Size(136, 32);
            _exportPatternButton.Margin = new Padding(6, 0, 0, 0);
            _exportPatternButton.Enabled = false;
            _exportPatternButton.Click += delegate { ExportPattern(); };

            _crystalliteButton = new ThemeButton();
            L.Bind(_crystalliteButton, "Crystallite Size...");
            _crystalliteButton.AutoSize = true;
            _crystalliteButton.MinimumSize = new Size(126, 32);
            _crystalliteButton.Margin = new Padding(6, 0, 0, 0);
            _crystalliteButton.Enabled = false;
            _crystalliteButton.Click += delegate { ShowCrystalliteSize(); };

            buttons.Controls.Add(closeButton);
            buttons.Controls.Add(_savePngButton);
            buttons.Controls.Add(_exportReportButton);
            buttons.Controls.Add(_exportPeaksButton);
            buttons.Controls.Add(_exportPatternButton);
            buttons.Controls.Add(_crystalliteButton);
            bottom.Controls.Add(buttons);

            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Appearance = TabAppearance.FlatButtons;
            _tabs.ItemSize = new Size(0, 1);
            _tabs.SizeMode = TabSizeMode.Fixed;
            _tabs.Font = Theme.UiFont;
            _tabs.Padding = new Point(0, 0);

            TabPage plotPage = new TabPage(L.T("Plot"));
            plotPage.BackColor = Theme.Surface;
            plotPage.Padding = new Padding(1);
            _plot = new XrdRefinePlotPanel();
            _plot.Dock = DockStyle.Fill;
            _hoverLabel = new Label();
            _hoverLabel.Dock = DockStyle.Bottom;
            _hoverLabel.Height = 26;
            _hoverLabel.AutoSize = false;
            _hoverLabel.TextAlign = ContentAlignment.MiddleLeft;
            _hoverLabel.BackColor = Theme.SurfaceAlt;
            _hoverLabel.ForeColor = Theme.MutedText;
            _hoverLabel.BorderStyle = BorderStyle.None;
            _hoverLabel.Font = Theme.UiSmall;
            _hoverLabel.Padding = new Padding(8, 0, 8, 0);
            _hoverLabel.Text = "";
            _plot.HoverTextChanged += delegate(string text)
            {
                _hoverLabel.Text = text ?? "";
            };
            plotPage.Controls.Add(_plot);
            plotPage.Controls.Add(_hoverLabel);

            TabPage peaksPage = new TabPage(L.T("Peaks"));
            peaksPage.BackColor = Theme.Surface;
            peaksPage.Padding = new Padding(12);
            _peaksGrid = new DataGridView();
            _peaksGrid.Dock = DockStyle.Fill;
            _peaksGrid.ReadOnly = true;
            _peaksGrid.AllowUserToAddRows = false;
            _peaksGrid.AllowUserToDeleteRows = false;
            _peaksGrid.AllowUserToResizeRows = false;
            _peaksGrid.RowHeadersVisible = false;
            _peaksGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _peaksGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            Theme.StyleGrid(_peaksGrid);
            AddGridColumn("2θ (deg)", 18);
            AddGridColumn("d (Å)", 18);
            AddGridColumn("h", 8);
            AddGridColumn("k", 8);
            AddGridColumn("l", 8);
            AddGridColumn("Mult.", 10);
            AddGridColumn("I (%)", 14);
            AddGridColumn("FWHM (deg)", 16);
            peaksPage.Controls.Add(_peaksGrid);

            TabPage reportPage = new TabPage(L.T("Report"));
            reportPage.BackColor = Theme.Surface;
            reportPage.Padding = new Padding(12);
            _reportBox = new TextBox();
            _reportBox.Dock = DockStyle.Fill;
            _reportBox.Multiline = true;
            _reportBox.ReadOnly = true;
            _reportBox.ScrollBars = ScrollBars.Vertical;
            _reportBox.WordWrap = false;
            Theme.StyleReadOnlyTextBox(_reportBox, true);
            reportPage.Controls.Add(_reportBox);

            _tabs.TabPages.Add(plotPage);
            _tabs.TabPages.Add(peaksPage);
            _tabs.TabPages.Add(reportPage);

            Panel tabHeader = new Panel();
            tabHeader.Dock = DockStyle.Top;
            tabHeader.Height = 44;
            tabHeader.BackColor = Theme.Background;

            FlowLayoutPanel tabButtons = new FlowLayoutPanel();
            tabButtons.Dock = DockStyle.Fill;
            tabButtons.FlowDirection = FlowDirection.LeftToRight;
            tabButtons.WrapContents = false;
            tabButtons.BackColor = Theme.Background;
            tabButtons.Padding = new Padding(2, 4, 2, 0);

            UnderlineTabButton plotTabButton = new UnderlineTabButton();
            plotTabButton.Text = L.T("Plot");
            plotTabButton.Width = 120;
            plotTabButton.Height = 36;
            plotTabButton.Margin = new Padding(0, 0, 6, 0);
            UnderlineTabButton peaksTabButton = new UnderlineTabButton();
            peaksTabButton.Text = L.T("Peaks");
            peaksTabButton.Width = 120;
            peaksTabButton.Height = 36;
            peaksTabButton.Margin = new Padding(0, 0, 6, 0);
            UnderlineTabButton reportTabButton = new UnderlineTabButton();
            reportTabButton.Text = L.T("Report");
            reportTabButton.Width = 120;
            reportTabButton.Height = 36;
            reportTabButton.Margin = new Padding(0, 0, 6, 0);

            UnderlineTabButton[] tabHeaderButtons = new UnderlineTabButton[] { plotTabButton, peaksTabButton, reportTabButton };
            Action syncTabHeader = delegate
            {
                for (int i = 0; i < tabHeaderButtons.Length; i++)
                {
                    tabHeaderButtons[i].Active = (i == _tabs.SelectedIndex);
                }
            };
            plotTabButton.Click += delegate { _tabs.SelectedIndex = 0; syncTabHeader(); };
            peaksTabButton.Click += delegate { _tabs.SelectedIndex = 1; syncTabHeader(); };
            reportTabButton.Click += delegate { _tabs.SelectedIndex = 2; syncTabHeader(); };
            _tabs.SelectedIndexChanged += delegate { syncTabHeader(); };

            tabButtons.Controls.Add(plotTabButton);
            tabButtons.Controls.Add(peaksTabButton);
            tabButtons.Controls.Add(reportTabButton);
            tabHeader.Controls.Add(tabButtons);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.BackColor = Theme.Background;
            right.Controls.Add(_tabs);
            right.Controls.Add(tabHeader);
            right.Controls.Add(bottom);

            Controls.Add(right);
            Controls.Add(side);

            browseButton.Click += delegate { BrowseCif(); };
            _cifBox.Leave += delegate
            {
                if (_cifBox.Text.Trim() != _loadedCifPath) LoadCifInfo(false);
            };
            _resolutionBrowseButton.Click += delegate { BrowseResolution(); };
            _poCheck.CheckedChanged += delegate { UpdatePoEnabled(); };
            _useResolutionCheck.CheckedChanged += delegate { UpdateResolutionEnabled(); };
            _doubletCheck.CheckedChanged += delegate { UpdateDoubletEnabled(); };
            _wavelengthBox.Leave += delegate { ClearStaleDoublet(); };
            _refineAnisoCheck.CheckedChanged += delegate
            {
                _refineBisoCheck.Enabled = !_refineAnisoCheck.Checked;
            };
            _refineButton.Click += delegate { RunRefine(); };
            syncTabHeader();
            UpdatePoEnabled();
            UpdateResolutionEnabled();
        }

        private static Label MakeLabel(string key)
        {
            Label label = new Label();
            L.Bind(label, key);
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Margin = new Padding(0, 7, 10, 5);
            Theme.StyleLabel(label);
            return label;
        }

        private static TextBox MakeTextBox(string text)
        {
            TextBox box = new TextBox();
            box.Text = text;
            Theme.StyleTextBox(box);
            return box;
        }

        private static CheckBox MakeCheckBox(string key, bool checkedValue)
        {
            CheckBox check = new CheckBox();
            L.Bind(check, key);
            Theme.StyleCheckBox(check);
            check.AutoSize = true;
            check.Checked = checkedValue;
            check.Margin = new Padding(0, 6, 0, 3);
            return check;
        }

        private static void AddSection(TableLayoutPanel table, string headerKey, ref int row)
        {
            Label header = Theme.CreateSectionHeader(headerKey);
            header.AutoSize = true;
            header.Anchor = AnchorStyles.Left;
            header.Margin = new Padding(0, 10, 0, 4);
            table.Controls.Add(header, 0, row);
            table.SetColumnSpan(header, 2);
            row++;
        }

        private static void AddRow(TableLayoutPanel table, string labelKey, Control control, int row)
        {
            table.Controls.Add(MakeLabel(labelKey), 0, row);
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 4, 0, 4);
            control.AccessibleName = L.T(labelKey);
            table.Controls.Add(control, 1, row);
        }

        private static void AddCheckRow(TableLayoutPanel table, CheckBox check, int row)
        {
            table.Controls.Add(check, 0, row);
            table.SetColumnSpan(check, 2);
        }

        private void AddGridColumn(string headerKey, float weight)
        {
            DataGridViewTextBoxColumn column = new DataGridViewTextBoxColumn();
            column.HeaderText = L.T(headerKey);
            column.FillWeight = weight;
            column.SortMode = DataGridViewColumnSortMode.NotSortable;
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _peaksGrid.Columns.Add(column);
        }

        private void PopulateDefaults()
        {
            string wavelengthText = string.IsNullOrEmpty(_input.WavelengthText) ? "1.54056" : _input.WavelengthText;
            _wavelengthBox.Text = wavelengthText;
            string wl2Text = string.IsNullOrEmpty(_input.Wavelength2Text) ? "1.54439" : _input.Wavelength2Text;
            string ratioText = string.IsNullOrEmpty(_input.Ka2RatioText) ? "0.5" : _input.Ka2RatioText;
            _wavelength2Box.Text = wl2Text;
            _ka2RatioBox.Text = ratioText;
            double lambda;
            bool parsedLambda = double.TryParse(wavelengthText, NumberStyles.Float, CultureInfo.InvariantCulture, out lambda)
                                && !double.IsNaN(lambda) && !double.IsInfinity(lambda) && lambda > 0.0;
            bool cuKa = parsedLambda && lambda > 1.52 && lambda < 1.56;
            bool hasExplicitWavelength = !string.IsNullOrEmpty(_input.WavelengthText);
            bool hasExplicitWavelength2 = !string.IsNullOrEmpty(_input.Wavelength2Text);
            // Do not silently re-introduce a Cu Kalpha2 doublet after the scan
            // was Kalpha2-stripped, and only auto-enable it when the file
            // actually provided wavelength metadata (or an explicit Kalpha2).
            _doubletCheck.Checked = !_input.Ka2Stripped &&
                (hasExplicitWavelength2 || (hasExplicitWavelength && cuKa));
            _doubletWavelength = parsedLambda ? lambda : 0.0;
            _doubletWasCu = cuKa;
            UpdateDoubletEnabled();

            double minX = double.MaxValue;
            double maxX = double.MinValue;
            if (_input.X != null)
            {
                for (int i = 0; i < _input.X.Length; i++)
                {
                    double v = _input.X[i];
                    if (double.IsNaN(v) || double.IsInfinity(v)) continue;
                    if (v < minX) minX = v;
                    if (v > maxX) maxX = v;
                }
            }
            if (minX < maxX)
            {
                _minBox.Text = minX.ToString("0.###", CultureInfo.InvariantCulture);
                _maxBox.Text = maxX.ToString("0.###", CultureInfo.InvariantCulture);
            }

            _sourceKeys.Clear();
            _sourceCombo.Items.Clear();
            _sourceKeys.Add("raw");
            _sourceCombo.Items.Add(L.T("Raw"));
            if (_input.HasCorrected)
            {
                _sourceKeys.Add("corrected");
                _sourceCombo.Items.Add(L.T("Baseline-corrected"));
            }
            if (_input.HasSmoothed)
            {
                _sourceKeys.Add("smoothed");
                _sourceCombo.Items.Add(L.T("Smoothed"));
            }
            _sourceCombo.SelectedIndex = 0;

            _systemCombo.Items.Clear();
            for (int i = 0; i <= 6; i++) _systemCombo.Items.Add(XrdRefiner.CrystalSystemMenuName(i));
            _systemCombo.SelectedIndex = 0;

            _weightCombo.Items.Clear();
            _weightCombo.Items.Add(L.T("Poisson weights"));
            _weightCombo.Items.Add(L.T("Equal weights"));
            _weightCombo.SelectedIndex = 0;

            if (!string.IsNullOrEmpty(_input.SuggestedDirectory) && Directory.Exists(_input.SuggestedDirectory))
            {
                _lastDirectory = _input.SuggestedDirectory;
            }
            if (!string.IsNullOrEmpty(_input.SuggestedCifPath) && File.Exists(_input.SuggestedCifPath))
            {
                _cifBox.Text = _input.SuggestedCifPath;
                _lastDirectory = Path.GetDirectoryName(_input.SuggestedCifPath);
                LoadCifInfo(false);
            }
            else
            {
                _phaseInfoLabel.ForeColor = Theme.Text;
                _phaseInfoLabel.Text = L.T("No CIF loaded.");
            }
        }

        private void UpdateDoubletEnabled()
        {
            bool enabled = _doubletCheck.Checked;
            _wavelength2Box.Enabled = enabled;
            _ka2RatioBox.Enabled = enabled;
        }

        private void ClearStaleDoublet()
        {
            if (!_doubletCheck.Checked) return;
            double lambda;
            double lambda2;
            if (!double.TryParse(_wavelengthBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lambda) ||
                double.IsNaN(lambda) || double.IsInfinity(lambda) || lambda <= 0.0)
            {
                return;
            }
            bool parsedLambda2 = double.TryParse(_wavelength2Box.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out lambda2);
            bool cuLambda = lambda > 1.52 && lambda < 1.56;
            if (_doubletWavelength > 0.0 && Math.Abs(lambda - _doubletWavelength) < 1e-9) return;
            if (!parsedLambda2 || lambda2 <= lambda || (_doubletWasCu && !cuLambda))
            {
                // The wavelength no longer matches the stored Kalpha2 doublet
                // (e.g. switched from Cu to Mo/Co); require an explicit re-check.
                _doubletCheck.Checked = false;
            }
        }

        private void UpdatePoEnabled()
        {
            bool enabled = _poCheck.Checked;
            _poAxisBox.Enabled = enabled;
            _poRBox.Enabled = enabled;
            _refinePoCheck.Enabled = enabled;
        }

        private void UpdateResolutionEnabled()
        {
            bool enabled = _useResolutionCheck.Checked;
            _resolutionBox.Enabled = enabled;
            _resolutionBrowseButton.Enabled = true;
        }

        private void BrowseResolution()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = L.T("Select instrumental resolution file");
                dialog.Filter = L.T("Resolution files (*.irf;*.txt;*.csv;*.res;*.dat)|*.irf;*.txt;*.csv;*.res;*.dat|All files (*.*)|*.*");
                if (!string.IsNullOrEmpty(_lastDirectory) && Directory.Exists(_lastDirectory))
                {
                    dialog.InitialDirectory = _lastDirectory;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _resolutionBox.Text = dialog.FileName;
                    _lastDirectory = Path.GetDirectoryName(dialog.FileName);
                    _useResolutionCheck.Checked = true;
                    UpdateResolutionEnabled();
                    try
                    {
                        InstrumentResolution resolution = InstrumentResolution.Load(dialog.FileName);
                        if (resolution.HasCaglioti)
                        {
                            _uBox.Text = resolution.U.ToString("0.######", CultureInfo.InvariantCulture);
                            _vBox.Text = resolution.V.ToString("0.######", CultureInfo.InvariantCulture);
                            _wBox.Text = resolution.W.ToString("0.######", CultureInfo.InvariantCulture);
                            _xBox.Text = resolution.X.ToString("0.######", CultureInfo.InvariantCulture);
                            _yBox.Text = resolution.Y.ToString("0.######", CultureInfo.InvariantCulture);
                            _refineProfileCheck.Checked = false;
                        }
                        if (resolution.HasZero)
                        {
                            _zeroBox.Text = resolution.Zero.ToString("0.######", CultureInfo.InvariantCulture);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, L.T("Failed to load resolution file:") + "\n" + ex.Message,
                            L.T("XRD Refinement"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BrowseCif()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = L.T("Select CIF file");
                dialog.Filter = L.T("CIF files (*.cif)|*.cif|All files (*.*)|*.*");
                if (!string.IsNullOrEmpty(_lastDirectory) && Directory.Exists(_lastDirectory))
                {
                    dialog.InitialDirectory = _lastDirectory;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _cifBox.Text = dialog.FileName;
                    _lastDirectory = Path.GetDirectoryName(dialog.FileName);
                    LoadCifInfo(true);
                }
            }
        }

        private bool LoadCifInfo(bool showError)
        {
            string path = _cifBox.Text.Trim();
            if (path.Length == 0)
            {
                _phase = null;
                _loadedCifPath = "";
                _phaseInfoLabel.ForeColor = Theme.Text;
                _phaseInfoLabel.Text = L.T("No CIF loaded.");
                return false;
            }
            if (path == _loadedCifPath && _phase != null) return true;
            try
            {
                _phase = CifReader.Load(path);
                _loadedCifPath = path;
                _phaseInfoLabel.ForeColor = Theme.Text;
                UpdatePhaseInfoLabel(_phase);
                return true;
            }
            catch (Exception ex)
            {
                _phase = null;
                _loadedCifPath = "";
                _phaseInfoLabel.ForeColor = Theme.Error;
                _phaseInfoLabel.Text = ex.Message;
                if (showError)
                {
                    MessageBox.Show(this, L.T("Failed to load CIF:") + "\n" + ex.Message,
                        L.T("XRD Refinement"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return false;
            }
        }

        private void UpdatePhaseInfoLabel(CrystalPhase phase)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(phase.DisplayName + (phase.Formula.Length > 0 ? "  (" + phase.Formula + ")" : ""));
            sb.AppendLine(L.T("Space group: ") + phase.SpaceGroupHm + "  (No. " +
                          phase.SpaceGroupNumber.ToString(CultureInfo.InvariantCulture) + ")");
            sb.AppendLine(L.T("Cell: ") +
                          "a=" + phase.A.ToString("0.####", CultureInfo.InvariantCulture) +
                          " b=" + phase.B.ToString("0.####", CultureInfo.InvariantCulture) +
                          " c=" + phase.C.ToString("0.####", CultureInfo.InvariantCulture) + " Å; " +
                          "α=" + phase.Alpha.ToString("0.##", CultureInfo.InvariantCulture) +
                          " β=" + phase.Beta.ToString("0.##", CultureInfo.InvariantCulture) +
                          " γ=" + phase.Gamma.ToString("0.##", CultureInfo.InvariantCulture));
            sb.Append(L.T("Atoms: ") + phase.Atoms.Count.ToString(CultureInfo.InvariantCulture) +
                      " / " + phase.Sites.Count.ToString(CultureInfo.InvariantCulture) + " " + L.T("sites") +
                      "   " + L.T("Symmetry ops: ") + phase.SymmetryOps.Length.ToString(CultureInfo.InvariantCulture));
            int anisoSites = 0;
            for (int i = 0; i < phase.Sites.Count; i++)
            {
                if (phase.Sites[i].HasAniso) anisoSites++;
            }
            if (anisoSites > 0)
            {
                sb.Append("   " + L.T("Anisotropic sites: ") + anisoSites.ToString(CultureInfo.InvariantCulture));
            }
            if (phase.Warning.Length > 0)
            {
                sb.AppendLine();
                sb.Append(L.T("Warning: ") + phase.Warning);
            }
            _phaseInfoLabel.Text = sb.ToString();
        }

        private double[] GetObservedArray()
        {
            if (_sourceCombo.SelectedIndex < 0 || _sourceCombo.SelectedIndex >= _sourceKeys.Count) return null;
            string key = _sourceKeys[_sourceCombo.SelectedIndex];
            if (key == "corrected") return _input.CorrectedY;
            if (key == "smoothed") return _input.SmoothedY;
            return _input.RawY;
        }

        private void RunRefine()
        {
            if (_isRefining || IsDisposed) return;
            _refineTask = RunRefineAsync();
        }

        private async Task RunRefineAsync()
        {
            if (!LoadCifInfo(true) || _phase == null) return;
            CrystalPhase phase = _phase;
            string cifPath = _loadedCifPath;
            RefineOptions options;
            try
            {
                options = ReadOptions();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, L.T("XRD Refinement"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            double[] observed = GetObservedArray();
            if (observed == null || _input.X == null || observed.Length != _input.X.Length)
            {
                MessageBox.Show(this, L.T("Observed data is not available."), L.T("XRD Refinement"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            double[] x = (double[])_input.X.Clone();
            observed = (double[])observed.Clone();
            _isRefining = true;
            SetBusy(true);
            UseWaitCursor = true;
            _hoverLabel.Text = L.T("Refining...");
            System.Threading.CancellationTokenSource cts = new System.Threading.CancellationTokenSource();
            _cts = cts;
            try
            {
                System.Threading.CancellationToken token = cts.Token;
                RefineResult result = await Task.Run(
                    () => XrdRefiner.Refine(phase, x, observed, options, token), token);
                if (IsDisposed || _isClosing || !ReferenceEquals(_cts, cts)) return;
                ApplyResult(result, phase, cifPath);
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed && !_isClosing && ReferenceEquals(_cts, cts))
                {
                    _hoverLabel.Text = L.T("Refinement cancelled.");
                }
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !_isClosing && ReferenceEquals(_cts, cts))
                {
                    _hoverLabel.Text = ex.Message;
                    MessageBox.Show(this, L.T("Refinement failed:") + "\n" + ex.Message,
                        L.T("XRD Refinement"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                if (ReferenceEquals(_cts, cts)) _cts = null;
                cts.Dispose();
                _isRefining = false;
                if (!IsDisposed && !_isClosing)
                {
                    SetBusy(false);
                    UseWaitCursor = false;
                }
            }
        }

        private void SetBusy(bool busy)
        {
            if (_sidePanel != null) SetLeafControlsEnabled(_sidePanel, !busy);
            _refineButton.Enabled = !busy;
            _cancelButton.Enabled = busy;
            _exportPatternButton.Enabled = !busy && _result != null;
            _crystalliteButton.Enabled = !busy && _result != null;
            _exportPeaksButton.Enabled = !busy && _result != null;
            _exportReportButton.Enabled = !busy && _result != null;
            _savePngButton.Enabled = !busy && _result != null;
            if (!busy)
            {
                UpdateDoubletEnabled();
                UpdatePoEnabled();
                UpdateResolutionEnabled();
                _refineBisoCheck.Enabled = !_refineAnisoCheck.Checked;
            }
        }

        private static void SetLeafControlsEnabled(Control parent, bool enabled)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Panel || control is TableLayoutPanel || control is FlowLayoutPanel)
                {
                    SetLeafControlsEnabled(control, enabled);
                }
                else
                {
                    control.Enabled = enabled;
                }
            }
        }

        private RefineOptions ReadOptions()
        {
            RefineOptions options = new RefineOptions();
            double wavelength = ParseBoxDouble(_wavelengthBox, L.T("Wavelength (Å)"));
            if (wavelength <= 0.0) throw new ArgumentException(L.T("Wavelength must be a positive number."));
            options.Wavelength = wavelength;
            if (_doubletCheck.Checked)
            {
                double wavelength2 = ParseBoxDouble(_wavelength2Box, L.T("Kα2 wavelength (Å)"));
                double ratio = ParseBoxDouble(_ka2RatioBox, L.T("Kα2 ratio I2/I1"));
                if (wavelength2 <= wavelength)
                {
                    throw new ArgumentException(L.T("Kα2 wavelength must be larger than Kα1 wavelength."));
                }
                if (ratio <= 0.0) throw new ArgumentException(L.T("Kα2 ratio must be positive."));
                options.Wavelength2 = wavelength2;
                options.Ka2Ratio = ratio;
            }
            options.RangeMin = ParseBoxDouble(_minBox, L.T("2θ min (deg)"));
            options.RangeMax = ParseBoxDouble(_maxBox, L.T("2θ max (deg)"));
            if (options.RangeMax <= options.RangeMin)
            {
                throw new ArgumentException(L.T("2θ range max must be larger than range min."));
            }
            options.BackgroundOrder = ParseBoxInt(_bgOrderBox, L.T("Background order"));
            options.CrystalSystemMode = _systemCombo.SelectedIndex;
            options.RefineCell = _refineCellCheck.Checked;
            options.RefineZero = _refineZeroCheck.Checked;
            options.RefineProfile = _refineProfileCheck.Checked;
            options.RefineBackground = _refineBackgroundCheck.Checked;
            options.RefineScale = _refineScaleCheck.Checked;
            options.RefineBiso = _refineBisoCheck.Checked;
            options.RefineCoordinates = _refineCoordinatesCheck.Checked;
            options.RefineOccupancy = _refineOccupancyCheck.Checked;
            options.RefineAniso = _refineAnisoCheck.Checked;
            options.UseAnomalous = _anomalousCheck.Checked;
            options.PreferredOrientation = _poCheck.Checked;
            if (options.PreferredOrientation)
            {
                int h, k, l;
                if (!TryParseAxis(_poAxisBox.Text, out h, out k, out l))
                {
                    throw new ArgumentException(L.T("PO axis must be three integers (h k l)."));
                }
                options.PoH = h;
                options.PoK = k;
                options.PoL = l;
                options.PoR = ParseBoxDouble(_poRBox, L.T("Initial PO r"));
                if (options.PoR <= 0.0)
                {
                    throw new ArgumentException(L.T("Initial March-Dollase r must be positive."));
                }
                options.RefinePo = _refinePoCheck.Checked;
            }
            if (_useResolutionCheck.Checked)
            {
                string resolutionPath = _resolutionBox.Text.Trim();
                if (resolutionPath.Length == 0)
                {
                    throw new ArgumentException(L.T("Select an instrumental resolution file."));
                }
                if (!File.Exists(resolutionPath))
                {
                    throw new ArgumentException(L.T("Instrumental resolution file does not exist."));
                }
                options.InstrumentFile = resolutionPath;
            }
            options.Zero = ParseBoxDouble(_zeroBox, L.T("Initial zero (deg)"));
            options.U = ParseBoxDouble(_uBox, L.T("Initial U"));
            options.V = ParseBoxDouble(_vBox, L.T("Initial V"));
            options.W = ParseBoxDouble(_wBox, L.T("Initial W"));
            options.ProfileX = ParseBoxDouble(_xBox, L.T("Initial X"));
            options.ProfileY = ParseBoxDouble(_yBox, L.T("Initial Y"));
            options.PoissonWeights = _weightCombo.SelectedIndex == 0;
            options.MaxIterations = ParseBoxInt(_maxIterBox, L.T("Max iterations"));
            return options;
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

        private static bool TryParseAxis(string text, out int h, out int k, out int l)
        {
            h = 0;
            k = 0;
            l = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string cleaned = text.Replace('(', ' ').Replace(')', ' ')
                                 .Replace('[', ' ').Replace(']', ' ')
                                 .Replace(',', ' ');
            string[] parts = cleaned.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1 && parts[0].Length == 3)
            {
                bool allDigits = true;
                for (int i = 0; i < 3; i++)
                {
                    if (!char.IsDigit(parts[0][i])) { allDigits = false; break; }
                }
                if (allDigits)
                {
                    h = parts[0][0] - '0';
                    k = parts[0][1] - '0';
                    l = parts[0][2] - '0';
                    return true;
                }
            }
            if (parts.Length != 3) return false;
            return int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out h) &&
                   int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out k) &&
                   int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out l);
        }

        private void ApplyResult(RefineResult result, CrystalPhase phase, string cifPath)
        {
            if (result == null || phase == null) return;
            _plot.SetData(result);
            _result = result;
            _resultPhase = phase;
            _resultCifPath = cifPath ?? "";
            FillPeaksGrid(result);
            _reportBox.Text = XrdRefineIO.BuildReport(result, _resultPhase);
            _hoverLabel.Text = L.F("Rwp = {0:0.00}%   Rp = {1:0.00}%   Rexp = {2:0.00}%   Chi2 = {3:0.000}   GoF = {4:0.00}",
                result.Rwp, result.Rp, result.Rexp, result.Chi2, result.Gof);
            _exportPatternButton.Enabled = true;
_crystalliteButton.Enabled = true;
            _exportPeaksButton.Enabled = true;
            _exportReportButton.Enabled = true;
            _savePngButton.Enabled = true;
            _tabs.SelectedIndex = 0;
        }

        private void FillPeaksGrid(RefineResult result)
        {
            _peaksGrid.Rows.Clear();
            for (int i = 0; i < result.Peaks.Count; i++)
            {
                RefinePeak peak = result.Peaks[i];
                _peaksGrid.Rows.Add(
                    peak.TwoTheta.ToString("0.####", CultureInfo.InvariantCulture),
                    peak.D.ToString("0.####", CultureInfo.InvariantCulture),
                    peak.H.ToString(CultureInfo.InvariantCulture),
                    peak.K.ToString(CultureInfo.InvariantCulture),
                    peak.L.ToString(CultureInfo.InvariantCulture),
                    peak.Multiplicity.ToString(CultureInfo.InvariantCulture),
                    peak.RelativeIntensity.ToString("0.0", CultureInfo.InvariantCulture),
                    peak.Fwhm.ToString("0.####", CultureInfo.InvariantCulture));
            }
        }

        private string GetBaseName()
        {
            string source = _result != null ? _resultCifPath : _cifBox.Text.Trim();
            if (source.Length == 0 && _result != null && _resultPhase != null) source = _resultPhase.SourceFile;
            if (source.Length == 0 && _phase != null) source = _phase.SourceFile;
            string name = string.IsNullOrEmpty(source) ? "refinement" : Path.GetFileNameWithoutExtension(source);
            return name + "_refined";
        }

        private void PrepareDialog(SaveFileDialog dialog)
        {
            if (!string.IsNullOrEmpty(_lastDirectory) && Directory.Exists(_lastDirectory))
            {
                dialog.InitialDirectory = _lastDirectory;
            }
            dialog.OverwritePrompt = true;
        }

        private void ShowSaved(string path)
        {
            MessageBox.Show(this, L.F("Saved:\n{0}", path), L.T("Export"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ShowExportError(Exception ex)
        {
            MessageBox.Show(this, ex.Message, L.T("Export"),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void ExportPattern()
        {
            if (_result == null) return;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = L.T("Export Pattern CSV");
                dialog.Filter = L.T("CSV files (*.csv)|*.csv|All files (*.*)|*.*");
                dialog.FileName = GetBaseName() + "_pattern.csv";
                PrepareDialog(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    RefineResult result = _result;
                    if (result == null) return;
                    XrdAtomicIO.WriteAtomic(dialog.FileName,
                        temp => XrdRefineIO.WritePatternCsv(temp, result));
                    ShowSaved(dialog.FileName);
                }
                catch (Exception ex)
                {
                    ShowExportError(ex);
                }
            }
        }

        private void ExportPeaks()
        {
            if (_result == null) return;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = L.T("Export Peaks CSV");
                dialog.Filter = L.T("CSV files (*.csv)|*.csv|All files (*.*)|*.*");
                dialog.FileName = GetBaseName() + "_peaks.csv";
                PrepareDialog(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    RefineResult result = _result;
                    if (result == null) return;
                    XrdAtomicIO.WriteAtomic(dialog.FileName,
                        temp => XrdRefineIO.WritePeaksCsv(temp, result));
                    ShowSaved(dialog.FileName);
                }
                catch (Exception ex)
                {
                    ShowExportError(ex);
                }
            }
        }

        private void ExportReport()
        {
            if (_result == null || _resultPhase == null) return;
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = L.T("Export Report");
                dialog.Filter = L.T("Text files (*.txt)|*.txt|All files (*.*)|*.*");
                dialog.FileName = GetBaseName() + "_report.txt";
                PrepareDialog(dialog);
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    RefineResult result = _result;
                    CrystalPhase phase = _resultPhase;
                    if (result == null || phase == null) return;
                    AtomicFileUtility.WriteAllText(dialog.FileName,
                        XrdRefineIO.BuildReport(result, phase), new UTF8Encoding(true));
                    ShowSaved(dialog.FileName);
                }
                catch (Exception ex)
                {
                    ShowExportError(ex);
                }
            }
        }

        private void ShowCrystalliteSize()
{
    if (_result == null) return;
    using (Form dlg = new Form())
    {
        dlg.Text = L.T("Crystallite Size (Scherrer / W-H)");
        dlg.ClientSize = new Size(860, 580);
        dlg.MinimumSize = new Size(640, 420);
        dlg.StartPosition = FormStartPosition.CenterParent;
        dlg.MinimizeBox = false;
        dlg.ShowInTaskbar = false;
        Theme.ApplyForm(dlg);
        dlg.Padding = new Padding(14);

        FlowLayoutPanel top = new FlowLayoutPanel();
        top.Dock = DockStyle.Top;
        top.AutoSize = true;
        top.WrapContents = false;
        top.BackColor = Theme.Background;
        top.Padding = new Padding(0, 0, 0, 8);

        Label lblInst = new Label();
        lblInst.Text = L.T("Instrumental FWHM (deg):");
        lblInst.AutoSize = true;
        lblInst.Margin = new Padding(0, 8, 6, 0);
        Theme.StyleLabel(lblInst);

        TextBox instBox = new TextBox();
        instBox.Text = "0";
        instBox.Width = 76;
        instBox.Margin = new Padding(0, 4, 14, 0);
        Theme.StyleTextBox(instBox);

        Label lblK = new Label();
        lblK.Text = L.T("Shape factor K:");
        lblK.AutoSize = true;
        lblK.Margin = new Padding(0, 8, 6, 0);
        Theme.StyleLabel(lblK);

        TextBox kBox = new TextBox();
        kBox.Text = "0.9";
        kBox.Width = 68;
        kBox.Margin = new Padding(0, 4, 14, 0);
        Theme.StyleTextBox(kBox);

        ThemeButton computeBtn = new ThemeButton();
        computeBtn.Text = L.T("Compute");
        computeBtn.Primary = true;
        computeBtn.AutoSize = true;
        computeBtn.MinimumSize = new Size(96, 32);
        computeBtn.Margin = new Padding(0);

        top.Controls.Add(lblInst);
        top.Controls.Add(instBox);
        top.Controls.Add(lblK);
        top.Controls.Add(kBox);
        top.Controls.Add(computeBtn);

        TextBox box = new TextBox();
        box.Multiline = true;
        box.ReadOnly = true;
        box.ScrollBars = ScrollBars.Both;
        box.Dock = DockStyle.Fill;
        Theme.StyleReadOnlyTextBox(box, true);

        ThemeButton saveBtn = new ThemeButton();
        L.Bind(saveBtn, "Save...");
        saveBtn.Dock = DockStyle.Bottom;
        saveBtn.Height = 34;

        Action refresh = delegate
        {
            double inst, k;
            bool okInst = double.TryParse(instBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out inst) &&
                          !double.IsNaN(inst) && !double.IsInfinity(inst) && inst >= 0.0;
            bool okK = double.TryParse(kBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out k) &&
                       !double.IsNaN(k) && !double.IsInfinity(k) && k > 0.0;
            if (!okInst || !okK)
            {
                box.Text = L.T("Enter a finite non-negative instrumental FWHM and a positive shape factor K.");
                return;
            }
            try
            {
                box.Text = XrdCrystallite.BuildReport(_result, inst, k);
            }
            catch (Exception ex)
            {
                box.Text = L.T("Crystallite size analysis failed:") + Environment.NewLine + ex.Message;
            }
        };
        computeBtn.Click += delegate { refresh(); };
        saveBtn.Click += delegate
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = L.T("Text files (*.txt)|*.txt");
                d.FileName = GetBaseName() + "_crystallite.txt";
                d.OverwritePrompt = true;
                if (d.ShowDialog(dlg) == DialogResult.OK)
                {
                    try
                    {
                        AtomicFileUtility.WriteAllText(d.FileName, box.Text, new UTF8Encoding(true));
                        ShowSaved(d.FileName);
                    }
                    catch (Exception ex)
                    {
                        ShowExportError(ex);
                    }
                }
            }
        };

        dlg.Controls.Add(box);
        dlg.Controls.Add(saveBtn);
        dlg.Controls.Add(top);
        refresh();
        dlg.ShowDialog(this);
    }
}

        protected override async void OnFormClosing(FormClosingEventArgs e)
        {
            if (_isRefining && _refineTask != null && !_refineTask.IsCompleted)
            {
                e.Cancel = true;
                if (_closeRequested) return;
                _closeRequested = true;
                _isClosing = true;
                if (_cts != null)
                {
                    try { _cts.Cancel(); } catch { }
                }
                Task task = _refineTask;
                try
                {
                    await task;
                }
                catch
                {
                    // RunRefineAsync reports failures unless closing.
                }
                if (!IsDisposed)
                {
                    _isClosing = false;
                    _closeRequested = false;
                    Close();
                }
                return;
            }
            _isClosing = true;
            if (_cts != null)
            {
                try { _cts.Cancel(); } catch { }
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _cts != null)
            {
                try { _cts.Cancel(); } catch { }
            }
            base.Dispose(disposing);
        }

private void ExportPng()
{
    if (_result == null) return;
    using (SaveFileDialog dialog = new SaveFileDialog())
    {
        dialog.Title = L.T("Save Plot PNG");
        dialog.Filter = L.T("PNG image (*.png)|*.png");
        dialog.FileName = GetBaseName() + "_pattern.png";
        PrepareDialog(dialog);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _plot.SavePlotPng(dialog.FileName, 1400, 900);
            ShowSaved(dialog.FileName);
        }
        catch (Exception ex)
        {
            ShowExportError(ex);
        }
    }
}
}
}
