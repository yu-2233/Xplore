using System;
using System.IO;

namespace Xplore.Tests
{
    internal static class TestRunner
    {
        private static int _passed = 0;
        private static int _failed = 0;

        private static void Assert(bool condition, string name)
        {
            if (condition) { _passed++; Console.WriteLine("PASS: " + name); }
            else { _failed++; Console.WriteLine("FAIL: " + name); }
        }

        private static void Main(string[] args)
        {
            string root = ResolveExamplesRoot(args);
            string testDir = Path.Combine(Path.GetTempPath(), "xplore_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(testDir);
            int exitCode = 1;
            try
            {
            string example = Path.Combine(root, "examples", "public-xrd", "amethyst_quartz.xy");

            // 1. Read CSV/XY scan
            var scans = XrdIO.ReadScans(example);
            Assert(scans != null && scans.Count >= 1, "ReadScans returns at least one scan");
            Assert(scans[0].X.Length >= 3, "Scan has at least 3 points");
            Assert(scans[0].X.Length == scans[0].Y.Length, "X and Y lengths match");

            // 2. X sorted
            bool sorted = true;
            for (int i = 1; i < scans[0].X.Length; i++)
            {
                if (scans[0].X[i] < scans[0].X[i - 1]) { sorted = false; break; }
            }
            Assert(sorted, "X values are sorted");

            // 3. Baseline processing (ARPLS)
            var opts = new BaselineOptions();
            opts.Method = "ARPLS";
            opts.Lambda = 1e8;
            opts.DiffOrder = 3;
            opts.MaxIter = 100;
            opts.Tol = 1e-6;
            opts.PolyOrder = 3;
            opts.Smooth = true;
            opts.SmoothWindow = 11;
            opts.SmoothOrder = 3;
            var result = XrdBaseline.Process(scans[0].Y, opts);
            Assert(result != null, "Baseline.Process returns result");
            Assert(result.Original.Length == scans[0].Y.Length, "Original length matches");
            Assert(result.Baseline.Length == scans[0].Y.Length, "Baseline length matches");
            Assert(result.Corrected.Length == scans[0].Y.Length, "Corrected length matches");
            Assert(result.Smoothed.Length == scans[0].Y.Length, "Smoothed length matches");

            // 4. Corrected non-negative
            bool nonNeg = true;
            for (int i = 0; i < result.Corrected.Length; i++)
            {
                if (result.Corrected[i] < 0) { nonNeg = false; break; }
            }
            Assert(nonNeg, "Corrected intensities are non-negative");

            // 5. No NaN/Infinity
            bool finite = true;
            bool baselineFinite = true;
            bool correctedFinite = true;
            for (int i = 0; i < result.Smoothed.Length; i++)
            {
                if (!IsFinite(result.Baseline[i])) baselineFinite = false;
                if (!IsFinite(result.Corrected[i])) correctedFinite = false;
                if (!IsFinite(result.Smoothed[i])) finite = false;
            }
            Assert(finite, "Smoothed values are finite");
            Assert(baselineFinite, "Baseline values are finite");
            Assert(correctedFinite, "Corrected values are finite");

            // 6. Round-trip CSV write/read
            string tmpCsv = Path.Combine(testDir, "xplore_test_roundtrip.csv");
            XrdIO.WriteTwoColumnCsv(tmpCsv, scans[0].X, scans[0].Y);
            var scans2 = XrdIO.ReadScans(tmpCsv);
            Assert(scans2 != null && scans2.Count == 1, "Round-trip CSV reads one scan");
            Assert(scans2[0].X.Length == scans[0].X.Length, "Round-trip preserves point count");
            try { File.Delete(tmpCsv); } catch { }

            // 7. Anomalous dispersion factors (Cromer-Liberman with Kissel-Pratt)
            double cuKa = AnomalousFactors.EnergyFromWavelength(1.54056);
            double fp, fpp;
            AnomalousFactors.Get(26, cuKa, out fp, out fpp);
            Assert(Math.Abs(fp - (-1.13)) < 0.08 && Math.Abs(fpp - 3.20) < 0.08, "Fe anomalous factors at Cu Kα");
            double fpMo, fppMo;
            AnomalousFactors.Get(42, AnomalousFactors.EnergyFromWavelength(0.71073), out fpMo, out fppMo);
            Assert(Math.Abs(fpMo - (-1.66)) < 0.12 && Math.Abs(fppMo - 0.69) < 0.12, "Mo anomalous factors at Mo Kα");
            AnomalousFactors.Get(6, cuKa, out fp, out fpp);
            Assert(Math.Abs(fp) < 0.5 && Math.Abs(fpp) < 0.5, "C anomalous factors are small");

            // 8. Instrumental resolution files
            string resKeywordPath = Path.Combine(testDir, "xplore_test_irf.txt");
            File.WriteAllText(resKeywordPath, "# test IRF\nU = 0.01\nV = -0.005\nW = 0.01\nX = 0.03\nY = 0.02\n");
            InstrumentResolution irf = InstrumentResolution.Load(resKeywordPath);
            Assert(irf.HasCaglioti && Math.Abs(irf.U - 0.01) < 1e-9 && Math.Abs(irf.Y - 0.02) < 1e-9, "IRF U/V/W/X/Y keyword parse");
            double resFwhm, resEta;
            Assert(irf.TryGetProfile(30.0, out resFwhm, out resEta) && resFwhm > 0.01 && resEta >= 0.0 && resEta <= 1.0, "IRF Caglioti profile evaluation");

            string resTablePath = Path.Combine(testDir, "xplore_test_resolution.csv");
            File.WriteAllText(resTablePath, "2theta,FWHM\n10,0.1\n50,0.2\n90,0.15\n");
            InstrumentResolution irfTable = InstrumentResolution.Load(resTablePath);
            Assert(irfTable.TwoTheta.Length == 3, "IRF 2theta/FWHM table parse");
            double tableFwhm, tableEta;
            Assert(irfTable.TryGetProfile(30.0, out tableFwhm, out tableEta) && Math.Abs(tableFwhm - 0.15) < 1e-6, "IRF table interpolation");
            bool badIrfThrew = false;
            try { InstrumentResolution.Parse("this is not a resolution file\n", "bad.txt"); }
            catch (InvalidOperationException) { badIrfThrew = true; }
            Assert(badIrfThrew, "Invalid IRF content throws");

            // 9. Rietveld engine: PO / anomalous / resolution integration
            var calciteScans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
            CrystalPhase calcite = CifReader.Load(Path.Combine(root, "examples", "cif", "calcite.cif"));
            RefineOptions baseOptions = MakeFastOptions();
            RefineResult baseResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, baseOptions);
            Assert(baseResult != null && baseResult.Peaks.Count > 0, "Calcite refinement runs");

            RefineOptions poOneOptions = MakeFastOptions();
            poOneOptions.PreferredOrientation = true;
            poOneOptions.PoH = 0; poOneOptions.PoK = 0; poOneOptions.PoL = 1;
            poOneOptions.PoR = 1.0;
            poOneOptions.RefinePo = false;
            RefineResult poOneResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, poOneOptions);
            Assert(ArrayClose(baseResult.Calculated, poOneResult.Calculated, 1e-9), "March-Dollase r=1 leaves pattern unchanged");

            RefineOptions poOptions = MakeFastOptions();
            poOptions.PreferredOrientation = true;
            poOptions.PoH = 0; poOptions.PoK = 0; poOptions.PoL = 1;
            poOptions.PoR = 0.5;
            poOptions.RefinePo = true;
            RefineResult poResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, poOptions);
            Assert(poResult.UsePreferredOrientation && Math.Abs(poResult.PoR - 0.5) < 1e-12, "PO state retained in result");
            Assert(!ArrayClose(baseResult.Calculated, poResult.Calculated, 1e-6), "March-Dollase r=0.5 changes pattern");
            bool hasPoParameter = false;
            for (int i = 0; i < poResult.Parameters.Count; i++)
            {
                if (poResult.Parameters[i].Name.IndexOf("March-Dollase", StringComparison.Ordinal) >= 0) hasPoParameter = true;
            }
            Assert(hasPoParameter, "Refined PO parameter listed");

