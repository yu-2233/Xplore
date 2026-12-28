using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Xplore")]
[assembly: AssemblyDescription("A tiny XRD data toolkit: file conversion, baseline correction, smoothing and curve visualization")]
[assembly: AssemblyProduct("Xplore")]
[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyFileVersion("2.0.0.0")]

namespace Xplore
{
    internal sealed partial class MainForm : Form
    {
        private readonly string _startFile;

        private MenuStrip _menuStrip;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;

        private ToolStripMenuItem _langZhItem;
        private ToolStripMenuItem _langEnItem;

        public MainForm(string startFile)
        {
            _startFile = startFile;
            Text = "Xplore";
            ClientSize = new Size(1100, 760);
            MinimumSize = new Size(720, 520);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;

            BuildUi();
            WireEvents();

            UpdateTitle();
            UpdateStatus();
        }

        private void BuildUi()
        {
            _statusStrip = new StatusStrip();
            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.SizingGrip = false;
            _statusLabel = new ToolStripStatusLabel();
            _statusLabel.Spring = true;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusStrip.Items.Add(_statusLabel);

            _menuStrip = new MenuStrip();
            _menuStrip.Dock = DockStyle.Top;

            // File
            ToolStripMenuItem fileMenu = MakeMenuItem("&File", null);
            ToolStripMenuItem openXrdItem = MakeMenuItem("Open &XRD Data...", Keys.Control | Keys.Shift | Keys.O, delegate { OpenXrdDialog(); });
            ToolStripMenuItem batchItem = MakeMenuItem("&Batch Convert XRD Files...", delegate { ShowBatchConvert(); });
            ToolStripMenuItem closeItem = MakeMenuItem("&Close XRD Data", Keys.Control | Keys.W, delegate { CloseXrd(); });
            ToolStripMenuItem exitItem = MakeMenuItem("E&xit", delegate { Close(); });
            fileMenu.DropDownItems.Add(openXrdItem);
            fileMenu.DropDownItems.Add(batchItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(closeItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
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
                    L.T("Xplore 2.0\n\n" +
                        "A tiny XRD data toolkit.\n\n" +
                        "- Open .brml/.raw/.xrdml/.csv/.xy data and batch-convert a folder to CSV\n" +
                        "- Baseline correction (ARPLS, AirPLS, AsLS, iModPoly, ModPoly, Polynomial)\n" +
                        "- Savitzky-Golay smoothing with live preview\n" +
                        "- Interactive curve plot with zoom, pan, hover readout and PNG export\n\n" +
                        "No Python or extra runtime needed. Built with the .NET Framework\n" +
                        "that ships with Windows. MIT License."),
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
            BuildXrdTab(content);

            Controls.Add(content);
            Controls.Add(_statusStrip);
            Controls.Add(_menuStrip);
        }

        private static ToolStripMenuItem MakeMenuItem(string key, EventHandler handler)
        {
            ToolStripMenuItem item = new ToolStripMenuItem();
            L.Bind(item, key);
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

        private static ToolStripButton MakeButton(string textKey, string tooltipKey, MethodInvoker action)
        {
            ToolStripButton button = new ToolStripButton();
            L.Bind(button, textKey, tooltipKey);
            button.DisplayStyle = ToolStripItemDisplayStyle.Text;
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
