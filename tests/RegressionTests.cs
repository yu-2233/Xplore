using System;
using System.IO;
using System.Text;
using Xplore;

internal static class RegressionTests
{
    public static void Run(string root, Action<bool, string> assert)
    {
        string dir = Path.Combine(Path.GetTempPath(), "xplore_regression_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            TestCrystallinity(assert);
            TestCrystalliteAndKa2(assert);
            TestDspacingAndBaseline(assert);
            TestBaselineMethods(assert);
            TestPlotAndCrystallite(assert);
            TestCif(root, dir, assert);
            TestSymmetryAndResolution(assert);
            TestSettingsAndProject(dir, assert);
            TestRawOverflow(dir, assert);
            TestRefineValidation(root, assert);
            TestRefineSettings(root, dir, assert);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static void TestCrystallinity(Action<bool, string> assert)
    {
        string triangle = XrdCrystallinity.BuildReport(
            new double[] { 0, 1, 2 }, new double[] { 0, 10, 0 }, 0.05);
        assert(triangle.IndexOf("99.8", StringComparison.Ordinal) >= 0,
            "Crystallinity integrates threshold-crossing peak area");
        assert(Throws<ArgumentException>(delegate
        {
            XrdCrystallinity.BuildReport(new double[] { 0, 0.1, 0.6, 0.7 },
                new double[] { -20, 10, 10, -20 }, 0.05);
        }), "Crystallinity rejects negative intensities");
    }

    private static void TestCrystalliteAndKa2(Action<bool, string> assert)
    {
        double[] ox, oy;
        XrdKa2Strip.Strip(new double[] { 160, 165, 170 }, new double[] { 50, 80, 100 },
            1.54056, 1.54439, 0.5, out ox, out oy);
        assert(oy[0] == 50.0, "Ka2 strip leaves a low-angle point without lower-angle coverage unchanged");
        assert(Throws<ArgumentNullException>(delegate
        {
            XrdKa2Strip.Strip(null, new double[] { 1, 2, 3 }, 1.54056, 1.54439, 0.5, out ox, out oy);
        }), "Ka2 strip rejects null before dereferencing");
    }

    private static void TestDspacingAndBaseline(Action<bool, string> assert)
    {
        assert(XrdDspacing.TwoThetaToD(270, 1.5406) == 0, "d-spacing rejects angles outside 0..180");
        assert(XrdDspacing.TwoThetaToD(30, double.NaN) == 0, "d-spacing rejects non-finite wavelength");
        assert(Throws<ArgumentNullException>(delegate
        {
            XrdBaseline.Process(new double[] { 1, 2, 3 }, null);
        }), "Baseline rejects null options");
        bool rejected = false;
        try { XrdBaseline.Process(new double[] { 1, double.NaN, 3 }, new BaselineOptions()); }
        catch (ArgumentException) { rejected = true; }
        assert(rejected, "Baseline rejects non-finite input");
    }

    private static void TestBaselineMethods(Action<bool, string> assert)
    {
        double[] values = new double[101];
        for (int i = 0; i < values.Length; i++) values[i] = 10.0;
        for (int m = 0; m < XrdBaseline.Methods.Length; m++)
        {
            string method = XrdBaseline.Methods[m];
            BaselineOptions options = new BaselineOptions();
            options.Method = method;
            options.MaxIter = 30;
            options.Lambda = 1e6;
            bool finite = true;
            bool constant = true;
            try
            {
                BaselineResult result = XrdBaseline.Process(values, options);
                for (int i = 0; i < values.Length; i++)
                {
                    if (!IsFinite(result.Baseline[i]) || !IsFinite(result.Corrected[i]) ||
                        !IsFinite(result.Smoothed[i])) finite = false;
                    double expectedCorrected = method.Equals("None", StringComparison.OrdinalIgnoreCase) ? 10.0 : 0.0;
                    if (Math.Abs(result.Corrected[i] - expectedCorrected) > 1e-5) constant = false;
                }
            }
            catch { finite = false; }
            assert(finite, "Baseline method returns finite results: " + method);
            assert(constant, "Baseline method preserves a constant signal: " + method);
        }
    }

    private static void TestPlotAndCrystallite(Action<bool, string> assert)
    {
        using (CurvePlotPanel panel = new CurvePlotPanel())
        {
            BaselineResult result = new BaselineResult();
            result.Original = new double[] { 1, 2, 3 };
            result.Baseline = new double[] { 0, 0, 0 };
            result.Corrected = new double[] { 1, 2, 3 };
            result.Smoothed = new double[] { 1, 2, 3 };
            assert(Throws<ArgumentException>(delegate
            {
                panel.SetData(new double[] { -1e308, 0, 1e308 }, result);
            }), "Plot rejects extreme non-finite derived ranges");
            assert(Throws<ArgumentException>(delegate
            {
                panel.SetData(new double[] { 1, 2 }, result);
            }), "Plot rejects mismatched result lengths");
        }

        RefineResult refinement = new RefineResult();
        refinement.Wavelength = 1.54056;
        refinement.Peaks.Add(new RefinePeak { TwoTheta = 30, Fwhm = 0.05, D = 3.0 });
        string report = XrdCrystallite.BuildReport(refinement, 0.1, 0.9);
        assert(report.IndexOf("instrumental >= measured", StringComparison.Ordinal) >= 0 &&
            report.IndexOf("Usable peaks: 0", StringComparison.Ordinal) >= 0,
            "Crystallite analysis excludes instrument-limited peaks");
    }

    private static void TestCif(string root, string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "quoted_zero.cif");
        File.WriteAllText(path,
            "data_test\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 1\nloop_\n_atom_site_label\n_atom_site_type_symbol\n" +
            "_atom_site_fract_x\n_atom_site_fract_y\n_atom_site_fract_z\n_atom_site_occupancy\n" +
            "'_C1' C 0 0 0 0\n");
        CrystalPhase phase = CifReader.Load(path);
        assert(phase.Sites.Count == 1 && phase.Sites[0].Label == "_C1" && phase.Sites[0].Occupancy == 0,
            "CIF preserves quoted labels and zero occupancy");

        string malformed = Path.Combine(dir, "short_loop.cif");
        File.WriteAllText(malformed,
            "data_test\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 1\nloop_\n_atom_site_label\n_atom_site_type_symbol\n" +
            "_atom_site_fract_x\n_atom_site_fract_y\n_atom_site_fract_z\n" +
            "C1 C 0 0 0\nC2 C 0.1 0.2\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(malformed); }),
            "CIF rejects incomplete loop rows");
    }

    private static void TestSymmetryAndResolution(Action<bool, string> assert)
    {
        assert(Throws<FormatException>(delegate { SpaceGroups.ParseXyz("2x,y,z"); }),
            "Symmetry parser rejects invalid rotation");
        assert(Throws<FormatException>(delegate { SpaceGroups.ParseXyz("xy,y,z"); }),
            "Symmetry parser rejects malformed variable term");
        assert(Throws<FormatException>(delegate { SpaceGroups.ParseXyz("x+1/7,y,z"); }),
            "Symmetry parser rejects unsupported translation denominator");
        assert(Throws<InvalidOperationException>(delegate { InstrumentResolution.Parse("U = 0.01\n", "partial.txt"); }),
            "Resolution rejects incomplete Caglioti coefficients");
        InstrumentResolution resolution = InstrumentResolution.Parse("U = 0.01\nV = 0\nW = 0.01\nX = 0\nY = 0\n", "full.txt");
        double fwhm, eta;
        assert(resolution.TryGetProfile(30, out fwhm, out eta), "Complete Caglioti resolution loads");
    }

    private static void TestSettingsAndProject(string dir, Action<bool, string> assert)
    {
        XrdSettings settings = new XrdSettings();
        settings.Method = "AirPLS";
        settings.Lambda = 1e7;
        settings.Smooth = false;
        settings.RecentFiles.Add(@"C:\data\a""b.xy");
        StringBuilder json = new StringBuilder("{\n");
        XrdSettings.AppendJsonFields(json, settings, "  ", false);
        json.AppendLine("}");
        XrdSettings loaded = XrdSettings.FromJson(Json.Parse(json.ToString()), true);
        assert(loaded.Method == "AirPLS" && loaded.Lambda == 1e7 && !loaded.Smooth &&
            loaded.RecentFiles.Count == 1 && loaded.RecentFiles[0] == settings.RecentFiles[0],
            "Settings JSON round-trip preserves fields and escapes");
        settings.Tol = double.NaN;
        assert(XrdSettings.Validate(settings) != null, "Settings validation rejects NaN");

        XrdSettings limits = new XrdSettings();
        limits.MaxIter = XrdBaseline.MaxIterationCount;
        limits.PolyOrder = XrdBaseline.MaxPolynomialOrder;
        limits.SmoothWindow = XrdBaseline.MaxSmoothWindow;
        limits.SmoothOrder = XrdBaseline.MaxPolynomialOrder;
        assert(XrdSettings.Validate(limits) == null,
            "Settings validation accepts the algorithm's maximum parameter limits");
        limits.Method = "None";
        limits.Smooth = false;
        BaselineResult limitResult = XrdBaseline.Process(new double[] { 1, 2, 3 }, ToBaselineOptions(limits));
        assert(limitResult != null && limitResult.Corrected.Length == 3,
            "Baseline processing accepts settings at the validated parameter limits");
        limits.MaxIter = XrdBaseline.MaxIterationCount + 1;
        assert(XrdSettings.Validate(limits) != null, "Settings validation rejects excessive MaxIter");
        limits.MaxIter = 100;
        limits.PolyOrder = XrdBaseline.MaxPolynomialOrder + 1;
        assert(XrdSettings.Validate(limits) != null, "Settings validation rejects excessive PolyOrder");
        limits.PolyOrder = 3;
        limits.SmoothWindow = XrdBaseline.MaxSmoothWindow + 2;
        assert(XrdSettings.Validate(limits) != null, "Settings validation rejects excessive SmoothWindow");
        limits.SmoothWindow = 11;
        limits.SmoothOrder = XrdBaseline.MaxPolynomialOrder + 1;
        assert(XrdSettings.Validate(limits) != null, "Settings validation rejects excessive SmoothOrder");

        string data = Path.Combine(dir, "sample.xy");
        File.WriteAllText(data, "10 1\n11 2\n12 3\n");
        string projectPath = Path.Combine(dir, "sample.xplore.json");
        XrdSettings projectSettings = new XrdSettings();
        projectSettings.Method = "AsLS";
        projectSettings.Lambda = 2e7;
        XrdProject.Save(projectPath, data, projectSettings);
        XrdProjectData project = XrdProject.LoadProject(projectPath);
        assert(project.DataFilePath == data && project.Settings.Method == "AsLS" &&
            project.Settings.Lambda == 2e7, "Project round-trip restores data path and settings");

        string csv = Path.Combine(dir, "atomic.csv");
        File.WriteAllText(csv, "old");
        AtomicFileUtility.WriteAllText(csv, "new", new UTF8Encoding(false));
        assert(File.ReadAllText(csv) == "new", "Atomic text writer replaces existing output");
    }

    private static BaselineOptions ToBaselineOptions(XrdSettings settings)
    {
        BaselineOptions options = new BaselineOptions();
        options.Method = settings.Method;
        options.Lambda = settings.Lambda;
        options.DiffOrder = settings.DiffOrder;
        options.MaxIter = settings.MaxIter;
        options.Tol = settings.Tol;
        options.PolyOrder = settings.PolyOrder;
        options.Smooth = settings.Smooth;
        options.SmoothWindow = settings.SmoothWindow;
        options.SmoothOrder = settings.SmoothOrder;
        return options;
    }

    private static void TestRawOverflow(string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "overflow.raw");
        using (BinaryWriter writer = new BinaryWriter(File.Create(path)))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RAW4.00"));
            writer.Write(new byte[61 - 7]);
            writer.Write((uint)160);
            writer.Write(new byte[160]);
            long range = 61;
            writer.BaseStream.Position = range + 72;
            writer.Write(10.0);
            writer.Write(0.01);
            writer.Write((uint)0x40000000);
            writer.BaseStream.Position = range + 136;
            writer.Write((uint)8);
        }
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(path); }),
            "RAW4 rejects overflowing point count before allocation");
    }

    private static void TestRefineValidation(string root, Action<bool, string> assert)
    {
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        CrystalPhase phase = CifReader.Load(Path.Combine(root, "examples", "cif", "calcite.cif"));
        RefineOptions options = new RefineOptions();
        options.RangeMin = double.NaN;
        assert(Throws<ArgumentOutOfRangeException>(delegate
        {
            XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        }), "Refinement rejects NaN range before evaluation");
        options = new RefineOptions();
        options.MaxIterations = 0;
        options.BackgroundOrder = scans[0].X.Length + 2;
        assert(Throws<ArgumentOutOfRangeException>(delegate
        {
            XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        }), "Refinement rejects underdetermined background");

        options = new RefineOptions();
        options.MaxIterations = 3;
        options.RangeMin = 20;
        options.RangeMax = 60;
        RefineResult iterated = XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        assert(iterated.Iterations > 0 && iterated.FitStatisticsDefined &&
            IsFinite(iterated.Rwp) && IsFinite(iterated.Gof) && iterated.Log.Count > 0,
            "Refinement executes bounded LM iterations with finite statistics");
    }

    private static void TestRefineSettings(string root, string dir, Action<bool, string> assert)
    {
        string largeCif = Path.Combine(dir, "large_cell.cif");
        File.WriteAllText(largeCif,
            "data_large\n_cell_length_a 100\n_cell_length_b 100\n_cell_length_c 100\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 1\nloop_\n_atom_site_label\n_atom_site_type_symbol\n" +
            "_atom_site_fract_x\n_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0 0 0\n");
        CrystalPhase large = CifReader.Load(largeCif);
        RefineOptions largeOptions = new RefineOptions();
        largeOptions.MaxIterations = 0;
        largeOptions.Wavelength = 0.1;
        largeOptions.RangeMin = 14.35;
        largeOptions.RangeMax = 14.37;
        largeOptions.BackgroundOrder = 0;
        largeOptions.MaxReflectionCandidates = 1000000;
        double[] largeX = new double[11];
        double[] largeY = new double[11];
        for (int i = 0; i < largeX.Length; i++)
        {
            largeX[i] = 14.35 + i * 0.002;
            largeY[i] = 1.0 + Math.Sin(i * 0.5);
        }
        assert(Throws<InvalidOperationException>(delegate
        {
            XrdRefiner.Refine(large, largeX, largeY, largeOptions);
        }), "Reflection enumeration reports resource limits instead of silent truncation");

        string cif = Path.Combine(dir, "rhombohedral.cif");
        File.WriteAllText(cif,
            "data_r\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 80\n_cell_angle_beta 80\n_cell_angle_gamma 80\n" +
            "_space_group_IT_number 148\n_symmetry_space_group_name_H-M 'R -3 :R'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0 0 0\n");
        CrystalPhase phase = CifReader.Load(cif);
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        RefineOptions options = new RefineOptions();
        options.MaxIterations = 0;
        options.RangeMin = 20;
        options.RangeMax = 60;
        RefineResult result = XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        assert(result.RhombohedralAxes && Math.Abs(result.A - 5) < 1e-6 &&
            Math.Abs(result.Alpha - 80) < 1e-6 && result.SymmetryOperationCount > 1,
            "Rhombohedral axes retain a consistent primitive-R setting");

        options = new RefineOptions();
        options.MaxIterations = 0;
        options.RefineScale = true;
        options.RefineOccupancy = true;
        result = XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        assert(result.ReferenceOccupancyFixed && result.ReferenceOccupancySite >= 0 &&
            !string.IsNullOrEmpty(result.IdentifiabilityNote),
            "Scale and occupancy refinement resolves identifiability explicitly");

        options = new RefineOptions();
        options.MaxIterations = 0;
        options.Wavelength2 = double.PositiveInfinity;
        assert(Throws<ArgumentOutOfRangeException>(delegate
        {
            XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        }), "Refinement rejects infinite K-alpha2 wavelength");
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }
}
