using System;
using System.Collections.Generic;

namespace Xplore
{
    public sealed class BaselineOptions
    {
        public string Method = "ARPLS";
        public double Lambda = 1e8;
        public int DiffOrder = 3;
        public int MaxIter = 100;
        public double Tol = 1e-6;
        public int PolyOrder = 3;
        public bool Smooth = true;
        public int SmoothWindow = 11;
        public int SmoothOrder = 3;
    }

    public sealed class BaselineResult
    {
        public double[] Original;
        public double[] Baseline;
        public double[] Corrected;
        public double[] Smoothed;
        public string Method;
        public bool SmoothingApplied;
        public int SmoothWindowUsed;
        public int SmoothOrderUsed;
    }

    internal sealed class WhittakerSystem
    {
        private readonly int _n;
        private readonly int _d;
        private readonly int _stride;
        private readonly double[] _penalty;

        public WhittakerSystem(int n, int diffOrder, double lambda)
        {
            if (diffOrder < 1 || diffOrder > 3)
            {
                throw new ArgumentException(L.T("Difference order must be 1, 2 or 3."));
            }
            if (lambda <= 0 || double.IsNaN(lambda) || double.IsInfinity(lambda))
            {
                throw new ArgumentException(L.T("Lambda must be a positive number."));
            }
            if (n <= diffOrder)
            {
                throw new ArgumentException(L.F(
                    "Too few data points ({0}) for difference order {1}.", n, diffOrder));
            }
            _n = n;
            _d = diffOrder;
            _stride = diffOrder + 1;
            _penalty = new double[n * _stride];

            double[] stencil;
            if (diffOrder == 1) stencil = new double[] { -1.0, 1.0 };
            else if (diffOrder == 2) stencil = new double[] { 1.0, -2.0, 1.0 };
            else stencil = new double[] { -1.0, 3.0, -3.0, 1.0 };

            int rows = n - diffOrder;
            for (int r = 0; r < rows; r++)
            {
                for (int q = 0; q <= diffOrder; q++)
                {
                    for (int p = q; p <= diffOrder; p++)
                    {
                        int row = r + p;
                        int band = p - q;
                        _penalty[row * _stride + band] += lambda * stencil[p] * stencil[q];
                    }
                }
            }
        }

