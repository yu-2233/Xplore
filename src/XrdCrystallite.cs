using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xplore
{
    internal static class XrdCrystallite
    {
        public static string BuildReport(RefineResult result, double instrumentalFwhmDeg, double shapeFactor)
        {
            if (!IsFinite(instrumentalFwhmDeg) || instrumentalFwhmDeg < 0.0)
            {
                throw new ArgumentException("instrumentalFwhmDeg", L.T("Instrumental FWHM must be finite and >= 0."));
            }
            if (!IsFinite(shapeFactor) || shapeFactor <= 0.0)
            {
                throw new ArgumentException("shapeFactor", L.T("Shape factor must be finite and > 0."));
            }
            if (result == null || result.Peaks == null || result.Peaks.Count == 0) return "No peaks available.";

            double lambda = result.Wavelength;
            if (!IsFinite(lambda)) throw new ArgumentException(L.T("Wavelength must be finite."));
            if (lambda <= 0.0) lambda = 1.5406;
            double k = shapeFactor;
            double instRad = instrumentalFwhmDeg * Math.PI / 180.0;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Crystallite size analysis (Scherrer / Williamson-Hall)");
            sb.AppendLine("====================================================");
            sb.AppendLine("Wavelength (A): " + lambda.ToString("R", CultureInfo.InvariantCulture));
            sb.AppendLine("Shape factor K: " + k.ToString("R", CultureInfo.InvariantCulture));
            sb.AppendLine("Instrumental FWHM (deg): " + instrumentalFwhmDeg.ToString("R", CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("Peak  2theta(deg)  FWHM(deg)  beta_corr(rad)  Scherrer D (nm)  d (A)  status");
            sb.AppendLine("----  ------------  ---------  --------------  ---------------  -----  -----------------------");

            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            int unavailableCount = 0;
            for (int i = 0; i < result.Peaks.Count; i++)
            {
                RefinePeak p = result.Peaks[i];
                string twoThetaText = "N/A";
                string fwhmText = "N/A";
                string betaText = "N/A";
                string dText = "N/A";
                string spacingText = "N/A";
                string status;

                if (p == null)
                {
                    status = "invalid peak";
                    unavailableCount++;
                }
                else
                {
                    double twoTheta = p.TwoTheta;
                    double fwhmDeg = p.Fwhm;
                    twoThetaText = IsFinite(twoTheta) ? twoTheta.ToString("0.0000", CultureInfo.InvariantCulture) : "N/A";
                    fwhmText = IsFinite(fwhmDeg) ? fwhmDeg.ToString("0.0000", CultureInfo.InvariantCulture) : "N/A";
                    spacingText = IsFinite(p.D) && p.D > 0.0 ? p.D.ToString("0.0000", CultureInfo.InvariantCulture) : "N/A";

                    if (!IsFinite(twoTheta) || twoTheta <= 0.0 || twoTheta >= 180.0 ||
                        !IsFinite(fwhmDeg) || fwhmDeg <= 0.0)
                    {
                        status = "invalid measurement";
                        unavailableCount++;
                    }
                    else
                    {
                        double betaObsRad = fwhmDeg * Math.PI / 180.0;
                        // No physical deconvolution exists when the measured width is
                        // equal to or smaller than the instrumental width.
                        if (betaObsRad <= instRad)
                        {
                            status = "instrumental >= measured";
                            unavailableCount++;
                        }
                        else
                        {
                            double betaCorr = Math.Sqrt(betaObsRad * betaObsRad - instRad * instRad);
                            double thetaRad = twoTheta * Math.PI / 360.0;
                            double cosTheta = Math.Cos(thetaRad);
                            if (!IsFinite(betaCorr) || betaCorr <= 0.0 || cosTheta <= 0.0)
                            {
                                status = "outside usable range";
                                unavailableCount++;
                            }
                            else
                            {
                                betaText = betaCorr.ToString("0.000000", CultureInfo.InvariantCulture);
                                double dNm = (k / betaCorr) * (lambda / cosTheta) * 0.1;
                                if (!IsFinite(dNm) || dNm <= 0.0)
                                {
                                    status = "non-finite D";
                                    unavailableCount++;
                                }
                                else
                                {
                                    dText = dNm.ToString("0.0", CultureInfo.InvariantCulture);
                                    status = "usable";
                                    xs.Add(4.0 * Math.Sin(thetaRad));
                                    ys.Add(betaCorr * cosTheta);
                                }
                            }
                        }
                    }
                }

                sb.AppendLine(
                    (i + 1).ToString(CultureInfo.InvariantCulture).PadLeft(4) + "  " +
                    twoThetaText.PadLeft(12) + "  " +
                    fwhmText.PadLeft(9) + "  " +
                    betaText.PadLeft(14) + "  " +
                    dText.PadLeft(15) + "  " +
                    spacingText.PadLeft(5) + "  " +
                    status);
            }

            sb.AppendLine();
            sb.AppendLine("Usable peaks: " + xs.Count + "; unavailable peaks: " + unavailableCount);
            if (unavailableCount > 0)
            {
                sb.AppendLine("Peaks with instrumental FWHM >= measured FWHM have no corrected width and are excluded from Scherrer/W-H results.");
            }

            // Williamson-Hall linear fit: y = intercept + slope * x. Center x
            // to avoid the cancellation in the uncentered normal-equation formula.
            if (xs.Count >= 2)
            {
                double n = xs.Count;
                double meanX = 0.0;
                double meanY = 0.0;
                for (int i = 0; i < xs.Count; i++)
                {
                    meanX += xs[i];
                    meanY += ys[i];
                }
                meanX /= n;
                meanY /= n;
                double sxx = 0.0;
                double sxy = 0.0;
                for (int i = 0; i < xs.Count; i++)
                {
                    double dx = xs[i] - meanX;
                    sxx += dx * dx;
                    sxy += dx * (ys[i] - meanY);
                }
                if (IsFinite(sxx) && IsFinite(sxy) && sxx > 0.0)
                {
                    double slope = sxy / sxx;
                    double intercept = meanY - slope * meanX;
                    double dWh = 0.0;
                    if (IsFinite(intercept) && intercept > 0.0)
                    {
                        dWh = (k / intercept) * lambda * 0.1;
                    }
                    // The fit regresses beta*cos(theta) against x = 4*sin(theta), so the
                    // slope already equals the microstrain epsilon (not 4*epsilon).
                    double strain = slope;
                    sb.AppendLine();
                    sb.AppendLine("Williamson-Hall (beta*cos(theta) = K*lambda/D + 4*epsilon*sin(theta)):");
                    sb.AppendLine("  intercept = " + intercept.ToString("0.000000", CultureInfo.InvariantCulture));
                    sb.AppendLine("  slope     = " + slope.ToString("0.000000", CultureInfo.InvariantCulture));
                    sb.AppendLine("  D (W-H)   = " + (IsFinite(dWh) && dWh > 0.0 ? dWh.ToString("0.0", CultureInfo.InvariantCulture) + " nm" : "N/A"));
                    sb.AppendLine("  microstrain epsilon = " + strain.ToString("0.000000", CultureInfo.InvariantCulture));
                }
                else
                {
                    sb.AppendLine();
                    sb.AppendLine("Williamson-Hall: not available (peak coordinates do not define a finite fit).");
                }
            }
            else
            {
                sb.AppendLine();
                sb.AppendLine("Williamson-Hall: not available (fewer than two usable peaks).");
            }
            return sb.ToString();
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
