using System;
using System.Globalization;

namespace Xplore
{
    internal static class XrdKa2Strip
    {
        internal static bool TryReadMetadata(XrdScan scan, out double lambda1, out double lambda2, out double ratio)
        {
            lambda1 = 0.0;
            lambda2 = 0.0;
            ratio = 0.0;
            if (scan == null || scan.Metadata == null) return false;
            string lambda1Text;
            string lambda2Text;
            string ratioText;
            if (!scan.Metadata.TryGetValue("kalpha1_angstrom", out lambda1Text) ||
                !scan.Metadata.TryGetValue("kalpha2_angstrom", out lambda2Text) ||
                !scan.Metadata.TryGetValue("kalpha2_kalpha1_ratio", out ratioText))
            {
                return false;
            }
            return TryParseFinite(lambda1Text, out lambda1) && lambda1 > 0.0 &&
                   TryParseFinite(lambda2Text, out lambda2) && lambda2 > lambda1 &&
                   TryParseFinite(ratioText, out ratio) && ratio > 0.0 && ratio <= 1.0;
        }

        private static bool TryParseFinite(string text, out double value)
        {
            return double.TryParse((text ?? "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
                   !double.IsNaN(value) && !double.IsInfinity(value);
        }

        // Rachinger K-alpha2 stripping. Given observed pattern (x,y) with a
        // K-alpha1/K-alpha2 doublet, produce a K-alpha1-only pattern.
        // At a measured angle 2theta, the K-alpha2 contribution comes from the
        // K-alpha1 reflection at the lower angle 2theta' with
        // sin(theta') = sin(theta) * lambda1 / lambda2, so
        //   I1(2theta) = Iobs(2theta) - ratio * I1(2theta').
        // Processing in ascending 2theta makes every corrected I1(2theta')
        // available before it is needed (true Rachinger recursion). Only points
        // whose mapped lower angle lies inside the measured range are corrected;
        // lower-angle points without coverage are left unchanged.
        public static void Strip(double[] x, double[] y, double lambda1, double lambda2, double ratio, out double[] outX, out double[] outY)
        {
            outX = null;
            outY = null;

            // Check null before cloning or indexing either array.
            if (x == null) throw new ArgumentNullException("x", L.T("X values must not be null."));
            if (y == null) throw new ArgumentNullException("y", L.T("Y values must not be null."));
            if (x.Length != y.Length) throw new ArgumentException(L.T("X and Y arrays must have the same length."));
            if (x.Length < 3) throw new ArgumentException(L.T("At least three data points are required."));
            if (!IsFinite(lambda1) || lambda1 <= 0.0 || !IsFinite(lambda2) || lambda2 <= lambda1 || !IsFinite(ratio) || ratio <= 0.0 || ratio > 1.0)
            {
                throw new ArgumentException(L.T("Kα2 ratio must be between 0 and 1, and lambda2 must be greater than lambda1."));
            }
            double wavelengthRatio = lambda2 / lambda1;
            if (!IsFinite(wavelengthRatio) || wavelengthRatio <= 1.0)
            {
                throw new ArgumentException(L.T("The wavelength ratio must be finite and greater than 1."));
            }

            for (int i = 0; i < x.Length; i++)
            {
                if (!IsFinite(x[i]) || !IsFinite(y[i]))
                {
                    throw new ArgumentException(L.F("X and Y values at index {0} must be finite.", i));
                }
                if (x[i] < 0.0 || x[i] > 180.0)
                {
                    throw new ArgumentException(L.F("X value at index {0} must be within [0, 180] degrees.", i));
                }
                if (i > 0 && x[i] <= x[i - 1])
                {
                    throw new ArgumentException(L.F("X values must be strictly increasing; check index {0}.", i));
                }
            }

            outX = (double[])x.Clone();
            double[] result = (double[])y.Clone();
            for (int i = 0; i < x.Length; i++)
            {
                // sin(theta_lower) = sin(theta) * lambda1 / lambda2; x is 2theta.
                double theta = x[i] * Math.PI / 360.0;
                double sinT = Math.Sin(theta);
                if (sinT <= 0.0) continue;
                double sinLower = sinT / wavelengthRatio;
                if (!IsFinite(sinLower) || sinLower <= 0.0 || sinLower >= 1.0) continue;
                double lowerTwoTheta = 2.0 * Math.Asin(sinLower) * 180.0 / Math.PI;
                if (!IsFinite(lowerTwoTheta)) continue;
                // Do not invent extrapolated intensities below the measured range.
                if (lowerTwoTheta < x[0]) continue;

                double lowerCorrected = InterpolateCorrected(x, y, result, i, lowerTwoTheta, ratio);
                if (!IsFinite(lowerCorrected))
                {
                    throw new ArgumentException(L.T("K-alpha2 interpolation produced a non-finite intensity."));
                }
                double value = y[i] - ratio * lowerCorrected;
                if (!IsFinite(value)) throw new ArgumentException(L.T("K-alpha2 correction overflowed the supported range."));
                if (value < 0.0) value = 0.0;
                result[i] = value;
            }
            outY = result;
        }

        private static double InterpolateCorrected(double[] x, double[] observed, double[] corrected, int current, double target, double ratio)
        {
            // target < x[current]; entries [0, current-1] are already corrected.
            int lo = 0;
            int hi = current;
            while (hi - lo > 1)
            {
                int mid = lo + (hi - lo) / 2;
                if (x[mid] <= target) lo = mid; else hi = mid;
            }
            if (hi >= current)
            {
                // target lies between x[current-1] and x[current]. The corrected
                // value at x[current] itself depends on this interpolation:
                //   v = (1-t)*corrected[current-1] + t*(observed[current] - ratio*v)
                // which solves to the expression below.
                double span = x[current] - x[lo];
                double t = Math.Abs(span) > 0.0 ? (target - x[lo]) / span : 0.0;
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;
                return ((1.0 - t) * corrected[lo] + t * observed[current]) / (1.0 + t * ratio);
            }
            double dx = x[hi] - x[lo];
            double f = Math.Abs(dx) > 0.0 ? (target - x[lo]) / dx : 0.0;
            if (f < 0.0) f = 0.0;
            if (f > 1.0) f = 1.0;
            return (1.0 - f) * corrected[lo] + f * corrected[hi];
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
