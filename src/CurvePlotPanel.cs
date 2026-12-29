using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace Xplore
{
    public sealed class CurvePlotPanel : Control
    {
        private static readonly Color OriginalColor = Theme.PlotOriginal;
        private static readonly Color BaselineColor = Theme.PlotBaseline;
        private static readonly Color CorrectedColor = Theme.PlotCorrected;
        private static readonly Color SmoothedColor = Theme.PlotSmoothed;
        private static readonly Color GridColor = Theme.PlotGrid;
        private static readonly Color AxisColor = Theme.PlotAxis;
        private static readonly Color TextColor = Theme.PlotText;

        private double[] _overlayX;
        private double[] _overlayY;
        private string _overlayLabel = "";
        private bool _showOverlay;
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
            string error;
            if (!TryValidateData(x, result, out error))
            {
                ClearData();
                throw new ArgumentException(error, "x/result");
            }
            double min;
            double max;
            if (!TryComputePaddedRange(x, out min, out max))
            {
                ClearData();
                throw new ArgumentException(L.T("The X range is too extreme to plot safely."), "x");
            }

            bool hadData = _hasData;
            double oldMin = _viewMin;
            double oldMax = _viewMax;
            _x = x;
            _result = result;
            _hasData = true;
            _fullMin = min;
            _fullMax = max;
            _hoverIndex = -1;
            if (hadData && IsValidView(oldMin, oldMax) && oldMax > _fullMin && oldMin < _fullMax)
            {
                _viewMin = oldMin;
                _viewMax = oldMax;
                ClampViewToFullRange();
                Invalidate();
            }
            else
            {
                ResetView();
            }
        }

        private static bool TryValidateData(double[] x, BaselineResult result, out string error)
        {
            error = "";
            if (x == null || x.Length == 0)
            {
                error = L.T("X data is empty.");
                return false;
            }
            if (result == null || result.Original == null || result.Baseline == null ||
                result.Corrected == null || result.Smoothed == null)
            {
                error = L.T("The processing result is incomplete.");
                return false;
            }
            int length = x.Length;
            if (result.Original.Length != length || result.Baseline.Length != length ||
                result.Corrected.Length != length || result.Smoothed.Length != length)
            {
                error = L.T("X and processing result arrays must have the same length.");
                return false;
            }
            if (!IsFiniteArray(x) || !IsFiniteArray(result.Original) ||
                !IsFiniteArray(result.Baseline) || !IsFiniteArray(result.Corrected) ||
                !IsFiniteArray(result.Smoothed))
            {
                error = L.T("Plot data must contain only finite values.");
                return false;
            }
            return true;
        }

        private static bool IsFiniteArray(double[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (double.IsNaN(values[i]) || double.IsInfinity(values[i])) return false;
            }
            return true;
        }

        private static bool TryComputePaddedRange(double[] values, out double min, out double max)
        {
            min = 0.0;
            max = 0.0;
            if (values == null || values.Length == 0) return false;
            min = values[0];
            max = values[0];
            for (int i = 1; i < values.Length; i++)
            {
                double value = values[i];
                if (double.IsNaN(value) || double.IsInfinity(value)) return false;
                if (value < min) min = value;
                if (value > max) max = value;
            }
            double span = max - min;
            if (double.IsNaN(span) || double.IsInfinity(span)) return false;
            double pad = span > 0.0 ? span * 0.02 : Math.Max(1.0, Math.Abs(min) * 0.02);
            if (double.IsNaN(pad) || double.IsInfinity(pad)) return false;
            min -= pad;
            max += pad;
            return IsValidView(min, max);
        }

        private static bool IsValidView(double min, double max)
        {
            double span = max - min;
            return !double.IsNaN(min) && !double.IsInfinity(min) &&
                   !double.IsNaN(max) && !double.IsInfinity(max) &&
                   !double.IsNaN(span) && !double.IsInfinity(span) && max > min;
        }

        private void ClampViewToFullRange()
        {
            if (!_hasData || !IsValidView(_fullMin, _fullMax)) return;
            if (!IsValidView(_viewMin, _viewMax))
            {
                ResetView();
                return;
            }
            double fullSpan = _fullMax - _fullMin;
            double viewSpan = _viewMax - _viewMin;
            if (viewSpan > fullSpan)
            {
                double center = _viewMin + viewSpan * 0.5;
                if (double.IsNaN(center) || double.IsInfinity(center)) center = _fullMin + fullSpan * 0.5;
                _viewMin = center - fullSpan * 0.5;
                _viewMax = center + fullSpan * 0.5;
            }
            if (_viewMin < _fullMin)
            {
                double delta = _fullMin - _viewMin;
                _viewMin += delta;
                _viewMax += delta;
            }
            if (_viewMax > _fullMax)
            {
                double delta = _viewMax - _fullMax;
                _viewMin -= delta;
                _viewMax -= delta;
            }
            if (!IsValidView(_viewMin, _viewMax)) ResetView();
        }

        public void ClearData()
        {
            ClearOverlay();
            _x = null;
            _result = null;
            _hasData = false;
            _hoverIndex = -1;
            Invalidate();
            RaiseHoverText("");
        }

public void SetOverlay(double[] x, double[] y, string label)
        {
            if (x == null || y == null || x.Length == 0 || x.Length != y.Length ||
                !IsFiniteArray(x) || !IsFiniteArray(y))
            {
                ClearOverlay();
                return;
            }
            _overlayX = x;
            _overlayY = y;
            _overlayLabel = label ?? "";
            _showOverlay = true;
            Invalidate();
        }

        public void ClearOverlay()
        {
            _overlayX = null;
            _overlayY = null;
            _overlayLabel = "";
            _showOverlay = false;
            Invalidate();
        }

        public void ResetView()
        {
            if (!_hasData || !IsValidView(_fullMin, _fullMax)) return;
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
            if (minSpan <= 0.0 || double.IsNaN(minSpan)) minSpan = fullSpan;
            double maxSpan = fullSpan;
            if (newSpan < minSpan) newSpan = minSpan;
            if (newSpan > maxSpan) newSpan = maxSpan;
            double newMin = anchor - ratio * newSpan;
            _viewMin = newMin;
            _viewMax = newMin + newSpan;
            ClampViewToFullRange();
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
                ClampViewToFullRange();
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
            if (!IsValidView(_viewMin, _viewMax))
            {
                ResetView();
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

        public void SavePlotEmf(string path, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException("width/height");
            XrdAtomicIO.WriteAtomic(path, temp =>
            {
                using (Graphics reference = CreateGraphics())
                {
                    IntPtr hdc = reference.GetHdc();
                    try
                    {
                        using (Metafile metafile = new Metafile(temp, hdc, new Rectangle(0, 0, width, height), MetafileFrameUnit.Pixel))
                        using (Graphics graphics = Graphics.FromImage(metafile))
                        {
                            float scale = Math.Min(width / 1000f, height / 650f);
                            if (scale < 1f) scale = 1f;
                            if (scale > 3f) scale = 3f;
                            Render(graphics, width, height, scale);
                        }
                    }
                    finally
                    {
                        reference.ReleaseHdc(hdc);
                    }
                }
            });
        }

        public void SavePlotPng(string path, int width, int height)
        {
            if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException("width/height");
            XrdAtomicIO.WriteAtomic(path, temp =>
            {
                using (Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    float scale = Math.Min(width / 1000f, height / 650f);
                    if (scale < 1f) scale = 1f;
                    if (scale > 2.2f) scale = 2.2f;
                    Render(graphics, width, height, scale);
                    bitmap.Save(temp, ImageFormat.Png);
                }
            });
        }

        private void DrawOverlaySeries(Graphics g, RectangleF plot, double[] ox, double[] oy, Color color, float thickness, double yMin, double yMax, double xMin, double xMax)
{
    if (ox == null || oy == null || ox.Length < 2) return;
    double xSpan = xMax - xMin;
    double ySpan = yMax - yMin;
    if (xSpan <= 0 || ySpan <= 0 || double.IsInfinity(xSpan) || double.IsInfinity(ySpan) ||
        double.IsNaN(xSpan) || double.IsNaN(ySpan)) return;
    List<PointF> pts = new List<PointF>();
    for (int i = 0; i < ox.Length; i++)
    {
        if (ox[i] < xMin || ox[i] > xMax) continue;
        float px = plot.Left + (float)((ox[i] - xMin) / xSpan * plot.Width);
        float py = plot.Bottom - (float)((oy[i] - yMin) / ySpan * plot.Height);
        if (float.IsNaN(px) || float.IsInfinity(px) || float.IsNaN(py) || float.IsInfinity(py)) continue;
        pts.Add(new PointF(px, py));
    }
    if (pts.Count < 2) return;
    using (Pen pen = new Pen(color, thickness))
    {
        pen.LineJoin = LineJoin.Round;
        pen.DashStyle = DashStyle.Dash;
        GraphicsState state = g.Save();
        g.SetClip(plot);
        g.DrawLines(pen, pts.ToArray());
        g.Restore(state);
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
                using (Font font = new Font(Theme.UiFont.FontFamily, 10.5f * scale))
                using (SolidBrush brush = new SolidBrush(Theme.MutedText))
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
            if (!IsValidView(xMin, xMax))
            {
                xMin = _fullMin;
                xMax = _fullMax;
                _viewMin = xMin;
                _viewMax = xMax;
            }
            if (!IsValidView(xMin, xMax)) return;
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
            if (_showOverlay && _overlayX != null && _overlayY != null && _overlayX.Length == _overlayY.Length)
            {
                // The overlay shares the top panel with Original/Baseline: its
                // visible values must contribute to the Y range or a reference
                // pattern with another intensity scale can be clipped away.
                for (int i = 0; i < _overlayX.Length; i++)
                {
                    double ox = _overlayX[i];
                    if (ox < xMin || ox > xMax) continue;
                    UpdateRange(_overlayY[i], ref min1, ref max1);
                }
            }
            if (min1 > max1) { min1 = 0; max1 = 1; }
            if (min2 > max2) { min2 = 0; max2 = 1; }
            PadRange(ref min1, ref max1);
            PadRange(ref min2, ref max2);

            DrawPanelFrameAndTicks(g, topPlot, xMin, xMax, min1, max1, scale, false);
            DrawPanelFrameAndTicks(g, bottomPlot, xMin, xMax, min2, max2, scale, true);

            using (Font titleFont = new Font(Theme.UiFont.FontFamily, 9.5f * scale, FontStyle.Bold))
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

            if (_showOverlay && _overlayX != null && _overlayY != null)
            {
                DrawOverlaySeries(g, topPlot, _overlayX, _overlayY, Theme.PlotOverlay, 1.6f * scale, min1, max1, xMin, xMax);
            }

            DrawZeroLine(g, bottomPlot, min2, max2, scale);

            if (_hoverIndex >= 0 && _hoverIndex < _x.Length && _x[_hoverIndex] >= xMin && _x[_hoverIndex] <= xMax)
            {
                float hx = topPlot.Left + (float)((_x[_hoverIndex] - xMin) / (xMax - xMin) * topPlot.Width);
                using (Pen hoverPen = new Pen(Color.FromArgb(150, Theme.BorderStrong), 1f))
                {
                    hoverPen.DashStyle = DashStyle.Dash;
                    g.DrawLine(hoverPen, hx, topPlot.Top, hx, topPlot.Bottom);
                    g.DrawLine(hoverPen, hx, bottomPlot.Top, hx, bottomPlot.Bottom);
                }
            }

            LegendEntry[] topEntries;
            if (_showBaseline)
            {
                if (_showOverlay)
                {
                    topEntries = new LegendEntry[]
                    {
                        new LegendEntry(L.T("Original"), OriginalColor),
                        new LegendEntry(L.T("Baseline"), BaselineColor),
                        new LegendEntry(_overlayLabel.Length > 0 ? _overlayLabel : L.T("Reference"), Theme.PlotOverlay)
                    };
                }
                else
                {
                    topEntries = new LegendEntry[]
                    {
                        new LegendEntry(L.T("Original"), OriginalColor),
                        new LegendEntry(L.T("Baseline"), BaselineColor)
                    };
                }
            }
            else
            {
                if (_showOverlay)
                {
                    topEntries = new LegendEntry[]
                    {
                        new LegendEntry(L.T("Original"), OriginalColor),
                        new LegendEntry(_overlayLabel.Length > 0 ? _overlayLabel : L.T("Reference"), Theme.PlotOverlay)
                    };
                }
                else
                {
                    topEntries = new LegendEntry[] { new LegendEntry(L.T("Original"), OriginalColor) };
                }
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

            using (Font axisFont = new Font(Theme.UiFont.FontFamily, 9f * scale))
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
            if (double.IsNaN(min) || double.IsInfinity(min) ||
                double.IsNaN(max) || double.IsInfinity(max))
            {
                min = 0.0;
                max = 1.0;
                return;
            }
            double span = max - min;
            if (double.IsNaN(span) || double.IsInfinity(span))
            {
                min = 0.0;
                max = 1.0;
                return;
            }
            if (span <= 0.0)
            {
                double pad = Math.Max(1.0, Math.Abs(min) * 0.1);
                if (double.IsNaN(pad) || double.IsInfinity(pad) ||
                    double.IsInfinity(min - pad) || double.IsInfinity(max + pad))
                {
                    min = 0.0;
                    max = 1.0;
                    return;
                }
                min -= pad;
                max += pad;
                return;
            }
            double padding = span * 0.06;
            if (double.IsNaN(padding) || double.IsInfinity(padding) ||
                double.IsInfinity(min - padding) || double.IsInfinity(max + padding))
            {
                min = 0.0;
                max = 1.0;
                return;
            }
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
            if (!IsValidView(xMin, xMax) || !IsValidView(yMin, yMax)) return;
            using (Pen gridPen = new Pen(GridColor, 1f))
            using (Pen framePen = new Pen(AxisColor, 1f))
            using (Font tickFont = new Font(Theme.UiFont.FontFamily, 8f * scale))
            using (SolidBrush textBrush = new SolidBrush(Theme.MutedText))
            using (StringFormat far = new StringFormat())
            using (StringFormat center = new StringFormat())
            {
                far.Alignment = StringAlignment.Far;
                far.LineAlignment = StringAlignment.Center;
                center.Alignment = StringAlignment.Center;
                center.LineAlignment = StringAlignment.Near;

                double xStep = NiceStep(xMax - xMin, 6);
                double xFirst = Math.Ceiling(xMin / xStep) * xStep;
                double tick = xFirst;
                for (int i = 0; i < 64 && tick <= xMax; i++)
                {
                    float px = plot.Left + (float)((tick - xMin) / (xMax - xMin) * plot.Width);
                    g.DrawLine(gridPen, px, plot.Top, px, plot.Bottom);
                    if (showXLabels)
                    {
                        g.DrawString(FormatTick(tick, xStep), tickFont, textBrush,
                            new RectangleF(px - 40f * scale, plot.Bottom + 4f * scale, 80f * scale, 18f * scale), center);
                    }
                    double next = tick + xStep;
                    if (!(next > tick) || double.IsInfinity(next) || double.IsNaN(next)) break;
                    tick = next;
                }

                double yStep = NiceStep(yMax - yMin, 5);
                double yFirst = Math.Ceiling(yMin / yStep) * yStep;
                tick = yFirst;
                for (int i = 0; i < 64 && tick <= yMax; i++)
                {
                    float py = plot.Bottom - (float)((tick - yMin) / (yMax - yMin) * plot.Height);
                    g.DrawLine(gridPen, plot.Left, py, plot.Right, py);
                    g.DrawString(FormatTick(tick, yStep), tickFont, textBrush,
                        new RectangleF(plot.Left - 64f * scale, py - 9f * scale, 58f * scale, 18f * scale), far);
                    double next = tick + yStep;
                    if (!(next > tick) || double.IsInfinity(next) || double.IsNaN(next)) break;
                    tick = next;
                }

                g.DrawRectangle(framePen, plot.X, plot.Y, plot.Width, plot.Height);
                if (showXLabels)
                {
                    // Short tick marks on the bottom axis.
                    tick = xFirst;
                    for (int i = 0; i < 64 && tick <= xMax; i++)
                    {
                        float px = plot.Left + (float)((tick - xMin) / (xMax - xMin) * plot.Width);
                        g.DrawLine(framePen, px, plot.Bottom, px, plot.Bottom + 4f * scale);
                        double next = tick + xStep;
                        if (!(next > tick) || double.IsInfinity(next) || double.IsNaN(next)) break;
                        tick = next;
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
            double xSpan = _viewMax - _viewMin;
            double ySpan = yMax - yMin;
            if (xSpan <= 0.0 || ySpan <= 0.0 || double.IsInfinity(xSpan) || double.IsInfinity(ySpan) ||
                double.IsNaN(xSpan) || double.IsNaN(ySpan)) return;
            PointF[] points = PlotSeriesBuilder.Build(plot, _x, values, _viewMin, xSpan, yMin, ySpan, start, end);
            if (points.Length == 0) return;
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
            double span = yMax - yMin;
            if (yMin > 0.0 || yMax < 0.0 || span <= 0.0 || double.IsInfinity(span) || double.IsNaN(span)) return;
            float py = plot.Bottom - (float)((0.0 - yMin) / span * plot.Height);
            using (Pen pen = new Pen(Color.FromArgb(210, Theme.BorderStrong), 1f * scale))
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

            using (Font font = new Font(Theme.UiFont.FontFamily, 8.25f * scale))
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

                using (SolidBrush background = new SolidBrush(Color.FromArgb(240, Theme.Surface)))
                using (Pen border = new Pen(Theme.Border, 1f * scale))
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
            if (raw <= 0.0 || double.IsNaN(raw) || double.IsInfinity(raw)) return 1.0;
            double exponent = Math.Floor(Math.Log10(raw));
            double power = Math.Pow(10.0, exponent);
            if (power <= 0.0 || double.IsInfinity(power) || double.IsNaN(power)) return 1.0;
            double fraction = raw / power;
            if (double.IsNaN(fraction) || double.IsInfinity(fraction)) return 1.0;
            double nice;
            if (fraction <= 1.0) nice = 1.0;
            else if (fraction <= 2.0) nice = 2.0;
            else if (fraction <= 5.0) nice = 5.0;
            else nice = 10.0;
            double step = nice * power;
            return step > 0.0 && !double.IsInfinity(step) && !double.IsNaN(step) ? step : 1.0;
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

    internal static class PlotSeriesBuilder
    {
        // Builds screen-space points for one series. Dense scans are reduced to
        // per-pixel-column buckets (first/min/max/last point of each column) so
        // peaks stay visible while paint allocations and draw calls stay small.
        public static PointF[] Build(RectangleF plot, double[] xValues, double[] values,
            double viewMin, double xSpan, double yMin, double ySpan, int start, int end)
        {
            int count = end - start + 1;
            if (count <= 0) return new PointF[0];
            int maxRaw = Math.Max(64, (int)Math.Ceiling(plot.Width) * 2);
            if (count <= maxRaw)
            {
                PointF[] raw = new PointF[count];
                for (int k = 0; k < count; k++)
                {
                    int i = start + k;
                    float px = (float)(plot.Left + (xValues[i] - viewMin) / xSpan * plot.Width);
                    float py = (float)(plot.Bottom - (values[i] - yMin) / ySpan * plot.Height);
                    if (float.IsNaN(px) || float.IsInfinity(px) || float.IsNaN(py) || float.IsInfinity(py)) return new PointF[0];
                    raw[k] = new PointF(px, py);
                }
                return raw;
            }
            List<PointF> points = new List<PointF>(maxRaw * 2 + 4);
            int currentColumn = int.MinValue;
            int bucketStart = start;
            int bucketEnd = start;
            int minIndex = start;
            int maxIndex = start;
            for (int i = start; i <= end; i++)
            {
                int column = (int)Math.Floor((xValues[i] - viewMin) / xSpan * plot.Width);
                if (currentColumn == int.MinValue)
                {
                    currentColumn = column;
                    bucketStart = bucketEnd = minIndex = maxIndex = i;
                }
                else if (column != currentColumn)
                {
                    AddBucket(points, plot, xValues, values, bucketStart, bucketEnd, minIndex, maxIndex, viewMin, xSpan, yMin, ySpan);
                    currentColumn = column;
                    bucketStart = bucketEnd = minIndex = maxIndex = i;
                }
                else
                {
                    bucketEnd = i;
                    if (values[i] < values[minIndex]) minIndex = i;
                    if (values[i] > values[maxIndex]) maxIndex = i;
                }
            }
            if (currentColumn != int.MinValue)
            {
                AddBucket(points, plot, xValues, values, bucketStart, bucketEnd, minIndex, maxIndex, viewMin, xSpan, yMin, ySpan);
            }
            return points.ToArray();
        }

        private static void AddBucket(List<PointF> points, RectangleF plot, double[] xValues, double[] values,
            int bucketStart, int bucketEnd, int minIndex, int maxIndex,
            double viewMin, double xSpan, double yMin, double ySpan)
        {
            int[] indices = new int[] { bucketStart, minIndex, maxIndex, bucketEnd };
            Array.Sort(indices);
            int previous = -1;
            for (int k = 0; k < indices.Length; k++)
            {
                int i = indices[k];
                if (i == previous) continue;
                previous = i;
                float px = (float)(plot.Left + (xValues[i] - viewMin) / xSpan * plot.Width);
                float py = (float)(plot.Bottom - (values[i] - yMin) / ySpan * plot.Height);
                if (float.IsNaN(px) || float.IsInfinity(px) || float.IsNaN(py) || float.IsInfinity(py)) continue;
                points.Add(new PointF(px, py));
            }
        }
    }
}
