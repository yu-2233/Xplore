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
        private const double Eps = 2.220446049250313e-16;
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

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        public double[] Solve(double[] y, double[] weights)
        {
            int n = _n;
            int d = _d;
            int stride = _stride;
            int positiveWeights = 0;
            double magnitude = 0.0;
            for (int i = 0; i < n; i++)
            {
                if (weights[i] > 0.0) positiveWeights++;
                magnitude = Math.Max(magnitude, Math.Abs(y[i]));
            }
            if (positiveWeights < d + 1)
            {
                throw new InvalidOperationException(L.T(
                    "Whittaker system is rank deficient: fewer positive weights than difference order plus one."));
            }

            bool constant = true;
            for (int i = 1; i < n; i++)
            {
                if (y[i] != y[0]) { constant = false; break; }
            }
            if (constant) return (double[])y.Clone();

            // Polynomials of degree < d (i.e. whose d-th differences vanish) are the
            // exact null modes of the penalty. Detect them before factorization,
            // where a very large Lambda would otherwise amplify round-off in those
            // nearly singular directions. A degree-d polynomial has non-zero d-th
            // differences and must not take this shortcut.
            double[] differences = (double[])y.Clone();
            double polynomialTolerance = 64.0 * Eps * Math.Max(1.0, magnitude);
            for (int degree = 1; degree <= d; degree++)
            {
                for (int i = n - 1; i >= degree; i--) differences[i] -= differences[i - 1];
                double largestDifference = 0.0;
                for (int i = degree; i < n; i++) largestDifference = Math.Max(largestDifference, Math.Abs(differences[i]));
                if (largestDifference <= polynomialTolerance) return (double[])y.Clone();
            }

            double[] a = (double[])_penalty.Clone();
            for (int i = 0; i < n; i++)
            {
                a[i * stride] += weights[i];
            }

            // Diagonal equilibration keeps the banded Cholesky stable even when
            // Lambda makes the penalty much larger than the weights. Solving
            // D A D x = D W y and setting z = D x preserves polynomial null modes.
            double[] diagonalScale = new double[n];
            for (int i = 0; i < n; i++)
            {
                double diagonal = a[i * stride];
                if (!IsFinite(diagonal) || diagonal <= 0.0)
                {
                    throw new InvalidOperationException(L.T(
                        "Whittaker system has a non-positive or non-finite diagonal. Check Lambda and weights."));
                }
                diagonalScale[i] = 1.0 / Math.Sqrt(diagonal);
            }
            for (int i = 0; i < n; i++)
            {
                int baseI = i * stride;
                a[baseI] = 1.0;
                for (int band = 1; band <= d && i - band >= 0; band++)
                {
                    a[baseI + band] *= diagonalScale[i] * diagonalScale[i - band];
                }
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
                        // The equilibrated matrix has unit diagonal. At extreme
                        // Lambda a pivot can round to zero (or slightly negative)
                        // in a polynomial null direction; use an explicit scaled
                        // regularization floor rather than a silent fixed 1e-18.
                        double pivotTolerance = Eps * Math.Max(1, n);
                        if (!IsFinite(sum))
                        {
                            throw new InvalidOperationException(L.T(
                                "Whittaker Cholesky decomposition encountered a non-finite pivot. Check Lambda and weights."));
                        }
                        if (sum < pivotTolerance) sum = pivotTolerance;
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
                double sum = diagonalScale[i] * weights[i] * y[i];
                int baseI = i * stride;
                int startJ = Math.Max(0, i - d);
                for (int j = startJ; j < i; j++)
                {
                    sum -= a[baseI + (i - j)] * u[j];
                }
                u[i] = sum / a[baseI];
            }

            double[] scaled = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = u[i];
                int endJ = Math.Min(n - 1, i + d);
                for (int j = i + 1; j <= endJ; j++)
                {
                    sum -= a[j * stride + (j - i)] * scaled[j];
                }
                scaled[i] = sum / a[i * stride];
            }
            double[] z = new double[n];
            for (int i = 0; i < n; i++) z[i] = diagonalScale[i] * scaled[i];
            return z;
        }
    }

    public static class XrdBaseline
    {
        private const double Eps = 2.220446049250313e-16;
        private const double MaxInputMagnitude = 1e100;
        public const int MaxPolynomialOrder = 10;
        public const int MaxIterationCount = 10000;
        public const int MaxSmoothWindow = 1001;

        public static readonly string[] Methods =
        {
            "ARPLS", "AirPLS", "AsLS", "iModPoly", "ModPoly", "Polynomial", "None"
        };

        public static BaselineResult Process(double[] y, BaselineOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException("options", L.T("Baseline options must not be null."));
            }
            if (y == null)
            {
                throw new ArgumentNullException("y", L.T("Input intensities must not be null."));
            }
            if (y.Length < 3)
            {
                throw new ArgumentException(L.T("At least three data points are required."));
            }
            for (int i = 0; i < y.Length; i++)
            {
                if (!IsFinite(y[i]) || Math.Abs(y[i]) > MaxInputMagnitude)
                {
                    throw new ArgumentException(L.F("Intensity at index {0} must be finite and within the supported range.", i));
                }
            }
            ValidateOptions(options);

            string method = string.IsNullOrEmpty(options.Method) ? "ARPLS" : options.Method.Trim();
            bool noBaseline = method.Equals("None", StringComparison.OrdinalIgnoreCase);
            bool isWhittaker = method.Equals("ARPLS", StringComparison.OrdinalIgnoreCase)
                || method.Equals("AirPLS", StringComparison.OrdinalIgnoreCase)
                || method.Equals("AsLS", StringComparison.OrdinalIgnoreCase);
            bool isPolynomial = method.Equals("iModPoly", StringComparison.OrdinalIgnoreCase)
                || method.Equals("ModPoly", StringComparison.OrdinalIgnoreCase)
                || method.Equals("Polynomial", StringComparison.OrdinalIgnoreCase);
            if (isWhittaker && y.Length <= options.DiffOrder)
            {
                throw new ArgumentException(L.F(
                    "Too few data points ({0}) for difference order {1}.", y.Length, options.DiffOrder));
            }
            if (isPolynomial && y.Length <= options.PolyOrder)
            {
                throw new ArgumentException(L.F(
                    "Not enough data points ({0}) for polynomial order {1}.", y.Length, options.PolyOrder));
            }

            double[] baseline;
            if (noBaseline)
            {
                baseline = new double[y.Length];
            }
            else if (method.Equals("ARPLS", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputeArpls(y, options);
            }
            else if (method.Equals("AirPLS", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputeAirpls(y, options);
            }
            else if (method.Equals("AsLS", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputeAsls(y, options);
            }
            else if (method.Equals("iModPoly", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputeImodpoly(y, options);
            }
            else if (method.Equals("ModPoly", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputeModpoly(y, options);
            }
            else if (method.Equals("Polynomial", StringComparison.OrdinalIgnoreCase))
            {
                baseline = ComputePoly(y, options);
            }
            else
            {
                throw new ArgumentException(L.F("Unknown baseline method: {0}", method));
            }
            EnsureFinite(baseline, "Baseline calculation produced non-finite values. Check the input range and options.");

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
            EnsureFinite(corrected, "Baseline correction produced non-finite values. Check the input range and options.");

            double[] smoothed;
            bool smoothingApplied = false;
            int smoothWindowUsed = 0;
            int smoothOrderUsed = 0;
            if (options.Smooth)
            {
                int window = options.SmoothWindow;
                int order = options.SmoothOrder;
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
                    smoothOrderUsed = order;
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
            EnsureFinite(smoothed, "Smoothing produced non-finite values. Check the input range and options.");

            BaselineResult result = new BaselineResult();
            result.Original = (double[])y.Clone();
            result.Baseline = baseline;
            result.Corrected = corrected;
            result.Smoothed = smoothed;
            result.Method = method;
            result.SmoothingApplied = smoothingApplied;
            result.SmoothWindowUsed = smoothWindowUsed;
            result.SmoothOrderUsed = smoothOrderUsed;
            return result;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static void EnsureFinite(double[] values, string message)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (!IsFinite(values[i]))
                {
                    throw new InvalidOperationException(L.T(message));
                }
            }
        }

        private static void ValidateOptions(BaselineOptions options)
        {
            if (options.MaxIter < 1 || options.MaxIter > MaxIterationCount)
            {
                throw new ArgumentException(L.F("Max iterations must be between 1 and {0}.", MaxIterationCount));
            }
            if (!IsFinite(options.Tol) || options.Tol <= 0.0 || options.Tol > 1.0)
            {
                throw new ArgumentException(L.T("Tolerance must be finite, > 0 and <= 1."));
            }
            if (!IsFinite(options.Lambda) || options.Lambda <= 0.0 || options.Lambda > MaxInputMagnitude)
            {
                throw new ArgumentException(L.F("Lambda must be finite, > 0 and <= {0}.", MaxInputMagnitude));
            }
            if (options.DiffOrder < 1 || options.DiffOrder > 3)
            {
                throw new ArgumentException(L.T("Difference order must be 1, 2 or 3."));
            }
            if (options.PolyOrder < 0 || options.PolyOrder > MaxPolynomialOrder)
            {
                throw new ArgumentException(L.F("Polynomial order must be between 0 and {0}.", MaxPolynomialOrder));
            }
            if (options.SmoothWindow < 5 || options.SmoothWindow % 2 == 0 || options.SmoothWindow > MaxSmoothWindow)
            {
                throw new ArgumentException(L.F("Smooth window must be an odd integer between 5 and {0}.", MaxSmoothWindow));
            }
            if (options.SmoothOrder < 1 || options.SmoothOrder > MaxPolynomialOrder || options.SmoothOrder >= options.SmoothWindow)
            {
                throw new ArgumentException(L.F(
                    "Smooth polynomial order must be between 1 and {0}, and smaller than the window.", MaxPolynomialOrder));
            }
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
                int positiveWeights = 0;
                for (int i = 0; i < n; i++)
                {
                    if (weights[i] > 0.0) positiveWeights++;
                }
                // D^T W D is rank deficient for difference order d when fewer
                // than d + 1 weights are positive. Keep the last valid baseline
                // instead of passing a singular system to the solver.
                if (baseline != null && positiveWeights < options.DiffOrder + 1) return baseline;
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

        private sealed class QrDecomposition
        {
            private readonly double[,] _r;
            private readonly int _rows;
            private readonly int _columns;
            private readonly int[] _permutation;

            internal QrDecomposition(double[,] design)
            {
                _rows = design.GetLength(0);
                _columns = design.GetLength(1);
                if (_columns == 0 || _columns > _rows)
                {
                    throw new InvalidOperationException(L.T("Least-squares system has invalid dimensions."));
                }
                _r = (double[,])design.Clone();
                _permutation = new int[_columns];
                for (int i = 0; i < _columns; i++) _permutation[i] = i;

                double largestNorm = 0.0;
                for (int col = 0; col < _columns; col++)
                {
                    double norm = ColumnNorm(col, 0);
                    if (norm > largestNorm) largestNorm = norm;
                }
                double rankTolerance = Math.Max(1.0, largestNorm) * Math.Max(_rows, _columns) * 1e-14;

                for (int k = 0; k < _columns; k++)
                {
                    int pivot = k;
                    double pivotNorm = ColumnNorm(k, k);
                    for (int col = k + 1; col < _columns; col++)
                    {
                        double norm = ColumnNorm(col, k);
                        if (norm > pivotNorm)
                        {
                            pivotNorm = norm;
                            pivot = col;
                        }
                    }
                    if (!IsFinite(pivotNorm) || pivotNorm <= rankTolerance)
                    {
                        throw new InvalidOperationException(L.T(
                            "Least-squares design matrix is rank deficient. Try a lower polynomial order."));
                    }
                    if (pivot != k)
                    {
                        SwapColumns(k, pivot);
                        int p = _permutation[k];
                        _permutation[k] = _permutation[pivot];
                        _permutation[pivot] = p;
                    }

                    double normK = ColumnNorm(k, k);
                    double alpha = _r[k, k] >= 0.0 ? -normK : normK;
                    double v0 = _r[k, k] - alpha;
                    // The stored reflector is [1, v/v0], so its first
                    // component is one in all subsequent transformations.
                    _r[k, k] = alpha;
                    for (int row = k + 1; row < _rows; row++) _r[row, k] /= v0;

                    double normV2 = 1.0;
                    for (int row = k + 1; row < _rows; row++) normV2 += _r[row, k] * _r[row, k];
                    for (int col = k + 1; col < _columns; col++)
                    {
                        double dot = _r[k, col];
                        for (int row = k + 1; row < _rows; row++) dot += _r[row, k] * _r[row, col];
                        double factor = 2.0 * dot / normV2;
                        _r[k, col] -= factor;
                        for (int row = k + 1; row < _rows; row++) _r[row, col] -= factor * _r[row, k];
                    }
                }
            }

            private double ColumnNorm(int col, int firstRow)
            {
                double sum = 0.0;
                for (int row = firstRow; row < _rows; row++) sum += _r[row, col] * _r[row, col];
                return Math.Sqrt(sum);
            }

            private void SwapColumns(int first, int second)
            {
                if (first == second) return;
                for (int row = 0; row < _rows; row++)
                {
                    double tmp = _r[row, first];
                    _r[row, first] = _r[row, second];
                    _r[row, second] = tmp;
                }
            }

            private void CheckRhs(double[] rhs)
            {
                if (rhs == null || rhs.Length != _rows)
                {
                    throw new ArgumentException(L.T("Least-squares right-hand side has the wrong length."));
                }
            }

            private double[] ApplyQT(double[] rhs)
            {
                CheckRhs(rhs);
                double[] b = (double[])rhs.Clone();
                for (int k = 0; k < _columns; k++)
                {
                    double dot = b[k];
                    for (int row = k + 1; row < _rows; row++) dot += _r[row, k] * b[row];
                    double factor = 2.0 * dot / (1.0 + ReflectorSquareNorm(k));
                    b[k] -= factor;
                    for (int row = k + 1; row < _rows; row++) b[row] -= factor * _r[row, k];
                }
                return b;
            }

            private double ReflectorSquareNorm(int k)
            {
                double sum = 0.0;
                for (int row = k + 1; row < _rows; row++) sum += _r[row, k] * _r[row, k];
                return sum;
            }

            internal double[] ApplyQ(double[] rhs)
            {
                if (rhs == null || rhs.Length != _columns)
                {
                    throw new ArgumentException(L.T("Q-transform right-hand side has the wrong length."));
                }
                double[] b = new double[_rows];
                for (int i = 0; i < _columns; i++) b[i] = rhs[i];
                for (int k = _columns - 1; k >= 0; k--)
                {
                    double dot = b[k];
                    for (int row = k + 1; row < _rows; row++) dot += _r[row, k] * b[row];
                    double factor = 2.0 * dot / (1.0 + ReflectorSquareNorm(k));
                    b[k] -= factor;
                    for (int row = k + 1; row < _rows; row++) b[row] -= factor * _r[row, k];
                }
                return b;
            }

            internal double[] SolveTranspose(double[] rhs)
            {
                if (rhs == null || rhs.Length != _columns)
                {
                    throw new ArgumentException(L.T("Transposed least-squares right-hand side has the wrong length."));
                }
                double[] permuted = new double[_columns];
                for (int i = 0; i < _columns; i++) permuted[i] = rhs[_permutation[i]];
                double[] u = new double[_columns];
                // R is upper triangular, so R^T is lower triangular. Entries
                // below the diagonal in _r store Householder reflectors and
                // must not be treated as mathematical zeroes of R.
                for (int row = 0; row < _columns; row++)
                {
                    double sum = permuted[row];
                    for (int col = 0; col < row; col++) sum -= _r[col, row] * u[col];
                    u[row] = sum / _r[row, row];
                }
                return u;
            }

            internal double[] SolveUpper(double[] rhs)
            {
                CheckRhs(rhs);
                double[] solution = new double[_columns];
                for (int row = _columns - 1; row >= 0; row--)
                {
                    double sum = rhs[row];
                    for (int col = row + 1; col < _columns; col++) sum -= _r[row, col] * solution[col];
                    solution[row] = sum / _r[row, row];
                }
                return solution;
            }

            internal double[] Solve(double[] rhs)
            {
                double[] transformed = ApplyQT(rhs);
                double[] permuted = SolveUpper(transformed);
                double[] result = new double[_columns];
                for (int i = 0; i < _columns; i++) result[_permutation[i]] = permuted[i];
                return result;
            }
        }

        private static double[] ChebyshevBasis(double x, int terms)
        {
            double[] values = new double[terms];
            values[0] = 1.0;
            if (terms > 1) values[1] = x;
            for (int p = 2; p < terms; p++) values[p] = 2.0 * x * values[p - 1] - values[p - 2];
            return values;
        }

        private static double[] FitPolynomial(double[] t, double[] values, bool[] mask, int order)
        {
            int included = 0;
            if (mask == null)
            {
                included = t.Length;
            }
            else
            {
                for (int i = 0; i < mask.Length; i++) if (mask[i]) included++;
            }
            if (included <= order)
            {
                throw new InvalidOperationException(L.F(
                    "Not enough points for a polynomial of order {0}. Try a lower polynomial order.", order));
            }

            int terms = order + 1;
            double[,] design = new double[included, terms];
            double[] rhs = new double[included];
            int row = 0;
            for (int i = 0; i < t.Length; i++)
            {
                if (mask != null && !mask[i]) continue;
                double[] basis = ChebyshevBasis(t[i], terms);
                for (int p = 0; p < terms; p++) design[row, p] = basis[p];
                rhs[row] = values[i];
                row++;
            }
            QrDecomposition qr = new QrDecomposition(design);
            double[] coefficients = qr.Solve(rhs);
            EnsureFinite(coefficients, "Polynomial fit produced non-finite coefficients.");
            return coefficients;
        }

        private static double[] EvaluatePolynomial(double[] t, double[] coefficients)
        {
            double[] result = new double[t.Length];
            for (int i = 0; i < t.Length; i++)
            {
                // Clenshaw evaluation of the Chebyshev basis used by FitPolynomial.
                double b1 = 0.0;
                double b2 = 0.0;
                for (int p = coefficients.Length - 1; p >= 1; p--)
                {
                    double b0 = 2.0 * t[i] * b1 - b2 + coefficients[p];
                    b2 = b1;
                    b1 = b0;
                }
                result[i] = t[i] * b1 - b2 + coefficients[0];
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
            double signalScale = 1.0;
            for (int i = 0; i < n; i++) signalScale = Math.Max(signalScale, Math.Abs(work[i]));
            // A constant (or numerically constant) signal has no positive residual
            // population. Round-off must not exclude every point from the fit.
            if (deviation <= signalScale * 1e-12) return baseline;

            bool[] mask = new bool[n];
            int maskCount = 0;
            for (int i = 0; i < n; i++)
            {
                mask[i] = !(baseline[i] + deviation < work[i]);
                if (mask[i]) maskCount++;
            }
            if (maskCount <= options.PolyOrder) return baseline;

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

        private static QrDecomposition SavGolDesign(int window, int polyOrder, int half)
        {
            int terms = polyOrder + 1;
            double[,] design = new double[window, terms];
            double scale = Math.Max(1.0, half);
            for (int j = 0; j < window; j++)
            {
                double x = (j - half) / scale;
                double[] basis = ChebyshevBasis(x, terms);
                for (int p = 0; p < terms; p++) design[j, p] = basis[p];
            }
            return new QrDecomposition(design);
        }

        private static double[] SavGolCoefficients(QrDecomposition qr, int polyOrder, double evaluationPosition, int half)
        {
            int terms = polyOrder + 1;
            double scale = Math.Max(1.0, half);
            double[] evalVector = ChebyshevBasis(evaluationPosition / scale, terms);
            double[] upper = qr.SolveTranspose(evalVector);
            double[] coefficients = qr.ApplyQ(upper);
            EnsureFinite(coefficients, "Savitzky-Golay coefficients are non-finite. Try a lower smoothing order.");
            return coefficients;
        }

        private static double[] SavitzkyGolay(double[] y, int window, int polyOrder)
        {
            int n = y.Length;
            int half = window / 2;
            double[] smoothed = new double[n];
            QrDecomposition qr = SavGolDesign(window, polyOrder, half);
            double[] center = SavGolCoefficients(qr, polyOrder, 0.0, half);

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
                double[] coefficients = SavGolCoefficients(qr, polyOrder, i - half, half);
                double sum = 0.0;
                for (int j = 0; j < window; j++) sum += coefficients[j] * y[j];
                smoothed[i] = sum;
            }
            int rightStart = n - window;
            for (int i = n - half; i < n; i++)
            {
                double[] coefficients = SavGolCoefficients(qr, polyOrder, (i - rightStart) - half, half);
                double sum = 0.0;
                for (int j = 0; j < window; j++) sum += coefficients[j] * y[rightStart + j];
                smoothed[i] = sum;
            }
            return smoothed;
        }
    }
}