        public double[] Solve(double[] y, double[] weights)
        {
            int n = _n;
            int d = _d;
            int stride = _stride;
            double[] a = (double[])_penalty.Clone();
            for (int i = 0; i < n; i++)
            {
                a[i * stride] += weights[i];
            }

            // In-place banded Cholesky: lower band stored as a[i * stride + (i - j)].
            for (int i = 0; i < n; i++)
            {
                int baseI = i * stride;
                int startJ = Math.Max(0, i - d);
                for (int j = startJ; j <= i; j++)
                {
                    double sum = a[baseI + (i - j)];
                    int baseJ = j * stride;
                    for (int m = startJ; m < j; m++)
                    {
                        sum -= a[baseI + (i - m)] * a[baseJ + (j - m)];
                    }
                    if (i == j)
                    {
                        if (sum <= 0.0) sum = 1e-18;
                        a[baseI] = Math.Sqrt(sum);
                    }
                    else
                    {
                        a[baseI + (i - j)] = sum / a[baseJ];
                    }
                }
            }

            double[] u = new double[n];
            for (int i = 0; i < n; i++)
            {
                double sum = weights[i] * y[i];
                int baseI = i * stride;
                int startJ = Math.Max(0, i - d);
                for (int j = startJ; j < i; j++)
                {
                    sum -= a[baseI + (i - j)] * u[j];
                }
                u[i] = sum / a[baseI];
            }

            double[] z = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = u[i];
                int endJ = Math.Min(n - 1, i + d);
                for (int j = i + 1; j <= endJ; j++)
                {
                    sum -= a[j * stride + (j - i)] * z[j];
                }
                z[i] = sum / a[i * stride];
            }
            return z;
        }
    }

    public static class XrdBaseline
    {
        private const double Eps = 2.220446049250313e-16;

        public static readonly string[] Methods =
        {
            "ARPLS", "AirPLS", "AsLS", "iModPoly", "ModPoly", "Polynomial", "None"
        };

        public static BaselineResult Process(double[] y, BaselineOptions options)
        {
            if (y == null || y.Length < 3)
            {
                throw new ArgumentException(L.T("At least three data points are required."));
            }
            string method = string.IsNullOrEmpty(options.Method) ? "ARPLS" : options.Method.Trim();
            bool noBaseline = method.Equals("None", StringComparison.OrdinalIgnoreCase);

            double[] baseline;
            if (noBaseline)
            {
                baseline = new double[y.Length];
            }
            else if (method.Equals("ARPLS", StringComparison.OrdinalIgnoreCase))
            {
                ValidateWhittaker(options);
                baseline = ComputeArpls(y, options);
            }
            else if (method.Equals("AirPLS", StringComparison.OrdinalIgnoreCase))
            {
                ValidateWhittaker(options);
                baseline = ComputeAirpls(y, options);
            }
            else if (method.Equals("AsLS", StringComparison.OrdinalIgnoreCase))
            {
                ValidateWhittaker(options);
                baseline = ComputeAsls(y, options);
            }
            else if (method.Equals("iModPoly", StringComparison.OrdinalIgnoreCase))
            {
                ValidatePolynomial(options);
                baseline = ComputeImodpoly(y, options);
            }
            else if (method.Equals("ModPoly", StringComparison.OrdinalIgnoreCase))
            {
                ValidatePolynomial(options);
                baseline = ComputeModpoly(y, options);
            }
            else if (method.Equals("Polynomial", StringComparison.OrdinalIgnoreCase))
            {
                ValidatePolynomial(options);
                baseline = ComputePoly(y, options);
            }
            else
            {
                throw new ArgumentException(L.F("Unknown baseline method: {0}", method));
            }

            double[] corrected = new double[y.Length];
            if (noBaseline)
            {
                for (int i = 0; i < y.Length; i++) corrected[i] = y[i];
            }
            else
            {
                for (int i = 0; i < y.Length; i++)
                {
                    // Keep corrected intensities non-negative (matches the Python tool).
                    if (baseline[i] > y[i]) baseline[i] = y[i];
                    corrected[i] = y[i] - baseline[i];
                }
            }

            double[] smoothed;
            bool smoothingApplied = false;
            int smoothWindowUsed = 0;
            if (options.Smooth)
            {
                int window = options.SmoothWindow;
                int order = options.SmoothOrder;
                if (window < 5 || window % 2 == 0)
                {
                    throw new ArgumentException(L.T("Smooth window must be an odd integer >= 5."));
                }
                if (order < 1 || order >= window)
                {
                    throw new ArgumentException(L.T("Smooth polynomial order must be >= 1 and smaller than the window."));
                }
                if (window > y.Length)
                {
                    int maxWindow = y.Length % 2 == 0 ? y.Length - 1 : y.Length;
                    window = maxWindow;
                }
                if (window >= 5 && order < window)
                {
                    smoothed = SavitzkyGolay(corrected, window, order);
                    smoothingApplied = true;
                    smoothWindowUsed = window;
                }
                else
                {
                    smoothed = (double[])corrected.Clone();
                }
            }
            else
            {
                smoothed = (double[])corrected.Clone();
            }

            BaselineResult result = new BaselineResult();
            result.Original = (double[])y.Clone();
            result.Baseline = baseline;
            result.Corrected = corrected;
            result.Smoothed = smoothed;
            result.Method = method;
            result.SmoothingApplied = smoothingApplied;
            result.SmoothWindowUsed = smoothWindowUsed;
            result.SmoothOrderUsed = options.SmoothOrder;
            return result;
        }

        private static void ValidateWhittaker(BaselineOptions options)
        {
            if (options.MaxIter < 1) throw new ArgumentException(L.T("Max iterations must be >= 1."));
            if (options.Tol <= 0) throw new ArgumentException(L.T("Tolerance must be > 0."));
            if (options.Lambda <= 0 || double.IsNaN(options.Lambda) || double.IsInfinity(options.Lambda))
            {
                throw new ArgumentException(L.T("Lambda must be a positive number."));
            }
            if (options.DiffOrder < 1 || options.DiffOrder > 3)
            {
                throw new ArgumentException(L.T("Difference order must be 1, 2 or 3."));
            }
        }

        private static void ValidatePolynomial(BaselineOptions options)
        {
            if (options.MaxIter < 1) throw new ArgumentException(L.T("Max iterations must be >= 1."));
            if (options.Tol <= 0) throw new ArgumentException(L.T("Tolerance must be > 0."));
            if (options.PolyOrder < 0) throw new ArgumentException(L.T("Polynomial order must be >= 0."));
        }

        // ------------------------------------------------------------------
        // Numerical helpers
        // ------------------------------------------------------------------

        private static double Logistic(double x)
        {
            if (x >= 0.0)
            {
                double e = Math.Exp(-x);
                return 1.0 / (1.0 + e);
            }
            else
            {
                double e = Math.Exp(x);
                return e / (1.0 + e);
            }
        }

        private static double SampleStd(List<double> values)
        {
            if (values.Count < 2) return Eps;
            double sum = 0.0;
            for (int i = 0; i < values.Count; i++) sum += values[i];
            double mean = sum / values.Count;
            double sq = 0.0;
            for (int i = 0; i < values.Count; i++)
            {
                double d = values[i] - mean;
                sq += d * d;
            }
            double std = Math.Sqrt(sq / (values.Count - 1));
            return std == 0.0 ? Eps : std;
        }

        private static double RelativeDifference(double[] oldValues, double[] newValues)
        {
            double num = 0.0;
            double den = 0.0;
            for (int i = 0; i < oldValues.Length; i++)
            {
                double d = newValues[i] - oldValues[i];
                num += d * d;
                den += oldValues[i] * oldValues[i];
            }
            double denominator = Math.Max(Math.Sqrt(den), Eps);
            return Math.Sqrt(num) / denominator;
        }

        // ------------------------------------------------------------------
        // Whittaker smoothing baselines
        // ------------------------------------------------------------------

        private static double[] ComputeArpls(double[] y, BaselineOptions options)
        {
            int n = y.Length;
            WhittakerSystem system = new WhittakerSystem(n, options.DiffOrder, options.Lambda);
            double[] weights = new double[n];
            for (int i = 0; i < n; i++) weights[i] = 1.0;
            double[] baseline = null;

            for (int iteration = 0; iteration <= options.MaxIter; iteration++)
            {
                baseline = system.Solve(y, weights);
                double[] residual = new double[n];
                List<double> negative = new List<double>();
                double negSum = 0.0;
                for (int i = 0; i < n; i++)
                {
                    residual[i] = y[i] - baseline[i];
                    if (residual[i] < 0.0)
                    {
                        negative.Add(residual[i]);
                        negSum += residual[i];
                    }
                }
                if (negative.Count < 2) break;

                double std = SampleStd(negative);
                double meanNegative = negSum / negative.Count;
                double center = 2.0 * std - meanNegative;
                double[] newWeights = new double[n];
                for (int i = 0; i < n; i++)
                {
                    newWeights[i] = Logistic(-(2.0 / std) * (residual[i] - center));
                }
                double difference = RelativeDifference(weights, newWeights);
                if (difference < options.Tol) break;
                weights = newWeights;
            }
            return baseline;
        }

        private static double[] ComputeAsls(double[] y, BaselineOptions options)
        {
            const double p = 0.01;
            int n = y.Length;
            WhittakerSystem system = new WhittakerSystem(n, options.DiffOrder, options.Lambda);
            double[] weights = new double[n];
            for (int i = 0; i < n; i++) weights[i] = 1.0;
            double[] baseline = null;

            for (int iteration = 0; iteration <= options.MaxIter; iteration++)
            {
                baseline = system.Solve(y, weights);
                double[] newWeights = new double[n];
                for (int i = 0; i < n; i++)
                {
                    newWeights[i] = y[i] > baseline[i] ? p : 1.0 - p;
                }
                double difference = RelativeDifference(weights, newWeights);
                if (difference < options.Tol) break;
                weights = newWeights;
            }
            return baseline;
        }

        private static double[] ComputeAirpls(double[] y, BaselineOptions options)
        {
            int n = y.Length;
            WhittakerSystem system = new WhittakerSystem(n, options.DiffOrder, options.Lambda);
            double[] weights = new double[n];
            for (int i = 0; i < n; i++) weights[i] = 1.0;
            double yL1 = 0.0;
            for (int i = 0; i < n; i++) yL1 += Math.Abs(y[i]);
            if (yL1 == 0.0) yL1 = Eps;
            double[] baseline = null;

            for (int iteration = 1; iteration <= options.MaxIter + 1; iteration++)
            {
                baseline = system.Solve(y, weights);
                double[] residual = new double[n];
                double negL1 = 0.0;
                int negCount = 0;
                for (int i = 0; i < n; i++)
                {
                    residual[i] = y[i] - baseline[i];
                    if (residual[i] < 0.0)
                    {
                        negL1 += -residual[i];
                        negCount++;
                    }
                }
                if (negCount < 2 || negL1 == 0.0) break;

                double multiplier = Math.Min(iteration, 50);
                double[] newWeights = new double[n];
                for (int i = 0; i < n; i++)
                {
                    if (residual[i] < 0.0)
                    {
                        double inner = multiplier * (-residual[i]) / negL1;
                        if (inner < 0.0) inner = 0.0;
                        if (inner > 700.0) inner = 700.0;
                        newWeights[i] = Math.Exp(inner);
                    }
                }
                double difference = negL1 / yL1;
                if (difference < options.Tol) break;
                weights = newWeights;
            }
            return baseline;
        }

        // ------------------------------------------------------------------
        // Polynomial baselines
        // ------------------------------------------------------------------

        private static double[] NormalizedIndex(int n)
        {
            double[] t = new double[n];
            if (n == 1)
            {
                t[0] = 0.0;
                return t;
            }
            for (int i = 0; i < n; i++)
            {
                t[i] = -1.0 + 2.0 * i / (n - 1);
            }
            return t;
        }

        private static double[] SolveLinearSystem(double[,] matrix, double[] rhs)
        {
            int n = rhs.Length;
            double[,] a = (double[,])matrix.Clone();
            double[] b = (double[])rhs.Clone();
            for (int col = 0; col < n; col++)
            {
                int pivot = col;
                double maxAbs = Math.Abs(a[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    double candidate = Math.Abs(a[row, col]);
                    if (candidate > maxAbs)
                    {
                        maxAbs = candidate;
                        pivot = row;
                    }
                }
                if (maxAbs < 1e-18)
                {
                    throw new InvalidOperationException(L.T("Polynomial fit is singular."));
                }
                if (pivot != col)
                {
                    for (int k = col; k < n; k++)
                    {
                        double tmp = a[col, k];
                        a[col, k] = a[pivot, k];
                        a[pivot, k] = tmp;
                    }
                    double tmpB = b[col];
                    b[col] = b[pivot];
                    b[pivot] = tmpB;
                }
                double diag = a[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    double factor = a[row, col] / diag;
                    if (factor == 0.0) continue;
                    for (int k = col; k < n; k++)
                    {
                        a[row, k] -= factor * a[col, k];
                    }
                    b[row] -= factor * b[col];
                }
            }
            double[] result = new double[n];
            for (int row = n - 1; row >= 0; row--)
            {
                double sum = b[row];
                for (int k = row + 1; k < n; k++)
                {
                    sum -= a[row, k] * result[k];
                }
                result[row] = sum / a[row, row];
            }
            return result;
        }

        private static double[] FitPolynomial(double[] t, double[] values, bool[] mask, int order)
        {
            int terms = order + 1;
            double[,] normal = new double[terms, terms];
            double[] rhs = new double[terms];
            int included = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (mask != null && !mask[i]) continue;
                double x = t[i];
                double[] powers = new double[terms * 2 - 1];
                powers[0] = 1.0;
                for (int p = 1; p < powers.Length; p++) powers[p] = powers[p - 1] * x;
                for (int p = 0; p < terms; p++)
                {
                    rhs[p] += powers[p] * values[i];
                    for (int q = 0; q < terms; q++)
                    {
                        normal[p, q] += powers[p + q];
                    }
                }
                included++;
            }
            if (included <= order)
            {
                throw new InvalidOperationException(L.F(
                    "Not enough points for a polynomial of order {0}. Try a lower polynomial order.", order));
            }
            return SolveLinearSystem(normal, rhs);
        }

        private static double[] EvaluatePolynomial(double[] t, double[] coefficients)
        {
            double[] result = new double[t.Length];
            for (int i = 0; i < t.Length; i++)
            {
                double value = 0.0;
                for (int p = coefficients.Length - 1; p >= 0; p--)
                {
                    value = value * t[i] + coefficients[p];
                }
                result[i] = value;
            }
            return result;
        }

        private static double[] ComputePoly(double[] y, BaselineOptions options)
        {
            double[] t = NormalizedIndex(y.Length);
            double[] coef = FitPolynomial(t, y, null, options.PolyOrder);
            return EvaluatePolynomial(t, coef);
        }

        private static double[] ComputeModpoly(double[] y, BaselineOptions options)
        {
            int n = y.Length;
            double[] t = NormalizedIndex(n);
            double[] work = (double[])y.Clone();
            double[] baseline = EvaluatePolynomial(t, FitPolynomial(t, work, null, options.PolyOrder));
            for (int iteration = 0; iteration < options.MaxIter; iteration++)
            {
                double[] previous = baseline;
                for (int i = 0; i < n; i++)
                {
                    if (work[i] > previous[i]) work[i] = previous[i];
                }
                baseline = EvaluatePolynomial(t, FitPolynomial(t, work, null, options.PolyOrder));
                if (RelativeDifference(previous, baseline) < options.Tol) break;
            }
            return baseline;
        }

        private static double PopulationStd(double[] values)
        {
            int n = values.Length;
            if (n == 0) return 0.0;
            double sum = 0.0;
            for (int i = 0; i < n; i++) sum += values[i];
            double mean = sum / n;
            double sq = 0.0;
            for (int i = 0; i < n; i++)
            {
                double d = values[i] - mean;
                sq += d * d;
            }
            return Math.Sqrt(sq / n);
        }

        private static double[] Differences(double[] a, double[] b)
        {
            double[] result = new double[a.Length];
            for (int i = 0; i < a.Length; i++) result[i] = a[i] - b[i];
            return result;
        }

        private static double[] ComputeImodpoly(double[] y, BaselineOptions options)
        {
            int n = y.Length;
            double[] t = NormalizedIndex(n);
            double[] work = (double[])y.Clone();
            double[] baseline = EvaluatePolynomial(t, FitPolynomial(t, work, null, options.PolyOrder));
            double deviation = PopulationStd(Differences(work, baseline));

            bool[] mask = new bool[n];
            for (int i = 0; i < n; i++)
            {
                mask[i] = !(baseline[i] + deviation < work[i]);
            }

            for (int iteration = 0; iteration < options.MaxIter; iteration++)
            {
                for (int i = 0; i < n; i++)
                {
                    double cap = baseline[i] + deviation;
                    if (work[i] > cap) work[i] = cap;
                }
                double[] newBaseline = EvaluatePolynomial(t, FitPolynomial(t, work, mask, options.PolyOrder));
                double newDeviation = PopulationStd(Differences(work, newBaseline));
                double difference = Math.Abs(newDeviation - deviation) / Math.Max(deviation, Eps);
                baseline = newBaseline;
                if (difference < options.Tol) break;
                deviation = newDeviation;
            }
            return baseline;
        }

        // ------------------------------------------------------------------
        // Savitzky-Golay smoothing
        // ------------------------------------------------------------------

        private static double[] SavGolCoefficients(int window, int polyOrder, double evaluationPosition, int half)
        {
            int terms = polyOrder + 1;
            double[,] normal = new double[terms, terms];
            double[] evalVector = new double[terms];
            double[] points = new double[window];
            for (int j = 0; j < window; j++) points[j] = j - half;

            for (int j = 0; j < window; j++)
            {
                double x = points[j];
                double[] powers = new double[terms * 2 - 1];
                powers[0] = 1.0;
                for (int p = 1; p < powers.Length; p++) powers[p] = powers[p - 1] * x;
                for (int p = 0; p < terms; p++)
                {
                    for (int q = 0; q < terms; q++)
                    {
                        normal[p, q] += powers[p + q];
                    }
                }
            }
            double[] evalPowers = new double[terms];
            evalPowers[0] = 1.0;
            for (int p = 1; p < terms; p++) evalPowers[p] = evalPowers[p - 1] * evaluationPosition;
            for (int p = 0; p < terms; p++) evalVector[p] = evalPowers[p];

            // d = normal^{-1} * evalVector, then coefficient_j = sum_p d[p] * points_j^p
            double[] d = SolveLinearSystem(normal, evalVector);
            double[] coefficients = new double[window];
            for (int j = 0; j < window; j++)
            {
                double sum = 0.0;
                double x = points[j];
                double power = 1.0;
                for (int p = 0; p < terms; p++)
                {
                    sum += d[p] * power;
                    power *= x;
                }
                coefficients[j] = sum;
            }
            return coefficients;
        }

        private static double[] SavitzkyGolay(double[] y, int window, int polyOrder)
        {
            int n = y.Length;
            int half = window / 2;
            double[] smoothed = new double[n];
            double[] center = SavGolCoefficients(window, polyOrder, 0.0, half);

            for (int i = half; i + half < n; i++)
            {
                double sum = 0.0;
                int start = i - half;
                for (int j = 0; j < window; j++)
                {
                    sum += center[j] * y[start + j];
                }
                smoothed[i] = sum;
            }
            for (int i = 0; i < half; i++)
            {
                double[] coefficients = SavGolCoefficients(window, polyOrder, i - half, half);
                double sum = 0.0;
                for (int j = 0; j < window; j++) sum += coefficients[j] * y[j];
                smoothed[i] = sum;
            }
            int rightStart = n - window;
            for (int i = n - half; i < n; i++)
            {
                double[] coefficients = SavGolCoefficients(window, polyOrder, (i - rightStart) - half, half);
                double sum = 0.0;
                for (int j = 0; j < window; j++) sum += coefficients[j] * y[rightStart + j];
                smoothed[i] = sum;
            }
            for (int i = 0; i < n; i++)
            {
                if (smoothed[i] < 0.0) smoothed[i] = 0.0;
            }
            return smoothed;
        }
    }
}