            RefineOptions anomalousOptions = MakeFastOptions();
            anomalousOptions.UseAnomalous = true;
            RefineResult anomalousResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, anomalousOptions);
            Assert(anomalousResult.UseAnomalousDispersion && anomalousResult.ElementSymbols.Length == 3, "Anomalous result metadata");
            Assert(!ArrayClose(baseResult.Calculated, anomalousResult.Calculated, 1e-6), "Anomalous dispersion changes pattern");
            int caIndex = -1;
            for (int i = 0; i < anomalousResult.ElementSymbols.Length; i++)
            {
                if (anomalousResult.ElementSymbols[i] == "Ca") caIndex = i;
            }
            Assert(caIndex >= 0 && Math.Abs(anomalousResult.ElementFpp[caIndex] - 1.285) < 0.05, "Ca f'' applied at Cu Kα");

            RefineOptions resolutionOptions = MakeFastOptions();
            resolutionOptions.RefineProfile = true;
            resolutionOptions.InstrumentFile = resKeywordPath;
            RefineResult resolutionResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, resolutionOptions);
            Assert(resolutionResult.ProfileFromResolution && resolutionResult.InstrumentResolutionInfo.IndexOf("Caglioti", StringComparison.Ordinal) >= 0, "Resolution metadata recorded");
            bool hasProfileParameter = false;
            for (int i = 0; i < resolutionResult.Parameters.Count; i++)
            {
                string name = resolutionResult.Parameters[i].Name;
                if (name == "U" || name == "V" || name == "W" || name == "profileX" || name == "profileY") hasProfileParameter = true;
            }
            Assert(!hasProfileParameter, "Profile fixed by resolution file is not refined");

            RefineOptions tableResolutionOptions = MakeFastOptions();
            tableResolutionOptions.RefineProfile = true;
            tableResolutionOptions.InstrumentFile = resTablePath;
            RefineResult tableResolutionResult = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, tableResolutionOptions);
            bool tableHasX = false;
            bool tableHasU = false;
            for (int i = 0; i < tableResolutionResult.Parameters.Count; i++)
            {
                string name = tableResolutionResult.Parameters[i].Name;
                if (name == "profileX" || name == "profileY") tableHasX = true;
                if (name == "U" || name == "V" || name == "W") tableHasU = true;
            }
            Assert(tableResolutionResult.ProfileFromResolution &&
                   tableResolutionResult.InstrumentResolutionInfo.IndexOf("profile table", StringComparison.Ordinal) >= 0,
                   "Table resolution metadata recorded");
            Assert(tableHasX && !tableHasU, "Table without eta refines only X/Y mixing");

            // 10. Anisotropic displacement parameters and structural refinement
            string calciteCifPath = Path.Combine(root, "examples", "cif", "calcite.cif");
            string calciteText = File.ReadAllText(calciteCifPath);
            string anisoCifPath = Path.Combine(testDir, "xplore_test_aniso.cif");
            File.WriteAllText(anisoCifPath, calciteText +
                "\nloop_\n_atom_site_aniso_label\n_atom_site_aniso_U_11\n_atom_site_aniso_U_22\n" +
                "_atom_site_aniso_U_33\n_atom_site_aniso_U_12\n_atom_site_aniso_U_13\n_atom_site_aniso_U_23\n" +
                "Ca 0.015 0.015 0.015 0.0 0.0 0.0\n" +
                "C 0.02 0.02 0.02 0.0 0.0 0.0\n" +
                "O 0.02 0.02 0.02 0.0 0.0 0.0\n");
            CrystalPhase anisoPhase = CifReader.Load(anisoCifPath);
            bool anisoParsed = false;
            bool oxygenAniso = false;
            for (int i = 0; i < anisoPhase.Sites.Count; i++)
            {
                CifAtomSite site = anisoPhase.Sites[i];
                if (site.Label == "Ca" && site.HasAniso && Math.Abs(site.U11 - 0.015) < 1e-9 && Math.Abs(site.U12) < 1e-9)
                {
                    anisoParsed = true;
                }
                if (site.Label == "O" && site.HasAniso && Math.Abs(site.U33 - 0.02) < 1e-9)
                {
                    oxygenAniso = true;
                }
            }
            Assert(anisoParsed && oxygenAniso, "CIF _atom_site_aniso_U_* parsed");

            double[] calciteRecip = CrystalPhaseExtensions.ReciprocalMetric(
                calcite.A, calcite.B, calcite.C, calcite.Alpha, calcite.Beta, calcite.Gamma);
            double[] hexIsoU = new double[] { 0.02, 0.02, 0.02, 0.01, 0.0, 0.0 };
            double ueq = CrystalPhaseExtensions.EquivalentIsotropicU(
                calciteRecip, calcite.A, calcite.B, calcite.C, calcite.Alpha, calcite.Beta, calcite.Gamma, hexIsoU);
            Assert(Math.Abs(ueq - 0.02) < 1e-6, "Equivalent isotropic U in hexagonal cell");

            SiteAdpConstraint caConstraint = AdpConstraints.Build(
                calcite, calcite.Sites[0].X, calcite.Sites[0].Y, calcite.Sites[0].Z);
            double[] hexIsoU2 = (double[])hexIsoU.Clone();
            caConstraint.Enforce(hexIsoU2);
            bool constraintPreserves = true;
            for (int c = 0; c < 6; c++)
            {
                if (Math.Abs(hexIsoU2[c] - hexIsoU[c]) > 1e-9) constraintPreserves = false;
            }
            Assert(constraintPreserves, "Site-symmetry ADP constraint preserves isotropic hexagonal U");

            RefineOptions anisoRefineOptions = MakeFastOptions();
            anisoRefineOptions.RefineAniso = true;
            anisoRefineOptions.RefineBiso = true;
            RefineResult anisoRefineResult = XrdRefiner.Refine(anisoPhase, calciteScans[0].X, calciteScans[0].Y, anisoRefineOptions);
            Assert(anisoRefineResult.RefineAniso && anisoRefineResult.SiteAnisoUsed.Length == 3 && anisoRefineResult.SiteAnisoUsed[0],
                "Anisotropic refinement metadata");
            bool hasAnisoParam = false;
            bool hasBisoParam = false;
            for (int i = 0; i < anisoRefineResult.Parameters.Count; i++)
            {
                string name = anisoRefineResult.Parameters[i].Name;
                if (name.IndexOf("U11", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("U22", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("U33", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("U12", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("U13", StringComparison.Ordinal) >= 0 ||
                    name.IndexOf("U23", StringComparison.Ordinal) >= 0) hasAnisoParam = true;
                if (name.IndexOf("Biso", StringComparison.Ordinal) >= 0) hasBisoParam = true;
            }
            Assert(hasAnisoParam && !hasBisoParam, "Refined anisotropic Uij listed and Biso suppressed");

            RefineResult calciteFixed = XrdRefiner.Refine(calcite, calciteScans[0].X, calciteScans[0].Y, MakeFastOptions());
            RefineResult anisoFixed = XrdRefiner.Refine(anisoPhase, calciteScans[0].X, calciteScans[0].Y, MakeFastOptions());
            Assert(!ArrayClose(calciteFixed.Calculated, anisoFixed.Calculated, 1e-6), "CIF anisotropic U changes calculated pattern");
            Assert(anisoFixed.SiteAnisoUsed[0] && anisoFixed.SiteUeq[0] > 0.0, "Anisotropic site used and Ueq reported");

            CrystalPhase quartz = CifReader.Load(Path.Combine(root, "examples", "cif", "quartz.cif"));
            RefineOptions coordOptions = MakeFastOptions();
            coordOptions.RefineCoordinates = true;
            coordOptions.MaxIterations = 1;
            RefineResult coordResult = XrdRefiner.Refine(quartz, scans[0].X, scans[0].Y, coordOptions);
            Assert(coordResult.RefineCoordinates && coordResult.SiteX.Length == quartz.Sites.Count, "Coordinate refinement metadata");
            bool coordHasO = false;
            bool coordHasSiX = false;
            bool coordHasSiYZ = false;
            for (int i = 0; i < coordResult.Parameters.Count; i++)
            {
                string name = coordResult.Parameters[i].Name;
                if (name == "x(O)" || name == "y(O)" || name == "z(O)") coordHasO = true;
                if (name == "x(Si)") coordHasSiX = true;
                if (name == "y(Si)" || name == "z(Si)") coordHasSiYZ = true;
            }
            Assert(coordHasO && coordHasSiX && !coordHasSiYZ && coordResult.ParameterCount == 4,
                "Coordinates refined only along symmetry-allowed directions");
            bool coordMoved = Math.Abs(coordResult.SiteX[1] - quartz.Sites[1].X) > 1e-9 ||
                              Math.Abs(coordResult.SiteY[1] - quartz.Sites[1].Y) > 1e-9 ||
                              Math.Abs(coordResult.SiteZ[1] - quartz.Sites[1].Z) > 1e-9;
            Assert(coordMoved, "Refined coordinate changes state");

            string quartzText = File.ReadAllText(Path.Combine(root, "examples", "cif", "quartz.cif"));
            string halfText = quartzText.Replace(
                "Si 0.46970 0.00000 0.00000 1.0 0.0068",
                "Si 0.46970 0.00000 0.00000 0.5 0.0068");
            string halfOccCifPath = Path.Combine(testDir, "xplore_test_halfocc.cif");
            File.WriteAllText(halfOccCifPath, halfText);
            CrystalPhase halfOccPhase = CifReader.Load(halfOccCifPath);
            Assert(Math.Abs(halfOccPhase.Sites[0].Occupancy - 0.5) < 1e-9, "CIF occupancy parsed");
            RefineResult quartzBase = XrdRefiner.Refine(quartz, scans[0].X, scans[0].Y, MakeFastOptions());
            RefineResult halfOccResult = XrdRefiner.Refine(halfOccPhase, scans[0].X, scans[0].Y, MakeFastOptions());
            Assert(!ArrayClose(quartzBase.Calculated, halfOccResult.Calculated, 1e-6), "Occupancy affects calculated pattern");
            RefineOptions occOptions = MakeFastOptions();
            occOptions.RefineOccupancy = true;
            occOptions.MaxIterations = 1;
            RefineResult occResult = XrdRefiner.Refine(quartz, scans[0].X, scans[0].Y, occOptions);
            bool hasOccParam = false;
            for (int i = 0; i < occResult.Parameters.Count; i++)
            {
                string name = occResult.Parameters[i].Name;
                if (name.StartsWith("Occupancy", StringComparison.Ordinal) ||
                    name.IndexOf("占位", StringComparison.Ordinal) >= 0) hasOccParam = true;
            }
            Assert(hasOccParam && occResult.RefineOccupancy, "Occupancy refinement parameters listed");
            bool occMoved = Math.Abs(occResult.SiteOccupancy[0] - quartz.Sites[0].Occupancy) > 1e-9 ||
                            Math.Abs(occResult.SiteOccupancy[1] - quartz.Sites[1].Occupancy) > 1e-9;
            Assert(occMoved, "Refined occupancy changes state");
            try { File.Delete(anisoCifPath); } catch { }
            try { File.Delete(halfOccCifPath); } catch { }
            try { File.Delete(resKeywordPath); } catch { }
            try { File.Delete(resTablePath); } catch { }

            // 11. d-spacing calculator
            double d = XrdDspacing.TwoThetaToD(30.0, 1.5406);
            Assert(d > 2.9 && d < 3.0, "d-spacing at 30 deg ~2.95 A");
            double t2 = XrdDspacing.DToTwoTheta(d, 1.5406);
            Assert(Math.Abs(t2 - 30.0) < 1e-6, "round-trip d <-> 2theta");

            // 12. K-alpha2 stripping
            double[] kx = new double[] { 10, 11, 12, 13, 14, 15 };
            double[] ky = new double[] { 100, 50, 80, 40, 60, 30 };
            double[] ox, oy;
            XrdKa2Strip.Strip(kx, ky, 1.54056, 1.54439, 0.5, out ox, out oy);
            Assert(ox.Length == kx.Length && oy.Length == ky.Length, "Ka2 strip preserves length");
            Assert(oy[0] >= 0, "Ka2 strip non-negative");

            // 13. Crystallinity
            double[] cx = new double[] { 10, 11, 12, 13, 14, 15 };
            double[] cy = new double[] { 1, 5, 10, 5, 1, 0 };
            string creport = XrdCrystallinity.BuildReport(cx, cy, 0.05);
            Assert(creport.IndexOf("Crystallinity index") >= 0, "Crystallinity report generated");

            // 14. Settings default load (round-trip is covered in RegressionTests).
            var st2 = XrdSettings.Load();
            Assert(st2 != null, "Settings load returns non-null");

            RegressionTests.Run(root, Assert);
            FixRegressionTests.Run(root, Assert);

            Console.WriteLine();
            Console.WriteLine("Passed: " + _passed + "  Failed: " + _failed);
            exitCode = _failed == 0 ? 0 : 1;
            }
            finally
            {
                try { Directory.Delete(testDir, true); } catch { }
            }
            Environment.Exit(exitCode);
        }

        private static string ResolveExamplesRoot(string[] args)
        {
            string current = Directory.GetCurrentDirectory();
            if (args.Length > 0)
            {
                string requested = Path.GetFullPath(args[0]);
                if (HasExamples(requested)) return requested;
                string nested = Path.Combine(requested, "Xplore 2.0");
                if (HasExamples(nested)) return nested;
            }
            if (HasExamples(current)) return current;
            string packaged = Path.Combine(current, "Xplore 2.0");
            if (HasExamples(packaged)) return packaged;
            return current;
        }

        private static bool HasExamples(string root)
        {
            return File.Exists(Path.Combine(root, "examples", "public-xrd", "amethyst_quartz.xy"));
        }

        private static RefineOptions MakeFastOptions()
        {
            RefineOptions options = new RefineOptions();
            options.Wavelength = 1.54056;
            options.Wavelength2 = 0.0;
            options.Ka2Ratio = 0.0;
            options.RangeMin = 20.0;
            options.RangeMax = 60.0;
            options.BackgroundOrder = 3;
            options.RefineCell = false;
            options.RefineZero = false;
            options.RefineProfile = false;
            options.RefineBackground = false;
            options.RefineScale = false;
            options.RefineBiso = false;
            options.MaxIterations = 0;
            return options;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool ArrayClose(double[] a, double[] b, double tolerance)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (!IsFinite(a[i]) || !IsFinite(b[i])) return false;
                double scale = Math.Max(1.0, Math.Abs(a[i]));
                if (Math.Abs(a[i] - b[i]) > tolerance * scale) return false;
            }
            return true;
        }
    }
}