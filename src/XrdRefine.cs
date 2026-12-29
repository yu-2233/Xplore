using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Xplore
{
    internal sealed class RefineOptions
    {
        public double Wavelength = 1.54056;
        public double Wavelength2 = 0.0;
        public double Ka2Ratio = 0.0;
        public double RangeMin = 10.0;
        public double RangeMax = 90.0;
        public int BackgroundOrder = 3;
        public bool RefineCell = true;
        public bool RefineZero = true;
        public bool RefineProfile = true;
        public bool RefineBackground = true;
        public bool RefineScale = true;
        public bool RefineBiso = false;
        public bool RefineCoordinates = false;
        public bool RefineOccupancy = false;
        public bool RefineAniso = false;
        public int CrystalSystemMode = 0; // 0 auto, 1 triclinic, 2 monoclinic, 3 orthorhombic, 4 tetragonal, 5 hexagonal/trigonal, 6 cubic
        public double Zero = 0.0;
        public double U = 0.01;
        public double V = -0.005;
        public double W = 0.01;
        public double ProfileX = 0.03;
        public double ProfileY = 0.02;
        public int MaxIterations = 100;
        public int MaxReflectionCandidates = 2000000;
        public bool PoissonWeights = true;
        public double ConvergenceTol = 1e-6;
        public bool UseAnomalous = false;
        public bool PreferredOrientation = false;
        public int PoH = 0;
        public int PoK = 0;
        public int PoL = 1;
        public double PoR = 1.0;
        public bool RefinePo = true;
        public string InstrumentFile = "";
    }

    internal sealed class RefineParameterRow
    {
        public string Name;
        public double Value;
        public double Error;
        public string Unit;
    }

    internal sealed class RefinePeak
    {
        public int H;
        public int K;
        public int L;
        public int Multiplicity;
        public double D;
        public double TwoTheta;
        public double F2;
        public double Intensity;
        public double RelativeIntensity;
        public double Fwhm;
    }

    internal sealed class RefineResult
    {
        public double[] X;
        public double[] Observed;
        public double[] Calculated;
        public double[] Background;
        public double[] Difference;
        public double Rwp;
        public double Rp;
        public double Rexp;
        public double Chi2;
        public double Gof;
        public double DurbinWatson;
        public int Points;
        public int ParameterCount;
        public int Iterations;
        public bool Converged;
        public double A, B, C, Alpha, Beta, Gamma, Volume;
        public double Zero, U, V, W, ProfileX, ProfileY, Scale;
        public double[] BackgroundCoefficients;
        public double[] SiteBiso;
        public string[] SiteLabels;
        public bool RefineCoordinates;
        public bool RefineOccupancy;
        public bool RefineAniso;
        public double[] SiteX = new double[0];
        public double[] SiteY = new double[0];
        public double[] SiteZ = new double[0];
        public double[] SiteOccupancy = new double[0];
        public bool[] SiteAnisoUsed = new bool[0];
        public double[][] SiteAniso = new double[0][];
        public double[] SiteUeq = new double[0];
        public List<RefinePeak> Peaks = new List<RefinePeak>();
        public List<RefineParameterRow> Parameters = new List<RefineParameterRow>();
        public List<string> Log = new List<string>();
        public string Message = "";
        public int SpaceGroupNumber;
        public string SpaceGroupHm = "";
        public string PhaseName = "";
        public string Formula = "";
        public double Wavelength;
        public double Wavelength2;
        public double Ka2Ratio;
        public int BackgroundOrder;
        public string CrystalSystemName = "";
        public bool UseAnomalousDispersion;
        public bool UsePreferredOrientation;
        public int PoH;
        public int PoK;
        public int PoL;
        public double PoR;
        public string InstrumentFile = "";
        public string InstrumentResolutionInfo = "";
        public bool ProfileFromResolution;
        public string SymmetrySetting = "";
        public bool RhombohedralAxes;
        public int AtomsInUnitCell;
        public int SymmetryOperationCount;
        public int DegreesOfFreedom = -1;
        public bool FitStatisticsDefined;
        public int ReferenceOccupancySite = -1;
        public double ReferenceOccupancy;
        public bool ReferenceOccupancyFixed;
        public string IdentifiabilityNote = "";
        public int ReflectionEnumerationLimit;
        public int ReflectionCandidatesVisited;
        public string[] ElementSymbols = new string[0];
        public double[] ElementFp = new double[0];
        public double[] ElementFpp = new double[0];
    }

    internal sealed class RefineState
    {
        public double A, B, C, Alpha, Beta, Gamma;
        public double Zero;
        public double U, V, W, ProfileX, ProfileY;
        public double[] BackgroundCoefficients;
        public double Scale;
        public double[] SiteBiso;
        public double PoR = 1.0;
        public double[] SiteX = new double[0];
        public double[] SiteY = new double[0];
        public double[] SiteZ = new double[0];
        public double[] SiteOccupancy = new double[0];
        public bool[] SiteAnisoUsed = new bool[0];
        public double[][] SiteU = new double[0][];
        public bool[] SiteCoordinateFree = new bool[0];
        public double[][][] SiteCoordinateBasis = new double[0][][];
        public double[][] SiteCoordinateQ = new double[0][];
        public double[] SiteBaseX = new double[0];
        public double[] SiteBaseY = new double[0];
        public double[] SiteBaseZ = new double[0];
        public SiteAdpConstraint[] SiteAdpConstraints = new SiteAdpConstraint[0];
        public int StructureVersion;
    }

    internal sealed class SiteAdpConstraint
    {
        public int[] FreeComponents = new int[0];
        public double[][] Map = new double[6][];

        public void Enforce(double[] u)
        {
            if (u == null || FreeComponents.Length == 0) return;
            for (int comp = 0; comp < 6; comp++)
            {
                bool isFree = false;
                for (int k = 0; k < FreeComponents.Length; k++)
                {
                    if (FreeComponents[k] == comp) { isFree = true; break; }
                }
                if (isFree) continue;
                double sum = 0.0;
                for (int k = 0; k < FreeComponents.Length; k++)
                {
                    double coeff = Map != null && Map[comp] != null && k < Map[comp].Length ? Map[comp][k] : 0.0;
                    sum += coeff * u[FreeComponents[k]];
                }
                u[comp] = sum;
            }
        }
    }

    internal sealed class ReflectionRec
    {
        public int H, K, L;
        public double D;
        public double F2;
        public double F2B;
        public double PoFactor = 1.0;
    }

    internal sealed class ActiveParameter
    {
        public string Name;
        public string Unit;
        public string Key;
        public double Step;
        public double Min;
        public double Max;
        public Func<double> Get;
        public Action<double> Set;
    }

    internal sealed class InvalidTrialStateException : Exception
    {
        public InvalidTrialStateException(string message) : base(message) { }
    }

    internal sealed class PatternEvaluator
    {
        private readonly CrystalPhase _phase;
        private readonly double _wavelength;
        private readonly double _wavelength2;
        private readonly double _ka2Ratio;
        private readonly double _rangeMin;
        private readonly double _rangeMax;
        private readonly double[] _x;
        private readonly double[] _observed;
        private readonly double[] _weights;
        private readonly double[] _t;
        private readonly ElementScattering[] _uniqueElements;
        private readonly int[] _siteElementIndex;
        private readonly double[] _elementFactorBuffer;
        private readonly double[] _siteDampBuffer;
        private readonly bool _useAnomalous;
        private readonly bool _poEnabled;
        private readonly int _poH, _poK, _poL;
        private readonly InstrumentResolution _resolution;
        private readonly int _maxReflectionCandidates;
        private readonly double[] _fp1, _fpp1, _fp2, _fpp2;
        private readonly SymOp[] _ops;
        private readonly System.Threading.CancellationToken _cancellationToken;
        private int _atomCount;
        private int[] _atomSite = new int[0];
        private double[] _atomX = new double[0];
        private double[] _atomY = new double[0];
        private double[] _atomZ = new double[0];
        private int[] _atomOp = new int[0];
        private double[][] _atomU = new double[0][];
        private int _structureVersion = -1;
        private bool _hasStructure;
        private int _reflectionCandidatesVisited;
        private List<ReflectionRec> _reflections = new List<ReflectionRec>();
        private double _cacheA, _cacheB, _cacheC, _cacheAlpha, _cacheBeta, _cacheGamma;
        private double[] _cacheBiso = new double[0];
        private double _cachePoR = 1.0;
        private int _cacheStructureVersion = -1;
        private double _cacheMargin = -1.0;
        private bool _hasCache;

        public double[] Observed { get { return _observed; } }
        public double[] Weights { get { return _weights; } }
        public List<ReflectionRec> Reflections { get { return _reflections; } }
        public int PointCount { get { return _x.Length; } }
        public int ReflectionCandidatesVisited { get { return _reflectionCandidatesVisited; } }
        public int ReflectionEnumerationLimit { get { return _maxReflectionCandidates; } }
        public string[] ElementSymbols
        {
            get
            {
                string[] symbols = new string[_uniqueElements.Length];
                for (int i = 0; i < symbols.Length; i++) symbols[i] = _uniqueElements[i].Symbol;
                return symbols;
            }
        }
        public double[] ElementFp { get { return _fp1; } }
        public double[] ElementFpp { get { return _fpp1; } }

        public PatternEvaluator(CrystalPhase phase, double[] x, double[] observed, RefineOptions options,
            InstrumentResolution resolution, System.Threading.CancellationToken cancellationToken)
        {
            _phase = phase;
            _ops = phase.SymmetryOps != null && phase.SymmetryOps.Length > 0
                ? phase.SymmetryOps
                : new SymOp[] { SymOp.Identity() };
            _resolution = resolution;
            _cancellationToken = cancellationToken;
            _maxReflectionCandidates = options.MaxReflectionCandidates;
            if (_maxReflectionCandidates <= 0)
            {
                throw new ArgumentOutOfRangeException("options.MaxReflectionCandidates", L.T("Reflection candidate limit must be positive."));
            }
            _useAnomalous = options.UseAnomalous;
            _poEnabled = options.PreferredOrientation &&
                         (options.PoH != 0 || options.PoK != 0 || options.PoL != 0);
            _poH = _poEnabled ? options.PoH : 0;
            _poK = _poEnabled ? options.PoK : 0;
            _poL = _poEnabled ? options.PoL : 0;
            _wavelength = options.Wavelength;
            if (options.Wavelength2 > options.Wavelength && options.Ka2Ratio > 0.0)
            {
                _wavelength2 = options.Wavelength2;
                _ka2Ratio = options.Ka2Ratio;
            }
            else
            {
                _wavelength2 = 0.0;
                _ka2Ratio = 0.0;
            }
            _rangeMin = options.RangeMin;
            _rangeMax = options.RangeMax;
            _x = x;
            _observed = observed;
            int n = x.Length;
            _weights = new double[n];
            _t = new double[n];
            double span = _rangeMax - _rangeMin;
            if (span <= 0.0) span = 1.0;
            for (int i = 0; i < n; i++)
            {
                double w = options.PoissonWeights ? 1.0 / Math.Max(Math.Abs(observed[i]), 1.0) : 1.0;
                _weights[i] = w;
                double t = 2.0 * (x[i] - _rangeMin) / span - 1.0;
                if (t < -1.0) t = -1.0;
                if (t > 1.0) t = 1.0;
                _t[i] = t;
            }

            Dictionary<string, int> elementIndex = new Dictionary<string, int>();
            List<ElementScattering> elements = new List<ElementScattering>();
            List<int> siteIndices = new List<int>();
            for (int s = 0; s < phase.Sites.Count; s++)
            {
                string symbol = phase.Sites[s].Element;
                int index;
                if (!elementIndex.TryGetValue(symbol, out index))
                {
                    ElementScattering element = ScatteringFactors.Get(symbol);
                    index = elements.Count;
                    elements.Add(element);
                    elementIndex[symbol] = index;
                }
                siteIndices.Add(index);
            }
            _uniqueElements = elements.ToArray();
            _siteElementIndex = siteIndices.ToArray();
            _elementFactorBuffer = new double[_uniqueElements.Length];
            _siteDampBuffer = new double[phase.Sites.Count];
            _fp1 = new double[_uniqueElements.Length];
            _fpp1 = new double[_uniqueElements.Length];
            _fp2 = new double[_uniqueElements.Length];
            _fpp2 = new double[_uniqueElements.Length];
            if (_useAnomalous)
            {
                double energy1 = AnomalousFactors.EnergyFromWavelength(_wavelength);
                double energy2 = _ka2Ratio > 0.0
                    ? AnomalousFactors.EnergyFromWavelength(_wavelength2)
                    : energy1;
                for (int e = 0; e < _uniqueElements.Length; e++)
                {
                    double fp, fpp;
                    AnomalousFactors.Get(_uniqueElements[e].Z, energy1, out fp, out fpp);
                    _fp1[e] = fp;
                    _fpp1[e] = fpp;
                    if (_ka2Ratio > 0.0)
                    {
                        AnomalousFactors.Get(_uniqueElements[e].Z, energy2, out fp, out fpp);
                        _fp2[e] = fp;
                        _fpp2[e] = fpp;
                    }
                    else
                    {
                        _fp2[e] = _fp1[e];
                        _fpp2[e] = _fpp1[e];
                    }
                }
            }
        }

        private void RefreshReflections(RefineState state)
        {
            // Evaluate truncates each profile at 15 FWHM.  Include enough
            // reflections for those tails even when the widest profile lies
            // just outside the observed range.  Zero shift and profile width
            // can change during refinement, so the cache remains valid only
            // while its stored margin covers the current requirement.
            double maxFwhm = EstimateMaxFwhm(state, _rangeMin, _rangeMax);
            double requiredMargin = Math.Max(8.0, 15.0 * maxFwhm + Math.Abs(state.Zero));
            if (_hasCache && requiredMargin <= _cacheMargin + 1e-9 &&
                _cacheA == state.A && _cacheB == state.B && _cacheC == state.C &&
                _cacheAlpha == state.Alpha && _cacheBeta == state.Beta && _cacheGamma == state.Gamma &&
                _cachePoR == state.PoR && _cacheStructureVersion == state.StructureVersion &&
                _cacheBiso.Length == state.SiteBiso.Length)
            {
                bool same = true;
                for (int i = 0; i < state.SiteBiso.Length; i++)
                {
                    if (_cacheBiso[i] != state.SiteBiso[i])
                    {
                        same = false;
                        break;
                    }
                }
                if (same) return;
            }

            double alpha = state.Alpha * Math.PI / 180.0;
            double beta = state.Beta * Math.PI / 180.0;
            double gamma = state.Gamma * Math.PI / 180.0;
            double ca = Math.Cos(alpha);
            double cb = Math.Cos(beta);
            double cg = Math.Cos(gamma);
            double a2 = state.A * state.A;
            double b2 = state.B * state.B;
            double c2 = state.C * state.C;
            double g11 = b2;
            double g22 = c2;
            double g12 = state.B * state.C * ca;
            double g01 = state.A * state.B * cg;
            double g02 = state.A * state.C * cb;
            double det = a2 * (g11 * g22 - g12 * g12)
                       - g01 * (g01 * g22 - g12 * g02)
                       + g02 * (g01 * g12 - g11 * g02);
            if (det <= 1e-12)
            {
                throw new InvalidOperationException(L.T("Unit cell volume is non-positive."));
            }
            double inv00 = (g11 * g22 - g12 * g12) / det;
            double inv11 = (a2 * g22 - g02 * g02) / det;
            double inv22 = (a2 * g11 - g01 * g01) / det;
            double inv01 = (g02 * g12 - g01 * g22) / det;
            double inv02 = (g01 * g12 - g02 * g11) / det;
            double inv12 = (g01 * g02 - a2 * g12) / det;

            EnsureStructure(state);
            double sqrtInv00Inv11 = Math.Sqrt(inv00 * inv11);
            double sqrtInv00Inv22 = Math.Sqrt(inv00 * inv22);
            double sqrtInv11Inv22 = Math.Sqrt(inv11 * inv22);
            double twoPiSq = 2.0 * Math.PI * Math.PI;

            double qAxis = 0.0;
            if (_poEnabled)
            {
                double poH = _poH;
                double poK = _poK;
                double poL = _poL;
                qAxis = poH * poH * inv00 + poK * poK * inv11 + poL * poL * inv22
                      + 2.0 * poH * poK * inv01 + 2.0 * poH * poL * inv02 + 2.0 * poK * poL * inv12;
                if (qAxis <= 1e-12) qAxis = 0.0;
            }

            double margin = requiredMargin;
            double thetaMin = Math.Max(0.0, (_rangeMin - margin) * 0.5) * Math.PI / 180.0;
            double thetaMax = Math.Min(90.0, (_rangeMax + margin) * 0.5) * Math.PI / 180.0;
            double lambdaForMin = _ka2Ratio > 0.0 ? _wavelength2 : _wavelength;
            double lambdaForMax = _wavelength;
            double qMin = 4.0 * Math.Sin(thetaMin) * Math.Sin(thetaMin) / (lambdaForMin * lambdaForMin);
            double qMax = 4.0 * Math.Sin(thetaMax) * Math.Sin(thetaMax) / (lambdaForMax * lambdaForMax);

            double sqrtQMax = Math.Sqrt(qMax);
            double hBound = sqrtQMax * state.A;
            double kBound = sqrtQMax * state.B;
            if (double.IsNaN(hBound) || double.IsInfinity(hBound) ||
                double.IsNaN(kBound) || double.IsInfinity(kBound) ||
                hBound > int.MaxValue - 1 || kBound > int.MaxValue - 1)
            {
                throw new InvalidOperationException(L.T("Reflection enumeration exceeds the configured resource limit."));
            }
            int hmax = (int)Math.Ceiling(hBound);
            int kmax = (int)Math.Ceiling(kBound);
            double cellVolume = _phase.VolumeForCell(state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma);
            double shellVolume = Math.Max(0.0, Math.Pow(qMax, 1.5) - Math.Pow(qMin, 1.5));
            double estimatedCandidates = cellVolume * 4.0 * Math.PI / 3.0 * shellVolume;
            if (double.IsNaN(estimatedCandidates) || double.IsInfinity(estimatedCandidates) ||
                estimatedCandidates > (double)_maxReflectionCandidates + 128.0)
            {
                throw new InvalidOperationException(L.F(
                    "Reflection enumeration needs approximately {0} candidates, exceeding the limit of {1}. Increase MaxReflectionCandidates only if sufficient memory and time are available.",
                    estimatedCandidates.ToString("0", CultureInfo.InvariantCulture), _maxReflectionCandidates));
            }
            double projectedWork = Math.PI * state.A * state.B * qMax;
            if (double.IsNaN(projectedWork) || double.IsInfinity(projectedWork) ||
                projectedWork > (double)_maxReflectionCandidates * 8.0 + 128.0)
            {
                throw new InvalidOperationException(L.F(
                    "Reflection enumeration projected work exceeds the safe limit derived from MaxReflectionCandidates ({0}).",
                    _maxReflectionCandidates));
            }

            List<ReflectionRec> reflections = new List<ReflectionRec>();
            double[] elemF = _elementFactorBuffer;
            double[] siteDamp = _siteDampBuffer;
            int atomCount = _atomCount;
            int visited = 0;
            double coefK = inv11 - inv12 * inv12 / inv22;
            double crossK = inv01 - inv02 * inv12 / inv22;
            double rootEpsilon = 1e-10;
            double qTolerance = 1e-10 * Math.Max(1.0, qMax);
            if (coefK <= 0.0 || double.IsNaN(coefK) || double.IsInfinity(coefK))
            {
                throw new InvalidOperationException(L.T("Unit cell volume is non-positive."));
            }

            for (int h = -hmax; h <= hmax; h++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                double remainingForK = qMax - (double)h * (double)h / (state.A * state.A);
                if (remainingForK < -qTolerance) continue;
                double centerK = -(double)h * crossK / coefK;
                double radiusK = Math.Sqrt(Math.Max(0.0, remainingForK) / coefK);
                int kStart = Math.Max(-kmax, (int)Math.Ceiling(centerK - radiusK - rootEpsilon));
                int kEnd = Math.Min(kmax, (int)Math.Floor(centerK + radiusK + rootEpsilon));
                for (int k = kStart; k <= kEnd; k++)
                {
                    _cancellationToken.ThrowIfCancellationRequested();
                    double qa = inv22;
                    double qb = 2.0 * (inv12 * k + inv02 * h);
                    double qc = inv11 * k * k + 2.0 * inv01 * h * k + inv00 * h * h;
                    double discMax = qb * qb - 4.0 * qa * (qc - qMax);
                    double discScale = Math.Max(1.0, Math.Abs(qb * qb) + Math.Abs(4.0 * qa * qc));
                    if (discMax < -1e-12 * discScale) continue;
                    double sqrtDiscMax = Math.Sqrt(Math.Max(0.0, discMax));
                    int outerStart = (int)Math.Ceiling((-qb - sqrtDiscMax) / (2.0 * qa) - rootEpsilon);
                    int outerEnd = (int)Math.Floor((-qb + sqrtDiscMax) / (2.0 * qa) + rootEpsilon);
                    if (outerStart > outerEnd) continue;

                    int innerLow = outerEnd + 1;
                    int innerHigh = outerStart - 1;
                    double discMin = qb * qb - 4.0 * qa * (qc - qMin);
                    if (discMin > 0.0)
                    {
                        double sqrtDiscMin = Math.Sqrt(discMin);
                        double rootLow = (-qb - sqrtDiscMin) / (2.0 * qa);
                        double rootHigh = (-qb + sqrtDiscMin) / (2.0 * qa);
                        innerLow = (int)Math.Floor(rootLow + rootEpsilon);
                        innerHigh = (int)Math.Ceiling(rootHigh - rootEpsilon);
                    }

                    int intervalCount = discMin > 0.0 ? 2 : 1;
                    for (int interval = 0; interval < intervalCount; interval++)
                    {
                        int lStart = interval == 0 ? outerStart : Math.Max(outerStart, innerHigh);
                        int lEnd = interval == 0 ? Math.Min(outerEnd, innerLow) : outerEnd;
                        for (int l = lStart; l <= lEnd; l++)
                        {
                            if (h == 0 && k == 0 && l == 0) continue;
                            double q = (double)h * (double)h * inv00 + (double)k * (double)k * inv11 + (double)l * (double)l * inv22
                                     + 2.0 * h * k * inv01 + 2.0 * h * l * inv02 + 2.0 * k * l * inv12;
                            if (q < qMin - qTolerance || q > qMax + qTolerance || q <= 0.0) continue;
                            visited++;
                            if (visited > _maxReflectionCandidates)
                            {
                                throw new InvalidOperationException(L.F(
                                    "Reflection enumeration exceeded the limit of {0} candidates. Increase MaxReflectionCandidates only if sufficient memory and time are available.",
                                    _maxReflectionCandidates));
                            }
                            double d = 1.0 / Math.Sqrt(q);
                            double s2 = q * 0.25;
                            for (int e = 0; e < _uniqueElements.Length; e++)
                            {
                                elemF[e] = _uniqueElements[e].Factor(s2);
                            }
                            for (int s = 0; s < siteDamp.Length; s++)
                            {
                                siteDamp[s] = Math.Exp(-state.SiteBiso[s] * s2);
                            }
                            double sumRe = 0.0;
                            double sumIm = 0.0;
                            double sumRe2 = 0.0;
                            double sumIm2 = 0.0;
                            bool hasSecondAnomalous = _useAnomalous && _ka2Ratio > 0.0;
                            for (int a = 0; a < atomCount; a++)
                            {
                                int site = _atomSite[a];
                                int elementIdx = _siteElementIndex[site];
                                double damp = siteDamp[site];
                                if (state.SiteAnisoUsed[site])
                                {
                                    double[] u = _atomU[a];
                                    double dw = u[0] * (h * h * inv00)
                                              + u[1] * (k * k * inv11)
                                              + u[2] * (l * l * inv22)
                                              + 2.0 * u[3] * (h * k * sqrtInv00Inv11)
                                              + 2.0 * u[4] * (h * l * sqrtInv00Inv22)
                                              + 2.0 * u[5] * (k * l * sqrtInv11Inv22);
                                    if (double.IsNaN(dw) || double.IsInfinity(dw) || dw < -1e-10)
                                    {
                                        throw new InvalidTrialStateException(L.T("Anisotropic displacement parameters produced a non-physical reflection."));
                                    }
                                    // Only remove round-off at a positive-semidefinite boundary;
                                    // genuinely negative variances are rejected above.
                                    if (dw < 0.0) dw = 0.0;
                                    damp = Math.Exp(-twoPiSq * dw);
                                }
                                double occDamp = state.SiteOccupancy[site] * damp;
                                double phase = 2.0 * Math.PI * (h * _atomX[a] + k * _atomY[a] + l * _atomZ[a]);
                                double cosPhase = Math.Cos(phase);
                                double sinPhase = Math.Sin(phase);
                                if (_useAnomalous)
                                {
                                    double fReal = (elemF[elementIdx] + _fp1[elementIdx]) * occDamp;
                                    double fImag = _fpp1[elementIdx] * occDamp;
                                    sumRe += fReal * cosPhase - fImag * sinPhase;
                                    sumIm += fReal * sinPhase + fImag * cosPhase;
                                    if (hasSecondAnomalous)
                                    {
                                        double fReal2 = (elemF[elementIdx] + _fp2[elementIdx]) * occDamp;
                                        double fImag2 = _fpp2[elementIdx] * occDamp;
                                        sumRe2 += fReal2 * cosPhase - fImag2 * sinPhase;
                                        sumIm2 += fReal2 * sinPhase + fImag2 * cosPhase;
                                    }
                                }
                                else
                                {
                                    double f = elemF[elementIdx] * occDamp;
                                    sumRe += f * cosPhase;
                                    sumIm += f * sinPhase;
                                }
                            }
                            double f2 = sumRe * sumRe + sumIm * sumIm;
                            double f2b = hasSecondAnomalous
                                ? sumRe2 * sumRe2 + sumIm2 * sumIm2
                                : f2;
                            if (f2 < 1e-8 && f2b < 1e-8) continue;
                            double po = 1.0;
                            if (_poEnabled && qAxis > 0.0)
                            {
                                double dot = _poH * (h * inv00 + k * inv01 + l * inv02)
                                           + _poK * (h * inv01 + k * inv11 + l * inv12)
                                           + _poL * (h * inv02 + k * inv12 + l * inv22);
                                double cosA = dot / Math.Sqrt(q * qAxis);
                                if (cosA < -1.0) cosA = -1.0;
                                if (cosA > 1.0) cosA = 1.0;
                                double cos2 = cosA * cosA;
                                double r = state.PoR;
                                if (r > 1e-6)
                                {
                                    double denom = r * r * cos2 + (1.0 - cos2) / r;
                                    if (denom > 1e-12) po = Math.Pow(denom, -1.5);
                                }
                            }
                            ReflectionRec rec = new ReflectionRec();
                            rec.H = h;
                            rec.K = k;
                            rec.L = l;
                            rec.D = d;
                            rec.F2 = f2;
                            rec.F2B = f2b;
                            rec.PoFactor = po;
                            reflections.Add(rec);
                        }
                    }
                }
            }
            _reflectionCandidatesVisited = visited;

            _reflections = reflections;
            _cacheA = state.A; _cacheB = state.B; _cacheC = state.C;
            _cacheAlpha = state.Alpha; _cacheBeta = state.Beta; _cacheGamma = state.Gamma;
            _cacheBiso = (double[])state.SiteBiso.Clone();
            _cachePoR = state.PoR;
            _cacheStructureVersion = state.StructureVersion;
            _cacheMargin = requiredMargin;
            _hasCache = true;
        }

        private void EnsureStructure(RefineState state)
        {
            if (_hasStructure && _structureVersion == state.StructureVersion) return;
            List<int> sites = new List<int>();
            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            List<double> zs = new List<double>();
            List<int> ops = new List<int>();
            List<double[]> us = new List<double[]>();
            int siteCount = _phase.Sites.Count;
            double[] trans = new double[6];
            for (int s = 0; s < siteCount; s++)
            {
                List<double[]> positions = new List<double[]>();
                for (int o = 0; o < _ops.Length; o++)
                {
                    double x, y, z;
                    _ops[o].Apply(state.SiteX[s], state.SiteY[s], state.SiteZ[s], out x, out y, out z);
                    x = CrystalPhase.Wrap01(x);
                    y = CrystalPhase.Wrap01(y);
                    z = CrystalPhase.Wrap01(z);
                    bool duplicate = false;
                    for (int p = 0; p < positions.Count; p++)
                    {
                        if (CrystalPhase.PeriodicDistance(x, positions[p][0]) < 2e-3 &&
                            CrystalPhase.PeriodicDistance(y, positions[p][1]) < 2e-3 &&
                            CrystalPhase.PeriodicDistance(z, positions[p][2]) < 2e-3)
                        {
                            duplicate = true;
                            break;
                        }
                    }
                    if (duplicate) continue;
                    positions.Add(new double[] { x, y, z });
                    sites.Add(s);
                    xs.Add(x);
                    ys.Add(y);
                    zs.Add(z);
                    ops.Add(o);
                    double[] atomU = new double[6];
                    if (state.SiteAnisoUsed[s] && state.SiteU[s] != null)
                    {
                        TransformAdp(_ops[o].Rotation, state.SiteU[s], trans);
                        atomU[0] = trans[0];
                        atomU[1] = trans[1];
                        atomU[2] = trans[2];
                        atomU[3] = trans[3];
                        atomU[4] = trans[4];
                        atomU[5] = trans[5];
                        if (!IsPositiveDefiniteAdp(atomU))
                        {
                            throw new InvalidTrialStateException(L.T("Anisotropic displacement parameters must be positive definite."));
                        }
                    }
                    us.Add(atomU);
                }
            }
            _atomCount = sites.Count;
            _atomSite = sites.ToArray();
            _atomX = xs.ToArray();
            _atomY = ys.ToArray();
            _atomZ = zs.ToArray();
            _atomOp = ops.ToArray();
            _atomU = us.ToArray();
            _structureVersion = state.StructureVersion;
            _hasStructure = true;
        }

        internal static void TransformAdp(int[] rotation, double[] u, double[] output)
        {
            if (rotation == null || u == null || output == null) return;
            double[,] matrix = new double[3, 3];
            matrix[0, 0] = u[0];
            matrix[1, 1] = u[1];
            matrix[2, 2] = u[2];
            matrix[0, 1] = matrix[1, 0] = u[3];
            matrix[0, 2] = matrix[2, 0] = u[4];
            matrix[1, 2] = matrix[2, 1] = u[5];
            double[,] w = new double[3, 3];
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    double sum = 0.0;
                    for (int p = 0; p < 3; p++)
                    {
                        double rip = rotation[i * 3 + p];
                        if (rip == 0.0) continue;
                        for (int q = 0; q < 3; q++)
                        {
                            double rjq = rotation[j * 3 + q];
                            if (rjq == 0.0) continue;
                            sum += rip * matrix[p, q] * rjq;
                        }
                    }
                    w[i, j] = sum;
                }
            }
            output[0] = w[0, 0];
            output[1] = w[1, 1];
            output[2] = w[2, 2];
            output[3] = w[0, 1];
            output[4] = w[0, 2];
            output[5] = w[1, 2];
        }

        internal static bool IsPositiveDefiniteAdp(double[] u)
        {
            if (u == null || u.Length < 6) return false;
            for (int i = 0; i < 6; i++)
            {
                if (double.IsNaN(u[i]) || double.IsInfinity(u[i])) return false;
            }
            double u00 = u[0];
            double u11 = u[1];
            double u22 = u[2];
            double u01 = u[3];
            double u02 = u[4];
            double u12 = u[5];
            if (u00 <= 0.0) return false;
            double minor2 = u00 * u11 - u01 * u01;
            if (minor2 <= 0.0 || double.IsNaN(minor2) || double.IsInfinity(minor2)) return false;
            double determinant = u00 * (u11 * u22 - u12 * u12)
                               - u01 * (u01 * u22 - u12 * u02)
                               + u02 * (u01 * u12 - u11 * u02);
            return determinant > 0.0 && !double.IsNaN(determinant) && !double.IsInfinity(determinant);
        }

        internal static void ValidateState(RefineState state)
        {
            if (state == null) throw new InvalidTrialStateException(L.T("Refinement state is null."));
            RequireFiniteStateValue(state.A, "a");
            RequireFiniteStateValue(state.B, "b");
            RequireFiniteStateValue(state.C, "c");
            RequireFiniteStateValue(state.Alpha, "alpha");
            RequireFiniteStateValue(state.Beta, "beta");
            RequireFiniteStateValue(state.Gamma, "gamma");
            if (state.A <= 0.0 || state.B <= 0.0 || state.C <= 0.0 ||
                state.Alpha <= 0.0 || state.Alpha >= 180.0 ||
                state.Beta <= 0.0 || state.Beta >= 180.0 ||
                state.Gamma <= 0.0 || state.Gamma >= 180.0)
            {
                throw new InvalidTrialStateException(L.T("Unit cell parameters are outside their physical ranges."));
            }
            double volume = CrystalPhaseExtensions.VolumeForCell(
                state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma);
            if (volume <= 0.0 || double.IsNaN(volume) || double.IsInfinity(volume))
            {
                throw new InvalidTrialStateException(L.T("Unit cell volume is non-positive."));
            }
            RequireFiniteStateValue(state.Zero, "zero");
            RequireFiniteStateValue(state.U, "U");
            RequireFiniteStateValue(state.V, "V");
            RequireFiniteStateValue(state.W, "W");
            RequireFiniteStateValue(state.ProfileX, "X");
            RequireFiniteStateValue(state.ProfileY, "Y");
            RequireFiniteStateValue(state.Scale, "scale");
            RequireFiniteStateValue(state.PoR, "PoR");
            if (Math.Abs(state.Zero) > 5.0 || state.U < 0.0 || state.U > 1.0 ||
                state.V < -0.5 || state.V > 0.5 || state.W <= 0.0 || state.W > 1.0 ||
                state.ProfileX < 0.0 || state.ProfileX > 2.0 ||
                state.ProfileY < 0.0 || state.ProfileY > 2.0 ||
                state.Scale < 0.0 || state.PoR <= 0.0 || state.PoR > 5.0)
            {
                throw new InvalidTrialStateException(L.T("Profile, scale, zero shift, or orientation parameters are outside their physical ranges."));
            }
            if (state.BackgroundCoefficients == null)
            {
                throw new InvalidTrialStateException(L.T("Background coefficients are missing."));
            }
            for (int i = 0; i < state.BackgroundCoefficients.Length; i++)
            {
                RequireFiniteStateValue(state.BackgroundCoefficients[i], "background");
            }
            int siteCount = state.SiteX != null ? state.SiteX.Length : 0;
            if (siteCount == 0 || state.SiteY == null || state.SiteZ == null ||
                state.SiteOccupancy == null || state.SiteBiso == null ||
                state.SiteY.Length != siteCount || state.SiteZ.Length != siteCount ||
                state.SiteOccupancy.Length != siteCount || state.SiteBiso.Length != siteCount ||
                state.SiteAnisoUsed == null || state.SiteAnisoUsed.Length != siteCount ||
                state.SiteU == null || state.SiteU.Length != siteCount)
            {
                throw new InvalidTrialStateException(L.T("Atomic-site state arrays are inconsistent."));
            }
            for (int s = 0; s < siteCount; s++)
            {
                RequireFiniteStateValue(state.SiteX[s], "x");
                RequireFiniteStateValue(state.SiteY[s], "y");
                RequireFiniteStateValue(state.SiteZ[s], "z");
                RequireFiniteStateValue(state.SiteOccupancy[s], "occupancy");
                RequireFiniteStateValue(state.SiteBiso[s], "Biso");
                if (state.SiteOccupancy[s] < 0.0 || state.SiteOccupancy[s] > 1.0 ||
                    state.SiteBiso[s] < -5.0 || state.SiteBiso[s] > 100.0)
                {
                    throw new InvalidTrialStateException(L.T("Atomic occupancy or Biso is outside its physical range."));
                }
                if (state.SiteAnisoUsed[s] && !IsPositiveDefiniteAdp(state.SiteU[s]))
                {
                    throw new InvalidTrialStateException(L.T("Anisotropic displacement parameters must be positive definite."));
                }
            }
        }

        private static void RequireFiniteStateValue(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new InvalidTrialStateException(L.F("Refinement state contains a non-finite value for {0}.", name));
            }
        }

        public void Evaluate(RefineState state, double[] total, double[] backgroundOut, double[] peakOut)
        {
            ValidateState(state);
            RefreshReflections(state);
            int n = _x.Length;
            double[] coeffs = state.BackgroundCoefficients;
            for (int i = 0; i < n; i++)
            {
                double bg = ChebyshevValue(coeffs, _t[i]);
                total[i] = bg;
                if (backgroundOut != null) backgroundOut[i] = bg;
            }
            if (peakOut != null)
            {
                Array.Clear(peakOut, 0, n);
            }
            if (state.Scale == 0.0 || _reflections.Count == 0) return;

            double sqrt4ln2pi = Math.Sqrt(4.0 * Math.Log(2.0) / Math.PI);
            double ln2x4 = 4.0 * Math.Log(2.0);
            int wavelengthCount = _ka2Ratio > 0.0 ? 2 : 1;
            for (int r = 0; r < _reflections.Count; r++)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                ReflectionRec rec = _reflections[r];
                for (int wIndex = 0; wIndex < wavelengthCount; wIndex++)
                {
                    double lambda = wIndex == 0 ? _wavelength : _wavelength2;
                    double weight = wIndex == 0 ? 1.0 : _ka2Ratio;
                    double sinTheta = lambda / (2.0 * rec.D);
                    if (sinTheta <= 1e-8 || sinTheta >= 0.999999) continue;
                    double theta = Math.Asin(sinTheta);
                    double twoTheta = 2.0 * theta * 180.0 / Math.PI;
                    double sinT = Math.Sin(theta);
                    double cosTheta = Math.Cos(theta);
                    double cos2T = Math.Cos(2.0 * theta);
                    if (sinT < 1e-8 || cosTheta < 1e-8) continue;
                    double lp = (1.0 + cos2T * cos2T) / (sinT * sinT * cosTheta);
                    if (lp <= 0.0 || double.IsNaN(lp) || double.IsInfinity(lp)) continue;
                    double tanTheta = sinT / cosTheta;
                    double fwhm, eta;
                    ResolveProfile(state, tanTheta, cosTheta, twoTheta, out fwhm, out eta);

                    double center = twoTheta + state.Zero;
                    double cut = 15.0 * fwhm;
                    if (cut < 0.02) cut = 0.02;
                    int start = LowerBound(_x, center - cut);
                    int end = UpperBound(_x, center + cut);
                    if (start >= end) continue;
                    double f2ForLambda = wIndex == 0 ? rec.F2 : rec.F2B;
                    double area = state.Scale * f2ForLambda * lp * weight * rec.PoFactor;
                    if (area == 0.0 || double.IsNaN(area) || double.IsInfinity(area)) continue;
                    double normG = sqrt4ln2pi / fwhm;
                    double normL = 2.0 / (Math.PI * fwhm);
                    double invFwhm = 1.0 / fwhm;
                    for (int i = start; i < end; i++)
                    {
                        double dx = _x[i] - center;
                        double u = dx * invFwhm;
                        double g = normG * Math.Exp(-ln2x4 * u * u);
                        double l = normL / (1.0 + 4.0 * u * u);
                        double value = area * ((1.0 - eta) * g + eta * l);
                        total[i] += value;
                        if (peakOut != null) peakOut[i] += value;
                    }
                }
            }
        }

        public double WeightedCost(double[] total)
        {
            double sum = 0.0;
            for (int i = 0; i < total.Length; i++)
            {
                double diff = _observed[i] - total[i];
                sum += _weights[i] * diff * diff;
            }
            return sum;
        }

        public static double TchFwhm(double fg, double fl)
        {
            double fg2 = fg * fg;
            double fg3 = fg2 * fg;
            double fg4 = fg3 * fg;
            double fg5 = fg4 * fg;
            double fl2 = fl * fl;
            double fl3 = fl2 * fl;
            double fl4 = fl3 * fl;
            double fl5 = fl4 * fl;
            double sum = fg5
                       + 2.69269 * fg4 * fl
                       + 2.42843 * fg3 * fl2
                       + 4.47163 * fg2 * fl3
                       + 0.07842 * fg * fl4
                       + fl5;
            if (sum <= 0.0) return 1e-4;
            return Math.Pow(sum, 0.2);
        }

        private double EstimateMaxFwhm(RefineState state, double rangeMin, double rangeMax)
        {
            double low = Math.Max(0.0, rangeMin - Math.Abs(state.Zero) - 8.0);
            double high = Math.Min(180.0, rangeMax + Math.Abs(state.Zero) + 8.0);
            double maxFwhm = 0.0;
            if (_resolution != null && _resolution.UsesFixedProfile)
            {
                for (int i = 0; i < _resolution.Fwhm.Length; i++)
                {
                    if (_resolution.Fwhm[i] > maxFwhm) maxFwhm = _resolution.Fwhm[i];
                }
            }
            // Caglioti widths need not be monotonic when V is negative, so
            // sample the extended angular interval as well as both endpoints.
            const int samples = 256;
            for (int i = 0; i <= samples; i++)
            {
                double twoTheta = low + (high - low) * i / samples;
                double theta = twoTheta * Math.PI / 360.0;
                double fwhm, eta;
                ResolveProfile(state, Math.Tan(theta), Math.Cos(theta), twoTheta, out fwhm, out eta);
                if (fwhm > maxFwhm) maxFwhm = fwhm;
            }
            if (double.IsNaN(maxFwhm) || double.IsInfinity(maxFwhm))
            {
                throw new InvalidOperationException(L.T("The instrumental profile width is not finite."));
            }
            return maxFwhm;
        }

        private void ResolveProfile(RefineState state, double tanTheta, double cosTheta, double twoThetaDeg,
            out double fwhm, out double eta)
        {
            if (_resolution != null && _resolution.UsesFixedProfile)
            {
                double rfwhm, reta;
                if (_resolution.TryGetProfile(twoThetaDeg, out rfwhm, out reta))
                {
                    fwhm = rfwhm;
                    if (fwhm < 1e-4) fwhm = 1e-4;
                    if (reta >= 0.0)
                    {
                        eta = reta;
                        return;
                    }
                    double flCur = state.ProfileX * tanTheta + state.ProfileY / cosTheta;
                    if (flCur < 1e-6) flCur = 1e-6;
                    eta = MixingEta(flCur, fwhm);
                    return;
                }
            }
            double gg2 = state.U * tanTheta * tanTheta + state.V * tanTheta + state.W;
            if (gg2 < 1e-8) gg2 = 1e-8;
            double fg = Math.Sqrt(gg2);
            double fl = state.ProfileX * tanTheta + state.ProfileY / cosTheta;
            if (fl < 1e-6) fl = 1e-6;
            fwhm = TchFwhm(fg, fl);
            eta = MixingEta(fl, fwhm);
        }

        private static double MixingEta(double fl, double fwhm)
        {
            double rMix = fl / fwhm;
            if (rMix < 0.0) rMix = 0.0;
            if (rMix > 1.0) rMix = 1.0;
            double eta = 1.36603 * rMix - 0.47719 * rMix * rMix + 0.11116 * rMix * rMix * rMix;
            if (eta < 0.0) eta = 0.0;
            if (eta > 1.0) eta = 1.0;
            return eta;
        }

        public void ComputeFwhm(RefineState state, double twoThetaDeg, out double fwhm, out double eta)
        {
            double theta = twoThetaDeg * Math.PI / 360.0;
            double tanTheta = Math.Tan(theta);
            double cosTheta = Math.Cos(theta);
            if (cosTheta < 1e-6) cosTheta = 1e-6;
            ResolveProfile(state, tanTheta, cosTheta, twoThetaDeg, out fwhm, out eta);
        }

        public void ReflectionMainPosition(ReflectionRec rec, out double twoTheta, out double lp)
        {
            twoTheta = 0.0;
            lp = 0.0;
            double sinTheta = _wavelength / (2.0 * rec.D);
            if (sinTheta <= 1e-8 || sinTheta >= 0.999999) return;
            double theta = Math.Asin(sinTheta);
            twoTheta = 2.0 * theta * 180.0 / Math.PI;
            double sinT = Math.Sin(theta);
            double cosTheta = Math.Cos(theta);
            if (sinT < 1e-8 || cosTheta < 1e-8) return;
            double cos2T = Math.Cos(2.0 * theta);
            lp = (1.0 + cos2T * cos2T) / (sinT * sinT * cosTheta);
        }

        private static double ChebyshevValue(double[] coeffs, double t)
        {
            if (coeffs == null || coeffs.Length == 0) return 0.0;
            double sum = coeffs[0];
            if (coeffs.Length == 1) return sum;
            double tPrev = 1.0;
            double tCur = t;
            sum += coeffs[1] * tCur;
            for (int k = 2; k < coeffs.Length; k++)
            {
                double tNext = 2.0 * t * tCur - tPrev;
                sum += coeffs[k] * tNext;
                tPrev = tCur;
                tCur = tNext;
            }
            return sum;
        }

        private static double[] ChebyshevTerms(double t, int count)
        {
            double[] terms = new double[count];
            if (count <= 0) return terms;
            terms[0] = 1.0;
            if (count == 1) return terms;
            terms[1] = t;
            for (int k = 2; k < count; k++)
            {
                terms[k] = 2.0 * t * terms[k - 1] - terms[k - 2];
            }
            return terms;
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
    }

    internal static class XrdRefiner
    {
        private const double MaxObservedIntensity = 1e150;

        public static RefineResult Refine(CrystalPhase phase, double[] inputX, double[] inputY, RefineOptions options)
        {
            return Refine(phase, inputX, inputY, options, System.Threading.CancellationToken.None);
        }

        public static RefineResult Refine(CrystalPhase phase, double[] inputX, double[] inputY, RefineOptions options, System.Threading.CancellationToken cancellationToken)
        {
            if (phase == null) throw new ArgumentNullException("phase");
            if (inputX == null || inputY == null || inputX.Length != inputY.Length)
            {
                throw new ArgumentException(L.T("Observed data arrays are invalid."));
            }
            if (options == null) options = new RefineOptions();
            ValidateOptions(options);
            ValidateObservedArrays(inputX, inputY);
            ValidatePhase(phase);

            InstrumentResolution resolution = null;
            if (!string.IsNullOrEmpty(options.InstrumentFile))
            {
                resolution = InstrumentResolution.Load(options.InstrumentFile);
            }

            double[] x;
            double[] y;
            SelectObserved(inputX, inputY, options.RangeMin, options.RangeMax, out x, out y);
            if (x.Length < 10)
            {
                throw new ArgumentException(L.T("At least 10 observed points are required in the selected 2θ range."));
            }
            if (x.Length <= options.BackgroundOrder + 1)
            {
                throw new ArgumentException(L.T("The number of observed points must be greater than the number of background coefficients."));
            }

            RefineSetting setting = PrepareRefineSetting(phase, options);
            CrystalPhase workPhase = setting.Phase;
            int resolvedSystem = setting.System;
            int uniqueAngle;
            RefineState state = CreateInitialState(
                workPhase, options, resolvedSystem, setting.RhombohedralAxes, out uniqueAngle);
            state.BackgroundCoefficients = new double[options.BackgroundOrder + 1];
            if (resolution != null)
            {
                if (resolution.HasCaglioti)
                {
                    state.U = resolution.U;
                    state.V = resolution.V;
                    state.W = resolution.W;
                    state.ProfileX = resolution.X;
                    state.ProfileY = resolution.Y;
                }
                if (resolution.HasZero) state.Zero = resolution.Zero;
            }
            try
            {
                PatternEvaluator.ValidateState(state);
            }
            catch (InvalidTrialStateException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            double[] initialBackground = FitPolynomialBackground(
                x, y, options.BackgroundOrder, options.RangeMin, options.RangeMax);
            state.BackgroundCoefficients = initialBackground;
            try
            {
                PatternEvaluator.ValidateState(state);
            }
            catch (InvalidTrialStateException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            PatternEvaluator evaluator = new PatternEvaluator(workPhase, x, y, options, resolution, cancellationToken);
            int n = x.Length;
            double[] calc = new double[n];
            double[] bg = new double[n];
            double[] peak = new double[n];
            state.Scale = 1.0;
            try
            {
                evaluator.Evaluate(state, calc, bg, peak);
            }
            catch (InvalidTrialStateException ex)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }

            // Use exactly the same weights as WeightedCost when estimating the
            // initial scale.  The previous unweighted estimate was inconsistent
            // with Poisson-weighted refinement.
            double num = 0.0;
            double den = 0.0;
            double[] initialWeights = evaluator.Weights;
            for (int i = 0; i < n; i++)
            {
                double residual = y[i] - bg[i];
                num += initialWeights[i] * peak[i] * residual;
                den += initialWeights[i] * peak[i] * peak[i];
            }
            if (den <= 1e-20 || double.IsNaN(den) || double.IsInfinity(den))
            {
                throw new InvalidOperationException(
                    L.T("No diffraction peaks fall within the selected 2θ range. Check the CIF, unit cell and wavelength."));
            }
            double initialScale = num / den;
            if (initialScale <= 0.0 || double.IsNaN(initialScale) || double.IsInfinity(initialScale))
            {
                double maxPeak = 0.0;
                double maxResidual = 0.0;
                for (int i = 0; i < n; i++)
                {
                    if (peak[i] > maxPeak) maxPeak = peak[i];
                    double r = y[i] - bg[i];
                    if (r > maxResidual) maxResidual = r;
                }
                initialScale = maxPeak > 0.0 ? Math.Max(maxResidual / maxPeak, 1e-9) : 1.0;
            }
            state.Scale = initialScale;

            double maxObserved = 0.0;
            for (int i = 0; i < n; i++)
            {
                if (y[i] > maxObserved) maxObserved = y[i];
            }
            if (maxObserved <= 0.0) maxObserved = 1.0;

            int referenceOccupancySite = -1;
            if (options.RefineScale && options.RefineOccupancy)
            {
                // Fixing a zero-occupancy site does not constrain the scale /
                // occupancy product at all, so pick the first occupied site.
                for (int s = 0; s < workPhase.Sites.Count; s++)
                {
                    if (workPhase.Sites[s].Occupancy > 1e-12)
                    {
                        referenceOccupancySite = s;
                        break;
                    }
                }
            }
            List<ActiveParameter> active = BuildActiveParameters(
                workPhase, state, options, resolvedSystem, uniqueAngle, maxObserved,
                resolution, setting.RhombohedralAxes, referenceOccupancySite);
            int p = active.Count;
            if (n <= p)
            {
                throw new InvalidOperationException(L.F(
                    "The refinement is underdetermined: {0} observed points for {1} free parameters. Reduce the parameter count or use more data points.",
                    n, p));
            }

            // Capture real values before entering the solver.  Every iteration
            // and every trial has its own snapshot and restores it on all exits.
            double[] oldValues = new double[p];
            CaptureActiveValues(active, oldValues);
            evaluator.Evaluate(state, calc, bg, peak);
            double cost = evaluator.WeightedCost(calc);
            double lambda = 1e-3;
            bool converged = false;
            bool stoppedNoImprovement = false;
            int iterationsDone = 0;
            double[] tempCalc = new double[n];
            double[][] jacobian = new double[p][];
            List<string> log = new List<string>();
            if (referenceOccupancySite >= 0)
            {
                string note = L.F(
                    "Scale and occupancy are not separately identifiable. Occupancy for reference site {0} is fixed at {1:0.######}; all other occupancies and the scale are refined.",
                    workPhase.Sites[referenceOccupancySite].Label, state.SiteOccupancy[referenceOccupancySite]);
                log.Add(note);
            }

            if (p == 0 || options.MaxIterations == 0)
            {
                converged = true;
            }
            else
            {
                for (int iter = 1; iter <= options.MaxIterations; iter++)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw new System.OperationCanceledException();
                    }
                    iterationsDone = iter;
                    double[] iterationStart = new double[p];
                    CaptureActiveValues(active, iterationStart);
                    bool committed = false;
                    bool accepted = false;
                    try
                    {
                        bool jacobianValid = true;
                        double[] trialScales = new double[] { 1.0, -1.0, 0.1, -0.1, 0.01, -0.01 };
                        for (int j = 0; j < p; j++)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            ActiveParameter ap = active[j];
                            double orig = ap.Get();
                            double baseStep = ap.Step;
                            if (baseStep <= 0.0 || double.IsNaN(baseStep) || double.IsInfinity(baseStep)) baseStep = 1e-5;
                            double[] column = new double[n];
                            bool gotColumn = false;
                            // A perturbation can leave the valid domain (e.g. an
                            // ADP near the positive-definite boundary). Retry with
                            // smaller signed steps; if none is valid, leave this
                            // column zero instead of aborting refinement of every
                            // other parameter.
                            for (int s = 0; s < trialScales.Length && !gotColumn; s++)
                            {
                                double h = baseStep * trialScales[s];
                                if (h == 0.0) continue;
                                double trial = orig + h;
                                if (trial < ap.Min || trial > ap.Max) continue;
                                try
                                {
                                    ap.Set(trial);
                                    evaluator.Evaluate(state, tempCalc, null, null);
                                    double invH = 1.0 / h;
                                    bool finite = true;
                                    for (int i = 0; i < n; i++)
                                    {
                                        if ((i & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                                        double value = (tempCalc[i] - calc[i]) * invH;
                                        if (double.IsNaN(value) || double.IsInfinity(value))
                                        {
                                            finite = false;
                                            break;
                                        }
                                        column[i] = value;
                                    }
                                    if (finite) gotColumn = true;
                                }
                                catch (InvalidTrialStateException)
                                {
                                }
                                finally
                                {
                                    ap.Set(orig);
                                }
                            }
                            if (!gotColumn) Array.Clear(column, 0, column.Length);
                            jacobian[j] = column;
                        }

                        double bestCost = cost;
                        double[] acceptedDelta = null;
                        if (jacobianValid)
                        {
                            double[,] normal = new double[p, p];
                            double[] rhs = new double[p];
                            double[] w = evaluator.Weights;
                            double[] obs = evaluator.Observed;
                            for (int j = 0; j < p; j++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                double[] colJ = jacobian[j];
                                double bsum = 0.0;
                                for (int i = 0; i < n; i++)
                                {
                                    if ((i & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                                    double weighted = w[i] * colJ[i];
                                    bsum += weighted * (obs[i] - calc[i]);
                                    for (int k = 0; k <= j; k++)
                                    {
                                        normal[j, k] += weighted * jacobian[k][i];
                                    }
                                }
                                rhs[j] = bsum;
                            }
                            for (int j = 0; j < p; j++)
                            {
                                for (int k = 0; k < j; k++) normal[k, j] = normal[j, k];
                            }
                            double maxDiag = 0.0;
                            for (int j = 0; j < p; j++)
                            {
                                if (normal[j, j] > maxDiag) maxDiag = normal[j, j];
                            }
                            if (maxDiag <= 0.0 || double.IsNaN(maxDiag) || double.IsInfinity(maxDiag)) maxDiag = 1.0;

                            for (int attempt = 0; attempt < 10; attempt++)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                double[,] damped = new double[p, p];
                                for (int j = 0; j < p; j++)
                                {
                                    for (int k = 0; k < p; k++) damped[j, k] = normal[j, k];
                                    damped[j, j] += lambda * Math.Max(normal[j, j], maxDiag * 1e-4);
                                    if (damped[j, j] <= 0.0) damped[j, j] = 1e-18;
                                }
                                double[] delta = SolveLinear(damped, rhs);
                                if (delta == null)
                                {
                                    lambda *= 10.0;
                                    continue;
                                }

                                double[] attemptStart = new double[p];
                                CaptureActiveValues(active, attemptStart);
                                bool acceptedAttempt = false;
                                try
                                {
                                    for (int j = 0; j < p; j++)
                                    {
                                        double value = attemptStart[j] + delta[j];
                                        if (value < active[j].Min) value = active[j].Min;
                                        if (value > active[j].Max) value = active[j].Max;
                                        active[j].Set(value);
                                    }
                                    double newCost = double.PositiveInfinity;
                                    try
                                    {
                                        newCost = evaluator.WeightedCost(EvaluateInto(evaluator, state, tempCalc));
                                    }
                                    catch (InvalidTrialStateException)
                                    {
                                        newCost = double.PositiveInfinity;
                                    }
                                    if (!double.IsNaN(newCost) && !double.IsInfinity(newCost) && newCost < cost)
                                    {
                                        accepted = true;
                                        acceptedAttempt = true;
                                        bestCost = newCost;
                                        acceptedDelta = delta;
                                    }
                                }
                                finally
                                {
                                    if (!acceptedAttempt) RestoreActiveValues(active, attemptStart);
                                }
                                if (accepted) break;
                                lambda *= 8.0;
                                if (lambda > 1e12) break;
                            }
                        }

                        if (!accepted)
                        {
                            stoppedNoImprovement = true;
                            log.Add(L.F("Iter {0}: no further improvement (Rwp {1:0.000}%)",
                                iter, ComputeRwpPercent(evaluator, calc)));
                        }
                        else
                        {
                            double previousCost = cost;
                            cost = bestCost;
                            double[] newCalc = new double[n];
                            evaluator.Evaluate(state, newCalc, null, null);
                            calc = newCalc;
                            lambda = Math.Max(lambda * 0.3, 1e-10);
                            double rwpNow = ComputeRwpPercent(evaluator, calc);
                            log.Add(L.F("Iter {0}: Rwp {1:0.000}%  lambda={2:0.###E+0}", iter, rwpNow, lambda));
                            double relative = (previousCost - cost) / Math.Max(previousCost, 1e-30);
                            bool smallDelta = true;
                            if (acceptedDelta != null)
                            {
                                for (int j = 0; j < p; j++)
                                {
                                    if (Math.Abs(acceptedDelta[j]) > Math.Max(1e-6, 1e-3 * active[j].Step))
                                    {
                                        smallDelta = false;
                                        break;
                                    }
                                }
                            }
                            if (relative < options.ConvergenceTol || smallDelta || rwpNow < 0.05)
                            {
                                converged = true;
                            }
                            committed = true;
                            if (converged) break;
                        }
                    }
                    finally
                    {
                        if (!committed) RestoreActiveValues(active, iterationStart);
                    }
                    if (!accepted) break;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            evaluator.Evaluate(state, calc, bg, peak);
            double finalCost = evaluator.WeightedCost(calc);
            double[] wFinal = evaluator.Weights;
            double sumWObs2 = 0.0;
            double sumWDiff2 = 0.0;
            double sumAbsDiff = 0.0;
            double sumAbsObs = 0.0;
            for (int i = 0; i < n; i++)
            {
                double diff = y[i] - calc[i];
                sumWObs2 += wFinal[i] * y[i] * y[i];
                sumWDiff2 += wFinal[i] * diff * diff;
                sumAbsDiff += Math.Abs(diff);
                sumAbsObs += Math.Abs(y[i]);
            }
            RefineResult result = new RefineResult();
            result.X = x;
            result.Observed = y;
            result.Calculated = calc;
            result.Background = bg;
            result.Difference = new double[n];
            for (int i = 0; i < n; i++) result.Difference[i] = y[i] - calc[i];

            double dwNum = 0.0;
            double dwDen = 0.0;
            for (int i = 1; i < n; i++)
            {
                double d = result.Difference[i] - result.Difference[i - 1];
                dwNum += d * d;
            }
            for (int i = 0; i < n; i++) dwDen += result.Difference[i] * result.Difference[i];
            result.DurbinWatson = dwDen > 0.0 && !double.IsNaN(dwNum) && !double.IsInfinity(dwNum) &&
                                  !double.IsNaN(dwDen) && !double.IsInfinity(dwDen)
                ? dwNum / dwDen : double.NaN;
            result.Points = n;
            result.ParameterCount = p;
            result.Iterations = iterationsDone;
            result.Converged = converged;
            result.Rwp = sumWObs2 > 0.0 ? Math.Sqrt(sumWDiff2 / sumWObs2) * 100.0 : double.NaN;
            result.Rp = sumAbsObs > 0.0 ? sumAbsDiff / sumAbsObs * 100.0 : double.NaN;
            result.DegreesOfFreedom = n - p;
            result.FitStatisticsDefined = n > p && sumWObs2 > 0.0;
            if (result.FitStatisticsDefined)
            {
                double rexpRatio = Math.Sqrt((double)(n - p) / sumWObs2) * 100.0;
                result.Rexp = rexpRatio;
                result.Gof = rexpRatio > 0.0 ? result.Rwp / rexpRatio : double.NaN;
                result.Chi2 = sumWDiff2 / (n - p);
            }
            else
            {
                result.Rexp = double.NaN;
                result.Gof = double.NaN;
                result.Chi2 = double.NaN;
            }
            if (!result.FitStatisticsDefined || double.IsNaN(result.Rwp) || double.IsInfinity(result.Rwp) ||
                double.IsNaN(result.Rp) || double.IsInfinity(result.Rp) ||
                double.IsNaN(result.Rexp) || double.IsInfinity(result.Rexp) ||
                double.IsNaN(result.Gof) || double.IsInfinity(result.Gof) ||
                double.IsNaN(result.Chi2) || double.IsInfinity(result.Chi2))
            {
                result.FitStatisticsDefined = false;
                result.Rwp = double.NaN;
                result.Rp = double.NaN;
                result.Rexp = double.NaN;
                result.Gof = double.NaN;
                result.Chi2 = double.NaN;
            }
            result.A = state.A;
            result.B = state.B;
            result.C = state.C;
            result.Alpha = state.Alpha;
            result.Beta = state.Beta;
            result.Gamma = state.Gamma;
            result.Volume = workPhase.VolumeForCell(state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma);
            result.Zero = state.Zero;
            result.U = state.U;
            result.V = state.V;
            result.W = state.W;
            result.ProfileX = state.ProfileX;
            result.ProfileY = state.ProfileY;
            result.Scale = state.Scale;
            result.BackgroundCoefficients = (double[])state.BackgroundCoefficients.Clone();
            result.SiteBiso = (double[])state.SiteBiso.Clone();
            result.SiteLabels = new string[workPhase.Sites.Count];
            for (int s = 0; s < workPhase.Sites.Count; s++) result.SiteLabels[s] = workPhase.Sites[s].Label;
            result.RefineCoordinates = options.RefineCoordinates;
            result.RefineOccupancy = options.RefineOccupancy;
            result.RefineAniso = options.RefineAniso;
            result.SiteX = (double[])state.SiteX.Clone();
            result.SiteY = (double[])state.SiteY.Clone();
            result.SiteZ = (double[])state.SiteZ.Clone();
            result.SiteOccupancy = (double[])state.SiteOccupancy.Clone();
            result.SiteAnisoUsed = (bool[])state.SiteAnisoUsed.Clone();
            result.SiteAniso = new double[workPhase.Sites.Count][];
            result.SiteUeq = new double[workPhase.Sites.Count];
            double[] recipFinal = CrystalPhaseExtensions.ReciprocalMetric(
                state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma);
            for (int s = 0; s < workPhase.Sites.Count; s++)
            {
                double[] u = state.SiteU[s] != null ? (double[])state.SiteU[s].Clone() : new double[6];
                result.SiteAniso[s] = u;
                if (state.SiteAnisoUsed[s])
                {
                    result.SiteUeq[s] = CrystalPhaseExtensions.EquivalentIsotropicU(
                        recipFinal, state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma, u);
                }
                else
                {
                    result.SiteUeq[s] = state.SiteBiso[s] / (8.0 * Math.PI * Math.PI);
                }
            }
            result.SpaceGroupNumber = phase.SpaceGroupNumber;
            result.SpaceGroupHm = phase.SpaceGroupHm;
            result.PhaseName = phase.DisplayName;
            result.Formula = phase.Formula;
            result.Wavelength = options.Wavelength;
            result.Wavelength2 = options.Wavelength2;
            result.Ka2Ratio = options.Ka2Ratio;
            result.BackgroundOrder = options.BackgroundOrder;
            result.CrystalSystemName = CrystalSystemDisplayName(resolvedSystem);
            result.UseAnomalousDispersion = options.UseAnomalous;
            result.UsePreferredOrientation = options.PreferredOrientation;
            result.PoH = options.PoH;
            result.PoK = options.PoK;
            result.PoL = options.PoL;
            result.PoR = state.PoR;
            result.InstrumentFile = options.InstrumentFile ?? "";
            if (resolution != null)
            {
                result.InstrumentResolutionInfo = resolution.Summary();
                result.ProfileFromResolution = resolution.UsesFixedProfile;
            }
            result.SymmetrySetting = setting.Description;
            result.RhombohedralAxes = setting.RhombohedralAxes;
            result.AtomsInUnitCell = workPhase.Atoms.Count;
            result.SymmetryOperationCount = workPhase.SymmetryOps.Length;
            result.ReferenceOccupancySite = referenceOccupancySite;
            result.ReferenceOccupancyFixed = referenceOccupancySite >= 0;
            if (referenceOccupancySite >= 0)
            {
                result.ReferenceOccupancy = state.SiteOccupancy[referenceOccupancySite];
                result.IdentifiabilityNote = L.F(
                    "Scale/occupancy degeneracy removed by fixing reference site {0} occupancy at {1:0.######}.",
                    workPhase.Sites[referenceOccupancySite].Label, result.ReferenceOccupancy);
            }
            result.ReflectionEnumerationLimit = evaluator.ReflectionEnumerationLimit;
            result.ReflectionCandidatesVisited = evaluator.ReflectionCandidatesVisited;
            if (options.UseAnomalous)
            {
                result.ElementSymbols = evaluator.ElementSymbols;
                result.ElementFp = (double[])evaluator.ElementFp.Clone();
                result.ElementFpp = (double[])evaluator.ElementFpp.Clone();
            }
            result.Log = log;
            if (phase.Warning.Length > 0) result.Message = phase.Warning;
            else if (!converged && options.MaxIterations > 0)
            {
                result.Message = stoppedNoImprovement
                    ? L.T("Refinement stopped because no further improvement was found.")
                    : L.T("Reached maximum iterations before full convergence.");
            }
            else
            {
                result.Message = L.T("Refinement finished.");
            }
            if (result.IdentifiabilityNote.Length > 0)
            {
                if (result.Message.Length > 0) result.Message += " ";
                result.Message += result.IdentifiabilityNote;
            }

            FillParameterRows(result, active, evaluator, state, calc, p, cancellationToken);
            // FillParameterRows restores each finite-difference perturbation;
            // recalculate the committed state so cached peaks and the returned
            // pattern cannot describe the last parameter column.
            evaluator.Evaluate(state, calc, bg, peak);
            result.Calculated = calc;
            result.Background = bg;
            FillPeaks(result, evaluator, state);
            return result;
        }

        private static void ValidateOptions(RefineOptions options)
        {
            RequireFiniteOption(options.Wavelength, "Wavelength");
            RequireFiniteOption(options.Wavelength2, "Wavelength2");
            RequireFiniteOption(options.Ka2Ratio, "Ka2Ratio");
            RequireFiniteOption(options.RangeMin, "RangeMin");
            RequireFiniteOption(options.RangeMax, "RangeMax");
            RequireFiniteOption(options.Zero, "Zero");
            RequireFiniteOption(options.U, "U");
            RequireFiniteOption(options.V, "V");
            RequireFiniteOption(options.W, "W");
            RequireFiniteOption(options.ProfileX, "ProfileX");
            RequireFiniteOption(options.ProfileY, "ProfileY");
            RequireFiniteOption(options.ConvergenceTol, "ConvergenceTol");
            RequireFiniteOption(options.PoR, "PoR");

            if (options.Wavelength <= 0.0)
            {
                throw new ArgumentOutOfRangeException("options.Wavelength", L.T("Wavelength must be a positive number."));
            }
            if (options.Wavelength2 < 0.0)
            {
                throw new ArgumentOutOfRangeException("options.Wavelength2", L.T("Wavelength2 must be non-negative."));
            }
            if (options.Ka2Ratio < 0.0 || options.Ka2Ratio > 1.0)
            {
                throw new ArgumentOutOfRangeException("options.Ka2Ratio", L.T("Kα2 ratio must be between 0 and 1."));
            }
            if (options.Wavelength2 > 0.0)
            {
                if (options.Wavelength2 <= options.Wavelength || options.Ka2Ratio <= 0.0)
                {
                    throw new ArgumentOutOfRangeException("options.Wavelength2",
                        L.T("A Kα2 wavelength must be longer than Kα1 and have a positive ratio."));
                }
            }
            else if (options.Ka2Ratio != 0.0)
            {
                throw new ArgumentOutOfRangeException("options.Ka2Ratio",
                    L.T("Kα2 ratio requires a valid second wavelength."));
            }
            if (options.RangeMin < 0.0 || options.RangeMax > 180.0 || options.RangeMax <= options.RangeMin)
            {
                throw new ArgumentOutOfRangeException("options.RangeMin",
                    L.T("The 2θ range must satisfy 0 <= min < max <= 180 degrees."));
            }
            if (options.BackgroundOrder < 0 || options.BackgroundOrder > 12)
            {
                throw new ArgumentOutOfRangeException("options.BackgroundOrder",
                    L.T("Background polynomial order must be 0-12."));
            }
            if (options.MaxIterations < 0 || options.MaxIterations > 10000)
            {
                throw new ArgumentOutOfRangeException("options.MaxIterations",
                    L.T("Max iterations must be between 0 and 10000."));
            }
            if (options.MaxReflectionCandidates <= 0)
            {
                throw new ArgumentOutOfRangeException("options.MaxReflectionCandidates",
                    L.T("Reflection candidate limit must be positive."));
            }
            if (options.CrystalSystemMode < 0 || options.CrystalSystemMode > 6)
            {
                throw new ArgumentOutOfRangeException("options.CrystalSystemMode",
                    L.T("Crystal system mode must be 0-6."));
            }
            if (Math.Abs(options.Zero) > 5.0)
            {
                throw new ArgumentOutOfRangeException("options.Zero", L.T("Zero shift must be between -5 and 5 degrees."));
            }
            if (options.U < 0.0 || options.U > 1.0 || options.V < -0.5 || options.V > 0.5 ||
                options.W <= 0.0 || options.W > 1.0 ||
                options.ProfileX < 0.0 || options.ProfileX > 2.0 ||
                options.ProfileY < 0.0 || options.ProfileY > 2.0)
            {
                throw new ArgumentOutOfRangeException("options",
                    L.T("Profile parameters are outside their physical ranges."));
            }
            if (options.ConvergenceTol <= 0.0 || options.ConvergenceTol > 1.0)
            {
                throw new ArgumentOutOfRangeException("options.ConvergenceTol",
                    L.T("Convergence tolerance must be between 0 and 1."));
            }
            if (options.PoR <= 0.0 || options.PoR > 5.0 ||
                (options.PreferredOrientation && options.PoR < 0.05))
            {
                throw new ArgumentOutOfRangeException("options.PoR",
                    L.T("Initial March-Dollase r must be between 0.05 and 5."));
            }
            if (options.PreferredOrientation && options.PoH == 0 && options.PoK == 0 && options.PoL == 0)
            {
                throw new ArgumentOutOfRangeException("options",
                    L.T("Preferred orientation axis must not be zero."));
            }
            if (Math.Abs(options.PoH) > 1000 || Math.Abs(options.PoK) > 1000 || Math.Abs(options.PoL) > 1000)
            {
                throw new ArgumentOutOfRangeException("options",
                    L.T("PO axis indices must be between -1000 and 1000."));
            }
        }

        private static void RequireFiniteOption(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException("options." + name, value,
                    L.F("{0} must be finite.", name));
            }
        }

        private static void ValidateObservedArrays(double[] x, double[] y)
        {
            for (int i = 0; i < x.Length; i++)
            {
                if (double.IsNaN(x[i]) || double.IsInfinity(x[i]))
                {
                    throw new ArgumentOutOfRangeException("inputX", x[i],
                        L.F("Observed 2θ value at index {0} is not finite.", i));
                }
                if (double.IsNaN(y[i]) || double.IsInfinity(y[i]))
                {
                    throw new ArgumentOutOfRangeException("inputY", y[i],
                        L.F("Observed intensity at index {0} is not finite.", i));
                }
                if (Math.Abs(y[i]) > MaxObservedIntensity)
                {
                    throw new ArgumentOutOfRangeException("inputY", y[i],
                        L.F("Observed intensity at index {0} exceeds the supported magnitude.", i));
                }
            }
        }

        private static void ValidatePhase(CrystalPhase phase)
        {
            double[] cell = new double[] { phase.A, phase.B, phase.C, phase.Alpha, phase.Beta, phase.Gamma };
            string[] names = new string[] { "A", "B", "C", "Alpha", "Beta", "Gamma" };
            for (int i = 0; i < cell.Length; i++)
            {
                if (double.IsNaN(cell[i]) || double.IsInfinity(cell[i]))
                {
                    throw new ArgumentOutOfRangeException("phase." + names[i], cell[i],
                        L.F("Unit-cell parameter {0} must be finite.", names[i]));
                }
            }
            if (phase.A <= 0.0 || phase.B <= 0.0 || phase.C <= 0.0 ||
                phase.Alpha <= 0.0 || phase.Alpha >= 180.0 ||
                phase.Beta <= 0.0 || phase.Beta >= 180.0 ||
                phase.Gamma <= 0.0 || phase.Gamma >= 180.0)
            {
                throw new ArgumentOutOfRangeException("phase", L.T("CIF unit cell parameters are invalid."));
            }
            double volume = CrystalPhaseExtensions.VolumeForCell(
                phase.A, phase.B, phase.C, phase.Alpha, phase.Beta, phase.Gamma);
            if (volume <= 0.0 || double.IsNaN(volume) || double.IsInfinity(volume))
            {
                throw new ArgumentOutOfRangeException("phase", L.T("CIF unit cell volume is non-positive."));
            }
            if (phase.Sites == null || phase.Sites.Count == 0 || phase.Atoms == null || phase.Atoms.Count == 0)
            {
                throw new ArgumentException(L.T("CIF has no atom sites."));
            }
            for (int s = 0; s < phase.Sites.Count; s++)
            {
                CifAtomSite site = phase.Sites[s];
                double[] values = new double[]
                {
                    site.X, site.Y, site.Z, site.Occupancy, site.Biso,
                    site.U11, site.U22, site.U33, site.U12, site.U13, site.U23
                };
                for (int i = 0; i < values.Length; i++)
                {
                    if (double.IsNaN(values[i]) || double.IsInfinity(values[i]))
                    {
                        throw new ArgumentOutOfRangeException("phase.Sites",
                            L.F("Atomic site {0} contains a non-finite value.", site.Label));
                    }
                }
                if (site.Occupancy < 0.0 || site.Occupancy > 1.0 ||
                    site.Biso < -5.0 || site.Biso > 100.0)
                {
                    throw new ArgumentOutOfRangeException("phase.Sites",
                        L.F("Atomic site {0} has an invalid occupancy or Biso.", site.Label));
                }
            }
        }

        private sealed class RefineSetting
        {
            public CrystalPhase Phase;
            public int System;
            public bool RhombohedralAxes;
            public string Description = "";
        }

        private static RefineSetting PrepareRefineSetting(CrystalPhase phase, RefineOptions options)
        {
            int system = ResolveCrystalSystem(phase, options.CrystalSystemMode);
            RefineSetting setting = new RefineSetting();
            setting.Phase = phase;
            setting.System = system;
            setting.Description = "Standard setting";

            bool rhombohedralGroup = IsRhombohedralSpaceGroup(phase.SpaceGroupNumber);
            bool trigonalGroup = IsTrigonalSpaceGroup(phase.SpaceGroupNumber);
            bool rhombohedralCell = IsRhombohedralCell(phase);
            if ((rhombohedralGroup || trigonalGroup) && rhombohedralCell && system == 4)
            {
                SymOp[] ops = phase.SymmetryOps;
                SymOp[] standard = SpaceGroups.FromNumber(phase.SpaceGroupNumber);
                // Built-in standard operations (and explicit copies of them)
                // describe the hexagonal setting and must be converted to the
                // primitive rhombohedral basis when the cell is rhombohedral.
                // Explicit operations already written in the rhombohedral
                // basis differ from the standard set and are kept as given.
                if (ops == null || ops.Length == 0 || SpaceGroups.SameOperationSet(ops, standard))
                {
                    ops = SpaceGroups.ToRhombohedralSetting(standard);
                }
                CrystalPhase converted = ClonePhase(phase, ops);
                converted.A = phase.A;
                converted.B = phase.A;
                converted.C = phase.A;
                converted.Alpha = phase.Alpha;
                converted.Beta = phase.Alpha;
                converted.Gamma = phase.Alpha;
                converted.ExpandAtoms();
                setting.Phase = converted;
                setting.System = 4;
                setting.RhombohedralAxes = true;
                setting.Description = "Rhombohedral axes (primitive R setting)";
            }
            else if (rhombohedralGroup && system == 4)
            {
                if (IsHexagonalCell(phase))
                {
                    setting.Description = "Hexagonal axes (conventional R setting)";
                }
                else
                {
                    throw new ArgumentException(L.T(
                        "An R space group requires a hexagonal or rhombohedral unit cell; the supplied cell matches neither setting."));
                }
            }
            else if (system == 4)
            {
                setting.Description = "Hexagonal/trigonal setting";
            }
            return setting;
        }

        private static bool IsRhombohedralSpaceGroup(int number)
        {
            return number == 146 || number == 148 || number == 155 || number == 160 ||
                   number == 161 || number == 166 || number == 167;
        }

        private static bool IsTrigonalSpaceGroup(int number)
        {
            return number >= 143 && number <= 167;
        }

        private static bool IsRhombohedralCell(CrystalPhase phase)
        {
            if (!NearlyEqual(phase.A, phase.B, 1e-3) ||
                !NearlyEqual(phase.A, phase.C, 1e-3) ||
                Math.Abs(phase.Alpha - phase.Beta) > 0.05 ||
                Math.Abs(phase.Alpha - phase.Gamma) > 0.05 ||
                Math.Abs(phase.Alpha - 90.0) <= 0.05)
            {
                return false;
            }
            return CrystalPhaseExtensions.VolumeForCell(
                phase.A, phase.B, phase.C, phase.Alpha, phase.Beta, phase.Gamma) > 0.0;
        }

        private static bool IsHexagonalCell(CrystalPhase phase)
        {
            return NearlyEqual(phase.A, phase.B, 1e-3) &&
                   Math.Abs(phase.Alpha - 90.0) <= 0.1 &&
                   Math.Abs(phase.Beta - 90.0) <= 0.1 &&
                   Math.Abs(phase.Gamma - 120.0) <= 0.1;
        }

        private static bool NearlyEqual(double a, double b, double relativeTolerance)
        {
            return Math.Abs(a - b) <= relativeTolerance * Math.Max(Math.Abs(a), Math.Abs(b));
        }

        private static CrystalPhase ClonePhase(CrystalPhase source, SymOp[] operations)
        {
            CrystalPhase clone = new CrystalPhase();
            clone.SourceFile = source.SourceFile;
            clone.DataName = source.DataName;
            clone.Formula = source.Formula;
            clone.MineralName = source.MineralName;
            clone.A = source.A;
            clone.B = source.B;
            clone.C = source.C;
            clone.Alpha = source.Alpha;
            clone.Beta = source.Beta;
            clone.Gamma = source.Gamma;
            clone.SpaceGroupNumber = source.SpaceGroupNumber;
            clone.SpaceGroupHm = source.SpaceGroupHm;
            clone.UsedFallbackSymmetry = source.UsedFallbackSymmetry;
            clone.Warning = source.Warning;
            clone.SymmetryOps = operations;
            for (int s = 0; s < source.Sites.Count; s++)
            {
                CifAtomSite site = source.Sites[s];
                CifAtomSite copy = new CifAtomSite();
                copy.Label = site.Label;
                copy.Element = site.Element;
                copy.X = site.X;
                copy.Y = site.Y;
                copy.Z = site.Z;
                copy.Occupancy = site.Occupancy;
                copy.Biso = site.Biso;
                copy.HasAniso = site.HasAniso;
                copy.U11 = site.U11;
                copy.U22 = site.U22;
                copy.U33 = site.U33;
                copy.U12 = site.U12;
                copy.U13 = site.U13;
                copy.U23 = site.U23;
                clone.Sites.Add(copy);
            }
            clone.ExpandAtoms();
            return clone;
        }

        private static void CaptureActiveValues(List<ActiveParameter> active, double[] values)
        {
            for (int i = 0; i < active.Count; i++) values[i] = active[i].Get();
        }

        private static void RestoreActiveValues(List<ActiveParameter> active, double[] values)
        {
            for (int i = 0; i < active.Count; i++) active[i].Set(values[i]);
        }

        private static double[] EvaluateInto(PatternEvaluator evaluator, RefineState state, double[] buffer)
        {
            evaluator.Evaluate(state, buffer, null, null);
            return buffer;
        }

        private static double ComputeRwpPercent(PatternEvaluator evaluator, double[] calc)
        {
            double num = 0.0;
            double den = 0.0;
            double[] obs = evaluator.Observed;
            double[] w = evaluator.Weights;
            for (int i = 0; i < calc.Length; i++)
            {
                double d = obs[i] - calc[i];
                num += w[i] * d * d;
                den += w[i] * obs[i] * obs[i];
            }
            return den > 0.0 ? Math.Sqrt(num / den) * 100.0 : 0.0;
        }

        private static void SelectObserved(
            double[] inputX, double[] inputY, double rangeMin, double rangeMax, out double[] x, out double[] y)
        {
            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            for (int i = 0; i < inputX.Length; i++)
            {
                double xv = inputX[i];
                double yv = inputY[i];
                if (double.IsNaN(xv) || double.IsInfinity(xv) || double.IsNaN(yv) || double.IsInfinity(yv)) continue;
                if (xv < rangeMin || xv > rangeMax) continue;
                xs.Add(xv);
                ys.Add(yv);
            }
            x = xs.ToArray();
            y = ys.ToArray();
            bool sorted = true;
            for (int i = 1; i < x.Length; i++)
            {
                if (x[i] < x[i - 1])
                {
                    sorted = false;
                    break;
                }
            }
            if (!sorted && x.Length > 1)
            {
                Array.Sort(x, y);
            }
        }

        private static int ResolveCrystalSystem(CrystalPhase phase, int mode)
        {
            if (mode >= 1 && mode <= 6)
            {
                if (mode <= 5) return mode - 1;
                return 5;
            }
            if (!phase.UsedFallbackSymmetry && phase.SpaceGroupNumber >= 1 && phase.SpaceGroupNumber <= 230)
            {
                return SpaceGroups.CrystalSystemFromNumber(phase.SpaceGroupNumber);
            }
            double eps = 1e-3;
            bool rightAngles = Math.Abs(phase.Alpha - 90.0) < 1.0 &&
                               Math.Abs(phase.Beta - 90.0) < 1.0 &&
                               Math.Abs(phase.Gamma - 90.0) < 1.0;
            bool equalAB = Math.Abs(phase.A - phase.B) / Math.Max(phase.A, 1e-9) < eps;
            bool equalC = Math.Abs(phase.A - phase.C) / Math.Max(phase.A, 1e-9) < eps;
            if (rightAngles && equalAB && equalC) return 5;
            if (rightAngles && equalAB) return Math.Abs(phase.Gamma - 120.0) < 1.0 ? 4 : 3;
            if (Math.Abs(phase.Gamma - 120.0) < 1.0 && equalAB &&
                Math.Abs(phase.Alpha - 90.0) < 1.0 && Math.Abs(phase.Beta - 90.0) < 1.0) return 4;
            if (rightAngles) return 2;
            int nonRight = 0;
            if (Math.Abs(phase.Alpha - 90.0) >= 1.0) nonRight++;
            if (Math.Abs(phase.Beta - 90.0) >= 1.0) nonRight++;
            if (Math.Abs(phase.Gamma - 90.0) >= 1.0) nonRight++;
            if (nonRight == 1) return 1;
            return 0;
        }

        private static bool IsDiagonalIsotropicAdp(double[] u)
        {
            if (u == null || u.Length < 6 || !PatternEvaluator.IsPositiveDefiniteAdp(u)) return false;
            double scale = Math.Max(Math.Abs(u[0]), Math.Max(Math.Abs(u[1]), Math.Abs(u[2])));
            double tolerance = Math.Max(1e-12, scale * 1e-8);
            return Math.Abs(u[0] - u[1]) <= tolerance &&
                   Math.Abs(u[0] - u[2]) <= tolerance &&
                   Math.Abs(u[3]) <= tolerance &&
                   Math.Abs(u[4]) <= tolerance &&
                   Math.Abs(u[5]) <= tolerance;
        }

        private static bool AdpEqual(double[] first, double[] second)
        {
            if (first == null || second == null || first.Length < 6 || second.Length < 6) return false;
            for (int c = 0; c < 6; c++)
            {
                if (Math.Abs(first[c] - second[c]) > 1e-12 * Math.Max(1.0, Math.Abs(first[c]))) return false;
            }
            return true;
        }

        private static RefineState CreateInitialState(
            CrystalPhase phase, RefineOptions options, int resolvedSystem, bool rhombohedralAxes, out int uniqueAngle)
        {
            RefineState state = new RefineState();
            state.A = phase.A;
            state.B = phase.B;
            state.C = phase.C;
            state.Alpha = phase.Alpha;
            state.Beta = phase.Beta;
            state.Gamma = phase.Gamma;
            state.Zero = options.Zero;
            state.U = options.U;
            state.V = options.V;
            state.W = options.W;
            state.ProfileX = options.ProfileX;
            state.ProfileY = options.ProfileY;
            state.PoR = options.PreferredOrientation ? options.PoR : 1.0;

            uniqueAngle = 1;
            if (resolvedSystem == 5)
            {
                state.B = state.A;
                state.C = state.A;
                state.Alpha = state.Beta = state.Gamma = 90.0;
            }
            else if (resolvedSystem == 3)
            {
                state.B = state.A;
                state.Alpha = state.Beta = state.Gamma = 90.0;
            }
            else if (resolvedSystem == 4 && rhombohedralAxes)
            {
                state.B = state.A;
                state.C = state.A;
                state.Beta = state.Alpha;
                state.Gamma = state.Alpha;
            }
            else if (resolvedSystem == 4)
            {
                state.B = state.A;
                state.Alpha = 90.0;
                state.Beta = 90.0;
                state.Gamma = 120.0;
            }
            else if (resolvedSystem == 2)
            {
                state.Alpha = state.Beta = state.Gamma = 90.0;
            }
            else if (resolvedSystem == 1)
            {
                double[] angles = new double[] { state.Alpha, state.Beta, state.Gamma };
                double best = -1.0;
                for (int i = 0; i < 3; i++)
                {
                    double dev = Math.Abs(angles[i] - 90.0);
                    if (dev > best + 1e-9)
                    {
                        best = dev;
                        uniqueAngle = i;
                    }
                }
                if (best < 1e-6) uniqueAngle = 1;
                if (uniqueAngle != 0) state.Alpha = 90.0;
                if (uniqueAngle != 1) state.Beta = 90.0;
                if (uniqueAngle != 2) state.Gamma = 90.0;
            }

            int siteCount = phase.Sites.Count;
            state.SiteBiso = new double[siteCount];
            state.SiteX = new double[siteCount];
            state.SiteY = new double[siteCount];
            state.SiteZ = new double[siteCount];
            state.SiteOccupancy = new double[siteCount];
            state.SiteAnisoUsed = new bool[siteCount];
            state.SiteU = new double[siteCount][];
            state.SiteCoordinateFree = new bool[siteCount];
            state.SiteCoordinateBasis = new double[siteCount][][];
            state.SiteCoordinateQ = new double[siteCount][];
            state.SiteBaseX = new double[siteCount];
            state.SiteBaseY = new double[siteCount];
            state.SiteBaseZ = new double[siteCount];
            state.SiteAdpConstraints = new SiteAdpConstraint[siteCount];
            SymOp[] symOps = phase.SymmetryOps != null && phase.SymmetryOps.Length > 0
                ? phase.SymmetryOps
                : new SymOp[] { SymOp.Identity() };
            double[] recip = CrystalPhaseExtensions.ReciprocalMetric(
                state.A, state.B, state.C, state.Alpha, state.Beta, state.Gamma);
            for (int i = 0; i < siteCount; i++)
            {
                CifAtomSite site = phase.Sites[i];
                state.SiteBiso[i] = site.Biso;
                state.SiteBaseX[i] = site.X;
                state.SiteBaseY[i] = site.Y;
                state.SiteBaseZ[i] = site.Z;
                state.SiteX[i] = site.X;
                state.SiteY[i] = site.Y;
                state.SiteZ[i] = site.Z;
                state.SiteOccupancy[i] = site.Occupancy;
                state.SiteCoordinateBasis[i] = BuildCoordinateBasis(symOps, site.X, site.Y, site.Z);
                state.SiteCoordinateQ[i] = new double[state.SiteCoordinateBasis[i].Length];
                state.SiteCoordinateFree[i] = state.SiteCoordinateBasis[i].Length > 0;
                state.SiteAdpConstraints[i] = AdpConstraints.Build(phase, site.X, site.Y, site.Z);
                bool useAniso = site.HasAniso || options.RefineAniso;
                state.SiteAnisoUsed[i] = useAniso;
                state.SiteU[i] = new double[6];
                if (useAniso)
                {
                    if (site.HasAniso)
                    {
                        state.SiteU[i][0] = site.U11;
                        state.SiteU[i][1] = site.U22;
                        state.SiteU[i][2] = site.U33;
                        state.SiteU[i][3] = site.U12;
                        state.SiteU[i][4] = site.U13;
                        state.SiteU[i][5] = site.U23;
                        // Keep the CIF's Uij values as given for general
                        // positions: a diagonal tensor with equal diagonal
                        // entries is only isotropic in an orthogonal cell, and
                        // in non-orthogonal cells rewriting it would silently
                        // change a genuine anisotropic model. Only when the
                        // site symmetry actually requires off-diagonal terms
                        // and the literal diagonal notation would become
                        // non-positive-definite under the constraint do we
                        // upgrade it to the metric-consistent isotropic tensor.
                        double[] constrained = (double[])state.SiteU[i].Clone();
                        state.SiteAdpConstraints[i].Enforce(constrained);
                        bool constraintsChanged = !AdpEqual(state.SiteU[i], constrained);
                        if (constraintsChanged && IsDiagonalIsotropicAdp(state.SiteU[i]) &&
                            !PatternEvaluator.IsPositiveDefiniteAdp(constrained))
                        {
                            double uiso = (site.U11 + site.U22 + site.U33) / 3.0;
                            double[] iso = CrystalPhaseExtensions.IsotropicAdp(recip, uiso);
                            state.SiteAdpConstraints[i].Enforce(iso);
                            if (PatternEvaluator.IsPositiveDefiniteAdp(iso))
                            {
                                for (int c = 0; c < 6; c++) state.SiteU[i][c] = iso[c];
                            }
                        }
                    }
                    else
                    {
                        double uiso = site.Biso / (8.0 * Math.PI * Math.PI);
                        double[] iso = CrystalPhaseExtensions.IsotropicAdp(recip, uiso);
                        for (int c = 0; c < 6; c++) state.SiteU[i][c] = iso[c];
                    }
                    state.SiteAdpConstraints[i].Enforce(state.SiteU[i]);
                }
            }
            return state;
        }

        private static double[] FitPolynomialBackground(
            double[] x, double[] y, int order, double rangeMin, double rangeMax)
        {
            int n = x.Length;
            double[] baseline = new double[n];
            try
            {
                BaselineOptions baselineOptions = new BaselineOptions();
                baselineOptions.Method = "ARPLS";
                baselineOptions.Smooth = false;
                BaselineResult baselineResult = XrdBaseline.Process(y, baselineOptions);
                baseline = baselineResult.Baseline;
            }
            catch
            {
                baseline = new double[n];
            }
            int terms = order + 1;
            double[,] matrix = new double[terms, terms];
            double[] rhs = new double[terms];
            double span = rangeMax - rangeMin;
            if (span <= 0.0) span = 1.0;
            for (int i = 0; i < n; i++)
            {
                double t = 2.0 * (x[i] - rangeMin) / span - 1.0;
                if (t < -1.0) t = -1.0;
                if (t > 1.0) t = 1.0;
                double[] T = ChebyshevTerms(t, terms);
                for (int j = 0; j < terms; j++)
                {
                    rhs[j] += T[j] * baseline[i];
                    for (int k = 0; k < terms; k++)
                    {
                        matrix[j, k] += T[j] * T[k];
                    }
                }
            }
            double[] coeffs = SolveLinear(matrix, rhs);
            if (coeffs == null)
            {
                coeffs = new double[terms];
                double sum = 0.0;
                for (int i = 0; i < n; i++) sum += baseline[i];
                coeffs[0] = n > 0 ? sum / n : 0.0;
            }
            return coeffs;
        }

        private static double[] ChebyshevTerms(double t, int count)
        {
            double[] terms = new double[count];
            if (count <= 0) return terms;
            terms[0] = 1.0;
            if (count == 1) return terms;
            terms[1] = t;
            for (int k = 2; k < count; k++)
            {
                terms[k] = 2.0 * t * terms[k - 1] - terms[k - 2];
            }
            return terms;
        }

        // Coordinates of a site may move only along directions that are invariant
        // under every symmetry operation that fixes the site (its site-symmetry
        // stabilizer). General positions get the three Cartesian axes; special
        // positions keep only their symmetry-allowed directions.
        private static double[][] BuildCoordinateBasis(SymOp[] ops, double x, double y, double z)
        {
            List<int[]> rotations = new List<int[]>();
            double wx = CrystalPhase.Wrap01(x);
            double wy = CrystalPhase.Wrap01(y);
            double wz = CrystalPhase.Wrap01(z);
            for (int i = 0; i < ops.Length; i++)
            {
                double ox, oy, oz;
                ops[i].Apply(x, y, z, out ox, out oy, out oz);
                if (CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(ox), wx) < 2e-3 &&
                    CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(oy), wy) < 2e-3 &&
                    CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(oz), wz) < 2e-3)
                {
                    rotations.Add(ops[i].Rotation);
                }
            }
            if (rotations.Count == 0)
            {
                return new double[][]
                {
                    new double[] { 1, 0, 0 },
                    new double[] { 0, 1, 0 },
                    new double[] { 0, 0, 1 }
                };
            }
            int rows = rotations.Count * 3;
            double[,] a = new double[rows, 3];
            for (int r = 0; r < rotations.Count; r++)
            {
                int[] rot = rotations[r];
                a[r * 3, 0] = rot[0] - 1; a[r * 3, 1] = rot[1]; a[r * 3, 2] = rot[2];
                a[r * 3 + 1, 0] = rot[3]; a[r * 3 + 1, 1] = rot[4] - 1; a[r * 3 + 1, 2] = rot[5];
                a[r * 3 + 2, 0] = rot[6]; a[r * 3 + 2, 1] = rot[7]; a[r * 3 + 2, 2] = rot[8] - 1;
            }
            int pivotRow = 0;
            int[] pivotColumns = new int[3];
            bool[] isPivot = new bool[3];
            for (int col = 0; col < 3 && pivotRow < rows; col++)
            {
                int best = pivotRow;
                double bestAbs = Math.Abs(a[pivotRow, col]);
                for (int r = pivotRow + 1; r < rows; r++)
                {
                    double candidate = Math.Abs(a[r, col]);
                    if (candidate > bestAbs)
                    {
                        bestAbs = candidate;
                        best = r;
                    }
                }
                if (bestAbs < 1e-9) continue;
                if (best != pivotRow)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        double tmp = a[pivotRow, c];
                        a[pivotRow, c] = a[best, c];
                        a[best, c] = tmp;
                    }
                }
                double pivot = a[pivotRow, col];
                for (int c = 0; c < 3; c++) a[pivotRow, c] /= pivot;
                for (int r = 0; r < rows; r++)
                {
                    if (r == pivotRow) continue;
                    double factor = a[r, col];
                    if (Math.Abs(factor) < 1e-12) continue;
                    for (int c = 0; c < 3; c++) a[r, c] -= factor * a[pivotRow, c];
                }
                pivotColumns[pivotRow] = col;
                isPivot[col] = true;
                pivotRow++;
            }
            List<double[]> basis = new List<double[]>();
            for (int freeColumn = 0; freeColumn < 3; freeColumn++)
            {
                if (isPivot[freeColumn]) continue;
                double[] v = new double[3];
                v[freeColumn] = 1.0;
                for (int r = 0; r < pivotRow; r++)
                {
                    v[pivotColumns[r]] = -a[r, freeColumn];
                }
                int firstNonzero = -1;
                for (int c = 0; c < 3; c++)
                {
                    if (Math.Abs(v[c]) > 1e-9) { firstNonzero = c; break; }
                }
                if (firstNonzero >= 0 && v[firstNonzero] < 0.0)
                {
                    for (int c = 0; c < 3; c++) v[c] = -v[c];
                }
                basis.Add(v);
            }
            return basis.ToArray();
        }

        private static void RecomputeSiteCoordinate(RefineState state, int siteIndex)
        {
            double x = state.SiteBaseX[siteIndex];
            double y = state.SiteBaseY[siteIndex];
            double z = state.SiteBaseZ[siteIndex];
            double[][] basis = state.SiteCoordinateBasis[siteIndex];
            double[] q = state.SiteCoordinateQ[siteIndex];
            if (basis != null && q != null)
            {
                for (int k = 0; k < basis.Length && k < q.Length; k++)
                {
                    double[] direction = basis[k];
                    x += q[k] * direction[0];
                    y += q[k] * direction[1];
                    z += q[k] * direction[2];
                }
            }
            state.SiteX[siteIndex] = x;
            state.SiteY[siteIndex] = y;
            state.SiteZ[siteIndex] = z;
        }

        private static string CoordinateParameterAxisName(double[] direction, int basisIndex)
        {
            int nonzero = 0;
            int axis = -1;
            for (int c = 0; c < 3; c++)
            {
                if (Math.Abs(direction[c]) > 1e-9)
                {
                    nonzero++;
                    axis = c;
                }
            }
            if (nonzero == 1) return axis == 0 ? "x" : (axis == 1 ? "y" : "z");
            return "u" + (basisIndex + 1).ToString(CultureInfo.InvariantCulture);
        }

        private static List<ActiveParameter> BuildActiveParameters(
            CrystalPhase phase, RefineState state, RefineOptions options,
            int system, int uniqueAngle, double maxObserved, InstrumentResolution resolution,
            bool rhombohedralAxes, int referenceOccupancySite)
        {
            List<ActiveParameter> list = new List<ActiveParameter>();
            if (options.RefineCell)
            {
                if (system == 5)
                {
                    list.Add(CellParameter(state, "a", "a", "Å", 1e-3, 0.5, 1000.0, 0, true, true));
                }
                else if (system == 4 && rhombohedralAxes)
                {
                    list.Add(RhombohedralLengthParameter(state));
                    list.Add(RhombohedralAngleParameter(state));
                }
                else if (system == 3 || system == 4)
                {
                    list.Add(CellParameter(state, "a", "a", "Å", 1e-3, 0.5, 1000.0, 0, true));
                    list.Add(CellParameter(state, "c", "c", "Å", 1e-3, 0.5, 1000.0, 2, false));
                }
                else if (system == 2)
                {
                    list.Add(CellParameter(state, "a", "a", "Å", 1e-3, 0.5, 1000.0, 0, false));
                    list.Add(CellParameter(state, "b", "b", "Å", 1e-3, 0.5, 1000.0, 1, false));
                    list.Add(CellParameter(state, "c", "c", "Å", 1e-3, 0.5, 1000.0, 2, false));
                }
                else if (system == 1)
                {
                    list.Add(CellParameter(state, "a", "a", "Å", 1e-3, 0.5, 1000.0, 0, false));
                    list.Add(CellParameter(state, "b", "b", "Å", 1e-3, 0.5, 1000.0, 1, false));
                    list.Add(CellParameter(state, "c", "c", "Å", 1e-3, 0.5, 1000.0, 2, false));
                    string angleName = uniqueAngle == 0 ? "alpha" : (uniqueAngle == 1 ? "beta" : "gamma");
                    list.Add(AngleParameter(state, angleName, 1e-3, 20.0, 160.0, uniqueAngle));
                }
                else
                {
                    list.Add(CellParameter(state, "a", "a", "Å", 1e-3, 0.5, 1000.0, 0, false));
                    list.Add(CellParameter(state, "b", "b", "Å", 1e-3, 0.5, 1000.0, 1, false));
                    list.Add(CellParameter(state, "c", "c", "Å", 1e-3, 0.5, 1000.0, 2, false));
                    list.Add(AngleParameter(state, "alpha", 1e-3, 20.0, 160.0, 0));
                    list.Add(AngleParameter(state, "beta", 1e-3, 20.0, 160.0, 1));
                    list.Add(AngleParameter(state, "gamma", 1e-3, 20.0, 160.0, 2));
                }
            }
            if (options.RefineZero)
            {
                ActiveParameter zero = new ActiveParameter();
                zero.Name = L.T("Zero shift");
                zero.Unit = "deg";
                zero.Key = "zero";
                zero.Step = 1e-3;
                zero.Min = -5.0;
                zero.Max = 5.0;
                zero.Get = delegate { return state.Zero; };
                zero.Set = delegate(double v) { state.Zero = v; };
                list.Add(zero);
            }
            if (options.RefineProfile)
            {
                bool fixedProfile = resolution != null && resolution.UsesFixedProfile;
                bool refineGaussian = !fixedProfile;
                bool refineMixing = !fixedProfile ||
                    (resolution.TwoTheta.Length > 0 && resolution.Eta.Length != resolution.TwoTheta.Length);
                if (refineGaussian)
                {
                    list.Add(ScalarParameter(state, "U", "deg²", "U", 1e-3, 1e-8, 1.0, delegate { return state.U; }, delegate(double v) { state.U = v; }));
                    list.Add(ScalarParameter(state, "V", "deg²", "V", 1e-3, -0.5, 0.5, delegate { return state.V; }, delegate(double v) { state.V = v; }));
                    list.Add(ScalarParameter(state, "W", "deg²", "W", 1e-3, 1e-6, 1.0, delegate { return state.W; }, delegate(double v) { state.W = v; }));
                }
                if (refineMixing)
                {
                    list.Add(ScalarParameter(state, "X", "deg", "profileX", 1e-3, 0.0, 2.0, delegate { return state.ProfileX; }, delegate(double v) { state.ProfileX = v; }));
                    list.Add(ScalarParameter(state, "Y", "deg", "profileY", 1e-3, 0.0, 2.0, delegate { return state.ProfileY; }, delegate(double v) { state.ProfileY = v; }));
                }
            }
            if (options.PreferredOrientation && options.RefinePo)
            {
                ActiveParameter po = new ActiveParameter();
                po.Name = L.T("March-Dollase r");
                po.Unit = "";
                po.Key = "por";
                po.Step = 1e-3;
                po.Min = 0.05;
                po.Max = 5.0;
                po.Get = delegate { return state.PoR; };
                po.Set = delegate(double v) { state.PoR = v; };
                list.Add(po);
            }
            if (options.RefineBackground && state.BackgroundCoefficients != null)
            {
                for (int i = 0; i < state.BackgroundCoefficients.Length; i++)
                {
                    int index = i;
                    double initial = state.BackgroundCoefficients[i];
                    double step = Math.Max(Math.Abs(initial) * 1e-3, Math.Max(maxObserved * 1e-4, 1e-6));
                    double bound = Math.Max(maxObserved * 50.0, 1.0);
                    ActiveParameter param = new ActiveParameter();
                    param.Name = L.F("Background c{0}", index);
                    param.Unit = "";
                    param.Key = "bg" + index;
                    param.Step = step;
                    param.Min = -bound;
                    param.Max = bound;
                    param.Get = delegate { return state.BackgroundCoefficients[index]; };
                    param.Set = delegate(double v) { state.BackgroundCoefficients[index] = v; };
                    list.Add(param);
                }
            }
            if (options.RefineScale)
            {
                double scaleValue = state.Scale;
                if (scaleValue <= 0.0 || double.IsNaN(scaleValue) || double.IsInfinity(scaleValue)) scaleValue = 1.0;
                ActiveParameter param = new ActiveParameter();
                param.Name = L.T("Scale");
                param.Unit = "";
                param.Key = "scale";
                param.Step = Math.Max(Math.Abs(scaleValue) * 1e-3, 1e-12);
                param.Min = Math.Max(1e-15, Math.Abs(scaleValue) * 1e-4);
                param.Max = Math.Max(Math.Abs(scaleValue) * 1e4, 1e-9);
                param.Get = delegate { return state.Scale; };
                param.Set = delegate(double v) { state.Scale = v; };
                list.Add(param);
            }
            if (options.RefineCoordinates)
            {
                for (int i = 0; i < phase.Sites.Count; i++)
                {
                    double[][] basis = state.SiteCoordinateBasis[i];
                    if (basis == null || basis.Length == 0) continue;
                    int siteIndex = i;
                    string label = phase.Sites[i].Label;
                    for (int k = 0; k < basis.Length; k++)
                    {
                        int basisIndex = k;
                        string axisName = CoordinateParameterAxisName(basis[k], k);
                        ActiveParameter param = new ActiveParameter();
                        param.Name = L.F("{0}({1})", axisName, label);
                        param.Unit = "frac";
                        param.Key = axisName + siteIndex + "_" + k;
                        param.Step = 1e-4;
                        param.Min = -0.25;
                        param.Max = 0.25;
                        param.Get = delegate
                        {
                            return state.SiteCoordinateQ[siteIndex][basisIndex];
                        };
                        param.Set = delegate(double v)
                        {
                            state.SiteCoordinateQ[siteIndex][basisIndex] = v;
                            RecomputeSiteCoordinate(state, siteIndex);
                            state.StructureVersion++;
                        };
                        list.Add(param);
                    }
                }
            }
            if (options.RefineOccupancy)
            {
                for (int i = 0; i < phase.Sites.Count; i++)
                {
                    if (i == referenceOccupancySite) continue;
                    int siteIndex = i;
                    ActiveParameter param = new ActiveParameter();
                    param.Name = L.F("Occupancy {0}", phase.Sites[i].Label);
                    param.Unit = "";
                    param.Key = "occ" + siteIndex;
                    param.Step = 1e-3;
                    param.Min = 0.0;
                    param.Max = 1.0;
                    param.Get = delegate { return state.SiteOccupancy[siteIndex]; };
                    param.Set = delegate(double v)
                    {
                        state.SiteOccupancy[siteIndex] = v;
                        state.StructureVersion++;
                    };
                    list.Add(param);
                }
            }
            if (options.RefineAniso)
            {
                for (int i = 0; i < phase.Sites.Count; i++)
                {
                    int siteIndex = i;
                    SiteAdpConstraint constraint = state.SiteAdpConstraints[i];
                    if (constraint == null) continue;
                    for (int k = 0; k < constraint.FreeComponents.Length; k++)
                    {
                        int comp = constraint.FreeComponents[k];
                        string compName = AdpComponentName(comp);
                        ActiveParameter param = new ActiveParameter();
                        param.Name = L.F(compName + " {0}", phase.Sites[i].Label);
                        param.Unit = "Å²";
                        param.Key = compName + i;
                        param.Step = 1e-4;
                        if (comp < 3)
                        {
                            param.Min = 1e-4;
                            param.Max = 0.5;
                        }
                        else
                        {
                            param.Min = -0.25;
                            param.Max = 0.25;
                        }
                        param.Get = delegate { return state.SiteU[siteIndex][comp]; };
                        param.Set = delegate(double v)
                        {
                            double[] u = state.SiteU[siteIndex];
                            u[comp] = v;
                            constraint.Enforce(u);
                            state.StructureVersion++;
                        };
                        list.Add(param);
                    }
                }
            }
            else if (options.RefineBiso)
            {
                for (int i = 0; i < phase.Sites.Count; i++)
                {
                    if (state.SiteAnisoUsed[i]) continue;
                    int index = i;
                    ActiveParameter param = new ActiveParameter();
                    param.Name = L.F("Biso {0}", phase.Sites[i].Label);
                    param.Unit = "Å²";
                    param.Key = "biso" + index;
                    param.Step = 5e-3;
                    param.Min = -2.0;
                    param.Max = 30.0;
                    param.Get = delegate { return state.SiteBiso[index]; };
                    param.Set = delegate(double v)
                    {
                        state.SiteBiso[index] = v;
                        state.StructureVersion++;
                    };
                    list.Add(param);
                }
            }
            return list;
        }

        private static string AdpComponentName(int comp)
        {
            switch (comp)
            {
                case 0: return "U11";
                case 1: return "U22";
                case 2: return "U33";
                case 3: return "U12";
                case 4: return "U13";
                default: return "U23";
            }
        }

        private static ActiveParameter CellParameter(
            RefineState state, string key, string name, string unit, double step, double min, double max,
            int axis, bool tiesAB, bool tiesABC = false)
        {
            ActiveParameter param = new ActiveParameter();
            param.Key = key;
            param.Name = name;
            param.Unit = unit;
            param.Step = step;
            param.Min = min;
            param.Max = max;
            if (axis == 0)
            {
                param.Get = delegate { return state.A; };
                if (tiesABC)
                {
                    param.Set = delegate(double v) { state.A = v; state.B = v; state.C = v; };
                }
                else if (tiesAB)
                {
                    param.Set = delegate(double v) { state.A = v; state.B = v; };
                }
                else
                {
                    param.Set = delegate(double v) { state.A = v; };
                }
            }
            else if (axis == 1)
            {
                param.Get = delegate { return state.B; };
                param.Set = delegate(double v) { state.B = v; };
            }
            else
            {
                param.Get = delegate { return state.C; };
                param.Set = delegate(double v) { state.C = v; };
            }
            return param;
        }

        private static ActiveParameter RhombohedralLengthParameter(RefineState state)
        {
            ActiveParameter param = new ActiveParameter();
            param.Key = "a";
            param.Name = "a";
            param.Unit = "Å";
            param.Step = 1e-3;
            param.Min = 0.5;
            param.Max = 1000.0;
            param.Get = delegate { return state.A; };
            param.Set = delegate(double v) { state.A = v; state.B = v; state.C = v; };
            return param;
        }

        private static ActiveParameter RhombohedralAngleParameter(RefineState state)
        {
            ActiveParameter param = new ActiveParameter();
            param.Key = "alpha";
            param.Name = "alpha";
            param.Unit = "deg";
            param.Step = 1e-3;
            param.Min = 20.0;
            param.Max = 160.0;
            param.Get = delegate { return state.Alpha; };
            param.Set = delegate(double v) { state.Alpha = v; state.Beta = v; state.Gamma = v; };
            return param;
        }

        private static ActiveParameter AngleParameter(
            RefineState state, string key, double step, double min, double max, int angleIndex)
        {
            ActiveParameter param = new ActiveParameter();
            param.Key = key;
            param.Name = key;
            param.Unit = "deg";
            param.Step = step;
            param.Min = min;
            param.Max = max;
            if (angleIndex == 0)
            {
                param.Get = delegate { return state.Alpha; };
                param.Set = delegate(double v) { state.Alpha = v; };
            }
            else if (angleIndex == 1)
            {
                param.Get = delegate { return state.Beta; };
                param.Set = delegate(double v) { state.Beta = v; };
            }
            else
            {
                param.Get = delegate { return state.Gamma; };
                param.Set = delegate(double v) { state.Gamma = v; };
            }
            return param;
        }

        private static ActiveParameter ScalarParameter(
            RefineState state, string key, string unit, string name, double step, double min, double max,
            Func<double> getter, Action<double> setter)
        {
            ActiveParameter param = new ActiveParameter();
            param.Key = key;
            param.Name = name;
            param.Unit = unit;
            param.Step = step;
            param.Min = min;
            param.Max = max;
            param.Get = getter;
            param.Set = setter;
            return param;
        }

        private static void FillParameterRows(
            RefineResult result, List<ActiveParameter> active, PatternEvaluator evaluator,
            RefineState state, double[] calc, int p, System.Threading.CancellationToken cancellationToken)
        {
            int n = calc.Length;
            double[] errors = new double[p];
            if (p > 0 && n > p)
            {
                try
                {
                    double[][] jacobian = new double[p][];
                    double[] temp = new double[n];
                    for (int j = 0; j < p; j++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        ActiveParameter ap = active[j];
                        double orig = ap.Get();
                        double h = ap.Step;
                        if (h <= 0.0 || double.IsNaN(h) || double.IsInfinity(h)) h = 1e-5;
                        if (orig + h > ap.Max && orig - h >= ap.Min) h = -h;
                        if (orig + h < ap.Min && orig - h <= ap.Max) h = -h;
                        bool perturbed = false;
                        try
                        {
                            perturbed = true;
                            ap.Set(orig + h);
                            evaluator.Evaluate(state, temp, null, null);
                        }
                        finally
                        {
                            if (perturbed) ap.Set(orig);
                        }
                        double[] col = new double[n];
                        double invH = 1.0 / h;
                        for (int i = 0; i < n; i++)
                        {
                            if ((i & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                            col[i] = (temp[i] - calc[i]) * invH;
                        }
                        jacobian[j] = col;
                    }
                    double[,] hessian = new double[p, p];
                    double[] w = evaluator.Weights;
                    for (int j = 0; j < p; j++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        for (int k = 0; k <= j; k++)
                        {
                            double sum = 0.0;
                            for (int i = 0; i < n; i++)
                            {
                                if ((i & 1023) == 0) cancellationToken.ThrowIfCancellationRequested();
                                sum += w[i] * jacobian[j][i] * jacobian[k][i];
                            }
                            hessian[j, k] = sum;
                            hessian[k, j] = sum;
                        }
                    }
                    double chi2red = result.Chi2;
                    if (chi2red < 0.0) chi2red = 0.0;
                    for (int j = 0; j < p; j++)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        double[] basis = new double[p];
                        basis[j] = 1.0;
                        double[] column = SolveLinear(hessian, basis);
                        if (column != null)
                        {
                            double variance = chi2red * column[j];
                            if (variance > 0.0) errors[j] = Math.Sqrt(variance);
                        }
                    }
                }
                catch (System.OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                }
            }
            for (int j = 0; j < p; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RefineParameterRow row = new RefineParameterRow();
                row.Name = active[j].Name;
                row.Value = active[j].Get();
                row.Error = errors[j];
                row.Unit = active[j].Unit;
                result.Parameters.Add(row);
            }
        }

        private static void FillPeaks(RefineResult result, PatternEvaluator evaluator, RefineState state)
        {
            List<ReflectionRec> refls = evaluator.Reflections;
            List<ReflectItem> items = new List<ReflectItem>();
            for (int i = 0; i < refls.Count; i++)
            {
                ReflectionRec rec = refls[i];
                double twoThetaPos, lp;
                evaluator.ReflectionMainPosition(rec, out twoThetaPos, out lp);
                if (lp <= 0.0) continue;
                double pos = twoThetaPos + state.Zero;
                if (pos < result.X[0] || pos > result.X[result.X.Length - 1]) continue;
                double area = state.Scale * rec.F2 * lp * rec.PoFactor;
                if (area <= 0.0 || double.IsNaN(area) || double.IsInfinity(area)) continue;
                ReflectItem item = new ReflectItem();
                item.Rec = rec;
                item.Pos = pos;
                item.Area = area;
                items.Add(item);
            }
            items.Sort(delegate(ReflectItem a, ReflectItem b)
            {
                if (a.Rec.D < b.Rec.D) return -1;
                if (a.Rec.D > b.Rec.D) return 1;
                return 0;
            });

            double maxArea = 0.0;
            List<RefinePeak> grouped = new List<RefinePeak>();
            int index = 0;
            while (index < items.Count)
            {
                ReflectItem first = items[index];
                RefinePeak peak = new RefinePeak();
                peak.D = first.Rec.D;
                peak.TwoTheta = first.Pos;
                peak.H = first.Rec.H;
                peak.K = first.Rec.K;
                peak.L = first.Rec.L;
                peak.Multiplicity = 0;
                peak.Intensity = 0.0;
                peak.F2 = 0.0;
                double bestScore = double.NegativeInfinity;
                int j = index;
                while (j < items.Count && Math.Abs(items[j].Rec.D - first.Rec.D) <= 1e-4)
                {
                    ReflectItem it = items[j];
                    peak.Multiplicity++;
                    peak.Intensity += it.Area;
                    peak.F2 += it.Rec.F2;
                    double score = (it.Rec.H >= 0 ? 40.0 : 0.0) + (it.Rec.K >= 0 ? 20.0 : 0.0) + (it.Rec.L >= 0 ? 10.0 : 0.0)
                                 + it.Rec.H + it.Rec.K * 0.5 + it.Rec.L * 0.25;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        peak.H = it.Rec.H;
                        peak.K = it.Rec.K;
                        peak.L = it.Rec.L;
                    }
                    j++;
                }
                double fwhm, eta;
                evaluator.ComputeFwhm(state, peak.TwoTheta - state.Zero, out fwhm, out eta);
                peak.Fwhm = fwhm;
                if (peak.Intensity > maxArea) maxArea = peak.Intensity;
                grouped.Add(peak);
                index = j;
            }
            for (int i = 0; i < grouped.Count; i++)
            {
                grouped[i].RelativeIntensity = maxArea > 0.0 ? grouped[i].Intensity / maxArea * 100.0 : 0.0;
            }
            grouped.Sort(delegate(RefinePeak a, RefinePeak b)
            {
                if (a.TwoTheta < b.TwoTheta) return -1;
                if (a.TwoTheta > b.TwoTheta) return 1;
                return 0;
            });
            result.Peaks = grouped;
        }

        private sealed class ReflectItem
        {
            public ReflectionRec Rec;
            public double Pos;
            public double Area;
        }

        internal static double[] SolveLinear(double[,] matrix, double[] rhs)
        {
            int n = rhs.Length;
            double[,] a = new double[n, n];
            double[] b = new double[n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++) a[i, j] = matrix[i, j];
                b[i] = rhs[i];
            }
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
                if (maxAbs < 1e-18 || double.IsNaN(maxAbs)) return null;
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
                for (int k = row + 1; k < n; k++) sum -= a[row, k] * result[k];
                double value = sum / a[row, row];
                if (double.IsNaN(value) || double.IsInfinity(value)) return null;
                result[row] = value;
            }
            return result;
        }

        private static string CrystalSystemDisplayName(int system)
        {
            switch (system)
            {
                case 0: return L.T("Triclinic");
                case 1: return L.T("Monoclinic");
                case 2: return L.T("Orthorhombic");
                case 3: return L.T("Tetragonal");
                case 4: return L.T("Trigonal / Hexagonal");
                default: return L.T("Cubic");
            }
        }

        internal static string CrystalSystemMenuName(int mode)
        {
            switch (mode)
            {
                case 0: return L.T("Auto");
                case 1: return L.T("Triclinic");
                case 2: return L.T("Monoclinic");
                case 3: return L.T("Orthorhombic");
                case 4: return L.T("Tetragonal");
                case 5: return L.T("Trigonal / Hexagonal");
                default: return L.T("Cubic");
            }
        }
    }

    internal static class XrdRefineIO
    {
        public static void WritePatternCsv(string path, RefineResult result)
        {
            AtomicFileUtility.WriteText(path, new UTF8Encoding(true), writer =>
            {
                writer.WriteLine("2theta_deg,observed,calculated,background,difference");
                for (int i = 0; i < result.X.Length; i++)
                {
                    writer.WriteLine(
                        Format(result.X[i]) + "," +
                        Format(result.Observed[i]) + "," +
                        Format(result.Calculated[i]) + "," +
                        Format(result.Background[i]) + "," +
                        Format(result.Difference[i]));
                }
            });
        }

        public static void WritePeaksCsv(string path, RefineResult result)
        {
            AtomicFileUtility.WriteText(path, new UTF8Encoding(true), writer =>
            {
                writer.WriteLine("two_theta_deg,d_angstrom,h,k,l,multiplicity,relative_intensity_percent,fwhm_deg");
                for (int i = 0; i < result.Peaks.Count; i++)
                {
                    RefinePeak peak = result.Peaks[i];
                    writer.WriteLine(
                        Format(peak.TwoTheta) + "," +
                        Format(peak.D) + "," +
                        peak.H.ToString(CultureInfo.InvariantCulture) + "," +
                        peak.K.ToString(CultureInfo.InvariantCulture) + "," +
                        peak.L.ToString(CultureInfo.InvariantCulture) + "," +
                        peak.Multiplicity.ToString(CultureInfo.InvariantCulture) + "," +
                        Format(peak.RelativeIntensity) + "," +
                        Format(peak.Fwhm));
                }
            });
        }

        public static void WriteReport(string path, RefineResult result, CrystalPhase phase)
        {
            AtomicFileUtility.WriteAllText(path, BuildReport(result, phase), new UTF8Encoding(true));
        }

        public static string BuildReport(RefineResult result, CrystalPhase phase)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Xplore XRD Refinement Report");
            sb.AppendLine("============================");
            sb.AppendLine("Phase: " + result.PhaseName + (result.Formula.Length > 0 ? " (" + result.Formula + ")" : ""));
            sb.AppendLine("Space group: " + result.SpaceGroupHm + " (No. " + result.SpaceGroupNumber.ToString(CultureInfo.InvariantCulture) + ")");
            sb.AppendLine("Crystal system: " + result.CrystalSystemName);
            if (result.SymmetrySetting.Length > 0) sb.AppendLine("Symmetry setting: " + result.SymmetrySetting);
            if (result.Ka2Ratio > 0.0 && result.Wavelength2 > result.Wavelength)
            {
                sb.AppendLine("Wavelengths (Å): " + Format(result.Wavelength) + " (Kα1) + " + Format(result.Wavelength2) +
                              " (Kα2, I2/I1 = " + Format(result.Ka2Ratio) + ")");
            }
            else
            {
                sb.AppendLine("Wavelength (Å): " + Format(result.Wavelength));
            }
            sb.AppendLine("2θ range: " + Format(result.X[0]) + " - " + Format(result.X[result.X.Length - 1]));
            sb.AppendLine("Points: " + result.Points.ToString(CultureInfo.InvariantCulture) +
                          "  Refined parameters: " + result.ParameterCount.ToString(CultureInfo.InvariantCulture) +
                          "  Iterations: " + result.Iterations.ToString(CultureInfo.InvariantCulture));
            if (result.DegreesOfFreedom >= 0)
            {
                sb.AppendLine("Degrees of freedom: " + result.DegreesOfFreedom.ToString(CultureInfo.InvariantCulture));
            }
            sb.AppendLine("Reflection enumeration: " + result.ReflectionCandidatesVisited.ToString(CultureInfo.InvariantCulture) +
                          " candidates (limit " + result.ReflectionEnumerationLimit.ToString(CultureInfo.InvariantCulture) + ")");
            sb.AppendLine();
            sb.AppendLine("Lattice:");
            sb.AppendLine("  a = " + Format(result.A) + " Å");
            sb.AppendLine("  b = " + Format(result.B) + " Å");
            sb.AppendLine("  c = " + Format(result.C) + " Å");
            sb.AppendLine("  alpha = " + Format(result.Alpha) + " deg");
            sb.AppendLine("  beta  = " + Format(result.Beta) + " deg");
            sb.AppendLine("  gamma = " + Format(result.Gamma) + " deg");
            sb.AppendLine("  Volume = " + Format(result.Volume) + " Å³");
            sb.AppendLine();
            sb.AppendLine("Profile:");
            sb.AppendLine("  Zero shift = " + Format(result.Zero) + " deg");
            sb.AppendLine("  U = " + Format(result.U) + "  V = " + Format(result.V) + "  W = " + Format(result.W));
            sb.AppendLine("  X = " + Format(result.ProfileX) + "  Y = " + Format(result.ProfileY));
            sb.AppendLine("  Scale = " + Format(result.Scale));
            sb.AppendLine("  Background order = " + result.BackgroundOrder.ToString(CultureInfo.InvariantCulture));
            if (result.UsePreferredOrientation)
            {
                sb.AppendLine("  Preferred orientation: March-Dollase, axis = [" +
                              result.PoH.ToString(CultureInfo.InvariantCulture) + " " +
                              result.PoK.ToString(CultureInfo.InvariantCulture) + " " +
                              result.PoL.ToString(CultureInfo.InvariantCulture) + "], r = " + Format(result.PoR));
            }
            if (result.InstrumentFile.Length > 0)
            {
                sb.AppendLine("  Instrumental resolution file: " + Path.GetFileName(result.InstrumentFile) +
                              " (" + result.InstrumentResolutionInfo + ")");
            }
            sb.AppendLine();
            if (result.UseAnomalousDispersion)
            {
                sb.AppendLine("Anomalous dispersion (Cromer-Liberman, f' / f''):");
                for (int i = 0; i < result.ElementSymbols.Length; i++)
                {
                    double fp = i < result.ElementFp.Length ? result.ElementFp[i] : 0.0;
                    double fpp = i < result.ElementFpp.Length ? result.ElementFpp[i] : 0.0;
                    sb.AppendLine("  " + result.ElementSymbols[i] + ": f' = " + Format(fp) +
                                  ", f'' = " + Format(fpp));
                }
                sb.AppendLine();
            }
            sb.AppendLine("Fit quality:");
            sb.AppendLine("  Rwp = " + Format(result.Rwp) + "%");
            sb.AppendLine("  Rp  = " + Format(result.Rp) + "%");
            sb.AppendLine("  Rexp = " + Format(result.Rexp) + "%");
            sb.AppendLine("  Chi2 = " + Format(result.Chi2));
            sb.AppendLine("  GoF = " + Format(result.Gof));
sb.AppendLine("  Durbin-Watson = " + Format(result.DurbinWatson));
            sb.AppendLine("  Status: " + result.Message);
            sb.AppendLine();
            sb.AppendLine("Atomic model:");
            sb.AppendLine("  Coordinates refined: " + (result.RefineCoordinates ? "yes (general positions and symmetry-allowed special-position directions)" : "no"));
            if (result.ReferenceOccupancySite >= 0 && result.ReferenceOccupancySite < result.SiteLabels.Length)
            {
                sb.AppendLine("  Occupancies refined: yes, except reference site " +
                              result.SiteLabels[result.ReferenceOccupancySite] + " fixed at " +
                              Format(result.ReferenceOccupancy) + " to remove scale/occupancy degeneracy");
            }
            else
            {
                sb.AppendLine("  Occupancies refined: " + (result.RefineOccupancy ? "yes" : "no"));
            }
            sb.AppendLine("  Anisotropic Uij refined: " + (result.RefineAniso ? "yes" : "no"));
            if (result.IdentifiabilityNote.Length > 0) sb.AppendLine("  Identifiability: " + result.IdentifiabilityNote);
            sb.AppendLine();
            sb.AppendLine("Refined parameters (value ± estimated error):");
            for (int i = 0; i < result.Parameters.Count; i++)
            {
                RefineParameterRow row = result.Parameters[i];
                string err = row.Error > 0.0 ? " ± " + Format(row.Error) : "";
                sb.AppendLine("  " + row.Name + " = " + Format(row.Value) + " " + row.Unit + err);
            }
            if (result.SiteLabels != null && result.SiteLabels.Length > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Atomic sites (x, y, z fractional; occupancy; displacement):");
                for (int i = 0; i < result.SiteLabels.Length; i++)
                {
                    string label = result.SiteLabels[i] ?? "";
                    double x = result.SiteX.Length > i ? result.SiteX[i] : phase.Sites[i].X;
                    double y = result.SiteY.Length > i ? result.SiteY[i] : phase.Sites[i].Y;
                    double z = result.SiteZ.Length > i ? result.SiteZ[i] : phase.Sites[i].Z;
                    double occ = result.SiteOccupancy.Length > i ? result.SiteOccupancy[i] : phase.Sites[i].Occupancy;
                    double ueq = result.SiteUeq.Length > i ? result.SiteUeq[i] : 0.0;
                    sb.AppendLine("  " + label + ": x=" + Format(x) + " y=" + Format(y) + " z=" + Format(z) +
                                  "  occ=" + Format(occ) + "  Ueq=" + Format(ueq) + " Å²");
                    if (result.SiteAnisoUsed != null && result.SiteAnisoUsed.Length > i && result.SiteAnisoUsed[i] &&
                        result.SiteAniso != null && result.SiteAniso.Length > i && result.SiteAniso[i] != null)
                    {
                        double[] u = result.SiteAniso[i];
                        sb.AppendLine("      Uij(Å²): U11=" + Format(u[0]) + " U22=" + Format(u[1]) +
                                      " U33=" + Format(u[2]) + " U12=" + Format(u[3]) +
                                      " U13=" + Format(u[4]) + " U23=" + Format(u[5]));
                    }
                    else
                    {
                        double biso = result.SiteBiso != null && result.SiteBiso.Length > i ? result.SiteBiso[i] : 0.0;
                        sb.AppendLine("      Biso=" + Format(biso) + " Å²");
                    }
                }
            }
            sb.AppendLine();
            int atomCount = result.AtomsInUnitCell > 0 ? result.AtomsInUnitCell : phase.Atoms.Count;
            int operationCount = result.SymmetryOperationCount > 0 ? result.SymmetryOperationCount : phase.SymmetryOps.Length;
            sb.AppendLine("Atoms in unit cell: " + atomCount.ToString(CultureInfo.InvariantCulture) +
                          " (" + result.SiteLabels.Length.ToString(CultureInfo.InvariantCulture) + " asymmetric sites)");
            sb.AppendLine("Symmetry operations: " + operationCount.ToString(CultureInfo.InvariantCulture));
            sb.AppendLine();
            sb.AppendLine("Bragg peaks (" + result.Peaks.Count.ToString(CultureInfo.InvariantCulture) + "):");
            sb.AppendLine("  2theta_deg      d(Å)     h  k  l   mult   I(%)    FWHM");
            for (int i = 0; i < result.Peaks.Count; i++)
            {
                RefinePeak peak = result.Peaks[i];
                sb.AppendLine(
                    "  " + Format(peak.TwoTheta).PadLeft(10) + "  " + Format(peak.D).PadLeft(8) + "  " +
                    peak.H.ToString(CultureInfo.InvariantCulture).PadLeft(3) + " " +
                    peak.K.ToString(CultureInfo.InvariantCulture).PadLeft(2) + " " +
                    peak.L.ToString(CultureInfo.InvariantCulture).PadLeft(2) + "  " +
                    peak.Multiplicity.ToString(CultureInfo.InvariantCulture).PadLeft(4) + "  " +
                    Format(peak.RelativeIntensity).PadLeft(6) + "  " + Format(peak.Fwhm));
            }
            if (result.Log.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Iteration log:");
                for (int i = 0; i < result.Log.Count; i++) sb.AppendLine("  " + result.Log[i]);
            }
            return sb.ToString();
        }

        private static string Format(double value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }
    }

    internal static class CrystalPhaseExtensions
    {
        public static double VolumeForCell(this CrystalPhase phase, double a, double b, double c, double alpha, double beta, double gamma)
        {
            return VolumeForCell(a, b, c, alpha, beta, gamma);
        }

        public static double VolumeForCell(double a, double b, double c, double alpha, double beta, double gamma)
        {
            double ar = alpha * Math.PI / 180.0;
            double br = beta * Math.PI / 180.0;
            double gr = gamma * Math.PI / 180.0;
            double ca = Math.Cos(ar);
            double cb = Math.Cos(br);
            double cg = Math.Cos(gr);
            double determinant = 1.0 - ca * ca - cb * cb - cg * cg + 2.0 * ca * cb * cg;
            if (determinant < 0.0) determinant = 0.0;
            return a * b * c * Math.Sqrt(determinant);
        }

        public static double[] ReciprocalMetric(double a, double b, double c, double alpha, double beta, double gamma)
        {
            double ar = alpha * Math.PI / 180.0;
            double br = beta * Math.PI / 180.0;
            double gr = gamma * Math.PI / 180.0;
            double ca = Math.Cos(ar);
            double cb = Math.Cos(br);
            double cg = Math.Cos(gr);
            double a2 = a * a;
            double b2 = b * b;
            double c2 = c * c;
            double g11 = b2;
            double g22 = c2;
            double g12 = b * c * ca;
            double g01 = a * b * cg;
            double g02 = a * c * cb;
            double det = a2 * (g11 * g22 - g12 * g12)
                       - g01 * (g01 * g22 - g12 * g02)
                       + g02 * (g01 * g12 - g11 * g02);
            if (det <= 1e-12) return new double[6];
            double inv00 = (g11 * g22 - g12 * g12) / det;
            double inv11 = (a2 * g22 - g02 * g02) / det;
            double inv22 = (a2 * g11 - g01 * g01) / det;
            double inv01 = (g02 * g12 - g01 * g22) / det;
            double inv02 = (g01 * g12 - g02 * g11) / det;
            double inv12 = (g01 * g02 - a2 * g12) / det;
            return new double[] { inv00, inv11, inv22, inv01, inv02, inv12 };
        }

        public static double[] IsotropicAdp(double[] recip, double uiso)
        {
            double[] u = new double[6];
            u[0] = uiso;
            u[1] = uiso;
            u[2] = uiso;
            if (recip == null || recip.Length < 6) return u;
            if (recip[0] > 1e-12 && recip[1] > 1e-12)
            {
                u[3] = uiso * recip[3] / Math.Sqrt(recip[0] * recip[1]);
            }
            if (recip[0] > 1e-12 && recip[2] > 1e-12)
            {
                u[4] = uiso * recip[4] / Math.Sqrt(recip[0] * recip[2]);
            }
            if (recip[1] > 1e-12 && recip[2] > 1e-12)
            {
                u[5] = uiso * recip[5] / Math.Sqrt(recip[1] * recip[2]);
            }
            return u;
        }

        public static double EquivalentIsotropicU(double[] recip, double a, double b, double c,
            double alpha, double beta, double gamma, double[] u)
        {
            if (recip == null || recip.Length < 6 || u == null || u.Length < 6) return 0.0;
            double ar = alpha * Math.PI / 180.0;
            double br = beta * Math.PI / 180.0;
            double gr = gamma * Math.PI / 180.0;
            double ca = Math.Cos(ar);
            double cb = Math.Cos(br);
            double cg = Math.Cos(gr);
            double g00 = a * a;
            double g11 = b * b;
            double g22 = c * c;
            double g01 = a * b * cg;
            double g02 = a * c * cb;
            double g12 = b * c * ca;
            double us11 = recip[0] * u[0];
            double us22 = recip[1] * u[1];
            double us33 = recip[2] * u[2];
            double us12 = Math.Sqrt(recip[0] * recip[1]) * u[3];
            double us13 = Math.Sqrt(recip[0] * recip[2]) * u[4];
            double us23 = Math.Sqrt(recip[1] * recip[2]) * u[5];
            double sum = us11 * g00 + us22 * g11 + us33 * g22
                       + 2.0 * (us12 * g01 + us13 * g02 + us23 * g12);
            return sum / 3.0;
        }
    }

    internal static class AdpConstraints
    {
        private static readonly int[][] ComponentMap =
        {
            new int[] { 0, 0 }, new int[] { 1, 1 }, new int[] { 2, 2 },
            new int[] { 0, 1 }, new int[] { 0, 2 }, new int[] { 1, 2 }
        };

        public static SiteAdpConstraint Build(CrystalPhase phase, double x, double y, double z)
        {
            SymOp[] ops = phase.SymmetryOps != null && phase.SymmetryOps.Length > 0
                ? phase.SymmetryOps
                : new SymOp[] { SymOp.Identity() };
            List<int[]> rotations = new List<int[]>();
            double wx = CrystalPhase.Wrap01(x);
            double wy = CrystalPhase.Wrap01(y);
            double wz = CrystalPhase.Wrap01(z);
            for (int i = 0; i < ops.Length; i++)
            {
                double ox, oy, oz;
                ops[i].Apply(x, y, z, out ox, out oy, out oz);
                if (CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(ox), wx) < 2e-3 &&
                    CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(oy), wy) < 2e-3 &&
                    CrystalPhase.PeriodicDistance(CrystalPhase.Wrap01(oz), wz) < 2e-3)
                {
                    rotations.Add(ops[i].Rotation);
                }
            }
            if (rotations.Count == 0) rotations.Add(SymOp.Identity().Rotation);

            List<double[]> rows = new List<double[]>();
            for (int r = 0; r < rotations.Count; r++)
            {
                double[,] transform = TransformMatrix(rotations[r]);
                for (int i = 0; i < 6; i++)
                {
                    double[] row = new double[6];
                    bool nonzero = false;
                    for (int j = 0; j < 6; j++)
                    {
                        row[j] = transform[i, j] - (i == j ? 1.0 : 0.0);
                        if (Math.Abs(row[j]) > 1e-9) nonzero = true;
                    }
                    if (nonzero) rows.Add(row);
                }
            }

            int m = rows.Count;
            double[,] mat = new double[m, 6];
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < 6; j++) mat[i, j] = rows[i][j];
            }
            int[] pivots = ComputeRref(mat, m, 6);
            bool[] isPivot = new bool[6];
            for (int i = 0; i < pivots.Length; i++) isPivot[pivots[i]] = true;
            List<int> free = new List<int>();
            for (int c = 0; c < 6; c++)
            {
                if (!isPivot[c]) free.Add(c);
            }
            SiteAdpConstraint result = new SiteAdpConstraint();
            result.FreeComponents = free.ToArray();
            result.Map = new double[6][];
            for (int comp = 0; comp < 6; comp++) result.Map[comp] = new double[free.Count];
            for (int k = 0; k < free.Count; k++) result.Map[free[k]][k] = 1.0;
            for (int r = 0; r < pivots.Length; r++)
            {
                int pivot = pivots[r];
                for (int k = 0; k < free.Count; k++)
                {
                    result.Map[pivot][k] = -mat[r, free[k]];
                }
            }
            return result;
        }

        private static double[,] TransformMatrix(int[] rotation)
        {
            double[,] result = new double[6, 6];
            double[] basis = new double[6];
            double[] transformed = new double[6];
            for (int col = 0; col < 6; col++)
            {
                for (int i = 0; i < 6; i++) basis[i] = 0.0;
                basis[col] = 1.0;
                PatternEvaluator.TransformAdp(rotation, basis, transformed);
                for (int row = 0; row < 6; row++) result[row, col] = transformed[row];
            }
            return result;
        }

        private static int[] ComputeRref(double[,] a, int rows, int cols)
        {
            List<int> pivots = new List<int>();
            int r = 0;
            for (int c = 0; c < cols && r < rows; c++)
            {
                int sel = -1;
                double maxAbs = 1e-8;
                for (int i = r; i < rows; i++)
                {
                    double v = Math.Abs(a[i, c]);
                    if (v > maxAbs) { maxAbs = v; sel = i; }
                }
                if (sel < 0) continue;
                if (sel != r)
                {
                    for (int j = 0; j < cols; j++)
                    {
                        double tmp = a[r, j];
                        a[r, j] = a[sel, j];
                        a[sel, j] = tmp;
                    }
                }
                double pivot = a[r, c];
                for (int j = 0; j < cols; j++) a[r, j] /= pivot;
                for (int i = 0; i < rows; i++)
                {
                    if (i == r) continue;
                    double factor = a[i, c];
                    if (Math.Abs(factor) < 1e-12) continue;
                    for (int j = 0; j < cols; j++) a[i, j] -= factor * a[r, j];
                }
                pivots.Add(c);
                r++;
            }
            return pivots.ToArray();
        }
    }
}
