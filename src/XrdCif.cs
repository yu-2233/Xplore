using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Xplore
{
    internal sealed class CifAtomSite
    {
        public string Label = "";
        public string Element = "";
        public double X;
        public double Y;
        public double Z;
        public double Occupancy = 1.0;
        public double Biso = 0.5;
        public bool HasAniso;
        public double U11;
        public double U22;
        public double U33;
        public double U12;
        public double U13;
        public double U23;
    }

    internal sealed class ExpandedAtom
    {
        public int SiteIndex;
        public string Label = "";
        public string Element = "";
        public double X;
        public double Y;
        public double Z;
        public double Occupancy = 1.0;
        public double Biso = 0.5;
    }

    internal sealed class CrystalPhase
    {
        public string SourceFile = "";
        public string DataName = "";
        public string Formula = "";
        public string MineralName = "";
        public double A = 1.0;
        public double B = 1.0;
        public double C = 1.0;
        public double Alpha = 90.0;
        public double Beta = 90.0;
        public double Gamma = 90.0;
        public int SpaceGroupNumber;
        public string SpaceGroupHm = "";
        public bool UsedFallbackSymmetry;
        public string Warning = "";
        public SymOp[] SymmetryOps = new SymOp[0];
        public List<CifAtomSite> Sites = new List<CifAtomSite>();
        public List<ExpandedAtom> Atoms = new List<ExpandedAtom>();

        public double Volume
        {
            get
            {
                double alpha = Alpha * Math.PI / 180.0;
                double beta = Beta * Math.PI / 180.0;
                double gamma = Gamma * Math.PI / 180.0;
                double ca = Math.Cos(alpha);
                double cb = Math.Cos(beta);
                double cg = Math.Cos(gamma);
                double determinant = 1.0 - ca * ca - cb * cb - cg * cg + 2.0 * ca * cb * cg;
                if (double.IsNaN(determinant) || double.IsInfinity(determinant) || determinant <= 1e-10)
                {
                    throw new InvalidOperationException(L.T("CIF unit cell angles do not form a valid metric tensor."));
                }
                double volume = A * B * C * Math.Sqrt(determinant);
                if (double.IsNaN(volume) || double.IsInfinity(volume) || volume <= 0.0)
                {
                    throw new InvalidOperationException(L.T("CIF unit cell volume must be finite and positive."));
                }
                return volume;
            }
        }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(MineralName)) return MineralName;
                if (!string.IsNullOrEmpty(Formula)) return Formula;
                if (!string.IsNullOrEmpty(DataName)) return DataName;
                if (!string.IsNullOrEmpty(SourceFile)) return Path.GetFileNameWithoutExtension(SourceFile);
                return "CIF";
            }
        }

        public void ExpandAtoms()
        {
            Atoms.Clear();
            SymOp[] ops = SymmetryOps;
            if (ops == null || ops.Length == 0)
            {
                ops = new SymOp[] { SymOp.Identity() };
            }
            for (int s = 0; s < Sites.Count; s++)
            {
                CifAtomSite site = Sites[s];
                List<double[]> positions = new List<double[]>();
                for (int o = 0; o < ops.Length; o++)
                {
                    double x, y, z;
                    ops[o].Apply(site.X, site.Y, site.Z, out x, out y, out z);
                    if (double.IsNaN(x) || double.IsInfinity(x) ||
                        double.IsNaN(y) || double.IsInfinity(y) ||
                        double.IsNaN(z) || double.IsInfinity(z))
                    {
                        throw new InvalidOperationException(L.F("Non-finite coordinate generated for atom {0}.", site.Label));
                    }
                    x = Wrap01(x);
                    y = Wrap01(y);
                    z = Wrap01(z);
                    bool duplicate = false;
                    for (int p = 0; p < positions.Count; p++)
                    {
                        if (PeriodicDistance(x, positions[p][0]) < 2e-3 &&
                            PeriodicDistance(y, positions[p][1]) < 2e-3 &&
                            PeriodicDistance(z, positions[p][2]) < 2e-3)
                        {
                            duplicate = true;
                            break;
                        }
                    }
                    if (duplicate) continue;
                    double[] position = new double[] { x, y, z };
                    positions.Add(position);
                    ExpandedAtom atom = new ExpandedAtom();
                    atom.SiteIndex = s;
                    atom.Label = site.Label;
                    atom.Element = site.Element;
                    atom.X = x;
                    atom.Y = y;
                    atom.Z = z;
                    atom.Occupancy = site.Occupancy;
                    atom.Biso = site.Biso;
                    Atoms.Add(atom);
                }
            }
        }

        internal static double Wrap01(double value)
        {
            double wrapped = value - Math.Floor(value);
            if (wrapped < 1e-6 || wrapped > 1.0 - 1e-6) wrapped = 0.0;
            return wrapped;
        }

        internal static double PeriodicDistance(double a, double b)
        {
            double d = Math.Abs(a - b);
            if (d > 0.5) d = 1.0 - d;
            return d;
        }
    }

    internal static class CifReader
    {
        private sealed class CifToken
        {
            public string Value = "";
            public bool Quoted;
            public int Line;
        }

        private sealed class CifLoop
        {
            public List<string> Tags = new List<string>();
            public List<string> Values = new List<string>();
            public int Line;
        }

        private const long MaxCifBytes = 64L * 1024 * 1024;
        private const int MaxCifTokens = 2000000;

        public static CrystalPhase Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new InvalidOperationException(L.T("CIF file does not exist."));
            }
            string text;
            try
            {
                FileInfo info = new FileInfo(path);
                if (info.Length > MaxCifBytes)
                {
                    throw new InvalidOperationException(Path.GetFileName(path) + ": " + L.T("CIF file exceeds the input size limit."));
                }
                text = File.ReadAllText(path);
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(Path.GetFileName(path) + ": " + ex.Message);
            }
            return Parse(text, path);
        }

        private static CrystalPhase Parse(string text, string path)
        {
            List<CifToken> tokens = Tokenize(text);
            Dictionary<string, string> scalars = new Dictionary<string, string>();
            List<CifLoop> loops = new List<CifLoop>();
            string dataName = "";
            bool seenData = false;
            int i = 0;
            while (i < tokens.Count)
            {
                CifToken token = tokens[i++];
                if (token.Value.Length == 0) continue;
                string lower = token.Value.ToLowerInvariant();
                if (!token.Quoted && lower.StartsWith("data_"))
                {
                    if (seenData) break;
                    seenData = true;
                    dataName = token.Value.Substring(5);
                    continue;
                }
                if (!token.Quoted && lower == "loop_")
                {
                    List<string> tags = new List<string>();
                    while (i < tokens.Count && !tokens[i].Quoted && tokens[i].Value.StartsWith("_"))
                    {
                        tags.Add(tokens[i].Value.ToLowerInvariant());
                        i++;
                    }
                    if (tags.Count == 0)
                    {
                        throw new InvalidOperationException(L.F("CIF loop at line {0} has no data tags.", token.Line));
                    }
                    List<string> values = new List<string>();
                    while (i < tokens.Count)
                    {
                        CifToken next = tokens[i];
                        if (!next.Quoted && IsControlToken(next.Value)) break;
                        values.Add(next.Value);
                        i++;
                    }
                    if (values.Count == 0)
                    {
                        throw new InvalidOperationException(L.F("CIF loop at line {0} has no values.", token.Line));
                    }
                    if (values.Count % tags.Count != 0)
                    {
                        throw new InvalidOperationException(L.F(
                            "CIF loop at line {0} is incomplete: {1} values do not fill rows of {2} columns.",
                            token.Line, values.Count, tags.Count));
                    }
                    CifLoop loop = new CifLoop();
                    loop.Tags = tags;
                    loop.Values = values;
                    loop.Line = token.Line;
                    loops.Add(loop);
                    continue;
                }
                if (!token.Quoted && token.Value.StartsWith("_"))
                {
                    if (i >= tokens.Count || (!tokens[i].Quoted && IsControlToken(tokens[i].Value)))
                    {
                        throw new InvalidOperationException(L.F("CIF tag {0} at line {1} has no value.",
                            token.Value, token.Line));
                    }
                    scalars[lower] = tokens[i++].Value;
                    continue;
                }
            }

            CrystalPhase phase = new CrystalPhase();
            phase.SourceFile = path;
            phase.DataName = dataName;
            phase.Formula = GetScalar(scalars, "_chemical_formula_sum");
            phase.MineralName = FirstNonEmpty(
                GetScalar(scalars, "_chemical_name_mineral"),
                GetScalar(scalars, "_chemical_name_common"),
                GetScalar(scalars, "_chemical_name_systematic"));

            string aText = GetScalar(scalars, "_cell_length_a");
            string bText = GetScalar(scalars, "_cell_length_b");
            string cText = GetScalar(scalars, "_cell_length_c");
            string alphaText = GetScalar(scalars, "_cell_angle_alpha");
            string betaText = GetScalar(scalars, "_cell_angle_beta");
            string gammaText = GetScalar(scalars, "_cell_angle_gamma");
            if (aText.Length == 0 || bText.Length == 0 || cText.Length == 0)
            {
                throw new InvalidOperationException(L.T("CIF is missing unit cell lengths."));
            }
            if (alphaText.Length == 0 || betaText.Length == 0 || gammaText.Length == 0)
            {
                throw new InvalidOperationException(L.T("CIF is missing unit cell angles."));
            }
            phase.A = ParseNumber(aText, "_cell_length_a");
            phase.B = ParseNumber(bText, "_cell_length_b");
            phase.C = ParseNumber(cText, "_cell_length_c");
            phase.Alpha = ParseNumber(alphaText, "_cell_angle_alpha");
            phase.Beta = ParseNumber(betaText, "_cell_angle_beta");
            phase.Gamma = ParseNumber(gammaText, "_cell_angle_gamma");
            if (phase.A <= 0 || phase.B <= 0 || phase.C <= 0 ||
                phase.Alpha <= 0 || phase.Alpha >= 180 ||
                phase.Beta <= 0 || phase.Beta >= 180 ||
                phase.Gamma <= 0 || phase.Gamma >= 180)
            {
                throw new InvalidOperationException(L.T("CIF unit cell parameters are invalid."));
            }
            // Validate the metric determinant and finite positive volume now,
            // rather than allowing an invalid cell to propagate into refinement.
            double cellVolume = phase.Volume;

            int number = 0;
            string numberText = FirstNonEmpty(
                GetScalar(scalars, "_symmetry_int_tables_number"),
                GetScalar(scalars, "_space_group_it_number"));
            string numberMarker = numberText.Trim();
            if (numberText.Length > 0 && numberMarker != "." && numberMarker != "?" && numberMarker != "-")
            {
                string stripped = StripUncertainty(numberText);
                int parsedNumber;
                if (!int.TryParse(stripped, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedNumber))
                {
                    throw new InvalidOperationException(L.F("Invalid CIF number for {0}: {1}", "_space_group_IT_number", numberText));
                }
                if (parsedNumber < 1 || parsedNumber > 230)
                {
                    throw new InvalidOperationException(L.F("Space group number must be 1-230 (got {0}).", parsedNumber.ToString(CultureInfo.InvariantCulture)));
                }
                number = parsedNumber;
            }
            string hm = FirstNonEmpty(
                GetScalar(scalars, "_symmetry_space_group_name_h-m"),
                GetScalar(scalars, "_space_group_name_h-m_alt"),
                GetScalar(scalars, "_space_group_name_h-m"));
            if (number < 1 || number > 230)
            {
                int? fromHm = SpaceGroups.FindNumberByHm(hm);
                if (fromHm.HasValue) number = fromHm.Value;
            }
            phase.SpaceGroupNumber = number;
            phase.SpaceGroupHm = hm;

            List<string> symopTexts = CollectSymops(loops, scalars);
            List<SymOp> explicitOps = new List<SymOp>();
            if (symopTexts.Count > 0)
            {
                SymOp[] parsed = SpaceGroups.ParseSymOpStrings(symopTexts);
                if (parsed.Length != symopTexts.Count)
                {
                    // ParseSymOpStrings may de-duplicate equivalent valid operations.
                    // Verify each source expression individually so a count mismatch
                    // cannot hide an operation that failed to parse.
                    bool allParsed = true;
                    for (int k = 0; k < symopTexts.Count; k++)
                    {
                        SymOp[] single = SpaceGroups.ParseSymOpStrings(new string[] { symopTexts[k] });
                        if (single.Length != 1)
                        {
                            allParsed = false;
                            break;
                        }
                    }
                    if (!allParsed)
                    {
                        throw new InvalidOperationException(L.F(
                            "Failed to parse every explicit CIF symmetry operation ({0} of {1} parsed).",
                            parsed.Length, symopTexts.Count));
                    }
                }
                for (int k = 0; k < parsed.Length; k++) explicitOps.Add(parsed[k]);
            }

            if (explicitOps.Count > 0)
            {
                SymOp[] closedOps = SpaceGroups.CloseSymOps(explicitOps);
                if (number >= 1 && number <= 230)
                {
                    SymOp[] standard = SpaceGroups.FromNumber(number);
                    int expectedCount = standard.Length;
                    bool countMatches = closedOps.Length == expectedCount;
                    if (!countMatches && IsRhombohedralGroup(number) && IsRhombohedralCell(phase))
                    {
                        // R groups in the primitive rhombohedral setting have
                        // fewer operations than their hexagonal standard setting
                        // (e.g. R-3: 6 instead of 18, R-3c: 12 instead of 36).
                        SymOp[] rhombohedral = SpaceGroups.ToRhombohedralSetting(standard);
                        if (closedOps.Length == rhombohedral.Length) countMatches = true;
                    }
                    if (!countMatches)
                    {
                        throw new InvalidOperationException(L.F(
                            "CIF symmetry operations generate {0} operations but space group {1} requires {2} in the standard setting. Check the space group number and the explicit symmetry operations.",
                            closedOps.Length, number, expectedCount));
                    }
                }
                phase.SymmetryOps = closedOps;
            }
            else if (number >= 1 && number <= 230)
            {
                bool standardSetting = SpaceGroups.IsStandardHmSetting(hm, number);
                if (!standardSetting && IsRhombohedralGroup(number) &&
                    SpaceGroups.IsStandardRhombohedralHmSuffix(hm, number))
                {
                    string normalizedHm = SpaceGroups.NormalizeHm(hm);
                    bool rhombohedralSuffix = normalizedHm.EndsWith(":r", StringComparison.Ordinal);
                    bool hexagonalSuffix = normalizedHm.EndsWith(":h", StringComparison.Ordinal);
                    standardSetting = (rhombohedralSuffix && IsRhombohedralCell(phase)) ||
                                      (hexagonalSuffix && IsHexagonalCell(phase));
                }
                if (!standardSetting)
                {
                    throw new InvalidOperationException(L.F(
                        "CIF specifies space group {0} with non-standard H-M symbol '{1}' but gives no explicit symmetry operations. Add the CIF symmetry operations or use the standard-setting symbol.",
                        number, hm));
                }
                phase.SymmetryOps = SpaceGroups.FromNumber(number);
            }
            else
            {
                phase.UsedFallbackSymmetry = true;
                phase.SymmetryOps = new SymOp[] { SymOp.Identity() };
                if (phase.SpaceGroupNumber == 0) phase.SpaceGroupNumber = 1;
                if (phase.SpaceGroupHm.Length == 0) phase.SpaceGroupHm = "P 1";
                phase.Warning = L.T("No symmetry operations or space group number in CIF; using P1.");
            }

            List<CifAtomSite> sites = ParseAtomSites(loops);
            if (sites.Count == 0)
            {
                throw new InvalidOperationException(L.T("CIF has no atom sites."));
            }
            ParseAnisotropic(loops, sites);
            phase.Sites = sites;
            phase.ExpandAtoms();
            if (phase.Atoms.Count == 0)
            {
                throw new InvalidOperationException(L.T("CIF has no atoms after symmetry expansion."));
            }
            return phase;
        }

        private static SymOp[] EnsureIdentity(List<SymOp> ops)
        {
            string identityKey = SymOp.Identity().Key;
            bool found = false;
            for (int i = 0; i < ops.Count; i++)
            {
                if (ops[i].Key == identityKey)
                {
                    found = true;
                    break;
                }
            }
            if (!found) ops.Insert(0, SymOp.Identity());
            return ops.ToArray();
        }

        private static bool IsRhombohedralGroup(int number)
        {
            return number == 146 || number == 148 || number == 155 || number == 160 ||
                   number == 161 || number == 166 || number == 167;
        }

        private static bool IsRhombohedralCell(CrystalPhase phase)
        {
            if (phase == null) return false;
            double ab = Math.Max(Math.Abs(phase.A), 1e-9);
            if (Math.Abs(phase.A - phase.B) > 1e-3 * ab ||
                Math.Abs(phase.A - phase.C) > 1e-3 * ab ||
                Math.Abs(phase.Alpha - phase.Beta) > 0.05 ||
                Math.Abs(phase.Alpha - phase.Gamma) > 0.05 ||
                Math.Abs(phase.Alpha - 90.0) <= 0.05)
            {
                return false;
            }
            return true;
        }

        private static bool IsHexagonalCell(CrystalPhase phase)
        {
            if (phase == null) return false;
            double ab = Math.Max(Math.Abs(phase.A), 1e-9);
            return Math.Abs(phase.A - phase.B) <= 1e-3 * ab &&
                   Math.Abs(phase.Alpha - 90.0) <= 0.1 &&
                   Math.Abs(phase.Beta - 90.0) <= 0.1 &&
                   Math.Abs(phase.Gamma - 120.0) <= 0.1;
        }

        private static List<string> CollectSymops(List<CifLoop> loops, Dictionary<string, string> scalars)
        {
            string[] candidateTags =
            {
                "_symmetry_equiv_pos_as_xyz",
                "_space_group_symop_operation_xyz",
                "_symmetry_equiv.pos_as_xyz",
                "_space_group_symop.operation_xyz"
            };
            List<string> result = new List<string>();
            for (int l = 0; l < loops.Count; l++)
            {
                CifLoop loop = loops[l];
                if (loop.Tags.Count == 0) continue;
                int rows = loop.Values.Count / loop.Tags.Count;
                if (rows == 0) continue;
                for (int c = 0; c < candidateTags.Length; c++)
                {
                    int col = loop.Tags.IndexOf(candidateTags[c]);
                    if (col < 0) continue;
                    for (int r = 0; r < rows; r++)
                    {
                        string value = loop.Values[r * loop.Tags.Count + col];
                        if (!string.IsNullOrEmpty(value)) result.Add(value);
                    }
                    break;
                }
            }
            if (result.Count == 0)
            {
                for (int c = 0; c < candidateTags.Length; c++)
                {
                    string value;
                    if (scalars.TryGetValue(candidateTags[c], out value) && !string.IsNullOrEmpty(value))
                    {
                        result.Add(value);
                    }
                }
            }
            return result;
        }

        private static List<CifAtomSite> ParseAtomSites(List<CifLoop> loops)
        {
            List<CifAtomSite> sites = new List<CifAtomSite>();
            for (int l = 0; l < loops.Count; l++)
            {
                CifLoop loop = loops[l];
                if (loop.Tags.Count == 0) continue;
                int xCol = loop.Tags.IndexOf("_atom_site_fract_x");
                int yCol = loop.Tags.IndexOf("_atom_site_fract_y");
                int zCol = loop.Tags.IndexOf("_atom_site_fract_z");
                if (xCol < 0 || yCol < 0 || zCol < 0) continue;
                int labelCol = loop.Tags.IndexOf("_atom_site_label");
                int typeCol = loop.Tags.IndexOf("_atom_site_type_symbol");
                int occCol = loop.Tags.IndexOf("_atom_site_occupancy");
                int bCol = loop.Tags.IndexOf("_atom_site_b_iso_or_equiv");
                int uCol = loop.Tags.IndexOf("_atom_site_u_iso_or_equiv");
                bool hasB = bCol >= 0;
                bool hasU = uCol >= 0;
                int rowCount = loop.Values.Count / loop.Tags.Count;
                for (int r = 0; r < rowCount; r++)
                {
                    int row = r * loop.Tags.Count;
                    string label = labelCol >= 0 ? loop.Values[row + labelCol] : "";
                    string rowLabel = string.IsNullOrEmpty(label) ? "row " + (r + 1).ToString(CultureInfo.InvariantCulture) : label;
                    string xText = loop.Values[row + xCol];
                    string yText = loop.Values[row + yCol];
                    string zText = loop.Values[row + zCol];
                    double x, y, z;
                    if (!TryParseNumber(xText, out x) || !TryParseNumber(yText, out y) || !TryParseNumber(zText, out z))
                    {
                        throw new InvalidOperationException(L.F(
                            "Invalid or missing CIF fractional coordinates for atom {0}.", rowLabel));
                    }
                    string type = typeCol >= 0 ? loop.Values[row + typeCol] : "";
                    string typeTrim = type == null ? "" : type.Trim();
                    if (typeTrim == "." || typeTrim == "?" || typeTrim == "-") typeTrim = "";
                    string element = ScatteringFactors.NormalizeSymbol(typeTrim.Length > 0 ? typeTrim : label);
                    if (element.Length == 0)
                    {
                        throw new InvalidOperationException(L.F(
                            "CIF atom {0} has no recognizable element symbol.", rowLabel));
                    }
                    CifAtomSite site = new CifAtomSite();
                    site.Label = label;
                    site.Element = element;
                    site.X = x;
                    site.Y = y;
                    site.Z = z;
                    site.Occupancy = 1.0;
                    if (occCol >= 0)
                    {
                        string occupancyText = loop.Values[row + occCol];
                        string occupancyMarker = occupancyText == null ? "" : occupancyText.Trim();
                        if (occupancyMarker != "." && occupancyMarker != "?" && occupancyMarker != "-")
                        {
                            double occupancy;
                            if (!TryParseNumber(occupancyText, out occupancy))
                            {
                                throw new InvalidOperationException(L.F("Invalid CIF occupancy for atom {0}: {1}",
                                    rowLabel, occupancyText));
                            }
                            if (occupancy < 0.0 || occupancy > 1.0)
                            {
                                throw new InvalidOperationException(L.F("CIF occupancy for atom {0} must be between 0 and 1 (got {1}).",
                                    rowLabel, occupancy.ToString("R", CultureInfo.InvariantCulture)));
                            }
                            site.Occupancy = occupancy;
                        }
                    }
                    site.Biso = 0.5;
                    bool bisoAssigned = false;
                    if (hasB)
                    {
                        string bText = loop.Values[row + bCol];
                        string bMarker = bText == null ? "" : bText.Trim();
                        if (bMarker != "." && bMarker != "?" && bMarker != "-")
                        {
                            double b;
                            if (!TryParseNumber(bText, out b) || b < -5.0 || b >= 100.0)
                            {
                                throw new InvalidOperationException(L.F(
                                    "Invalid CIF {0} for atom {1}: {2}", "_atom_site_b_iso_or_equiv", rowLabel, bText));
                            }
                            site.Biso = b;
                            bisoAssigned = true;
                        }
                    }
                    if (!bisoAssigned && hasU)
                    {
                        string uText = loop.Values[row + uCol];
                        string uMarker = uText == null ? "" : uText.Trim();
                        if (uMarker != "." && uMarker != "?" && uMarker != "-")
                        {
                            double u;
                            if (!TryParseNumber(uText, out u) || u < -0.25 || u >= 10.0)
                            {
                                throw new InvalidOperationException(L.F(
                                    "Invalid CIF {0} for atom {1}: {2}", "_atom_site_u_iso_or_equiv", rowLabel, uText));
                            }
                            site.Biso = u * 8.0 * Math.PI * Math.PI;
                        }
                    }
                    sites.Add(site);
                }
                if (sites.Count > 0) break;
            }
            return sites;
        }

        private static void ParseAnisotropic(List<CifLoop> loops, List<CifAtomSite> sites)
        {
            if (sites.Count == 0) return;
            Dictionary<string, double[]> map = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase);
            for (int l = 0; l < loops.Count; l++)
            {
                CifLoop loop = loops[l];
                if (loop.Tags.Count == 0) continue;
                int labelCol = loop.Tags.IndexOf("_atom_site_aniso_label");
                if (labelCol < 0) continue;
                int[] cols = new int[6];
                for (int c = 0; c < 6; c++) cols[c] = -1;
                for (int c = 0; c < loop.Tags.Count; c++)
                {
                    string tag = loop.Tags[c];
                    if (!tag.StartsWith("_atom_site_aniso_u_")) continue;
                    int comp = AnisoComponent(tag.Substring("_atom_site_aniso_u_".Length));
                    if (comp >= 0) cols[comp] = c;
                }
                int rowCount = loop.Values.Count / loop.Tags.Count;
                for (int c = 0; c < 6; c++)
                {
                    if (cols[c] < 0)
                    {
                        throw new InvalidOperationException(L.F(
                            "CIF anisotropic ADP loop at line {0} is incomplete: all six U components are required.", loop.Line));
                    }
                }
                for (int r = 0; r < rowCount; r++)
                {
                    int row = r * loop.Tags.Count;
                    string label = loop.Values[row + labelCol];
                    if (string.IsNullOrEmpty(label)) continue;
                    double[] values = new double[6];
                    for (int comp = 0; comp < 6; comp++)
                    {
                        string text = loop.Values[row + cols[comp]];
                        double value;
                        if (!TryParseNumber(text, out value))
                        {
                            throw new InvalidOperationException(L.F(
                                "Invalid or missing CIF anisotropic ADP component for atom {0}: {1}", label, text));
                        }
                        values[comp] = value;
                    }
                    map[label] = values;
                }
            }
            if (map.Count == 0) return;
            for (int s = 0; s < sites.Count; s++)
            {
                double[] values;
                if (!map.TryGetValue(sites[s].Label ?? "", out values)) continue;
                sites[s].HasAniso = true;
                sites[s].U11 = values[0];
                sites[s].U22 = values[1];
                sites[s].U33 = values[2];
                sites[s].U12 = values[3];
                sites[s].U13 = values[4];
                sites[s].U23 = values[5];
            }
        }

        private static int AnisoComponent(string suffix)
        {
            StringBuilder digits = new StringBuilder();
            for (int i = 0; i < suffix.Length; i++)
            {
                if (char.IsDigit(suffix[i])) digits.Append(suffix[i]);
            }
            if (digits.Length != 2) return -1;
            char a = digits[0];
            char b = digits[1];
            if (a == '1' && b == '1') return 0;
            if (a == '2' && b == '2') return 1;
            if (a == '3' && b == '3') return 2;
            if ((a == '1' && b == '2') || (a == '2' && b == '1')) return 3;
            if ((a == '1' && b == '3') || (a == '3' && b == '1')) return 4;
            if ((a == '2' && b == '3') || (a == '3' && b == '2')) return 5;
            return -1;
        }

        private static string GetScalar(Dictionary<string, string> scalars, string key)
        {
            string value;
            if (scalars.TryGetValue(key, out value)) return value ?? "";
            return "";
        }

        private static string FirstNonEmpty(params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i])) return values[i].Trim();
            }
            return "";
        }

        private static double ParseNumber(string text, string tag)
        {
            double value;
            if (!TryParseNumber(text, out value))
            {
                throw new InvalidOperationException(L.F("Invalid CIF number for {0}: {1}", tag, text));
            }
            return value;
        }

        private static bool TryParseNumber(string text, out double value)
        {
            value = 0.0;
            if (string.IsNullOrEmpty(text)) return false;
            string trimmed = text.Trim();
            if (trimmed == "." || trimmed == "?" || trimmed == "-") return false;
            string stripped = StripUncertainty(trimmed);
            if (!double.TryParse(stripped, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static string StripUncertainty(string text)
        {
            string trimmed = text.Trim();
            int open = trimmed.IndexOf('(');
            if (open > 0 && trimmed.EndsWith(")"))
            {
                string inside = trimmed.Substring(open + 1, trimmed.Length - open - 2);
                int dummy;
                if (int.TryParse(inside, NumberStyles.Integer, CultureInfo.InvariantCulture, out dummy))
                {
                    return trimmed.Substring(0, open);
                }
            }
            return trimmed;
        }

        private static bool IsControlToken(string value)
        {
            if (value.StartsWith("_")) return true;
            string lower = value.ToLowerInvariant();
            return lower == "loop_" || lower == "stop_" || lower == "global_" ||
                   lower.StartsWith("data_") || lower.StartsWith("save_");
        }

        private static List<CifToken> Tokenize(string text)
        {
            List<CifToken> tokens = new List<CifToken>();
            int i = 0;
            int n = text.Length;
            int line = 1;
            while (i < n)
            {
                if (tokens.Count >= MaxCifTokens)
                {
                    throw new InvalidOperationException(L.T("CIF file contains too many tokens."));
                }
                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    if (c == '\n') line++;
                    i++;
                    continue;
                }
                if (c == '#')
                {
                    while (i < n && text[i] != '\n' && text[i] != '\r') i++;
                    continue;
                }
                if (c == '\'' || c == '"')
                {
                    char quote = c;
                    int tokenLine = line;
                    i++;
                    StringBuilder sb = new StringBuilder();
                    bool closed = false;
                    while (i < n)
                    {
                        char current = text[i];
                        if (current == quote && (i + 1 >= n || char.IsWhiteSpace(text[i + 1])))
                        {
                            i++;
                            closed = true;
                            break;
                        }
                        if (current == '\n') line++;
                        sb.Append(current);
                        i++;
                    }
                    if (!closed)
                    {
                        throw new InvalidOperationException(L.F("Unterminated quoted CIF token at line {0}.", tokenLine));
                    }
                    tokens.Add(new CifToken { Value = sb.ToString(), Quoted = true, Line = tokenLine });
                    continue;
                }
                if (c == ';' && (i == 0 || text[i - 1] == '\n' || text[i - 1] == '\r'))
                {
                    int tokenLine = line;
                    while (i < n && text[i] != '\n' && text[i] != '\r') i++;
                    if (i < n && text[i] == '\r') i++;
                    if (i < n && text[i] == '\n') { i++; line++; }
                    StringBuilder sb = new StringBuilder();
                    bool closed = false;
                    while (i < n)
                    {
                        int lineStart = i;
                        int lineEnd = i;
                        while (lineEnd < n && text[lineEnd] != '\n' && text[lineEnd] != '\r') lineEnd++;
                        if (text[lineStart] == ';')
                        {
                            i = lineEnd;
                            if (i < n && text[i] == '\r') i++;
                            if (i < n && text[i] == '\n') { i++; line++; }
                            closed = true;
                            break;
                        }
                        sb.Append(text, lineStart, lineEnd - lineStart);
                        sb.Append('\n');
                        i = lineEnd;
                        if (i < n && text[i] == '\r') i++;
                        if (i < n && text[i] == '\n') { i++; line++; }
                    }
                    if (!closed)
                    {
                        throw new InvalidOperationException(L.F("Unterminated semicolon text field at line {0}.", tokenLine));
                    }
                    tokens.Add(new CifToken { Value = sb.ToString(), Quoted = true, Line = tokenLine });
                    continue;
                }
                int start = i;
                int unquotedTokenLine = line;
                while (i < n && !char.IsWhiteSpace(text[i])) i++;
                tokens.Add(new CifToken
                {
                    Value = text.Substring(start, i - start),
                    Quoted = false,
                    Line = unquotedTokenLine
                });
            }
            return tokens;
        }
    }
}
