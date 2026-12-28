using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace Xplore
{
    public sealed class CurvePlotPanel : Control
    {
        private static readonly Color OriginalColor = Color.FromArgb(90, 90, 90);
        private static readonly Color BaselineColor = Color.FromArgb(214, 39, 40);
        private static readonly Color CorrectedColor = Color.FromArgb(120, 120, 120);
        private static readonly Color SmoothedColor = Color.FromArgb(0, 128, 128);
        private static readonly Color GridColor = Color.FromArgb(232, 232, 232);
        private static readonly Color AxisColor = Color.FromArgb(90, 90, 90);
        private static readonly Color TextColor = Color.FromArgb(35, 35, 35);

        private double[] _x;
        private BaselineResult _result;
        private bool _showBaseline = true;
        private bool _showSmoothed = true;
        private double _viewMin;
        private double _viewMax;
        private double _fullMin;
        private double _fullMax;
        private bool _hasData;
        private int _hoverIndex = -1;

        private bool _dragging;
        private int _dragStartX;
        private double _dragMin;
        private double _dragMax;

        public event Action<string> HoverTextChanged;

        public CurvePlotPanel()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable,
                true);
            BackColor = Color.White;
            Cursor = Cursors.Cross;
            TabStop = true;
        }

        public bool ShowBaseline
        {
            get { return _showBaseline; }
            set { if (_showBaseline != value) { _showBaseline = value; Invalidate(); } }
        }

        public bool ShowSmoothed
        {
            get { return _showSmoothed; }
            set { if (_showSmoothed != value) { _showSmoothed = value; Invalidate(); } }
        }

        public bool HasData
        {
            get { return _hasData; }
        }

        public void SetData(double[] x, BaselineResult result)
        {
            bool hadData = _hasData;
            double oldMin = _viewMin;
            double oldMax = _viewMax;
            _x = x;
            _result = result;
            _hasData = x != null && result != null && x.Length > 0;
            _hoverIndex = -1;
            if (!_hasData)
            {
                Invalidate();
                return;
            }
            double min = x[0];
            double max = x[x.Length - 1];
            if (max < min) { double tmp = min; min = max; max = tmp; }
            double span = max - min;
            if (span <= 0.0) span = 1.0;
            double pad = span * 0.02;
            _fullMin = min - pad;
            _fullMax = max + pad;
            if (hadData && oldMax > oldMin && oldMax > _fullMin && oldMin < _fullMax)
            {
                _viewMin = oldMin;
                _viewMax = oldMax;
                Invalidate();
            }
            else
            {
                ResetView();
            }
        }

        public void ClearData()
        {
            _x = null;
            _result = null;
            _hasData = false;
            _hoverIndex = -1;
            Invalidate();
            RaiseHoverText("");
        }

        public void ResetView()
        {
            if (!_hasData) return;
            double min = _x[0];
            double max = _x[_x.Length - 1];
            if (max < min) { double tmp = min; min = max; max = tmp; }
            double span = max - min;
            if (span <= 0.0) span = 1.0;
            double pad = span * 0.02;
            _fullMin = min - pad;
            _fullMax = max + pad;
            _viewMin = _fullMin;
            _viewMax = _fullMax;
            Invalidate();
        }

        // ------------------------------------------------------------------
        // Mouse interaction
        // ------------------------------------------------------------------

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            Focus();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_hasData) return;
            RectangleF topPlot;
            RectangleF bottomPlot;
            GetPlotBounds(ClientSize.Width, ClientSize.Height, 1f, out topPlot, out bottomPlot);
            if (e.X < topPlot.Left || e.X > topPlot.Right) return;
            double ratio = (e.X - topPlot.Left) / Math.Max(1.0, topPlot.Width);
            double anchor = _viewMin + ratio * (_viewMax - _viewMin);
            double span = _viewMax - _viewMin;
            double fullSpan = _fullMax - _fullMin;
            double factor = e.Delta > 0 ? 1.2 : 1.0 / 1.2;
            double newSpan = span / factor;
            double minSpan = fullSpan / 20000.0;
            double maxSpan = fullSpan * 2.0;
            if (newSpan < minSpan) newSpan = minSpan;
            if (newSpan > maxSpan) newSpan = maxSpan;
            double newMin = anchor - ratio * newSpan;
            _viewMin = newMin;
            _viewMax = newMin + newSpan;
            UpdateHover(e.Location);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (!_hasData || e.Button != MouseButtons.Left) return;
            RectangleF topPlot;
            RectangleF bottomPlot;
            GetPlotBounds(ClientSize.Width, ClientSize.Height, 1f, out topPlot, out bottomPlot);
            if (e.X < topPlot.Left || e.X > topPlot.Right || e.Y < topPlot.Top || e.Y > bottomPlot.Bottom) return;
            _dragging = true;
            _dragStartX = e.X;
            _dragMin = _viewMin;
            _dragMax = _viewMax;
            Capture = true;
            Cursor = Cursors.SizeAll;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_hasData) return;
            if (_dragging)
            {
                RectangleF topPlot;
                RectangleF bottomPlot;
                GetPlotBounds(ClientSize.Width, ClientSize.Height, 1f, out topPlot, out bottomPlot);
                double span = _dragMax - _dragMin;
                double delta = -(e.X - _dragStartX) * span / Math.Max(1.0, topPlot.Width);
                _viewMin = _dragMin + delta;
                _viewMax = _dragMax + delta;
                Invalidate();
            }
            UpdateHover(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging && e.Button == MouseButtons.Left)
            {
                _dragging = false;
                Capture = false;
                Cursor = Cursors.Cross;
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1)
            {
                _hoverIndex = -1;
                Invalidate();
            }
            RaiseHoverText("");
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (_hasData && e.Button == MouseButtons.Left)
            {
                ResetView();
            }
        }

        private void UpdateHover(Point point)
        {
            if (!_hasData)
            {
                RaiseHoverText("");
                return;
            }
            RectangleF topPlot;
            RectangleF bottomPlot;
            GetPlotBounds(ClientSize.Width, ClientSize.Height, 1f, out topPlot, out bottomPlot);
            if (point.X < topPlot.Left || point.X > topPlot.Right || point.Y < topPlot.Top || point.Y > bottomPlot.Bottom)
            {
                if (_hoverIndex != -1)
                {
                    _hoverIndex = -1;
                    Invalidate();
                }
                RaiseHoverText("");
                return;
            }
            double ratio = (point.X - topPlot.Left) / Math.Max(1.0, topPlot.Width);
            double dataX = _viewMin + ratio * (_viewMax - _viewMin);
            int index = FindNearest(_x, dataX);
            if (index != _hoverIndex)
            {
                _hoverIndex = index;
                Invalidate();
            }
            RaiseHoverText(BuildHoverText(index));
        }

        private void RaiseHoverText(string text)
        {
            if (HoverTextChanged != null) HoverTextChanged(text);
        }

        private string BuildHoverText(int index)
        {
            if (!_hasData || index < 0 || index >= _x.Length) return "";
            string text = "2θ: " + _x[index].ToString("0.####", CultureInfo.InvariantCulture) +
                          "   " + L.T("Original") + ": " + FormatValue(_result.Original[index]) +
                          "   " + L.T("Baseline") + ": " + FormatValue(_result.Baseline[index]) +
                          "   " + L.T("Corrected") + ": " + FormatValue(_result.Corrected[index]);
            if (_result.SmoothingApplied)
            {
                text += "   " + L.T("Smoothed") + ": " + FormatValue(_result.Smoothed[index]);
            }
            return text;
        }

        // ------------------------------------------------------------------
        // Painting
        // ------------------------------------------------------------------

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Render(e.Graphics, ClientSize.Width, ClientSize.Height, 1f);
        }

        public void SavePlotPng(string path, int width, int height)
        {
            using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                float scale = Math.Min(width / 1000f, height / 650f);
                if (scale < 1f) scale = 1f;
                if (scale > 2.2f) scale = 2.2f;
                Render(graphics, width, height, scale);
                bitmap.Save(path, ImageFormat.Png);
            }
        }

        private static void GetPlotBounds(int width, int height, float scale, out RectangleF topPlot, out RectangleF bottomPlot)
        {
            float left = 68f * scale;
            float right = 20f * scale;
            float topMargin = 28f * scale;
            float bottomMargin = 46f * scale;
            float gap = 34f * scale;
            float plotWidth = Math.Max(10f, width - left - right);
            float available = Math.Max(20f, height - topMargin - bottomMargin - gap);
            float panelHeight = available / 2f;
            topPlot = new RectangleF(left, topMargin, plotWidth, panelHeight);
            bottomPlot = new RectangleF(left, topMargin + panelHeight + gap, plotWidth, panelHeight);
        }

        private void Render(Graphics g, int width, int height, float scale)
        {
            g.Clear(Color.White);
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (!_hasData || _result == null || _x == null || _x.Length < 2)
            {
                using (Font font = new Font("Segoe UI", 11f * scale))
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(140, 140, 140)))
                using (StringFormat format = new StringFormat())
                {
                    format.Alignment = StringAlignment.Center;
                    format.LineAlignment = StringAlignment.Center;
                    g.DrawString(
                        L.T("Open an XRD data file (.brml, .raw, .xrdml, .csv) to view curves"),
                        font, brush, new RectangleF(0, 0, width, height), format);
                }
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF topPlot;
            RectangleF bottomPlot;
            GetPlotBounds(width, height, scale, out topPlot, out bottomPlot);
            if (topPlot.Width < 20f || topPlot.Height < 20f) return;

            double xMin = _viewMin;
            double xMax = _viewMax;
            if (xMax <= xMin) return;
            int first = LowerBound(_x, xMin);
            int last = UpperBound(_x, xMax) - 1;
            if (first > last)
            {
                return;
            }

            bool smoothVisible = _showSmoothed && _result.SmoothingApplied;

            double min1 = double.MaxValue;
            double max1 = double.MinValue;
            double min2 = 0.0;
            double max2 = 0.0;
            for (int i = first; i <= last; i++)
            {
                UpdateRange(_result.Original[i], ref min1, ref max1);
                if (_showBaseline) UpdateRange(_result.Baseline[i], ref min1, ref max1);
                UpdateRange(_result.Corrected[i], ref min2, ref max2);
                if (smoothVisible) UpdateRange(_result.Smoothed[i], ref min2, ref max2);
            }
            if (min1 > max1) { min1 = 0; max1 = 1; }
            if (min2 > max2) { min2 = 0; max2 = 1; }
            PadRange(ref min1, ref max1);
            PadRange(ref min2, ref max2);

            DrawPanelFrameAndTicks(g, topPlot, xMin, xMax, min1, max1, scale, false);
            DrawPanelFrameAndTicks(g, bottomPlot, xMin, xMax, min2, max2, scale, true);

            using (Font titleFont = new Font("Segoe UI", 9.5f * scale, FontStyle.Bold))
            using (SolidBrush titleBrush = new SolidBrush(TextColor))
            {
                g.DrawString(L.T("Original + Baseline"), titleFont, titleBrush, topPlot.Left, topPlot.Top - 19f * scale);
                g.DrawString(
                    L.T(smoothVisible ? "Corrected + Smoothed" : "Corrected"),
                    titleFont, titleBrush, bottomPlot.Left, bottomPlot.Top - 19f * scale);
            }

            int start = Math.Max(0, first - 1);
            int end = Math.Min(_x.Length - 1, last + 1);

            DrawSeries(g, topPlot, _result.Original, OriginalColor, 1.2f * scale, min1, max1, start, end);
            if (_showBaseline)
            {
                DrawSeries(g, topPlot, _result.Baseline, BaselineColor, 1.8f * scale, min1, max1, start, end);
            }
            DrawSeries(g, bottomPlot, _result.Corrected, CorrectedColor, 1.0f * scale, min2, max2, start, end);
            if (smoothVisible)
            {
                DrawSeries(g, bottomPlot, _result.Smoothed, SmoothedColor, 1.5f * scale, min2, max2, start, end);
            }

            DrawZeroLine(g, bottomPlot, min2, max2, scale);

            if (_hoverIndex >= 0 && _hoverIndex < _x.Length && _x[_hoverIndex] >= xMin && _x[_hoverIndex] <= xMax)
            {
                float hx = topPlot.Left + (float)((_x[_hoverIndex] - xMin) / (xMax - xMin) * topPlot.Width);
                using (Pen hoverPen = new Pen(Color.FromArgb(150, 80, 80, 80), 1f))
                {
                    hoverPen.DashStyle = DashStyle.Dash;
                    g.DrawLine(hoverPen, hx, topPlot.Top, hx, topPlot.Bottom);
                    g.DrawLine(hoverPen, hx, bottomPlot.Top, hx, bottomPlot.Bottom);
                }
            }

            LegendEntry[] topEntries;
            if (_showBaseline)
            {
                topEntries = new LegendEntry[]
                {
                    new LegendEntry(L.T("Original"), OriginalColor),
                    new LegendEntry(L.T("Baseline"), BaselineColor)
                };
            }
            else
            {
                topEntries = new LegendEntry[] { new LegendEntry(L.T("Original"), OriginalColor) };
            }
            DrawLegend(g, topPlot, scale, topEntries);
            LegendEntry[] bottomEntries;
            if (smoothVisible)
            {
                bottomEntries = new LegendEntry[]
                {
                    new LegendEntry(L.T("Corrected"), CorrectedColor),
                    new LegendEntry(L.T("Smoothed"), SmoothedColor)
                };
            }
            else
            {
                bottomEntries = new LegendEntry[] { new LegendEntry(L.T("Corrected"), CorrectedColor) };
            }
            DrawLegend(g, bottomPlot, scale, bottomEntries);

            using (Font axisFont = new Font("Segoe UI", 9f * scale))
            using (SolidBrush textBrush = new SolidBrush(TextColor))
            using (StringFormat center = new StringFormat())
            {
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Center;
                g.DrawString(L.T("2θ (deg)"), axisFont, textBrush,
                    new RectangleF(bottomPlot.Left, bottomPlot.Bottom + 24f * scale, bottomPlot.Width, 20f * scale), center);
                GraphicsState state = g.Save();
                g.TranslateTransform(16f * scale, (topPlot.Top + bottomPlot.Bottom) / 2f);
                g.RotateTransform(-90f);
                g.DrawString(L.T("Intensity"), axisFont, textBrush,
                    new RectangleF(-60f * scale, -10f * scale, 120f * scale, 20f * scale), center);
                g.Restore(state);
            }
        }

        private struct LegendEntry
        {
            public string Label;
            public Color Color;

            public LegendEntry(string label, Color color)
            {
                Label = label;
                Color = color;
            }
        }

        private static void UpdateRange(double value, ref double min, ref double max)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return;
            if (value < min) min = value;
            if (value > max) max = value;
        }

        private static void PadRange(ref double min, ref double max)
        {
            double span = max - min;
            if (span <= 0.0)
            {
                double pad = Math.Max(1.0, Math.Abs(min) * 0.1);
                min -= pad;
                max += pad;
                return;
            }
            double padding = span * 0.06;
            min -= padding;
            max += padding;
        }

        private void DrawPanelFrameAndTicks(
            Graphics g,
            RectangleF plot,
            double xMin,
            double xMax,
            double yMin,
            double yMax,
            float scale,
            bool showXLabels)
        {
            using (Pen gridPen = new Pen(GridColor, 1f))
            using (Pen framePen = new Pen(AxisColor, 1f))
            using (Font tickFont = new Font("Segoe UI", 8f * scale))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(80, 80, 80)))
            using (StringFormat far = new StringFormat())
            using (StringFormat center = new StringFormat())
            {
                far.Alignment = StringAlignment.Far;
                far.LineAlignment = StringAlignment.Center;
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Near;

                double xStep = NiceStep(xMax - xMin, 6);
                double xFirst = Math.Ceiling(xMin / xStep) * xStep;
                for (double tick = xFirst; tick <= xMax + xStep * 1e-6; tick += xStep)
                {
                    float px = plot.Left + (float)((tick - xMin) / (xMax - xMin) * plot.Width);
                    g.DrawLine(gridPen, px, plot.Top, px, plot.Bottom);
                    if (showXLabels)
                    {
                        g.DrawString(FormatTick(tick, xStep), tickFont, textBrush,
                            new RectangleF(px - 40f * scale, plot.Bottom + 4f * scale, 80f * scale, 18f * scale), center);
                    }
                }

                double yStep = NiceStep(yMax - yMin, 5);
                double yFirst = Math.Ceiling(yMin / yStep) * yStep;
                for (double tick = yFirst; tick <= yMax + yStep * 1e-6; tick += yStep)
                {
                    float py = plot.Bottom - (float)((tick - yMin) / (yMax - yMin) * plot.Height);
                    g.DrawLine(gridPen, plot.Left, py, plot.Right, py);
                    g.DrawString(FormatTick(tick, yStep), tickFont, textBrush,
                        new RectangleF(plot.Left - 64f * scale, py - 9f * scale, 58f * scale, 18f * scale), far);
                }

                g.DrawRectangle(framePen, plot.X, plot.Y, plot.Width, plot.Height);
                if (showXLabels)
                {
                    // Short tick marks on the bottom axis.
                    for (double tick = xFirst; tick <= xMax + xStep * 1e-6; tick += xStep)
                    {
                        float px = plot.Left + (float)((tick - xMin) / (xMax - xMin) * plot.Width);
                        g.DrawLine(framePen, px, plot.Bottom, px, plot.Bottom + 4f * scale);
                    }
                }
            }
        }

        private void DrawSeries(
            Graphics g,
            RectangleF plot,
            double[] values,
            Color color,
            float thickness,
            double yMin,
            double yMax,
            int start,
            int end)
        {
            int count = end - start + 1;
            if (count <= 0) return;
            PointF[] points = new PointF[count];
            double xSpan = _viewMax - _viewMin;
            double ySpan = yMax - yMin;
            for (int k = 0; k < count; k++)
            {
                int i = start + k;
                float px = plot.Left + (float)((_x[i] - _viewMin) / xSpan * plot.Width);
                double value = values[i];
                float py = plot.Bottom - (float)((value - yMin) / ySpan * plot.Height);
                points[k] = new PointF(px, py);
            }
            using (Pen pen = new Pen(color, thickness))
            {
                pen.LineJoin = LineJoin.Round;
                GraphicsState state = g.Save();
                g.SetClip(plot);
                if (points.Length == 1)
                {
                    using (SolidBrush marker = new SolidBrush(color))
                    {
                        g.FillEllipse(marker, points[0].X - 2f, points[0].Y - 2f, 4f, 4f);
                    }
                }
                else
                {
                    g.DrawLines(pen, points);
                }
                g.Restore(state);
            }
        }

        private void DrawZeroLine(Graphics g, RectangleF plot, double yMin, double yMax, float scale)
        {
            if (yMin > 0.0 || yMax < 0.0) return;
            float py = plot.Bottom - (float)((0.0 - yMin) / (yMax - yMin) * plot.Height);
            using (Pen pen = new Pen(Color.FromArgb(170, 90, 90, 90), 1f * scale))
            {
                pen.DashStyle = DashStyle.Dash;
                GraphicsState state = g.Save();
                g.SetClip(plot);
                g.DrawLine(pen, plot.Left, py, plot.Right, py);
                g.Restore(state);
            }
        }

        private void DrawLegend(Graphics g, RectangleF plot, float scale, LegendEntry[] entries)
        {
            int valid = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].Label != null) valid++;
            }
            if (valid == 0) return;

            using (Font font = new Font("Segoe UI", 8f * scale))
            {
                float lineLength = 20f * scale;
                float textGap = 5f * scale;
                float rowHeight = 15f * scale;
                float padding = 6f * scale;
                float maxTextWidth = 0f;
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].Label == null) continue;
                    SizeF size = g.MeasureString(entries[i].Label, font);
                    if (size.Width > maxTextWidth) maxTextWidth = size.Width;
                }
                float boxWidth = padding * 2f + lineLength + textGap + maxTextWidth;
                float boxHeight = padding * 2f + rowHeight * valid;
                RectangleF box = new RectangleF(plot.Right - boxWidth - 8f * scale, plot.Top + 8f * scale, boxWidth, boxHeight);

                using (SolidBrush background = new SolidBrush(Color.FromArgb(225, 255, 255, 255)))
                using (Pen border = new Pen(Color.FromArgb(190, 190, 190), 1f * scale))
                using (SolidBrush textBrush = new SolidBrush(TextColor))
                {
                    g.FillRectangle(background, box);
                    g.DrawRectangle(border, box.X, box.Y, box.Width, box.Height);

                    int row = 0;
                    for (int i = 0; i < entries.Length; i++)
                    {
                        if (entries[i].Label == null) continue;
                        float centerY = box.Top + padding + rowHeight * row + rowHeight / 2f;
                        using (Pen linePen = new Pen(entries[i].Color, 2f * scale))
                        {
                            g.DrawLine(linePen, box.Left + padding, centerY,
                                box.Left + padding + lineLength, centerY);
                        }
                        g.DrawString(entries[i].Label, font, textBrush,
                            box.Left + padding + lineLength + textGap, centerY - rowHeight / 2f);
                        row++;
                    }
                }
            }
        }

        private static double NiceStep(double range, int targetTicks)
        {
            if (range <= 0.0 || double.IsNaN(range) || double.IsInfinity(range)) return 1.0;
            double raw = range / Math.Max(1, targetTicks);
            double exponent = Math.Floor(Math.Log10(raw));
            double fraction = raw / Math.Pow(10.0, exponent);
            double nice;
            if (fraction <= 1.0) nice = 1.0;
            else if (fraction <= 2.0) nice = 2.0;
            else if (fraction <= 5.0) nice = 5.0;
            else nice = 10.0;
            return nice * Math.Pow(10.0, exponent);
        }

        private static string FormatTick(double value, double step)
        {
            double absValue = Math.Abs(value);
            double absStep = Math.Abs(step);
            if (absValue >= 1e6 || (absValue > 0.0 && absStep < 1e-3))
            {
                return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
            }
            int decimals = 0;
            if (absStep < 1.0)
            {
                decimals = (int)Math.Ceiling(-Math.Log10(absStep) - 1e-9);
                if (decimals < 0) decimals = 0;
                if (decimals > 6) decimals = 6;
            }
            string format = decimals == 0 ? "0" : "0." + new string('0', decimals);
            return value.ToString(format, CultureInfo.InvariantCulture);
        }

        private static string FormatValue(double value)
        {
            double abs = Math.Abs(value);
            if (abs >= 1e6 || (abs > 0.0 && abs < 1e-3))
            {
                return value.ToString("0.####E+0", CultureInfo.InvariantCulture);
            }
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static int LowerBound(double[] values, double target)
        {
            int lo = 0;
            int hi = values.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (values[mid] < target) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        private static int UpperBound(double[] values, double target)
        {
            int lo = 0;
            int hi = values.Length;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (values[mid] <= target) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        private static int FindNearest(double[] values, double target)
        {
            if (values.Length == 1) return 0;
            int index = LowerBound(values, target);
            if (index <= 0) return 0;
            if (index >= values.Length) return values.Length - 1;
            double before = Math.Abs(values[index - 1] - target);
            double after = Math.Abs(values[index] - target);
            return before <= after ? index - 1 : index;
        }
    }
}
