using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using Xplore;

internal static class FixRegressionTests
{
    public static void Run(string root, Action<bool, string> assert)
    {
        string dir = Path.Combine(Path.GetTempPath(), "xplore_fix_regression_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            TestSavitzkyGolay(assert);
            TestAirPlsRankDeficiency(assert);
            TestLargeLambdaStability(assert);
            TestTextRawAndBadRows(dir, assert);
            TestDoubleRoundTrip(assert);
            TestProjectSerialization(dir, assert);
            TestCifValidation(dir, assert);
            TestNewValidationFixes(root, dir, assert);
            TestBrmlFallbackRootEntry(dir, assert);
            TestRefinementFixes(root, dir, assert);
            TestSymmetryAndDspacing(assert);
            TestKa2Metadata(assert);
            TestOverlayCleanup(assert);
            TestBatchCancellation(dir, assert);
            TestBatchPairCleanup(dir, assert);
            AuditRegressionTests.Run(root, assert);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static void TestSavitzkyGolay(Action<bool, string> assert)
    {
        BaselineOptions options = new BaselineOptions();
        options.Method = "None";
        options.Smooth = true;
        options.SmoothWindow = 11;
        options.SmoothOrder = 3;

        double[] linear = new double[64];
        double[] quadratic = new double[64];
        for (int i = 0; i < linear.Length; i++)
        {
            linear[i] = 1.0 + i;
            quadratic[i] = 2.0 + 3.0 * i + 0.5 * i * i;
        }

        BaselineResult linearResult = XrdBaseline.Process(linear, options);
        double linearError = MaxDifference(linear, linearResult.Smoothed);
        assert(linearError < 1e-8, "Savitzky-Golay preserves a linear ramp");

        BaselineResult quadraticResult = XrdBaseline.Process(quadratic, options);
        double quadraticError = MaxDifference(quadratic, quadraticResult.Smoothed);
        assert(quadraticError < 1e-7, "Savitzky-Golay preserves a quadratic ramp");

        BaselineOptions edgeOptions = new BaselineOptions();
        edgeOptions.Method = "None";
        edgeOptions.Smooth = true;
        edgeOptions.SmoothWindow = 5;
        edgeOptions.SmoothOrder = 1;
        BaselineResult edgeResult = XrdBaseline.Process(new double[] { 0, 0, 0, 0, 1 }, edgeOptions);
        assert(Math.Abs(edgeResult.Smoothed[0] + 0.2) < 1e-10,
            "Savitzky-Golay edge interpolation is not silently clipped");
    }

    private static void TestAirPlsRankDeficiency(Action<bool, string> assert)
    {
        double[] values =
        {
            6.96767779857278, 2.42250018400257, 0.146592515589014,
            9.94742778593089, 4.87181389931208, 1.59782721735436,
            8.60885318769554, 1.11313007358142, 4.01560545154643,
            0.068286452474206, 7.86233261128065, 2.09747747615794
        };
        BaselineOptions options = new BaselineOptions();
        options.Method = "AirPLS";
        options.Lambda = 1e8;
        options.DiffOrder = 3;
        options.MaxIter = 100;
        options.Tol = 1e-6;
        options.Smooth = false;
        BaselineResult result = XrdBaseline.Process(values, options);
        bool finite = true;
        double max = 0.0;
        for (int i = 0; i < result.Baseline.Length; i++)
        {
            if (double.IsNaN(result.Baseline[i]) || double.IsInfinity(result.Baseline[i])) finite = false;
            max = Math.Max(max, Math.Abs(result.Baseline[i]));
        }
        assert(finite && max < 1e6, "AirPLS stops safely when the weight matrix becomes rank deficient");
    }

    private static void TestLargeLambdaStability(Action<bool, string> assert)
    {
        double[] values = new double[128];
        for (int i = 0; i < values.Length; i++) values[i] = 10.0 + Math.Sin(i * 0.31) + i * 0.002;
        BaselineOptions options = new BaselineOptions();
        options.Method = "ARPLS";
        options.Lambda = 1e16;
        options.DiffOrder = 3;
        options.MaxIter = 30;
        options.Smooth = false;
        BaselineResult result = XrdBaseline.Process(values, options);
        bool finite = true;
        double max = 0.0;
        for (int i = 0; i < result.Baseline.Length; i++)
        {
            if (double.IsNaN(result.Baseline[i]) || double.IsInfinity(result.Baseline[i])) finite = false;
            max = Math.Max(max, Math.Abs(result.Baseline[i]));
        }
        assert(finite && max < 1e6, "Whittaker baseline remains stable at large Lambda");
    }

    private static void TestTextRawAndBadRows(string dir, Action<bool, string> assert)
    {
        string raw = Path.Combine(dir, "text.raw");
        using (StreamWriter writer = new StreamWriter(raw))
        {
            for (int i = 0; i < 100; i++)
            {
                writer.WriteLine((10.0 + i * 0.01).ToString("0.00", CultureInfo.InvariantCulture) + " " + (1000 + i * 37));
            }
        }
        System.Collections.Generic.List<XrdScan> scans = XrdIO.ReadScans(raw);
        assert(scans.Count == 1 && scans[0].X.Length == 100 &&
               Math.Abs(scans[0].X[0] - 10.0) < 1e-12 &&
               Math.Abs(scans[0].X[scans[0].X.Length - 1] - 10.99) < 1e-12,
            "Text .raw is not misclassified as Rigaku binary");

        string bad = Path.Combine(dir, "bad.xy");
        File.WriteAllText(bad, "10 1\ngarbage\n11 2\n12\n13 4\n");
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(bad); }),
            "Headerless text rejects malformed data rows");
        string badRaw = Path.Combine(dir, "bad_text.raw");
        File.Copy(bad, badRaw);
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(badRaw); }),
            "Malformed text .raw fails cleanly instead of falling into binary layouts");

        string header = Path.Combine(dir, "header.xy");
        File.WriteAllText(header, "Angle Intensity\n10 1\n11 2\n12 3\n");
        System.Collections.Generic.List<XrdScan> headerScans = XrdIO.ReadScans(header);
        assert(headerScans.Count == 1 && headerScans[0].X.Length == 3,
            "Headerless text still accepts a single non-numeric header line");

        string ras = Path.Combine(dir, "multi_header.ras");
        File.WriteAllText(ras, "*RAS header\n*instrument line\n*third line\n10 1\n11 2\n12 3\n");
        System.Collections.Generic.List<XrdScan> rasScans = XrdIO.ReadScans(ras);
        assert(rasScans.Count == 1 && rasScans[0].X.Length == 3,
            "Text reader preserves multi-line RAS header compatibility");

        string xrdml = Path.Combine(dir, "descending.xrdml");
        File.WriteAllText(xrdml,
            "<xrdml><xrdMeasurement><scan><dataPoints>" +
            "<intensities>1 2 3</intensities>" +
            "<positions axis=\"2theta\"><listPositions>12 11 10</listPositions></positions>" +
            "</dataPoints></scan></xrdMeasurement></xrdml>");
        System.Collections.Generic.List<XrdScan> xrdmlScans = XrdIO.ReadScans(xrdml);
        assert(xrdmlScans.Count == 1 && Math.Abs(xrdmlScans[0].X[0] - 10.0) < 1e-12 &&
               Math.Abs(xrdmlScans[0].Y[0] - 3.0) < 1e-12,
            "XRDML scans are normalized to ascending X order");

        string utf16 = Path.Combine(dir, "utf16.xy");
        File.WriteAllText(utf16, "10 1\n11 2\n12 3\n", Encoding.Unicode);
        System.Collections.Generic.List<XrdScan> utf16Scans = XrdIO.ReadScans(utf16);
        assert(utf16Scans.Count == 1 && utf16Scans[0].X.Length == 3,
            "UTF-16 BOM text exports are decoded correctly");
    }

    private static void TestDoubleRoundTrip(Action<bool, string> assert)
    {
        double value = BitConverter.Int64BitsToDouble(unchecked((long)0xA1970FB72A8DD468));
        double parsed = double.Parse(Json.Number(value), NumberStyles.Float, CultureInfo.InvariantCulture);
        assert(BitConverter.DoubleToInt64Bits(value) == BitConverter.DoubleToInt64Bits(parsed),
            "JSON double formatting preserves all bits on .NET Framework");

        string csv = Path.Combine(Path.GetTempPath(), "xplore_double_roundtrip_" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            XrdIO.WriteTwoColumnCsv(csv, new double[] { 10, 11, 12 }, new double[] { value, 2, 3 });
            double csvValue = XrdIO.ReadScans(csv)[0].Y[0];
            assert(BitConverter.DoubleToInt64Bits(value) == BitConverter.DoubleToInt64Bits(csvValue),
                "CSV double formatting preserves all bits on .NET Framework");
        }
        finally
        {
            try { File.Delete(csv); } catch { }
        }
    }

    private static void TestProjectSerialization(string dir, Action<bool, string> assert)
    {
        string data = Path.Combine(dir, "sample.xy");
        File.WriteAllText(data, "10 1\n11 2\n12 3\n");
        XrdSettings settings = new XrdSettings();
        settings.Method = "AsLS";
        settings.RecentFiles.Add(data);
        string project = Path.Combine(dir, "sample.xplore.json");
        XrdProject.Save(project, data, settings);
        string json = File.ReadAllText(project);
        assert(json.IndexOf("\"method\"", StringComparison.Ordinal) >= 0 &&
               json.IndexOf("AsLS", StringComparison.Ordinal) >= 0 &&
               json.IndexOf("recentFiles", StringComparison.OrdinalIgnoreCase) < 0,
            "Project files exclude application-level recent-file state");
        assert(json.IndexOf("\"dataFile\": \"sample.xy\"", StringComparison.Ordinal) >= 0 &&
               XrdProject.LoadProject(project).DataFilePath == Path.GetFullPath(data),
            "Project files store co-located data paths relative to the project");
    }

    private static void TestCifValidation(string dir, Action<bool, string> assert)
    {
        string partial = Path.Combine(dir, "partial_aniso.cif");
        File.WriteAllText(partial,
            "data_partial\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 1\nloop_\n_atom_site_label\n_atom_site_type_symbol\n" +
            "_atom_site_fract_x\n_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0 0 0\n" +
            "loop_\n_atom_site_aniso_label\n_atom_site_aniso_U_11\nC1 0.01\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(partial); }),
            "CIF rejects incomplete anisotropic ADP data");

        string invalidCell = Path.Combine(dir, "invalid_cell.cif");
        File.WriteAllText(invalidCell,
            "data_bad\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 120\n_cell_angle_beta 120\n_cell_angle_gamma 120\n" +
            "_space_group_IT_number 1\nloop_\n_atom_site_label\n_atom_site_type_symbol\n" +
            "_atom_site_fract_x\n_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0 0 0\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(invalidCell); }),
            "CIF rejects geometrically impossible unit cells");
    }

    private static void TestNewValidationFixes(string root, string dir, Action<bool, string> assert)
    {
        string cell = "_cell_length_a 5\n_cell_length_b 6\n_cell_length_c 7\n" +
                      "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n";
        string atom = "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
                      "_atom_site_fract_y\n_atom_site_fract_z\nSi Si 0.1 0.2 0.3\n";

        string nonStandard = Path.Combine(dir, "nonstandard.cif");
        File.WriteAllText(nonStandard,
            "data_test\n" + cell + "_space_group_name_h-m_alt 'P 1 1 2'\n" + atom);
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(nonStandard); }),
            "CIF rejects non-standard H-M setting without explicit symmetry operations");

        string standard = Path.Combine(dir, "standard.cif");
        File.WriteAllText(standard,
            "data_test\n" + cell + "_space_group_name_h-m_alt 'P 1 2 1'\n" + atom);
        CrystalPhase standardPhase = CifReader.Load(standard);
        assert(standardPhase.SymmetryOps.Length == 2 && standardPhase.Atoms.Count == 2,
            "CIF accepts standard-setting H-M symbol without explicit operations");

        string partial = Path.Combine(dir, "partial225.cif");
        File.WriteAllText(partial,
            "data_test\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_symmetry_int_tables_number 225\nloop_\n_space_group_symop_operation_xyz\nx,y,z\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nCu Cu 0 0 0\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(partial); }),
            "CIF rejects explicit symmetry operations inconsistent with the declared space group");

        string generatorOnly = Path.Combine(dir, "generator_only.cif");
        File.WriteAllText(generatorOnly,
            "data_test\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 3\nloop_\n_space_group_symop_operation_xyz\n-x,-y,z\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nSi Si 0.1 0.2 0.3\n");
        CrystalPhase generatorPhase = CifReader.Load(generatorOnly);
        assert(generatorPhase.SymmetryOps.Length == 2 && generatorPhase.Atoms.Count == 2,
            "CIF explicit symmetry operations are closed and validated");

        string badAtom = Path.Combine(dir, "bad_atom.cif");
        File.WriteAllText(badAtom,
            "data_test\n_cell_length_a 5\n_cell_length_b 6\n_cell_length_c 7\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_name_h-m_alt 'P 1'\nloop_\n_atom_site_label\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nSi 0.1 0.2 0.3\nO bad 0.5 0.5\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(badAtom); }),
            "CIF rejects malformed atomic coordinate rows instead of dropping atoms");

        string noAngles = Path.Combine(dir, "no_angles.cif");
        File.WriteAllText(noAngles,
            "data_test\n_cell_length_a 5\n_cell_length_b 6\n_cell_length_c 7\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_space_group_name_h-m_alt 'P 1'\n" + atom);
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(noAngles); }),
            "CIF rejects a missing unit-cell angle instead of assuming 90 degrees");

        string trigonalRhombohedral = Path.Combine(dir, "p3_rhombohedral.cif");
        File.WriteAllText(trigonalRhombohedral,
            "data_p3r\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 80\n_cell_angle_beta 80\n_cell_angle_gamma 80\n" +
            "_space_group_IT_number 143\n_symmetry_space_group_name_H-M 'P 3'\n" + atom);
        CrystalPhase p3Phase = CifReader.Load(trigonalRhombohedral);
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        RefineOptions p3Options = new RefineOptions();
        p3Options.MaxIterations = 0;
        p3Options.RangeMin = 20;
        p3Options.RangeMax = 60;
        RefineResult p3Result = XrdRefiner.Refine(p3Phase, scans[0].X, scans[0].Y, p3Options);
        assert(p3Result.RhombohedralAxes && Math.Abs(p3Result.A - 5) < 1e-9 &&
               Math.Abs(p3Result.Alpha - 80) < 1e-9,
            "Trigonal P groups keep a rhombohedral cell in the primitive rhombohedral setting");

        string data = Path.Combine(dir, "guard_data.xy");
        File.WriteAllText(data, "10 1\n11 2\n12 3\n");
        string same = Path.Combine(dir, "guard_data.xy.xplore.json");
        File.WriteAllText(same, "10 1\n11 2\n12 3\n");
        assert(Throws<InvalidOperationException>(delegate { XrdProject.Save(same, same, new XrdSettings()); }) &&
               File.ReadAllText(same).StartsWith("10 1", StringComparison.Ordinal),
            "Project save refuses to overwrite the source XRD data file");
        assert(Throws<InvalidOperationException>(delegate
        {
            XrdProject.Save(Path.Combine(dir, "project.json"), data, new XrdSettings());
        }), "Project save requires a .xplore.json file name");
    }

    private static void TestBrmlFallbackRootEntry(string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "root_entry.brml");
        using (FileStream stream = File.Create(path))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        using (StreamWriter writer = new StreamWriter(archive.CreateEntry("ExperimentRawData0.xml").Open()))
        {
            writer.Write("<RawData/>");
        }
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(path); }),
            "BRML fallback handles root-level RawData entries safely");
    }

    private static void TestRefinementFixes(string root, string dir, Action<bool, string> assert)
    {
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        CrystalPhase calcite = CifReader.Load(Path.Combine(root, "examples", "cif", "calcite.cif"));

        string resolution = Path.Combine(dir, "resolution_no_eta.txt");
        File.WriteAllText(resolution, "10,0.1\n50,0.2\n90,0.15\n");
        InstrumentResolution parsedResolution = InstrumentResolution.Parse(File.ReadAllText(resolution), resolution);
        double parsedFwhm, parsedEta;
        bool parsedProfile = parsedResolution.TryGetProfile(30.0, out parsedFwhm, out parsedEta);
        assert(parsedProfile && (double.IsNaN(parsedEta) || parsedEta < 0.0),
            "Resolution table without eta reports mixing as unresolved");
        RefineResult first = Refine(calcite, scans[0], MakeFastOptions(), resolution, 0.03, 0.02);
        RefineResult second = Refine(calcite, scans[0], MakeFastOptions(), resolution, 0.3, 0.2);
        assert(MaxDifference(first.Calculated, second.Calculated) > 1e-8,
            "Resolution table without eta responds to ProfileX/ProfileY");

        string zeroMixing = Path.Combine(dir, "resolution_zero_mixing.txt");
        File.WriteAllText(zeroMixing, "U = 0.01\nV = -0.005\nW = 0.01\nX = 0\nY = 0\n");
        bool zeroMixingAccepted = false;
        try
        {
            Refine(calcite, scans[0], MakeFastOptions(), zeroMixing, 0.03, 0.02);
            zeroMixingAccepted = true;
        }
        catch { }
        assert(zeroMixingAccepted, "Fixed Caglioti resolution accepts X=0/Y=0");

        RefineOptions cubicOptions = MakeFastOptions();
        cubicOptions.RefineCell = true;
        cubicOptions.CrystalSystemMode = 6;
        cubicOptions.MaxIterations = 3;
        RefineResult cubic = XrdRefiner.Refine(calcite, scans[0].X, scans[0].Y, cubicOptions);
        assert(Math.Abs(cubic.A - cubic.B) < 1e-9 && Math.Abs(cubic.A - cubic.C) < 1e-9,
            "Cubic refinement keeps A=B=C");

        RefineOptions cubicInitialOptions = MakeFastOptions();
        cubicInitialOptions.RefineCell = true;
        cubicInitialOptions.CrystalSystemMode = 6;
        cubicInitialOptions.MaxIterations = 0;
        RefineResult cubicInitial = XrdRefiner.Refine(calcite, scans[0].X, scans[0].Y, cubicInitialOptions);
        assert(Math.Abs(cubicInitial.A - cubicInitial.C) < 1e-9,
            "Cubic refinement initializes a consistent A=B=C cell");

        RefineOptions cellOptions = MakeFastOptions();
        cellOptions.RefineCell = true;
        cellOptions.MaxIterations = 1;
        RefineResult cellResult = XrdRefiner.Refine(calcite, scans[0].X, scans[0].Y, cellOptions);
        double[] reciprocal = CrystalPhaseExtensions.ReciprocalMetric(
            cellResult.A, cellResult.B, cellResult.C, cellResult.Alpha, cellResult.Beta, cellResult.Gamma);
        bool peaksMatchFinalCell = true;
        for (int i = 0; i < cellResult.Peaks.Count; i++)
        {
            RefinePeak peak = cellResult.Peaks[i];
            double q = peak.H * peak.H * reciprocal[0] + peak.K * peak.K * reciprocal[1] +
                       peak.L * peak.L * reciprocal[2] + 2.0 * peak.H * peak.K * reciprocal[3] +
                       2.0 * peak.H * peak.L * reciprocal[4] + 2.0 * peak.K * peak.L * reciprocal[5];
            double d = 1.0 / Math.Sqrt(q);
            if (Math.Abs(d - peak.D) > 1e-5) peaksMatchFinalCell = false;
        }
        assert(cellResult.Peaks.Count > 0 && peaksMatchFinalCell, "Peak table matches the final refined unit cell");

        string originalQuartz = File.ReadAllText(Path.Combine(root, "examples", "cif", "quartz.cif"));
        string quartzText = originalQuartz
            .Replace("Si 0.46970 0.00000 0.00000 1.0 0.0068", "Si 0.46970 0.00000 0.00000 0.0 0.0068");
        assert(quartzText != originalQuartz, "Zero-occupancy CIF fixture updates the silicon site");
        string zeroOccupancy = Path.Combine(dir, "zero_occupancy.cif");
        File.WriteAllText(zeroOccupancy, quartzText);
        CrystalPhase zeroPhase = CifReader.Load(zeroOccupancy);
        assert(zeroPhase.Sites.Count > 0 && zeroPhase.Sites[0].Occupancy == 0.0,
            "Zero-occupancy CIF fixture loads a zero-occupancy site");
        var quartzScans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "amethyst_quartz.xy"));
        bool zeroOccupancyAccepted = false;
        try
        {
            XrdRefiner.Refine(zeroPhase, quartzScans[0].X, quartzScans[0].Y, MakeFastOptions());
            zeroOccupancyAccepted = true;
        }
        catch { }
        assert(zeroOccupancyAccepted, "Rietveld refinement accepts zero-occupancy sites");

        double[] extremeX = new double[32];
        double[] extremeY = new double[32];
        for (int i = 0; i < extremeX.Length; i++)
        {
            extremeX[i] = 20.0 + i * 1.0;
            extremeY[i] = 1e151;
        }
        RefineOptions extremeOptions = MakeFastOptions();
        extremeOptions.RangeMin = 20.0;
        extremeOptions.RangeMax = 51.0;
        extremeOptions.PoissonWeights = false;
        assert(Throws<ArgumentOutOfRangeException>(delegate
        {
            XrdRefiner.Refine(calcite, extremeX, extremeY, extremeOptions);
        }), "Refinement rejects observed magnitudes that overflow fit statistics");

        using (CancellationTokenSource cts = new CancellationTokenSource())
        {
            cts.Cancel();
            RefineOptions cancelledOptions = MakeFastOptions();
            cancelledOptions.RefineScale = true;
            cancelledOptions.MaxIterations = 0;
            assert(Throws<OperationCanceledException>(delegate
            {
                XrdRefiner.Refine(calcite, scans[0].X, scans[0].Y, cancelledOptions, cts.Token);
            }), "Rietveld refinement honors pre-cancelled tokens");
        }
    }

    private static RefineResult Refine(CrystalPhase phase, XrdScan scan, RefineOptions options,
        string instrumentFile, double profileX, double profileY)
    {
        options.InstrumentFile = instrumentFile;
        options.RefineProfile = true;
        options.ProfileX = profileX;
        options.ProfileY = profileY;
        return XrdRefiner.Refine(phase, scan.X, scan.Y, options);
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

    private static void TestSymmetryAndDspacing(Action<bool, string> assert)
    {
        bool allSpaceGroups = true;
        for (int i = 1; i <= 230; i++)
        {
            try { SpaceGroups.FromNumber(i); }
            catch { allSpaceGroups = false; }
        }
        assert(allSpaceGroups, "All 230 built-in space groups still generate");
        assert(ThrowsAny<FormatException, InvalidOperationException>(delegate { SpaceGroups.ParseXyz("x+y,y,z"); }),
            "Symmetry parser rejects infinite-order shear operations");
        assert(Math.Abs(XrdDspacing.TwoThetaToD(180.0, 1.5406) - 0.7703) < 1e-12,
            "d-spacing accepts the 180 degree backscattering limit");
        assert(XrdDspacing.TwoThetaToD(1e-320, 1.5406) == 0.0,
            "d-spacing returns a safe sentinel for non-finite results");

        double fp, fpp;
        assert(ThrowsAny<ArgumentException, InvalidOperationException>(delegate
        {
            AnomalousFactors.Get(26, double.Epsilon, out fp, out fpp);
        }), "Anomalous dispersion rejects unsupported extreme energies");
    }

    private static void TestKa2Metadata(Action<bool, string> assert)
    {
        XrdScan scan = new XrdScan();
        scan.Metadata["kalpha1_angstrom"] = "1.54056";
        scan.Metadata["kalpha2_angstrom"] = "1.54439";
        scan.Metadata["kalpha2_kalpha1_ratio"] = "0.5";
        double lambda1, lambda2, ratio;
        assert(XrdKa2Strip.TryReadMetadata(scan, out lambda1, out lambda2, out ratio) &&
               Math.Abs(lambda1 - 1.54056) < 1e-12 && Math.Abs(lambda2 - 1.54439) < 1e-12 &&
               Math.Abs(ratio - 0.5) < 1e-12,
            "Ka2 metadata parser accepts valid wavelength and ratio values");

        scan.Metadata["kalpha2_kalpha1_ratio"] = "1.5";
        assert(!XrdKa2Strip.TryReadMetadata(scan, out lambda1, out lambda2, out ratio),
            "Ka2 metadata parser rejects unphysical ratios");

        scan.Metadata["kalpha2_kalpha1_ratio"] = "0.5";
        scan.Metadata["kalpha2_angstrom"] = "1.54";
        assert(!XrdKa2Strip.TryReadMetadata(scan, out lambda1, out lambda2, out ratio),
            "Ka2 metadata parser rejects reversed wavelengths");

        scan.Metadata["kalpha2_angstrom"] = "NaN";
        assert(!XrdKa2Strip.TryReadMetadata(scan, out lambda1, out lambda2, out ratio),
            "Ka2 metadata parser rejects non-finite values");
    }

    private static void TestOverlayCleanup(Action<bool, string> assert)
    {
        using (CurvePlotPanel panel = new CurvePlotPanel())
        {
            panel.SetOverlay(new double[] { 10, 11, 12 }, new double[] { 1, 2, 3 }, "reference");
            panel.ClearData();
            System.Reflection.FieldInfo field = typeof(CurvePlotPanel).GetField(
                "_overlayX", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            assert(field != null && field.GetValue(panel) == null, "Clearing plot data also clears the overlay");
        }
        double[] denseX = new double[20000];
        double[] denseY = new double[20000];
        for (int i = 0; i < denseY.Length; i++)
        {
            denseX[i] = 10.0 + i * 0.004;
            denseY[i] = i == 12345 ? 1000000.0 : 0.0;
        }
        System.Drawing.RectangleF plot = new System.Drawing.RectangleF(0, 0, 400, 200);
        System.Drawing.PointF[] decimated = PlotSeriesBuilder.Build(plot, denseX, denseY, denseX[0],
            denseX[denseX.Length - 1] - denseX[0], 0.0, 2000000.0, 0, denseY.Length - 1);
        bool peakKept = false;
        for (int i = 0; i < decimated.Length; i++)
        {
            if (Math.Abs(decimated[i].Y - 100.0) < 0.01) peakKept = true;
        }
        assert(decimated.Length < 4000 && peakKept,
            "Dense plot series are decimated per pixel column while preserving peaks");
    }

    private static void TestBatchCancellation(string dir, Action<bool, string> assert)
    {
        string input = Path.Combine(dir, "batch_input");
        string output = Path.Combine(dir, "batch_output");
        Directory.CreateDirectory(input);
        for (int i = 0; i < 3; i++)
        {
            File.WriteAllText(Path.Combine(input, "sample" + i + ".xy"), "10 1\n11 2\n12 3\n");
        }
        using (CancellationTokenSource cts = new CancellationTokenSource())
        {
            cts.Cancel();
            assert(Throws<OperationCanceledException>(delegate
            {
                XrdIO.ConvertDirectory(input, output, false, false, null, false, cts.Token);
            }), "Batch conversion honors cancellation");
        }
    }

    private static void TestBatchPairCleanup(string dir, Action<bool, string> assert)
    {
        string input = Path.Combine(dir, "pair_input");
        string output = Path.Combine(dir, "pair_output");
        Directory.CreateDirectory(input);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(input, "sample.raw"), "10 1\n11 2\n12 3\n");
        File.WriteAllText(Path.Combine(output, "sample.csv"), "old csv");
        File.WriteAllText(Path.Combine(output, "sample.metadata.json"), "old json");
        XrdIO.ConvertDirectory(input, output, false, true, null, true);
        string[] staging = Array.FindAll(Directory.GetFiles(output),
            delegate(string path) { return Path.GetFileName(path).StartsWith("."); });
        assert(File.ReadAllText(Path.Combine(output, "sample.csv")).IndexOf("2theta_deg", StringComparison.Ordinal) >= 0 &&
               File.ReadAllText(Path.Combine(output, "sample.metadata.json")).IndexOf("source_file", StringComparison.Ordinal) >= 0 &&
               staging.Length == 0,
            "Batch pair commit updates both outputs without leaving staging files");
    }

    private static double MaxDifference(double[] a, double[] b)
    {
        double max = 0.0;
        for (int i = 0; i < a.Length; i++) max = Math.Max(max, Math.Abs(a[i] - b[i]));
        return max;
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }

    private static bool ThrowsAny<T1, T2>(Action action)
        where T1 : Exception
        where T2 : Exception
    {
        try { action(); return false; }
        catch (T1) { return true; }
        catch (T2) { return true; }
    }
}
