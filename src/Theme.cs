using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Xplore
{
    /// <summary>
    /// Central visual theme for Xplore: a light, calm Swiss-minimal palette with
    /// a single blue accent, consistent typography and accessible contrast.
    /// </summary>
    internal static class Theme
    {
        // Surfaces
        public static readonly Color Background = Color.FromArgb(244, 246, 250);
        public static readonly Color Surface = Color.FromArgb(255, 255, 255);
        public static readonly Color SurfaceAlt = Color.FromArgb(238, 242, 247);
        public static readonly Color Hover = Color.FromArgb(241, 245, 249);
        public static readonly Color Border = Color.FromArgb(214, 223, 234);
        public static readonly Color BorderStrong = Color.FromArgb(148, 163, 184);
        public static readonly Color GridLine = Color.FromArgb(226, 232, 240);

        // Text
        public static readonly Color Text = Color.FromArgb(15, 23, 42);
        public static readonly Color MutedText = Color.FromArgb(71, 85, 105);

        // Accent and states
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color AccentPressed = Color.FromArgb(30, 64, 175);
        public static readonly Color AccentSoft = Color.FromArgb(219, 234, 254);
        public static readonly Color Success = Color.FromArgb(15, 118, 110);
        public static readonly Color Warning = Color.FromArgb(146, 64, 14);
        public static readonly Color Error = Color.FromArgb(185, 28, 28);

        // Plot palette (colour-blind-aware spacing between hues)
        public static readonly Color PlotOriginal = Color.FromArgb(15, 23, 42);
        public static readonly Color PlotBaseline = Color.FromArgb(220, 38, 38);
        public static readonly Color PlotCorrected = Color.FromArgb(71, 85, 105);
        public static readonly Color PlotSmoothed = Color.FromArgb(13, 148, 136);
        public static readonly Color PlotOverlay = Color.FromArgb(124, 58, 237);
        public static readonly Color PlotCalculated = Color.FromArgb(220, 38, 38);
        public static readonly Color PlotBackground = Color.FromArgb(37, 99, 235);
        public static readonly Color PlotBragg = Color.FromArgb(15, 118, 110);
        public static readonly Color PlotDifference = Color.FromArgb(71, 85, 105);
        public static readonly Color PlotGrid = Color.FromArgb(232, 238, 246);
        public static readonly Color PlotAxis = Color.FromArgb(148, 163, 184);
        public static readonly Color PlotText = Color.FromArgb(15, 23, 42);

        public static readonly Font UiFont;
        public static readonly Font UiMedium;
        public static readonly Font UiSmall;
        public static readonly Font UiSmallMedium;
        public static readonly Font UiTitle;
        public static readonly Font MonoFont;

        static Theme()
        {
            string family = ResolveFamily("Segoe UI", "Microsoft YaHei UI", "Microsoft YaHei", "Tahoma");
            string monoFamily = ResolveFamily("Consolas", "Cascadia Mono", "Courier New");
            UiFont = new Font(family, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            UiMedium = new Font(family, 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            UiSmall = new Font(family, 8.25f, FontStyle.Regular, GraphicsUnit.Point);
            UiSmallMedium = new Font(family, 8.25f, FontStyle.Bold, GraphicsUnit.Point);
            UiTitle = new Font(family, 11f, FontStyle.Bold, GraphicsUnit.Point);
            MonoFont = new Font(monoFamily, 9.5f, FontStyle.Regular, GraphicsUnit.Point);
        }

        private static string ResolveFamily(params string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                try
                {
                    using (FontFamily family = new FontFamily(candidates[i]))
                    {
                        if (family.Name.Length > 0) return family.Name;
                    }
                }
                catch (ArgumentException)
                {
                }
            }
            return SystemFonts.MessageBoxFont.FontFamily.Name;
        }

        public static void ApplyForm(Form form)
        {
            form.Font = UiFont;
            form.BackColor = Background;
            form.ForeColor = Text;
        }

        public static void StyleTextBox(TextBox box)
        {
            box.Font = UiFont;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Surface;
            box.ForeColor = Text;
        }

        public static void StyleReadOnlyTextBox(TextBox box, bool mono)
        {
            box.Font = mono ? MonoFont : UiFont;
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Surface;
            box.ForeColor = Text;
        }

        public static void StyleComboBox(ComboBox box)
        {
            box.Font = UiFont;
            box.FlatStyle = FlatStyle.Flat;
            box.BackColor = Surface;
            box.ForeColor = Text;
            box.Cursor = Cursors.Hand;
        }

        public static void StyleCheckBox(CheckBox check)
        {
            check.Font = UiFont;
            check.ForeColor = Text;
            check.BackColor = Color.Transparent;
            check.Cursor = Cursors.Hand;
            check.UseVisualStyleBackColor = true;
        }

        public static void StyleLabel(Label label)
        {
            label.Font = UiFont;
            label.ForeColor = Text;
        }

        public static void UppercaseSectionHeaders(Control root)
        {
            if (root == null) return;
            Label label = root as Label;
            if (label != null && ReferenceEquals(label.Font, UiSmallMedium))
            {
                label.Text = label.Text.ToUpperInvariant();
            }
            foreach (Control child in root.Controls)
            {
                UppercaseSectionHeaders(child);
            }
        }

        public static Label CreateSectionHeader(string key)
        {
            Label label = new Label();
            L.Bind(label, key);
            label.Text = label.Text.ToUpperInvariant();
            label.UseMnemonic = false;
            label.AutoSize = true;
            label.Anchor = AnchorStyles.Left;
            label.Font = UiSmallMedium;
            label.ForeColor = MutedText;
            label.Margin = new Padding(0, 10, 0, 4);
            return label;
        }

        public static void StyleGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = Surface;
            grid.BorderStyle = BorderStyle.None;
            grid.GridColor = GridLine;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 34;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle.BackColor = SurfaceAlt;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
            grid.ColumnHeadersDefaultCellStyle.Font = UiSmallMedium;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = SurfaceAlt;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Text;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.Font = UiFont;
            grid.DefaultCellStyle.SelectionBackColor = AccentSoft;
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 251, 253);
            grid.RowTemplate.Height = 28;
        }

        public static GraphicsPath RoundedPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius <= 0f || rect.Width <= 0f || rect.Height <= 0f)
            {
                path.AddRectangle(rect);
                return path;
            }
            float diameter = radius * 2f;
            if (diameter > rect.Width) diameter = rect.Width;
            if (diameter > rect.Height) diameter = rect.Height;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180f, 90f);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270f, 90f);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static ToolStripRenderer CreateRenderer()
        {
            return new XploreToolStripRenderer();
        }
    }

    internal sealed class ThemeButton : Button
    {
        private bool _primary;

        public ThemeButton()
        {
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Primary = false;
        }

        public bool Primary
        {
            get { return _primary; }
            set { _primary = value; ApplyTheme(); }
        }

        public void ApplyTheme()
        {
            FlatAppearance.BorderSize = 1;
            if (_primary)
            {
                Font = Theme.UiMedium;
                BackColor = Enabled ? Theme.Accent : Theme.SurfaceAlt;
                ForeColor = Enabled ? Color.White : Theme.MutedText;
                FlatAppearance.BorderColor = Enabled ? Theme.Accent : Theme.Border;
                FlatAppearance.MouseOverBackColor = Theme.AccentHover;
                FlatAppearance.MouseDownBackColor = Theme.AccentPressed;
            }
            else
            {
                Font = Theme.UiFont;
                BackColor = Theme.Surface;
                ForeColor = Enabled ? Theme.Text : Theme.MutedText;
                FlatAppearance.BorderColor = Theme.Border;
                FlatAppearance.MouseOverBackColor = Theme.SurfaceAlt;
                FlatAppearance.MouseDownBackColor = Theme.AccentSoft;
            }
            Padding = new Padding(9, 4, 9, 4);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            ApplyTheme();
        }
    }

    internal sealed class PrimaryToolStripButton : ToolStripButton
    {
    }

    internal sealed class CardPanel : Panel
    {
        private int _cornerRadius = 8;

        public CardPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Theme.Surface;
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                UpdateRegion();
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            UpdateRegion();
        }

        private void UpdateRegion()
        {
            if (Width <= 0 || Height <= 0 || _cornerRadius <= 0)
            {
                Region oldRegion = Region;
                Region = null;
                if (oldRegion != null) oldRegion.Dispose();
                return;
            }
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0f, 0f, Width, Height + 1f), _cornerRadius))
            {
                Region oldRegion = Region;
                Region = new Region(path);
                if (oldRegion != null) oldRegion.Dispose();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_cornerRadius <= 0) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = Theme.RoundedPath(new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), _cornerRadius))
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    internal sealed class UnderlineTabButton : Control
    {
        private bool _active;
        private bool _hover;

        public UnderlineTabButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);
            BackColor = Theme.Background;
            ForeColor = Theme.MutedText;
            Font = Theme.UiFont;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        public bool Active
        {
            get { return _active; }
            set
            {
                if (_active == value) return;
                _active = value;
                Font = _active ? Theme.UiMedium : Theme.UiFont;
                ForeColor = _active ? Theme.Text : Theme.MutedText;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Enter || keyData == Keys.Space) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            base.OnPaintBackground(pevent);
            Graphics g = pevent.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            Color background = _hover && !_active ? Theme.SurfaceAlt : Theme.Background;
            using (SolidBrush brush = new SolidBrush(background))
            {
                g.FillRectangle(brush, ClientRectangle);
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width, Height - 2),
                _active ? Theme.Text : (_hover ? Theme.Text : Theme.MutedText),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (_active)
            {
                using (SolidBrush accent = new SolidBrush(Theme.Accent))
                {
                    g.FillRectangle(accent, 10, Height - 2, Math.Max(0, Width - 20), 2);
                }
            }
            if (Focused)
            {
                ControlPaint.DrawFocusRectangle(g, new Rectangle(4, 4, Math.Max(0, Width - 9), Math.Max(0, Height - 8)));
            }
        }
    }

    internal sealed class XploreColorTable : ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin { get { return Theme.Surface; } }
        public override Color ToolStripGradientMiddle { get { return Theme.Surface; } }
        public override Color ToolStripGradientEnd { get { return Theme.Surface; } }
        public override Color ToolStripBorder { get { return Theme.Border; } }
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color ImageMarginRevealedGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginRevealedGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginRevealedGradientEnd { get { return Theme.Surface; } }
        public override Color MenuStripGradientBegin { get { return Theme.Surface; } }
        public override Color MenuStripGradientEnd { get { return Theme.Surface; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelected { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color MenuItemPressedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedBorder { get { return Theme.Accent; } }
        public override Color ButtonSelectedHighlight { get { return Theme.AccentSoft; } }
        public override Color ButtonSelectedHighlightBorder { get { return Theme.Accent; } }
        public override Color ButtonPressedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedBorder { get { return Theme.Accent; } }
        public override Color ButtonPressedHighlight { get { return Theme.AccentSoft; } }
        public override Color ButtonPressedHighlightBorder { get { return Theme.Accent; } }
        public override Color ButtonCheckedGradientBegin { get { return Theme.AccentSoft; } }
        public override Color ButtonCheckedGradientMiddle { get { return Theme.AccentSoft; } }
        public override Color ButtonCheckedGradientEnd { get { return Theme.AccentSoft; } }
        public override Color ButtonCheckedHighlight { get { return Theme.AccentSoft; } }
        public override Color ButtonCheckedHighlightBorder { get { return Theme.Accent; } }
        public override Color CheckBackground { get { return Theme.AccentSoft; } }
        public override Color CheckSelectedBackground { get { return Theme.AccentSoft; } }
        public override Color CheckPressedBackground { get { return Theme.AccentSoft; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Surface; } }
        public override Color StatusStripGradientBegin { get { return Theme.Surface; } }
        public override Color StatusStripGradientEnd { get { return Theme.Surface; } }
        public override Color ToolStripPanelGradientBegin { get { return Theme.Surface; } }
        public override Color ToolStripPanelGradientEnd { get { return Theme.Surface; } }
        public override Color ToolStripContentPanelGradientBegin { get { return Theme.Surface; } }
        public override Color ToolStripContentPanelGradientEnd { get { return Theme.Surface; } }
        public override Color RaftingContainerGradientBegin { get { return Theme.Surface; } }
        public override Color RaftingContainerGradientEnd { get { return Theme.Surface; } }
        public override Color GripDark { get { return Theme.Border; } }
        public override Color GripLight { get { return Theme.Surface; } }
    }

    internal sealed class XploreToolStripRenderer : ToolStripProfessionalRenderer
    {
        public XploreToolStripRenderer() : base(new XploreColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(e.ToolStrip is StatusStrip || e.ToolStrip is MenuStrip || e.ToolStrip is ToolStrip
                ? Theme.Surface : Theme.Surface))
            {
                e.Graphics.FillRectangle(brush, new Rectangle(Point.Empty, e.ToolStrip.Size));
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                if (e.ToolStrip is StatusStrip)
                {
                    e.Graphics.DrawLine(pen, 0, 0, e.ToolStrip.Width, 0);
                }
                else if (e.ToolStrip is MenuStrip)
                {
                    e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
                }
                else if (e.ToolStrip is ToolStrip && e.ToolStrip is ToolStripDropDown == false)
                {
                    e.Graphics.DrawLine(pen, 0, e.ToolStrip.Height - 1, e.ToolStrip.Width, e.ToolStrip.Height - 1);
                }
            }
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            ToolStripButton button = e.Item as ToolStripButton;
            if (button == null)
            {
                base.OnRenderButtonBackground(e);
                return;
            }
            Rectangle bounds = new Rectangle(Point.Empty, button.Size);
            if (button is PrimaryToolStripButton)
            {
                Color fill = !button.Enabled ? Theme.SurfaceAlt
                    : (button.Pressed ? Theme.AccentPressed : (button.Selected ? Theme.AccentHover : Theme.Accent));
                using (SolidBrush brush = new SolidBrush(fill))
                {
                    e.Graphics.FillRectangle(brush, bounds);
                }
                return;
            }
            if (!button.Enabled)
            {
                return;
            }
            if (button.Pressed || button.Checked)
            {
                using (SolidBrush brush = new SolidBrush(Theme.AccentSoft))
                {
                    e.Graphics.FillRectangle(brush, bounds);
                }
            }
            else if (button.Selected)
            {
                using (SolidBrush brush = new SolidBrush(Theme.SurfaceAlt))
                {
                    e.Graphics.FillRectangle(brush, bounds);
                }
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (e.Item is PrimaryToolStripButton)
            {
                e.TextColor = e.Item.Enabled ? Color.White : Theme.MutedText;
            }
            else if (e.Item.Enabled)
            {
                e.TextColor = Theme.Text;
            }
            else
            {
                e.TextColor = Color.FromArgb(148, 163, 184);
            }
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Theme.Border, 1f))
            {
                e.Graphics.DrawLine(pen, 6, y, e.Item.Width - 6, y);
            }
        }
    }
}
