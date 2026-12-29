using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Xplore
{
    internal static class XrdDspacing
    {
        public static double TwoThetaToD(double twoThetaDeg, double wavelengthAngstrom)
        {
            if (!IsFinite(twoThetaDeg) || twoThetaDeg < 0.0 || twoThetaDeg > 180.0) return 0.0;
            if (!IsFinite(wavelengthAngstrom) || wavelengthAngstrom <= 0.0) return 0.0;
            double theta = twoThetaDeg * Math.PI / 360.0;
            double sinTheta = Math.Sin(theta);
            if (sinTheta <= 0.0) return 0.0;
            double d = wavelengthAngstrom / (2.0 * sinTheta);
            return IsFinite(d) ? d : 0.0;
        }

        public static double DToTwoTheta(double dAngstrom, double wavelengthAngstrom)
        {
            if (!IsFinite(dAngstrom) || dAngstrom <= 0.0) return 0.0;
            if (!IsFinite(wavelengthAngstrom) || wavelengthAngstrom <= 0.0) return 0.0;
            double sinTheta = wavelengthAngstrom / (2.0 * dAngstrom);
            if (!IsFinite(sinTheta) || sinTheta > 1.0 || sinTheta <= 0.0) return 0.0;
            double twoTheta = 2.0 * Math.Asin(sinTheta) * 180.0 / Math.PI;
            return IsFinite(twoTheta) ? twoTheta : 0.0;
        }

        public static void ShowCalculator(IWin32Window owner)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = L.T("d-spacing / 2θ calculator");
                dlg.ClientSize = new System.Drawing.Size(420, 270);
                dlg.MinimumSize = new System.Drawing.Size(400, 250);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false; dlg.MinimizeBox = false;
                Theme.ApplyForm(dlg);
                dlg.Padding = new Padding(16);

                TableLayoutPanel layout = new TableLayoutPanel();
                layout.Dock = DockStyle.Fill;
                layout.BackColor = Theme.Background;
                layout.ColumnCount = 2;
                layout.RowCount = 5;
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                for (int i = 0; i < 4; i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

                Label wl = new Label();
                L.Bind(wl, "Wavelength (Å)");
                Theme.StyleLabel(wl);
                wl.AutoSize = true;
                wl.Anchor = AnchorStyles.Left;
                wl.Margin = new Padding(0, 7, 10, 5);
                TextBox wbox = new TextBox();
                wbox.Text = "1.5406";
                Theme.StyleTextBox(wbox);
                wbox.Dock = DockStyle.Fill;
                wbox.Margin = new Padding(0, 4, 0, 4);
                wbox.AccessibleName = L.T("Wavelength (Å)");

                Label t2 = new Label();
                L.Bind(t2, "2θ (deg)");
                Theme.StyleLabel(t2);
                t2.AutoSize = true;
                t2.Anchor = AnchorStyles.Left;
                t2.Margin = new Padding(0, 7, 10, 5);
                TextBox tbox = new TextBox();
                tbox.Text = "30";
                Theme.StyleTextBox(tbox);
                tbox.Dock = DockStyle.Fill;
                tbox.Margin = new Padding(0, 4, 0, 4);
                tbox.AccessibleName = L.T("2θ (deg)");

                Label dd = new Label();
                L.Bind(dd, "d (Å)");
                Theme.StyleLabel(dd);
                dd.AutoSize = true;
                dd.Anchor = AnchorStyles.Left;
                dd.Margin = new Padding(0, 7, 10, 5);
                TextBox dbox = new TextBox();
                Theme.StyleTextBox(dbox);
                dbox.Dock = DockStyle.Fill;
                dbox.Margin = new Padding(0, 4, 0, 4);
                dbox.AccessibleName = L.T("d (Å)");

                ThemeButton calcD = new ThemeButton();
                calcD.Text = "2θ → d";
                calcD.Primary = true;
                calcD.AutoSize = true;
                calcD.MinimumSize = new Size(104, 32);
                calcD.Margin = new Padding(0, 0, 8, 0);
                ThemeButton calcT = new ThemeButton();
                calcT.Text = "d → 2θ";
                calcT.AutoSize = true;
                calcT.MinimumSize = new Size(104, 32);
                calcT.Margin = new Padding(0, 0, 8, 0);
                ThemeButton close = new ThemeButton();
                L.Bind(close, "Close");
                close.AutoSize = true;
                close.MinimumSize = new Size(84, 32);
                close.Margin = new Padding(0);
                close.DialogResult = DialogResult.Cancel;

                FlowLayoutPanel buttons = new FlowLayoutPanel();
                buttons.AutoSize = true;
                buttons.WrapContents = false;
                buttons.BackColor = Theme.Background;
                buttons.Margin = new Padding(0, 10, 0, 8);
                buttons.Controls.Add(calcD);
                buttons.Controls.Add(calcT);
                buttons.Controls.Add(close);

                Label status = new Label();
                status.AutoSize = false;
                status.Dock = DockStyle.Fill;
                status.TextAlign = ContentAlignment.TopLeft;
                status.Font = Theme.UiFont;
                status.ForeColor = Theme.MutedText;
                status.Margin = new Padding(0, 2, 0, 0);

                layout.Controls.Add(wl, 0, 0);
                layout.Controls.Add(wbox, 1, 0);
                layout.Controls.Add(t2, 0, 1);
                layout.Controls.Add(tbox, 1, 1);
                layout.Controls.Add(dd, 0, 2);
                layout.Controls.Add(dbox, 1, 2);
                layout.Controls.Add(buttons, 0, 3);
                layout.SetColumnSpan(buttons, 2);
                layout.Controls.Add(status, 0, 4);
                layout.SetColumnSpan(status, 2);

                calcD.Click += delegate
                {
                    double w, t;
                    if (!TryReadFinite(wbox, out w) || !TryReadFinite(tbox, out t))
                    {
                        dbox.Clear();
                        SetStatus(status, L.T("Enter finite numeric wavelength and 2θ values."), true);
                        return;
                    }
                    if (w <= 0.0)
                    {
                        dbox.Clear();
                        SetStatus(status, L.T("Wavelength must be finite and greater than 0."), true);
                        return;
                    }
                    if (t < 0.0 || t > 180.0)
                    {
                        dbox.Clear();
                        SetStatus(status, L.T("2θ must be finite and within [0, 180] degrees."), true);
                        return;
                    }
                    if (t == 0.0)
                    {
                        dbox.Text = "0";
                        SetStatus(status, L.T("No finite d exists at 0°."), true);
                        return;
                    }
                    double d = TwoThetaToD(t, w);
                    if (!IsFinite(d) || d <= 0.0)
                    {
                        dbox.Clear();
                        SetStatus(status, L.T("d could not be calculated from these values."), true);
                        return;
                    }
                    dbox.Text = d.ToString("R", CultureInfo.InvariantCulture);
                    SetStatus(status, L.T("d calculated."), false);
                };
                calcT.Click += delegate
                {
                    double w, d;
                    if (!TryReadFinite(wbox, out w) || !TryReadFinite(dbox, out d))
                    {
                        tbox.Clear();
                        SetStatus(status, L.T("Enter finite numeric wavelength and d values."), true);
                        return;
                    }
                    if (w <= 0.0 || d <= 0.0)
                    {
                        tbox.Clear();
                        SetStatus(status, L.T("Wavelength and d must be finite and greater than 0."), true);
                        return;
                    }
                    double twoTheta = DToTwoTheta(d, w);
                    if (!IsFinite(twoTheta) || twoTheta <= 0.0)
                    {
                        tbox.Clear();
                        SetStatus(status, L.T("d is too small for this wavelength; 2θ must not exceed 180°."), true);
                        return;
                    }
                    tbox.Text = twoTheta.ToString("R", CultureInfo.InvariantCulture);
                    SetStatus(status, L.T("2θ calculated."), false);
                };

                dlg.Controls.Add(layout);
                dlg.AcceptButton = calcD;
                dlg.CancelButton = close;
                dlg.ShowDialog(owner);
            }
        }

        private static bool TryReadFinite(TextBox box, out double value)
        {
            return double.TryParse(box.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && IsFinite(value);
        }

        private static void SetStatus(Label status, string message, bool isError)
        {
            status.Text = message;
            status.ForeColor = isError ? Theme.Error : Theme.Success;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
