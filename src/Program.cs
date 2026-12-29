using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Xplore")]
[assembly: AssemblyDescription("A tiny XRD data toolkit: file conversion, baseline correction, smoothing and curve visualization")]
[assembly: AssemblyProduct("Xplore")]
[assembly: AssemblyVersion("2.1.0.0")]
[assembly: AssemblyFileVersion("2.1.0.0")]

namespace Xplore
{
    internal sealed partial class MainForm : Form
    {
        private readonly string _startFile;
        private XrdSettings _settings;
        private ToolStripMenuItem _recentFilesMenu;

        private MenuStrip _menuStrip;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;

        private ToolStripMenuItem _langZhItem;
        private ToolStripMenuItem _langEnItem;

        public MainForm(string startFile)
        {
            _startFile = startFile;
            _settings = XrdSettings.Load();
            Text = "Xplore";
            ClientSize = new Size(1100, 760);
            MinimumSize = new Size(720, 520);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            Theme.ApplyForm(this);

            BuildUi();
            WireEvents();
            ApplySettingsToUi();
            RebuildRecentFilesMenu();

            FormClosing += OnMainFormClosing;
            FormClosed += delegate { SyncSettingsFromUi(); if (_settings != null) _settings.Save(); };

            UpdateTitle();
            UpdateStatus();
        }

