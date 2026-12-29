using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using Xplore;

internal static class AuditRegressionTests
{
    public static void Run(string root, Action<bool, string> assert)
    {
        string dir = Path.Combine(Path.GetTempPath(), "xplore_audit_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            TestKa2Direction(assert);
            TestRaw2Blocks(dir, assert);
            TestHmSettings(dir, assert);
            TestRhombohedralExplicitOps(dir, root, assert);
            TestResolutionParser(assert);
            TestWhittakerPolynomial(assert);
            TestCrystalliteStrain(assert);
            TestCifEdgeCases(dir, assert);
            TestBrmlMissingMember(dir, assert);
            TestXrdmlOmegaAxis(dir, assert);
            TestRaw4ScanType(dir, assert);
            TestRefineRobustness(root, dir, assert);
            TestBatchCollision(dir, assert);
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    private static void TestKa2Direction(Action<bool, string> assert)
    {
        double lam1 = 1.54056;
        double lam2 = 1.54439;
        double ratio = 0.5;
        int n = 4001;
        double[] x = new double[n];
        double[] y = new double[n];
        double c1 = 30.0;
        double c2 = 2.0 * Math.Asin(Math.Sin(c1 * Math.PI / 360.0) * lam2 / lam1) * 180.0 / Math.PI;
        for (int i = 0; i < n; i++)
        {
            x[i] = 29.5 + i * 0.00025;
            double d1 = (x[i] - c1) / 0.02;
            double d2 = (x[i] - c2) / 0.02;
            y[i] = 100.0 * Math.Exp(-0.5 * d1 * d1) + 50.0 * Math.Exp(-0.5 * d2 * d2);
        }
        double[] ox, oy;
        XrdKa2Strip.Strip(x, y, lam1, lam2, ratio, out ox, out oy);
        int i1 = (int)Math.Round((c1 - 29.5) / 0.00025);
        int i2 = (int)Math.Round((c2 - 29.5) / 0.00025);
        double truthAtC1 = 100.0;
        assert(Math.Abs(oy[i1] - truthAtC1) < 1.0 && Math.Abs(oy[i2]) < 2.0,
            "Ka2 strip removes the higher-angle Ka2 peak and preserves the Ka1 peak");
        double err = 0.0;
        for (int i = 0; i < n; i++)
        {
            double d1 = (x[i] - c1) / 0.02;
            double truth = 100.0 * Math.Exp(-0.5 * d1 * d1);
            err += (oy[i] - truth) * (oy[i] - truth);
        }
        assert(Math.Sqrt(err / n) < 1.0, "Ka2 strip matches a synthetic Ka1-only pattern");
        assert(Throws<ArgumentException>(delegate
        {
            XrdKa2Strip.Strip(x, y, lam1, lam2, 1.5, out ox, out oy);
        }), "Ka2 strip rejects ratios above 1");
    }

    private static void TestRaw2Blocks(string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "two_blocks.raw");
        // 256-byte header + block0 (68-byte header, 3 points) + block1 (84-byte header, 2 points).
        byte[] data = new byte[256 + 68 + 3 * 4 + 84 + 2 * 4];
        Array.Copy(Encoding.ASCII.GetBytes("RAW2"), 0, data, 0, 4);
        Array.Copy(BitConverter.GetBytes(2), 0, data, 4, 4);
        int b0 = 256;
        Array.Copy(BitConverter.GetBytes((ushort)68), 0, data, b0, 2);
        Array.Copy(BitConverter.GetBytes((ushort)3), 0, data, b0 + 2, 2);
        PutFloat(data, b0 + 12, 0.5f);
        PutFloat(data, b0 + 16, 25.0f);
        PutFloat(data, b0 + 68, 100.0f);
        PutFloat(data, b0 + 72, 200.0f);
        PutFloat(data, b0 + 76, 300.0f);
        int b1 = b0 + 68 + 12;
        Array.Copy(BitConverter.GetBytes((ushort)84), 0, data, b1, 2);
        Array.Copy(BitConverter.GetBytes((ushort)2), 0, data, b1 + 2, 2);
        PutFloat(data, b1 + 12, -0.25f);
        PutFloat(data, b1 + 16, 60.0f);
        PutFloat(data, b1 + 84, 400.0f);
        PutFloat(data, b1 + 88, 500.0f);
        File.WriteAllBytes(path, data);
        List<XrdScan> scans = XrdIO.ReadScans(path);
        assert(scans.Count == 2 && scans[0].X.Length == 3 && scans[1].X.Length == 2,
            "RAW2 parser reads each block as its own scan");
        assert(Math.Abs(scans[0].X[0] - 25.0) < 1e-6 && Math.Abs(scans[0].Y[2] - 300.0) < 1e-6 &&
               Math.Abs(scans[0].Metadata["step_deg"].Length) > 0 && scans[0].Y[0] == 100.0,
            "RAW2 parser reads the first block header and data with the block header length");
        assert(Math.Abs(scans[1].X[0] - 59.75) < 1e-6 && Math.Abs(scans[1].X[1] - 60.0) < 1e-6 &&
               Math.Abs(scans[1].Y[0] - 500.0) < 1e-6 && Math.Abs(scans[1].Y[1] - 400.0) < 1e-6,
            "RAW2 parser reads a second variable-length block and accepts negative steps");
    }

    private static void TestHmSettings(string dir, Action<bool, string> assert)
    {
        string atom = "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
                      "_atom_site_fract_y\n_atom_site_fract_z\nSi Si 0.1 0.2 0.3\n";
        string monoclinic = Path.Combine(dir, "p21c_c.cif");
        File.WriteAllText(monoclinic,
            "data_m\n_cell_length_a 5\n_cell_length_b 6\n_cell_length_c 7\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 14\n_space_group_name_H-M_alt 'P 21/c:c'\n" + atom);
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(monoclinic); }),
            "CIF rejects a non-standard H-M axis suffix without explicit operations");

        string cubic = Path.Combine(dir, "fd3m_origin.cif");
        File.WriteAllText(cubic,
            "data_c\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n" +
            "_space_group_IT_number 227\n_space_group_name_H-M_alt 'Fd-3m:1'\n" + atom);
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(cubic); }),
            "CIF rejects an origin-choice H-M suffix without explicit operations");
    }

    private static void TestRhombohedralExplicitOps(string dir, string root, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "r3_rhombohedral_explicit.cif");
        File.WriteAllText(path,
            "data_r3r\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 75\n_cell_angle_beta 75\n_cell_angle_gamma 75\n" +
            "_space_group_IT_number 148\n_symmetry_space_group_name_H-M 'R -3'\n" +
            "_chemical_formula_sum 'C'\n" +
            "loop_\n_symmetry_equiv_pos_as_xyz\n'x, y, z'\n'z, x, y'\n'y, z, x'\n" +
            "'-x, -y, -z'\n'-z, -x, -y'\n'-y, -z, -x'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0.1 0.1 0.1\n");
        CrystalPhase phase = CifReader.Load(path);
        assert(phase.SymmetryOps.Length == 6 && phase.Atoms.Count == 2,
            "CIF accepts rhombohedral explicit symmetry operations for an R space group");
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        RefineOptions options = new RefineOptions();
        options.MaxIterations = 0;
        options.RangeMin = 20.0;
        options.RangeMax = 60.0;
        RefineResult result = XrdRefiner.Refine(phase, scans[0].X, scans[0].Y, options);
        assert(result.RhombohedralAxes && Math.Abs(result.A - 5.0) < 1e-6,
            "Rhombohedral explicit-operations CIF refines in the primitive rhombohedral setting");
    }

    private static void TestResolutionParser(Action<bool, string> assert)
    {
        InstrumentResolution withHeader = InstrumentResolution.Parse("x,FWHM\n10,0.1\n50,0.2\n90,0.15\n", "hdr.txt");
        double fwhm, eta;
        assert(withHeader.TwoTheta.Length == 3 && withHeader.TryGetProfile(50.0, out fwhm, out eta) &&
               Math.Abs(fwhm - 0.2) < 1e-9 && eta < 0.0,
            "Resolution parser ignores an x/FWHM header line");
        InstrumentResolution withEta = InstrumentResolution.Parse("x y fwhm\n10 0.1 0.3\n50 0.2 0.4\n", "hdr2.txt");
        assert(withEta.TwoTheta.Length == 2 && withEta.Eta.Length == 2 &&
               withEta.TryGetProfile(10.0, out fwhm, out eta) && Math.Abs(eta - 0.3) < 1e-9,
            "Resolution parser ignores a header and keeps the eta column");
        InstrumentResolution single = InstrumentResolution.Parse("30 0.1\n", "single.txt");
        assert(single.TwoTheta.Length == 1 && single.TryGetProfile(60.0, out fwhm, out eta) &&
               Math.Abs(fwhm - 0.1) < 1e-9,
            "Resolution parser accepts a single-row profile table");
        assert(Throws<InvalidOperationException>(delegate
        {
            InstrumentResolution.Parse("2theta FWHM eta\n10 0.1 0.3\n50 0.2\n", "mixed.txt");
        }), "Resolution parser rejects table rows with inconsistent column counts");
        assert(Throws<InvalidOperationException>(delegate
        {
            InstrumentResolution.Parse("U = abc\n", "badkw.txt");
        }), "Resolution parser rejects a table with no usable parameters");
    }

    private static void TestWhittakerPolynomial(Action<bool, string> assert)
    {
        int n = 20;
        double[] y = new double[n];
        for (int i = 0; i < n; i++)
        {
            double t = i / 10.0;
            y[i] = t * t * t - 2.0 * t * t + t + 5.0;
        }
        BaselineOptions options = new BaselineOptions();
        options.Method = "ARPLS";
        options.Lambda = 100.0;
        options.DiffOrder = 3;
        options.Smooth = false;
        options.MaxIter = 100;
        BaselineResult result = XrdBaseline.Process(y, options);
        double maxCorrected = 0.0;
        for (int i = 0; i < n; i++) maxCorrected = Math.Max(maxCorrected, Math.Abs(result.Corrected[i]));
        assert(maxCorrected > 1e-3,
            "ARPLS does not treat a degree-d polynomial as an exact penalty null mode");
    }

    private static void TestCrystalliteStrain(Action<bool, string> assert)
    {
        double lambda = 1.5406;
        double k = 0.9;
        double dAngstrom = 500.0; // 50 nm crystallite
        double strain = 0.001;
        RefineResult result = new RefineResult();
        result.Wavelength = lambda;
        double[] angles = new double[] { 20.0, 40.0, 60.0, 80.0 };
        for (int i = 0; i < angles.Length; i++)
        {
            double theta = angles[i] * Math.PI / 360.0;
            double betaCorr = (k * lambda / dAngstrom + 4.0 * strain * Math.Sin(theta)) / Math.Cos(theta);
            RefinePeak peak = new RefinePeak();
            peak.TwoTheta = angles[i];
            peak.Fwhm = betaCorr * 180.0 / Math.PI;
            peak.D = lambda / (2.0 * Math.Sin(theta));
            result.Peaks.Add(peak);
        }
        string report = XrdCrystallite.BuildReport(result, 0.0, k);
        assert(report.IndexOf("microstrain epsilon = 0.001000", StringComparison.Ordinal) >= 0 &&
               report.IndexOf("D (W-H)   = 50.0 nm", StringComparison.Ordinal) >= 0,
            "Williamson-Hall reports the fitted slope as microstrain");
    }

    private static void TestCifEdgeCases(string dir, Action<bool, string> assert)
    {
        string baseCell = "_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
                          "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n";
        string marker = Path.Combine(dir, "marker_type.cif");
        File.WriteAllText(marker, "data_mk\n" + baseCell +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\n_atom_site_b_iso_or_equiv\n" +
            "C1 . 0.1 0.2 0.3 .\n");
        CrystalPhase markerPhase = CifReader.Load(marker);
        assert(markerPhase.Sites[0].Element == "C" && Math.Abs(markerPhase.Sites[0].Biso - 0.5) < 1e-12,
            "CIF missing type_symbol marker falls back to the atom label");

        string uFallback = Path.Combine(dir, "u_fallback.cif");
        File.WriteAllText(uFallback, "data_uf\n" + baseCell +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\n_atom_site_b_iso_or_equiv\n_atom_site_u_iso_or_equiv\n" +
            "C1 C 0.1 0.2 0.3 ? 0.02\n");
        CrystalPhase uPhase = CifReader.Load(uFallback);
        assert(Math.Abs(uPhase.Sites[0].Biso - 0.02 * 8.0 * Math.PI * Math.PI) < 1e-9,
            "CIF uses Uiso when the Biso column is a missing-value marker");

        string badB = Path.Combine(dir, "bad_biso.cif");
        File.WriteAllText(badB, "data_bb\n" + baseCell +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\n_atom_site_b_iso_or_equiv\n" +
            "C1 C 0.1 0.2 0.3 abc\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(badB); }),
            "CIF rejects a non-numeric isotropic Biso value");

        string badNumber = Path.Combine(dir, "bad_number.cif");
        File.WriteAllText(badNumber, "data_bn\n" + baseCell +
            "_space_group_IT_number 231\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0.1 0.2 0.3\n");
        assert(Throws<InvalidOperationException>(delegate { CifReader.Load(badNumber); }),
            "CIF rejects an out-of-range space group number instead of retaining it");
    }

    private static void TestBrmlMissingMember(string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "missing_member.brml");
        using (FileStream stream = File.Create(path))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            using (StreamWriter writer = new StreamWriter(archive.CreateEntry("Experiment0/DataContainer.xml").Open()))
            {
                writer.Write("<DataContainer><RawDataReferenceList>" +
                             "<RawDataReference>Experiment0/RawData0.xml</RawDataReference>" +
                             "</RawDataReferenceList></DataContainer>");
            }
            using (StreamWriter writer = new StreamWriter(archive.CreateEntry("Experiment0/RawData1.xml").Open()))
            {
                writer.Write("<RawData/>");
            }
        }
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(path); }),
            "BRML manifest with a missing referenced member is rejected instead of falling back");
    }

    private static void TestXrdmlOmegaAxis(string dir, Action<bool, string> assert)
    {
        string path = Path.Combine(dir, "omega_scan.xrdml");
        File.WriteAllText(path,
            "<?xml version=\"1.0\"?><xrdMeasurements><xrdMeasurement>" +
            "<scan scanAxis=\"Omega\"><dataPoints>" +
            "<positions axis=\"Omega\"><listPositions>10 11 12</listPositions></positions>" +
            "<intensities>1 2 3</intensities></dataPoints></scan>" +
            "</xrdMeasurement></xrdMeasurements>");
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(path); }),
            "XRDML fallback does not treat a named Omega axis as 2Theta");
    }

    private static void TestRaw4ScanType(string dir, Action<bool, string> assert)
    {
        string omega = Path.Combine(dir, "omega.raw");
        File.WriteAllBytes(omega, BuildRaw4Range("Omega scan"));
        assert(Throws<InvalidOperationException>(delegate { XrdIO.ReadScans(omega); }),
            "RAW4 rejects an unsupported non-2Theta scan type");
        string coupled = Path.Combine(dir, "coupled.raw");
        File.WriteAllBytes(coupled, BuildRaw4Range("Locked Coupled"));
        List<XrdScan> scans = XrdIO.ReadScans(coupled);
        assert(scans.Count == 1 && scans[0].X.Length == 3 && Math.Abs(scans[0].X[0] - 10.0) < 1e-9 &&
               scans[0].Y[2] == 7.0,
            "RAW4 still imports a valid Locked Coupled 2Theta scan");
    }

    private static byte[] BuildRaw4Range(string mode)
    {
        int range = 61;
        byte[] data = new byte[range + 160 + 3 * 4];
        Array.Copy(Encoding.ASCII.GetBytes("RAW4.00"), 0, data, 0, 7);
        Array.Copy(BitConverter.GetBytes((uint)0), 0, data, range, 4);
        byte[] modeBytes = Encoding.ASCII.GetBytes(mode);
        Array.Copy(modeBytes, 0, data, range + 32, Math.Min(modeBytes.Length, 24));
        Array.Copy(BitConverter.GetBytes(10.0), 0, data, range + 72, 8);
        Array.Copy(BitConverter.GetBytes(0.1), 0, data, range + 80, 8);
        Array.Copy(BitConverter.GetBytes((uint)3), 0, data, range + 88, 4);
        Array.Copy(BitConverter.GetBytes((uint)4), 0, data, range + 136, 4);
        Array.Copy(BitConverter.GetBytes((uint)0), 0, data, range + 140, 4);
        PutFloat(data, range + 160, 5.0f);
        PutFloat(data, range + 164, 6.0f);
        PutFloat(data, range + 168, 7.0f);
        return data;
    }

    private static void TestRefineRobustness(string root, string dir, Action<bool, string> assert)
    {
        var scans = XrdIO.ReadScans(Path.Combine(root, "examples", "public-xrd", "calcite.xy"));
        string cellCubic = "_cell_length_a 4.5\n_cell_length_b 4.5\n_cell_length_c 4.5\n" +
                           "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 90\n";

        string lmCif = Path.Combine(dir, "lm_boundary.cif");
        File.WriteAllText(lmCif, "data_lm\n" + cellCubic +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0.15 0.2 0.25\n" +
            "loop_\n_atom_site_aniso_label\n_atom_site_aniso_U_11\n_atom_site_aniso_U_22\n" +
            "_atom_site_aniso_U_33\n_atom_site_aniso_U_12\n_atom_site_aniso_U_13\n_atom_site_aniso_U_23\n" +
            "C1 0.01 0.01 0.01 0.009999 0 0\n");
        CrystalPhase lmPhase = CifReader.Load(lmCif);
        RefineOptions lmOptions = new RefineOptions();
        lmOptions.RangeMin = 20.0;
        lmOptions.RangeMax = 60.0;
        lmOptions.RefineCell = false;
        lmOptions.RefineZero = false;
        lmOptions.RefineProfile = false;
        lmOptions.RefineBackground = false;
        lmOptions.RefineScale = true;
        lmOptions.RefineAniso = true;
        lmOptions.MaxIterations = 10;
        RefineResult lmResult = XrdRefiner.Refine(lmPhase, scans[0].X, scans[0].Y, lmOptions);
        assert(lmResult.Iterations > 1 || lmResult.Converged,
            "A single invalid anisotropic perturbation does not abort the whole refinement");

        // Hexagonal P1 metric: a diagonal Uij tensor is genuinely anisotropic
        // and must not be rewritten with an off-diagonal component.
        string hexCell = "_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 8\n" +
                         "_cell_angle_alpha 90\n_cell_angle_beta 90\n_cell_angle_gamma 120\n";
        string adpCif = Path.Combine(dir, "hex_p1_adp.cif");
        File.WriteAllText(adpCif, "data_adp\n" + hexCell +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0.2 0.1 0.3\n" +
            "loop_\n_atom_site_aniso_label\n_atom_site_aniso_U_11\n_atom_site_aniso_U_22\n" +
            "_atom_site_aniso_U_33\n_atom_site_aniso_U_12\n_atom_site_aniso_U_13\n_atom_site_aniso_U_23\n" +
            "C1 0.02 0.02 0.02 0 0 0\n");
        CrystalPhase adpPhase = CifReader.Load(adpCif);
        RefineOptions adpOptions = new RefineOptions();
        adpOptions.MaxIterations = 0;
        adpOptions.RangeMin = 20.0;
        adpOptions.RangeMax = 60.0;
        RefineResult adpResult = XrdRefiner.Refine(adpPhase, scans[0].X, scans[0].Y, adpOptions);
        assert(Math.Abs(adpResult.SiteAniso[0][3]) < 1e-12 &&
               Math.Abs(adpResult.SiteAniso[0][4]) < 1e-12 && Math.Abs(adpResult.SiteAniso[0][5]) < 1e-12,
            "Anisotropic CIF Uij values in a non-orthogonal cell are preserved verbatim");

        string zeroOccCif = Path.Combine(dir, "zero_occ_ref.cif");
        File.WriteAllText(zeroOccCif, "data_zo\n" + hexCell +
            "_space_group_name_H-M 'P 1'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\n_atom_site_occupancy\n" +
            "Si Si 0 0 0 0\nO O 0.3 0.2 0.25 1\n");
        CrystalPhase zeroOccPhase = CifReader.Load(zeroOccCif);
        RefineOptions occOptions = new RefineOptions();
        occOptions.MaxIterations = 0;
        occOptions.RangeMin = 20.0;
        occOptions.RangeMax = 60.0;
        occOptions.RefineCell = false;
        occOptions.RefineZero = false;
        occOptions.RefineProfile = false;
        occOptions.RefineBackground = false;
        occOptions.RefineScale = true;
        occOptions.RefineOccupancy = true;
        RefineResult occResult = XrdRefiner.Refine(zeroOccPhase, scans[0].X, scans[0].Y, occOptions);
        assert(occResult.ReferenceOccupancyFixed && occResult.ReferenceOccupancySite == 1 &&
               occResult.ReferenceOccupancy > 0.5,
            "Scale/occupancy reference site skips a zero-occupancy site");

        string rhomboCif = Path.Combine(dir, "r3_mode.cif");
        File.WriteAllText(rhomboCif,
            "data_r3m\n_cell_length_a 5\n_cell_length_b 5\n_cell_length_c 5\n" +
            "_cell_angle_alpha 80\n_cell_angle_beta 80\n_cell_angle_gamma 80\n" +
            "_space_group_IT_number 148\n_symmetry_space_group_name_H-M 'R -3 :R'\n" +
            "loop_\n_atom_site_label\n_atom_site_type_symbol\n_atom_site_fract_x\n" +
            "_atom_site_fract_y\n_atom_site_fract_z\nC1 C 0.1 0.1 0.1\n");
        CrystalPhase rhomboPhase = CifReader.Load(rhomboCif);
        RefineOptions modeOptions = new RefineOptions();
        modeOptions.MaxIterations = 0;
        modeOptions.RangeMin = 20.0;
        modeOptions.RangeMax = 60.0;
        modeOptions.CrystalSystemMode = 1; // explicit triclinic
        RefineResult modeResult = XrdRefiner.Refine(rhomboPhase, scans[0].X, scans[0].Y, modeOptions);
        assert(!modeResult.RhombohedralAxes,
            "An explicit crystal-system choice is not overridden by rhombohedral auto-detection");

        RefineOptions poOptions = new RefineOptions();
        poOptions.MaxIterations = 0;
        poOptions.RangeMin = 20.0;
        poOptions.RangeMax = 60.0;
        poOptions.PreferredOrientation = true;
        poOptions.PoH = 50000;
        poOptions.PoK = 0;
        poOptions.PoL = 0;
        poOptions.RefinePo = false;
        CrystalPhase calcite = CifReader.Load(Path.Combine(root, "examples", "cif", "calcite.cif"));
        assert(Throws<ArgumentOutOfRangeException>(delegate
        {
            XrdRefiner.Refine(calcite, scans[0].X, scans[0].Y, poOptions);
        }), "Preferred-orientation axis indices are bounded instead of overflowing");
    }

    private static void TestBatchCollision(string dir, Action<bool, string> assert)
    {
        string input = Path.Combine(dir, "collision_input");
        string output = Path.Combine(dir, "collision_output");
        Directory.CreateDirectory(input);
        string multi =
            "<?xml version=\"1.0\"?><xrdMeasurements><xrdMeasurement>" +
            "<scan scanAxis=\"2Theta\"><dataPoints><positions axis=\"2Theta\">" +
            "<listPositions>10 11 12</listPositions></positions><intensities>1 2 3</intensities></dataPoints></scan>" +
            "<scan scanAxis=\"2Theta\"><dataPoints><positions axis=\"2Theta\">" +
            "<listPositions>10 11 12</listPositions></positions><intensities>4 5 6</intensities></dataPoints></scan>" +
            "</xrdMeasurement></xrdMeasurements>";
        string single =
            "<?xml version=\"1.0\"?><xrdMeasurements><xrdMeasurement>" +
            "<scan scanAxis=\"2Theta\"><dataPoints><positions axis=\"2Theta\">" +
            "<listPositions>20 21 22</listPositions></positions><intensities>7 8 9</intensities></dataPoints></scan>" +
            "</xrdMeasurement></xrdMeasurements>";
        File.WriteAllText(Path.Combine(input, "sample.xrdml"), multi);
        File.WriteAllText(Path.Combine(input, "sample_scan1.xrdml"), single);
        XrdConvertSummary summary = XrdIO.ConvertDirectory(input, output, false, false, null, true);
        bool firstKept = File.Exists(Path.Combine(output, "sample_scan1.csv")) &&
                         File.ReadAllText(Path.Combine(output, "sample_scan1.csv")).IndexOf("\n10,1", StringComparison.Ordinal) >= 0;
        bool secondKept = File.Exists(Path.Combine(output, "sample_scan1_xrdml.csv")) &&
                          File.ReadAllText(Path.Combine(output, "sample_scan1_xrdml.csv")).IndexOf("\n20,7", StringComparison.Ordinal) >= 0;
        assert(summary.CsvCount == 3 && firstKept && secondKept,
            "Batch conversion disambiguates output-name collisions instead of overwriting");
    }

    private static void PutFloat(byte[] buffer, int offset, float value)
    {
        Array.Copy(BitConverter.GetBytes(value), 0, buffer, offset, 4);
    }

    private static bool Throws<T>(Action action) where T : Exception
    {
        try { action(); return false; }
        catch (T) { return true; }
    }
}