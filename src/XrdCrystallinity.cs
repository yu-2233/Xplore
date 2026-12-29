using System;
using System.Globalization;
using System.Text;

namespace Xplore
{
    internal static class XrdCrystallinity
    {
        // Crystallinity index by peak-area method (Jade convention):
        // C = Ac / (Ac + Aa), where Ac is the area above a threshold and Aa is
        // the remaining area under the baseline-corrected curve. Each interval
        // is split at its threshold crossing before trapezoidal integration.
        public static string BuildReport(double[] x, double[] yCorrected, double thresholdFraction)
        {
            if (x == null || yCorrected == null || x.Length != yCorrected.Length || x.Length < 3)
            {
                return Failure(L.T("At least three matching X/Y data points are required."));
            }
            if (!IsFinite(thresholdFraction) || thresholdFraction <= 0.0 || thresholdFraction >= 1.0)
            {
                return Failure(L.T("Threshold fraction must be finite and strictly between 0 and 1."));
            }

            double max = 0.0;
            for (int i = 0; i < x.Length; i++)
            {
                if (!IsFinite(x[i])) return Failure(L.F("X value at index {0} is not finite.", i));
                if (!IsFinite(yCorrected[i])) return Failure(L.F("Intensity at index {0} is not finite.", i));
                if (yCorrected[i] < 0.0)
                {
                    throw new ArgumentException(L.F("Intensity at index {0} is negative.", i));
                }
                if (yCorrected[i] > max) max = yCorrected[i];
                if (i > 0 && x[i] <= x[i - 1])
                {
                    return Failure(L.F("X values must be strictly increasing; check index {0}.", i));
                }
            }

            double threshold = max * thresholdFraction;
            if (!IsFinite(threshold)) return Failure(L.T("Threshold intensity is outside the supported range."));

            double totalArea = 0.0;
            double peakArea = 0.0;
            for (int i = 1; i < x.Length; i++)
            {
                double dx = x[i] - x[i - 1];
                if (!IsFinite(dx) || dx <= 0.0)
                {
                    return Failure(L.F("X interval ending at index {0} is outside the supported range.", i));
                }

                double y0 = yCorrected[i - 1];
                double y1 = yCorrected[i];
                totalArea += 0.5 * (y0 + y1) * dx;
                if (!IsFinite(totalArea)) return Failure(L.T("Total integrated area is outside the supported range."));

                double peakSegment = 0.0;
                if (y0 >= threshold && y1 >= threshold)
                {
                    peakSegment = 0.5 * (y0 + y1) * dx;
                }
                else if (y0 < threshold && y1 < threshold)
                {
                    peakSegment = 0.0;
                }
                else
                {
                    // Split at the crossing. For a rising segment the crossing
                    // fraction is the below-threshold part; for a falling segment
                    // it is the above-threshold part.
                    double crossingFraction = (threshold - y0) / (y1 - y0);
                    crossingFraction = Math.Max(0.0, Math.Min(1.0, crossingFraction));
                    double aboveFraction;
                    double above0;
                    double above1;
                    if (y1 > y0)
                    {
                        aboveFraction = 1.0 - crossingFraction;
                        above0 = threshold;
                        above1 = y1;
                    }
                    else
                    {
                        aboveFraction = crossingFraction;
                        above0 = y0;
                        above1 = threshold;
                    }
                    peakSegment = 0.5 * (above0 + above1) * dx * aboveFraction;
                }
                peakArea += peakSegment;
                if (!IsFinite(peakArea)) return Failure(L.T("Peak integrated area is outside the supported range."));
            }

            double crystallinity = totalArea > 0.0 ? peakArea / totalArea * 100.0 : 0.0;
            // Round-off or a degenerate threshold must never produce an unphysical index.
            crystallinity = Math.Max(0.0, Math.Min(100.0, crystallinity));

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Crystallinity analysis (peak-area method)");
            sb.AppendLine("=========================================");
            sb.AppendLine("Points: " + x.Length);
            sb.AppendLine("Threshold fraction of max: " + thresholdFraction.ToString("0.00", CultureInfo.InvariantCulture));
            sb.AppendLine("Threshold intensity: " + threshold.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("Total area (corrected): " + totalArea.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("Peak (crystalline) area: " + peakArea.ToString("0.0", CultureInfo.InvariantCulture));
            sb.AppendLine("Crystallinity index: " + crystallinity.ToString("0.0", CultureInfo.InvariantCulture) + " %");
            sb.AppendLine();
            sb.AppendLine("Note: intervals are split at threshold crossings before trapezoidal integration.");
            sb.AppendLine("For publication-grade results, use full-pattern peak deconvolution.");
            return sb.ToString();
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static string Failure(string message)
        {
            return L.T("Crystallinity analysis failed: ") + L.T(message);
        }
    }
}