        private void BuildUi()
        {
            _statusStrip = new StatusStrip();
            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.SizingGrip = false;
            _statusStrip.BackColor = Theme.Surface;
            _statusStrip.ForeColor = Theme.MutedText;
            _statusStrip.Font = Theme.UiFont;
            _statusStrip.Renderer = Theme.CreateRenderer();
            _statusStrip.Padding = new Padding(10, 3, 10, 3);
            _statusLabel = new ToolStripStatusLabel();
            _statusLabel.Spring = true;
            _statusLabel.ForeColor = Theme.MutedText;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusStrip.Items.Add(_statusLabel);

            _menuStrip = new MenuStrip();
            _menuStrip.Dock = DockStyle.Top;
            _menuStrip.BackColor = Theme.Surface;
            _menuStrip.ForeColor = Theme.Text;
            _menuStrip.Font = Theme.UiFont;
            _menuStrip.Renderer = Theme.CreateRenderer();
            _menuStrip.Padding = new Padding(8, 2, 8, 2);

            // File
            ToolStripMenuItem fileMenu = MakeMenuItem("&File", null);
            ToolStripMenuItem openXrdItem = MakeMenuItem("Open &XRD Data...", Keys.Control | Keys.Shift | Keys.O, delegate { OpenXrdDialog(); });
            ToolStripMenuItem batchItem = MakeMenuItem("&Batch Convert XRD Files...", delegate { ShowBatchConvert(); });
            ToolStripMenuItem closeItem = MakeMenuItem("&Close XRD Data", Keys.Control | Keys.W, delegate { CloseXrd(); });
            ToolStripMenuItem saveProjectItem = MakeMenuItem("Save &Project...", delegate { SaveXrdProject(); });
            ToolStripMenuItem openProjectItem = MakeMenuItem("Open P&roject...", delegate { OpenXrdProject(); });
            ToolStripMenuItem recentMenu = new ToolStripMenuItem();
            L.Bind(recentMenu, "Recent &Files");
            _recentFilesMenu = recentMenu;
            fileMenu.DropDownItems.Add(openXrdItem);
            fileMenu.DropDownItems.Add(batchItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(saveProjectItem);
            fileMenu.DropDownItems.Add(openProjectItem);
            fileMenu.DropDownItems.Add(recentMenu);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(closeItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem exitItem = MakeMenuItem("E&xit", delegate { Close(); });
            fileMenu.DropDownItems.Add(exitItem);

            // XRD menu (built in MainForm.Xrd.cs)
            ToolStripMenuItem xrdMenu = BuildXrdMenu();

            // Language menu
            ToolStripMenuItem languageMenu = MakeMenuItem("&Language", null);
            _langZhItem = new ToolStripMenuItem("中文");
            _langEnItem = new ToolStripMenuItem("English");
            _langZhItem.Checked = L.IsChinese;
            _langEnItem.Checked = !L.IsChinese;
            _langZhItem.Click += delegate { SetLanguage(true); };
            _langEnItem.Click += delegate { SetLanguage(false); };
            languageMenu.DropDownItems.Add(_langZhItem);
            languageMenu.DropDownItems.Add(_langEnItem);

            // Help
            ToolStripMenuItem helpMenu = MakeMenuItem("&Help", null);
            ToolStripMenuItem aboutItem = MakeMenuItem("&About Xplore", delegate
            {
                MessageBox.Show(
                    this,
                    L.T("Xplore 2.1\n\n" +
                        "A tiny XRD data toolkit.\n\n" +
                        "- Open .brml/.raw/.xrdml/.csv/.xy data and batch-convert a folder to CSV\n" +
                        "- Baseline correction (ARPLS, AirPLS, AsLS, iModPoly, ModPoly, Polynomial)\n" +
                        "- Savitzky-Golay smoothing with live preview\n" +
                        "- Rietveld refinement from a CIF structure (cell, zero shift, TCH pseudo-Voigt profile,\n" +
                        "  background, scale, Biso, March-Dollase preferred orientation, anomalous dispersion and\n" +
                        "  instrumental resolution files; Kα1/Kα2 doublet; Rwp/Rp/GoF and Bragg peak table)\n" +
                        "- Interactive curve plot with zoom, pan, hover readout and PNG export\n\n" +
                        "No Python or extra runtime needed. Built with the .NET Framework\n" +
                        "that ships with Windows. Original Xplore code is MIT-licensed; third-party\n" +
                        "components retain their respective licenses. See THIRD_PARTY_NOTICES.md\n" +
                        "for license details."),
                    L.T("About Xplore"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            });
            helpMenu.DropDownItems.Add(aboutItem);

            _menuStrip.Items.Add(fileMenu);
            _menuStrip.Items.Add(xrdMenu);
            _menuStrip.Items.Add(languageMenu);
            _menuStrip.Items.Add(helpMenu);

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Background;
            BuildXrdTab(content);

            Controls.Add(content);
            Controls.Add(_statusStrip);
            Controls.Add(_menuStrip);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeXrdResources();
            base.Dispose(disposing);
        }

        private static ToolStripMenuItem MakeMenuItem(string key, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem();
            L.Bind(item, key);
            item.Padding = new Padding(4, 2, 4, 2);
            if (handler != null)
            {
                item.Click += handler;
            }
            return item;
        }

        private static ToolStripMenuItem MakeMenuItem(string key, Keys shortcut, EventHandler handler)
        {
            ToolStripMenuItem item = MakeMenuItem(key, handler);
            item.ShortcutKeys = shortcut;
            return item;
        }

        private static ToolStripButton MakeButton(string textKey, string tooltipKey, MethodInvoker action, bool primary = false)
        {
            ToolStripButton button = primary ? (ToolStripButton)new PrimaryToolStripButton() : new ToolStripButton();
            L.Bind(button, textKey, tooltipKey);
            button.DisplayStyle = ToolStripItemDisplayStyle.Text;
            button.AutoSize = true;
            button.Font = primary ? Theme.UiMedium : Theme.UiFont;
            button.ForeColor = Theme.Text;
            button.Padding = new Padding(10, 4, 10, 4);
            button.Margin = new Padding(1, 0, 1, 0);
            button.Click += delegate { action(); };
            return button;
        }

        private void WireEvents()
        {
            DragEnter += delegate(object sender, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object sender, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) OpenAnyFile(files[0]);
            };

            Shown += delegate
            {
                if (!string.IsNullOrEmpty(_startFile))
                {
                    string file = _startFile;
                    BeginInvoke(new MethodInvoker(delegate { OpenAnyFile(file); }));
                }
            };
        }

        private void UpdateTitle()
        {
            Text = GetXrdTitleText();
        }

        private void UpdateStatus()
        {
            UpdateXrdStatus();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            L.Load();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string startFile = args.Length > 0 ? args[0] : null;
            Application.Run(new MainForm(startFile));
        }
    }
}
