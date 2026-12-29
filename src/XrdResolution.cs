using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Xplore
{
    internal sealed class InstrumentResolution
    {
        public string SourceFile = "";
        public bool HasCaglioti;
        public double U;
        public double V;
        public double W;
        public double X;
        public double Y;
        public bool HasZero;
        public double Zero;
        public double[] TwoTheta = new double[0];
        public double[] Fwhm = new double[0];
        public double[] Eta = new double[0];

        public bool UsesFixedProfile
        {
            get { return HasCaglioti || TwoTheta.Length > 0; }
        }

        public static InstrumentResolution Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new InvalidOperationException(L.T("Instrumental resolution file does not exist."));
            }
            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(Path.GetFileName(path) + ": " + ex.Message);
            }
            return Parse(text, path);
        }

        public static InstrumentResolution Parse(string text, string path)
        {
            InstrumentResolution res = new InstrumentResolution();
            res.SourceFile = path ?? "";
            List<double[]> rows = new List<double[]>();
            int tableWidth = -1;
            HashSet<string> cagliotiKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = StripComment(lines[i]).Trim();
                if (line.Length == 0) continue;

                double[] nums = ParseNumbers(line);
                if (nums == null)
                {
                    // May be a keyword line or a non-numeric header such as
                    // "x,FWHM" / "2theta FWHM eta"; headers without any valid
                    // keyword=value pair are ignored.
                    TryParseKeywords(line, res, cagliotiKeys);
                    continue;
                }
                if (nums.Length == 2 || nums.Length == 3)
                {
                    if (tableWidth < 0) tableWidth = nums.Length;
                    else if (tableWidth != nums.Length)
                    {
                        throw new InvalidOperationException(L.T(
                            "Inconsistent instrumental resolution table: all rows must have the same number of columns."));
                    }
                    if (nums[1] <= 0.0)
                    {
                        throw new InvalidOperationException(L.F("Invalid instrumental profile FWHM on line {0}.", i + 1));
                    }
                    rows.Add(nums);
                }
                else if (nums.Length == 5)
                {
                    res.U = nums[0];
                    res.V = nums[1];
                    res.W = nums[2];
                    res.X = nums[3];
                    res.Y = nums[4];
                    cagliotiKeys.Add("U");
                    cagliotiKeys.Add("V");
                    cagliotiKeys.Add("W");
                    cagliotiKeys.Add("X");
                    cagliotiKeys.Add("Y");
                }
            }

            if (cagliotiKeys.Count > 0)
            {
                List<string> missing = new List<string>();
                AddMissingKey(missing, cagliotiKeys, "U");
                AddMissingKey(missing, cagliotiKeys, "V");
                AddMissingKey(missing, cagliotiKeys, "W");
                AddMissingKey(missing, cagliotiKeys, "X");
                AddMissingKey(missing, cagliotiKeys, "Y");
                if (missing.Count > 0)
                {
                    throw new InvalidOperationException(L.F("Incomplete Caglioti configuration; missing: {0}.", string.Join(", ", missing.ToArray())));
                }
                res.HasCaglioti = true;
            }

            if (rows.Count >= 1)
            {
                bool allRowsHaveEta = tableWidth == 3;
                rows.Sort(delegate(double[] a, double[] b)
                {
                    if (a[0] < b[0]) return -1;
                    if (a[0] > b[0]) return 1;
                    return 0;
                });
                List<double> xs = new List<double>();
                List<double> fs = new List<double>();
                List<double> es = new List<double>();
                for (int i = 0; i < rows.Count; i++)
                {
                    if (xs.Count > 0 && Math.Abs(xs[xs.Count - 1] - rows[i][0]) < 1e-9) continue;
                    xs.Add(rows[i][0]);
                    fs.Add(rows[i][1]);
                    if (allRowsHaveEta) es.Add(rows[i][2]);
                }
                res.TwoTheta = xs.ToArray();
                res.Fwhm = fs.ToArray();
                if (allRowsHaveEta) res.Eta = es.ToArray();
            }

            if (!res.HasCaglioti && res.TwoTheta.Length == 0 && !res.HasZero)
            {
                throw new InvalidOperationException(
                    L.T("Instrumental resolution file contains no usable profile parameters, 2theta/FWHM table, or zero shift."));
            }
            return res;
        }

        private static void AddMissingKey(List<string> missing, HashSet<string> keys, string key)
        {
            if (!keys.Contains(key)) missing.Add(key);
        }

        public bool TryGetProfile(double twoThetaDeg, out double fwhm, out double eta)
        {
            fwhm = 0.0;
            // A negative eta marks a FWHM-only table; the refinement state's
            // X/Y profile then determines the Lorentzian mixing fraction.
            eta = -1.0;
            if (double.IsNaN(twoThetaDeg) || double.IsInfinity(twoThetaDeg)) return false;

            if (TwoTheta.Length > 0)
            {
                if (Fwhm.Length != TwoTheta.Length) return false;
                fwhm = PositiveFinite(Interpolate(TwoTheta, Fwhm, twoThetaDeg));
                if (Eta.Length == TwoTheta.Length)
                {
                    eta = Clamp01(Interpolate(TwoTheta, Eta, twoThetaDeg));
                }
                return true;
            }
            if (HasCaglioti)
            {
                double theta = twoThetaDeg * Math.PI / 360.0;
                double tanTheta = Math.Tan(theta);
                double cosTheta = Math.Cos(theta);
                if (!double.IsNaN(cosTheta) && cosTheta < 1e-6) cosTheta = 1e-6;
                double gg2 = U * tanTheta * tanTheta + V * tanTheta + W;
                if (double.IsNaN(gg2) || double.IsInfinity(gg2) || gg2 < 1e-8) gg2 = 1e-8;
                double fg = Math.Sqrt(gg2);
                double fl = X * tanTheta + Y / cosTheta;
                if (double.IsNaN(fl) || double.IsInfinity(fl) || fl < 1e-6) fl = 1e-6;
                double calculated = PatternEvaluator.TchFwhm(fg, fl);
                if (double.IsNaN(calculated) || double.IsInfinity(calculated) || calculated <= 0.0) return false;
                fwhm = calculated;
                double rMix = fl / fwhm;
                if (double.IsNaN(rMix) || double.IsInfinity(rMix)) rMix = 0.0;
                if (rMix < 0.0) rMix = 0.0;
                if (rMix > 1.0) rMix = 1.0;
                eta = 1.36603 * rMix - 0.47719 * rMix * rMix + 0.11116 * rMix * rMix * rMix;
                eta = Clamp01(eta);
                return true;
            }
            return false;
        }

        private static double PositiveFinite(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 1e-6) return 1e-6;
            return value;
        }

        public string Summary()
        {
            StringBuilder sb = new StringBuilder();
            if (HasCaglioti)
            {
                sb.Append("Caglioti U=" + Format(U) + " V=" + Format(V) + " W=" + Format(W) +
                          " X=" + Format(X) + " Y=" + Format(Y));
            }
            if (TwoTheta.Length > 0)
            {
                if (sb.Length > 0) sb.Append("; ");
                sb.Append("profile table " + TwoTheta.Length.ToString(CultureInfo.InvariantCulture) + " points");
            }
            return sb.ToString();
        }

        private static string Format(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }

        private static bool TryParseKeywords(string line, InstrumentResolution res, HashSet<string> cagliotiKeys)
        {
            string[] tokens = line.Split(new char[] { ' ', '\t', ',', '=' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> keys = new List<string>();
            List<double> values = new List<double>();
            string malformedKey = null;
            int i = 0;
            while (i < tokens.Length)
            {
                string key = tokens[i];
                if (IsKeyword(key))
                {
                    double value;
                    if (i + 1 >= tokens.Length || !TryParseDouble(tokens[i + 1], out value))
                    {
                        if (malformedKey == null) malformedKey = key;
                        i++;
                    }
                    else
                    {
                        keys.Add(key);
                        values.Add(value);
                        i += 2;
                    }
                }
                else
                {
                    i++;
                }
            }
            if (keys.Count == 0) return false;
            if (malformedKey != null)
            {
                throw new InvalidOperationException(L.F("Invalid or missing value for instrumental keyword '{0}'.", malformedKey));
            }
            for (int k = 0; k < keys.Count; k++)
            {
                AssignKeyword(keys[k], values[k], res, cagliotiKeys);
            }
            return true;
        }

        private static bool IsKeyword(string token)
        {
            string key = NormalizeKey(token);
            switch (key)
            {
                case "u":
                case "gu":
                case "cagliotiu":
                case "v":
                case "gv":
                case "cagliotiv":
                case "w":
                case "gw":
                case "cagliotiw":
                case "x":
                case "lx":
                case "profilex":
                case "y":
                case "ly":
                case "profiley":
                case "zero":
                case "zeroshift":
                    return true;
            }
            return false;
        }

        private static string NormalizeKey(string token)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < token.Length; i++)
            {
                char c = char.ToLowerInvariant(token[i]);
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static void AssignKeyword(string token, double value, InstrumentResolution res, HashSet<string> cagliotiKeys)
        {
            string key = NormalizeKey(token);
            switch (key)
            {
                case "u":
                case "gu":
                case "cagliotiu":
                    res.U = value;
                    cagliotiKeys.Add("U");
                    break;
                case "v":
                case "gv":
                case "cagliotiv":
                    res.V = value;
                    cagliotiKeys.Add("V");
                    break;
                case "w":
                case "gw":
                case "cagliotiw":
                    res.W = value;
                    cagliotiKeys.Add("W");
                    break;
                case "x":
                case "lx":
                case "profilex":
                    res.X = value;
                    cagliotiKeys.Add("X");
                    break;
                case "y":
                case "ly":
                case "profiley":
                    res.Y = value;
                    cagliotiKeys.Add("Y");
                    break;
                case "zero":
                case "zeroshift":
                    res.Zero = value;
                    res.HasZero = true;
                    break;
            }
        }

        private static string StripComment(string line)
        {
            int cut = line.Length;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '#' || c == ';' || c == '!' || c == '%')
                {
                    cut = i;
                    break;
                }
                if (c == '/' && i + 1 < line.Length && line[i + 1] == '/')
                {
                    cut = i;
                    break;
                }
            }
            return line.Substring(0, cut);
        }

        private static double[] ParseNumbers(string line)
        {
            string[] tokens = line.Split(new char[] { ' ', '\t', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            if (tokens.Length == 0) return null;
            double[] values = new double[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!TryParseDouble(tokens[i], out values[i])) return null;
            }
            return values;
        }

        private static bool TryParseDouble(string text, out double value)
        {
            value = 0.0;
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();
            if (!double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static double Interpolate(double[] xs, double[] ys, double x)
        {
            int n = xs.Length;
            if (n == 0 || ys.Length != n) return 0.0;
            if (n == 1 || x <= xs[0]) return ys[0];
            if (x >= xs[n - 1]) return ys[n - 1];
            for (int i = 1; i < n; i++)
            {
                if (x <= xs[i])
                {
                    double span = xs[i] - xs[i - 1];
                    if (!double.IsNaN(span) && span > 0.0 && !double.IsInfinity(span))
                    {
                        double t = (x - xs[i - 1]) / span;
                        if (!double.IsNaN(t) && !double.IsInfinity(t))
                        {
                            // Weighted form avoids overflow in ys[i] - ys[i - 1].
                            return (1.0 - t) * ys[i - 1] + t * ys[i];
                        }
                    }
                    return ys[i];
                }
            }
            return ys[n - 1];
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value) || value <= 0.0) return 0.0;
            if (double.IsInfinity(value) || value >= 1.0) return 1.0;
            return value;
        }
    }
}
