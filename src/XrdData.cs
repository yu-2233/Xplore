using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Xplore
{
    public sealed class XrdScan
    {
        public string Label;
        public string SourceFile;
        public double[] X;
        public double[] Y;
        public Dictionary<string, string> Metadata = new Dictionary<string, string>();
    }

    public sealed class XrdConvertSummary
    {
        public int CsvCount;
        public List<KeyValuePair<string, string>> Failures = new List<KeyValuePair<string, string>>();
    }

    public static class XrdIO
    {
        private static readonly string[] XrdExtensions = { ".brml", ".raw", ".xrdml", ".csv", ".xy" };
        private static readonly Dictionary<string, int> SuffixPriority = new Dictionary<string, int>
        {
            { ".brml", 0 }, { ".xrdml", 1 }, { ".raw", 2 }
        };

        private static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        public static bool IsXrdPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            for (int i = 0; i < XrdExtensions.Length; i++)
            {
                if (ext == XrdExtensions[i]) return true;
            }
            return false;
        }

        public static List<XrdScan> ReadScans(string path)
        {
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".brml") return ReadBrml(path);
            if (ext == ".raw") return ReadRaw(path);
            if (ext == ".xrdml") return ReadXrdml(path);
            if (ext == ".csv" || ext == ".xy") return new List<XrdScan> { ReadCsvScan(path) };
            throw new InvalidOperationException(L.F("Unsupported file type: {0}", ext));
        }

        // ------------------------------------------------------------------
        // XML helpers
        // ------------------------------------------------------------------

        private static IEnumerable<XElement> Desc(XElement root, string localName)
        {
            return root.Descendants().Where(e => e.Name.LocalName == localName);
        }

        private static XElement FirstDesc(XElement root, string localName)
        {
            return root.Descendants().FirstOrDefault(e => e.Name.LocalName == localName);
        }

        private static IEnumerable<XElement> Children(XElement element, string localName)
        {
            return element.Elements().Where(e => e.Name.LocalName == localName);
        }

        private static XElement Child(XElement element, string localName)
        {
            if (element == null) return null;
            return element.Elements().FirstOrDefault(e => e.Name.LocalName == localName);
        }

        private static string TextOf(XElement element)
        {
            if (element == null) return "";
            string value = element.Value;
            return value == null ? "" : value.Trim();
        }

        private static string Attr(XElement element, string localName)
        {
            if (element == null) return "";
            XAttribute attribute = element.Attributes().FirstOrDefault(a => a.Name.LocalName == localName);
            return attribute == null ? "" : (attribute.Value ?? "").Trim();
        }

        private static double ParseDouble(string text, string context)
        {
            double value;
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new InvalidOperationException(context + ": " + L.T("invalid number") + " \"" + text + "\"");
            }
            return value;
        }

        private static double? TryDouble(string text)
        {
            if (text == null) return null;
            double value;
            if (!double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return null;
            }
            if (double.IsNaN(value) || double.IsInfinity(value)) return null;
            return value;
        }

        private static List<double> ParseFloatList(string text, string context)
        {
            List<double> result = new List<double>();
            string[] parts = text.Replace(",", " ").Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                result.Add(ParseDouble(parts[i], context));
            }
            return result;
        }

        private static string FormatInvariant(double value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------
        // Bruker .brml
        // ------------------------------------------------------------------

        private static XDocument LoadZipXml(ZipArchiveEntry entry)
        {
            using (Stream stream = entry.Open())
            {
                return XDocument.Load(stream);
            }
        }

        private static List<XrdScan> ReadBrml(string path)
        {
            List<XrdScan> scans = new List<XrdScan>();
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (ZipArchive archive = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                List<ZipArchiveEntry> entries = archive.Entries.ToList();
                ZipArchiveEntry container = entries.FirstOrDefault(
                    e => e.FullName.Equals("Experiment0/DataContainer.xml", StringComparison.OrdinalIgnoreCase));
                if (container == null)
                {
                    container = entries.FirstOrDefault(e => e.FullName.ToLowerInvariant().EndsWith("datacontainer.xml"));
                }

                Dictionary<string, string> shared = new Dictionary<string, string>();
                List<string> rawMembers = new List<string>();
                if (container != null)
                {
                    try
                    {
                        XDocument containerDoc = LoadZipXml(container);
                        shared = BrmlSharedMetadata(containerDoc);
                        rawMembers = BrmlRawMembersFromContainer(containerDoc, entries);
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException(path + ": " + ex.Message);
                    }
                }
                if (rawMembers.Count == 0)
                {
                    rawMembers = BrmlRawMembersFallback(entries);
                }
                if (rawMembers.Count == 0)
                {
                    throw new InvalidOperationException(path + ": " + L.T("no RawData XML found in brml archive"));
                }

                string baseName = Path.GetFileNameWithoutExtension(path);
                for (int m = 0; m < rawMembers.Count; m++)
                {
                    string member = rawMembers[m];
                    ZipArchiveEntry entry = entries.FirstOrDefault(
                        e => e.FullName.Equals(member, StringComparison.OrdinalIgnoreCase));
                    if (entry == null) continue;
                    XDocument rawDoc;
                    try
                    {
                        rawDoc = LoadZipXml(entry);
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException(path + ": " + L.F("invalid XML in {0}: {1}", member, ex.Message));
                    }
                    XElement rawRoot = rawDoc.Root;
                    if (rawRoot == null)
                    {
                        throw new InvalidOperationException(path + ": " + L.F("empty XML in {0}", member));
                    }

                    List<XElement> routes = Desc(rawRoot, "DataRoute").ToList();
                    List<XElement> finalRoutes = routes.Where(
                        r => Attr(r, "RouteFlag").Equals("final", StringComparison.OrdinalIgnoreCase)).ToList();
                    List<XElement> selected = finalRoutes.Count > 0 ? finalRoutes : routes;
                    if (selected.Count == 0) selected.Add(rawRoot);

                    for (int r = 0; r < selected.Count; r++)
                    {
                        try
                        {
                            XrdScan scan = ParseBrmlRoute(selected[r], rawRoot, path, baseName, member);
                            foreach (KeyValuePair<string, string> pair in shared)
                            {
                                scan.Metadata[pair.Key] = pair.Value;
                            }
                            scans.Add(scan);
                        }
                        catch (Exception ex)
                        {
                            throw new InvalidOperationException(path + ": " + member + ": " + ex.Message);
                        }
                    }
                }
            }
            if (scans.Count == 0)
            {
                throw new InvalidOperationException(path + ": " + L.T("no data points found"));
            }
            return scans;
        }

        private static Dictionary<string, string> BrmlSharedMetadata(XDocument containerDoc)
        {
            Dictionary<string, string> metadata = new Dictionary<string, string>();
            XElement root = containerDoc.Root;
            if (root == null) return metadata;
            XElement info = FirstDesc(root, "MeasurementInfo");
            if (info != null)
            {
                string[] attrs = { "SampleName", "UserName", "Comment" };
                string[] keys = { "sample_name", "user_name", "comment" };
                for (int i = 0; i < attrs.Length; i++)
                {
                    string value = Attr(info, attrs[i]);
                    if (value.Length > 0) metadata[keys[i]] = value;
                }
            }
            if (!metadata.ContainsKey("sample_name"))
            {
                foreach (XElement item in Desc(root, "InfoItem"))
                {
                    if (Attr(item, "Name").ToLowerInvariant() == "samplename")
                    {
                        string value = Attr(item, "Value");
                        if (value.Length == 0) value = TextOf(item);
                        if (value.Length > 0) metadata["sample_name"] = value;
                        break;
                    }
                }
            }
            return metadata;
        }

        private static List<string> BrmlRawMembersFromContainer(XDocument containerDoc, List<ZipArchiveEntry> entries)
        {
            List<string> members = new List<string>();
            XElement root = containerDoc.Root;
            if (root == null) return members;
            XElement refList = FirstDesc(root, "RawDataReferenceList");
            if (refList == null) return members;
            List<string> referenced = new List<string>();
            foreach (XElement element in refList.Descendants())
            {
                string value = TextOf(element);
                if (value.Length > 0) referenced.Add(value);
            }
            for (int i = 0; i < referenced.Count; i++)
            {
                string reference = referenced[i];
                ZipArchiveEntry entry = entries.FirstOrDefault(
                    e => e.FullName.Equals(reference, StringComparison.OrdinalIgnoreCase));
                if (entry != null) members.Add(entry.FullName);
            }
            return members;
        }

        private static List<string> BrmlRawMembersFallback(List<ZipArchiveEntry> entries)
        {
            List<KeyValuePair<string, string>> found = new List<KeyValuePair<string, string>>();
            foreach (ZipArchiveEntry entry in entries)
            {
                string name = entry.FullName;
                string lower = name.ToLowerInvariant();
                if (!lower.StartsWith("experiment")) continue;
                int dataIndex = lower.LastIndexOf("rawdata", StringComparison.Ordinal);
                if (dataIndex < 0) continue;
                string rest = name.Substring(dataIndex + 7);
                if (!rest.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) continue;
                string number = rest.Substring(0, rest.Length - 4);
                int parsed;
                if (!int.TryParse(number, out parsed)) continue;
                string experiment = lower.Substring(0, lower.IndexOf('/'));
                string sortKey = experiment + "|" + parsed.ToString("D8");
                found.Add(new KeyValuePair<string, string>(sortKey, name));
            }
            return found.OrderBy(k => k.Key).Select(k => k.Value).ToList();
        }

        private static void BrmlColumnIndices(XElement route, out int? twoThetaIndex, out int? intensityIndex)
        {
            twoThetaIndex = null;
            intensityIndex = null;
            XElement views = Child(route, "DataViews");
            if (views == null) return;

            int intensityPriority = 99;
            foreach (XElement view in Children(views, "RawDataView"))
            {
                string viewType = Attr(view, "type");
                int start;
                if (!int.TryParse(Attr(view, "Start"), NumberStyles.Integer, CultureInfo.InvariantCulture, out start))
                {
                    continue;
                }
                if (viewType == "FixedRawDataView")
                {
                    string logic = Attr(view, "LogicName").ToLowerInvariant();
                    if (logic == "twotheta" || logic == "2theta" || logic == "two_theta")
                    {
                        twoThetaIndex = start;
                    }
                }
                else if (viewType == "VaryingRawDataView")
                {
                    XElement varying = Child(view, "Varying");
                    if (varying == null || Attr(varying, "LogicName").ToLowerInvariant() != "scanaxes") continue;
                    int offset = 0;
                    foreach (XElement field in Children(varying, "FieldDefinitions"))
                    {
                        string fieldName = Attr(field, "FieldName");
                        if (fieldName.Length == 0) fieldName = Attr(field, "AxisId");
                        fieldName = fieldName.ToLowerInvariant();
                        if (fieldName == "twotheta" || fieldName == "2theta")
                        {
                            twoThetaIndex = start + offset;
                        }
                        offset++;
                    }
                }
                else if (viewType == "RecordedRawDataView")
                {
                    XElement recording = Child(view, "Recording");
                    string logic = recording == null ? "" : Attr(recording, "LogicName").ToLowerInvariant();
                    string category = recording == null ? "" : Attr(recording, "Category").ToLowerInvariant();
                    int priority = logic.Contains("counter") ? 0 : (category == "count" ? 1 : 2);
                    if (priority < intensityPriority)
                    {
                        intensityPriority = priority;
                        intensityIndex = start;
                    }
                }
            }
            if (twoThetaIndex.HasValue && twoThetaIndex.Value < 0) twoThetaIndex = null;
        }

        private static XrdScan ParseBrmlRoute(XElement route, XElement rawRoot, string path, string baseName, string member)
        {
            List<XElement> datums = Children(route, "Datum").ToList();
            if (datums.Count == 0) datums = Desc(route, "Datum").ToList();

            int? twoThetaIndex;
            int? intensityIndex;
            BrmlColumnIndices(route, out twoThetaIndex, out intensityIndex);

            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            int rowWidth = -1;
            int resolvedX = 2;
            int resolvedY = -1;

            for (int rowNumber = 0; rowNumber < datums.Count; rowNumber++)
            {
                string text = TextOf(datums[rowNumber]).Replace("\r", "").Replace("\n", "");
                if (text.Length == 0) continue;
                string[] rawFields = text.Split(',');
                string[] fields = new string[rawFields.Length];
                for (int i = 0; i < rawFields.Length; i++) fields[i] = rawFields[i].Trim();

                if (rowWidth < 0)
                {
                    rowWidth = fields.Length;
                    resolvedX = twoThetaIndex.HasValue ? twoThetaIndex.Value : 2;
                    if (intensityIndex.HasValue)
                    {
                        resolvedY = intensityIndex.Value;
                    }
                    else if (rowWidth == 5)
                    {
                        resolvedY = 4;
                    }
                    else
                    {
                        resolvedY = -1; // last column
                    }
                }
                int yIndex = resolvedY >= 0 ? resolvedY : fields.Length - 1;
                if (resolvedX >= fields.Length || yIndex >= fields.Length || resolvedX < 0 || yIndex < 0)
                {
                    throw new InvalidOperationException(L.F("Datum row {0} has too few columns", rowNumber + 1));
                }
                double x = ParseDouble(fields[resolvedX], "Datum row " + (rowNumber + 1));
                double y = ParseDouble(fields[yIndex], "Datum row " + (rowNumber + 1));
                xs.Add(x);
                ys.Add(y);
            }
            if (xs.Count == 0) throw new InvalidOperationException(L.T("no data points found"));

            XrdScan scan = new XrdScan();
            scan.X = xs.ToArray();
            scan.Y = ys.ToArray();
            scan.Label = baseName;
            scan.SourceFile = path;
            scan.Metadata["raw_version"] = "brml";
            scan.Metadata["raw_data_member"] = member;
            scan.Metadata["points"] = xs.Count.ToString(CultureInfo.InvariantCulture);

            string routeFlag = Attr(route, "RouteFlag");
            if (routeFlag.Length > 0) scan.Metadata["route_flag"] = routeFlag;

            string started = TextOf(Child(rawRoot, "TimeStampStarted"));
            string finished = TextOf(Child(rawRoot, "TimeStampFinished"));
            if (started.Length > 0) scan.Metadata["started"] = started;
            if (finished.Length > 0) scan.Metadata["finished"] = finished;

            XElement scanInfo = Child(route, "ScanInformation");
            if (scanInfo != null)
            {
                string scanName = Attr(scanInfo, "ScanName");
                if (scanName.Length == 0) scanName = Attr(scanInfo, "VisibleName");
                if (scanName.Length > 0) scan.Metadata["scan_name"] = scanName;
                string scanMode = TextOf(Child(scanInfo, "ScanMode"));
                if (scanMode.Length > 0) scan.Metadata["scan_mode"] = scanMode;
                double? tps = TryDouble(TextOf(Child(scanInfo, "TimePerStepEffective")));
                if (!tps.HasValue) tps = TryDouble(TextOf(Child(scanInfo, "TimePerStep")));
                if (tps.HasValue) scan.Metadata["time_per_step_s"] = FormatInvariant(tps.Value);

                foreach (XElement axis in Desc(scanInfo, "ScanAxisInfo"))
                {
                    if (Attr(axis, "AxisName").ToLowerInvariant() != "twotheta") continue;
                    double? start = TryDouble(TextOf(Child(axis, "Start")));
                    double? stop = TryDouble(TextOf(Child(axis, "Stop")));
                    double? increment = TryDouble(TextOf(Child(axis, "Increment")));
                    if (start.HasValue) scan.Metadata["two_theta_start_deg"] = FormatInvariant(start.Value);
                    if (stop.HasValue) scan.Metadata["two_theta_stop_deg"] = FormatInvariant(stop.Value);
                    if (increment.HasValue) scan.Metadata["two_theta_step_deg"] = FormatInvariant(increment.Value);
                    break;
                }
            }

            XElement fixedInfo = Child(rawRoot, "FixedInformation");
            XElement searchRoot = fixedInfo ?? rawRoot;
            string material = TextOf(FirstDesc(searchRoot, "TubeMaterial"));
            if (material.Length > 0) scan.Metadata["anode_material"] = material;
            string[] sourceNames = { "WaveLengthAlpha1", "WaveLengthAlpha2", "WaveLengthBeta", "WaveLengthRatio", "Voltage", "Current" };
            string[] sourceKeys = { "kalpha1_angstrom", "kalpha2_angstrom", "kbeta_angstrom", "kalpha2_kalpha1_ratio", "voltage_kv", "current_ma" };
            for (int i = 0; i < sourceNames.Length; i++)
            {
                XElement element = FirstDesc(searchRoot, sourceNames[i]);
                if (element == null) continue;
                string raw = element.Attribute("Value") != null ? Attr(element, "Value") : TextOf(element);
                double? value = TryDouble(raw);
                if (value.HasValue) scan.Metadata[sourceKeys[i]] = FormatInvariant(value.Value);
            }
            return scan;
        }

        // ------------------------------------------------------------------
        // Bruker .raw
        // ------------------------------------------------------------------

        private static string RawText(byte[] data, int start, int end)
        {
            if (start < 0 || end > data.Length || end <= start) return "";
            int stop = start;
            while (stop < end && data[stop] != 0) stop++;
            return Latin1.GetString(data, start, stop - start).Trim();
        }

        private static bool DataStartsWith(byte[] data, string text)
        {
            if (data.Length < text.Length) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (data[i] != (byte)text[i]) return false;
            }
            return true;
        }

        private static List<XrdScan> ReadRaw(string path)
        {
            byte[] data = File.ReadAllBytes(path);
            if (DataStartsWith(data, "RAW2")) return new List<XrdScan> { ParseRaw2(path, data) };
            if (DataStartsWith(data, "RAW4.00")) return ParseRaw4(path, data);
            if (DataStartsWith(data, "RAW1.01")) return ParseRaw1(path, data);
            string magic = RawText(data, 0, Math.Min(data.Length, 8));
            throw new InvalidOperationException(
                path + ": unsupported RAW header \"" + magic + "\" (supported: RAW2, RAW4.00, RAW1.01)");
        }

        private static XrdScan ParseRaw2(string path, byte[] data)
        {
            const int headerSize = 324;
            if (data.Length < headerSize) throw new InvalidOperationException(path + ": truncated RAW2 file");
            if ((data.Length - headerSize) % 4 != 0)
            {
                throw new InvalidOperationException(path + ": raw data length is not divisible by 4");
            }
            int count = (data.Length - headerSize) / 4;
            float start = BitConverter.ToSingle(data, 0x110);
            float step = BitConverter.ToSingle(data, 0x10C);
            if (count == 0 || float.IsNaN(start) || float.IsInfinity(start) || float.IsNaN(step)
                || float.IsInfinity(step) || step <= 0)
            {
                throw new InvalidOperationException(path + ": invalid RAW2 angle metadata");
            }
            double[] x = new double[count];
            double[] y = new double[count];
            for (int i = 0; i < count; i++)
            {
                x[i] = start + i * (double)step;
                y[i] = BitConverter.ToSingle(data, headerSize + i * 4);
            }
            XrdScan scan = new XrdScan();
            scan.X = x;
            scan.Y = y;
            scan.Label = Path.GetFileNameWithoutExtension(path);
            scan.SourceFile = path;
            scan.Metadata["raw_version"] = "RAW2";
            scan.Metadata["points"] = count.ToString(CultureInfo.InvariantCulture);
            scan.Metadata["start_deg"] = FormatInvariant(start);
            scan.Metadata["step_deg"] = FormatInvariant(step);
            return scan;
        }

        private static void Raw4Block(byte[] data, int offset, int limit, out uint kind, out int size)
        {
            if (offset + 8 > limit) throw new InvalidOperationException("truncated RAW4 block header");
            kind = BitConverter.ToUInt32(data, offset);
            size = (int)BitConverter.ToUInt32(data, offset + 4);
            if (size < 8 || offset + size > limit) throw new InvalidOperationException("invalid RAW4 block length");
        }

        private static void ParseRaw4Source(byte[] data, int offset, Dictionary<string, string> source)
        {
            string material = RawText(data, offset + 116, offset + 120);
            if (material.Length > 0) source["anode_material"] = material;
            string[] keys =
            {
                "kalpha_avg_angstrom", "kalpha1_angstrom", "kalpha2_angstrom",
                "kbeta_angstrom", "kalpha2_kalpha1_ratio"
            };
            for (int i = 0; i < keys.Length; i++)
            {
                double value = BitConverter.ToDouble(data, offset + 72 + i * 8);
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) continue;
                if (value == 0 && keys[i] != "kalpha2_kalpha1_ratio") continue;
                source[keys[i]] = FormatInvariant(value);
            }
        }

        private static XrdScan ParseRaw4Range(byte[] data, int offset, int rangeIndex, Dictionary<string, string> source, out int nextOffset)
        {
            if (offset + 160 > data.Length) throw new InvalidOperationException("truncated RAW4 range header");
            string mode = RawText(data, offset + 32, offset + 56);
            double start = BitConverter.ToDouble(data, offset + 72);
            double step = BitConverter.ToDouble(data, offset + 80);
            int count = (int)BitConverter.ToUInt32(data, offset + 88);
            float timeMs = BitConverter.ToSingle(data, offset + 92);
            float voltage = BitConverter.ToSingle(data, offset + 100);
            float current = BitConverter.ToSingle(data, offset + 104);
            int recordSize = (int)BitConverter.ToUInt32(data, offset + 136);
            int driveSize = (int)BitConverter.ToUInt32(data, offset + 140);
            if (count <= 0 || double.IsNaN(start) || double.IsInfinity(start)
                || double.IsNaN(step) || double.IsInfinity(step) || step == 0)
            {
                throw new InvalidOperationException("invalid RAW4 scan coordinates or point count");
            }
            if (recordSize < 4) throw new InvalidOperationException("RAW4 records cannot contain an intensity value");

            int drivesStart = offset + 160;
            int dataStart = drivesStart + driveSize;
            if (dataStart > data.Length) throw new InvalidOperationException("truncated RAW4 drive records");

            double? twoThetaDrive = null;
            int position = drivesStart;
            while (position < dataStart)
            {
                uint kind;
                int size;
                Raw4Block(data, position, dataStart, out kind, out size);
                if (kind == 50 && size >= 64)
                {
                    string name = RawText(data, position + 12, position + 36);
                    if (name == "2Theta")
                    {
                        twoThetaDrive = BitConverter.ToDouble(data, position + 56);
                    }
                }
                position += size;
            }
            if (twoThetaDrive.HasValue && Math.Abs(twoThetaDrive.Value - start) > 1e-6)
            {
                throw new InvalidOperationException("RAW4 2Theta drive contradicts the range start");
            }

            int dataEnd = dataStart + count * recordSize;
            if (dataEnd > data.Length) throw new InvalidOperationException("truncated RAW4 intensity data");

            double[] x = new double[count];
            double[] y = new double[count];
            for (int i = 0; i < count; i++)
            {
                x[i] = start + i * step;
                y[i] = BitConverter.ToSingle(data, dataStart + i * recordSize);
            }

            XrdScan scan = new XrdScan();
            scan.X = x;
            scan.Y = y;
            scan.Label = "range " + (rangeIndex + 1);
            scan.Metadata["points"] = count.ToString(CultureInfo.InvariantCulture);
            scan.Metadata["start_deg"] = FormatInvariant(start);
            scan.Metadata["step_deg"] = FormatInvariant(step);
            if (mode.Length > 0) scan.Metadata["scan_mode"] = mode;
            if (!float.IsNaN(timeMs) && !float.IsInfinity(timeMs))
            {
                scan.Metadata["time_per_step_ms"] = FormatInvariant(timeMs);
            }
            Dictionary<string, string> localSource = new Dictionary<string, string>(source);
            if (!float.IsNaN(voltage) && !float.IsInfinity(voltage))
            {
                localSource["voltage_kv"] = FormatInvariant(voltage);
            }
            if (!float.IsNaN(current) && !float.IsInfinity(current))
            {
                localSource["current_ma"] = FormatInvariant(current);
            }
            foreach (KeyValuePair<string, string> pair in localSource)
            {
                scan.Metadata[pair.Key] = pair.Value;
            }
            nextOffset = dataEnd;
            return scan;
        }

        private static List<XrdScan> ParseRaw4(string path, byte[] data)
        {
            if (data.Length < 61) throw new InvalidOperationException(path + ": truncated RAW4 header");
            Dictionary<string, string> shared = new Dictionary<string, string>();
            shared["raw_version"] = "RAW4.00";
            string date = RawText(data, 12, 24);
            string time = RawText(data, 24, 34);
            if (date.Length > 0) shared["date"] = date;
            if (time.Length > 0) shared["time"] = time;

            Dictionary<string, string> source = new Dictionary<string, string>();
            List<XrdScan> scans = new List<XrdScan>();
            int offset = 61;
            while (offset + 4 <= data.Length)
            {
                uint kind = BitConverter.ToUInt32(data, offset);
                if (kind == 0 || kind == 160)
                {
                    int next;
                    XrdScan scan = ParseRaw4Range(data, offset, scans.Count, source, out next);
                    scans.Add(scan);
                    offset = next;
                    continue;
                }
                uint blockKind;
                int size;
                try
                {
                    Raw4Block(data, offset, data.Length, out blockKind, out size);
                }
                catch (InvalidOperationException)
                {
                    if (scans.Count > 0) break;
                    throw;
                }
                if (blockKind == 10 && size >= 36)
                {
                    string key = RawText(data, offset + 12, offset + 36).ToUpperInvariant();
                    string value = RawText(data, offset + 36, offset + size);
                    string[] knownKeys = { "USER", "SITE", "SAMPLEID", "COMMENT", "CREATOR", "CREATOR_VERSION" };
                    string[] metaKeys = { "user", "site", "sample_id", "comment", "creator", "creator_version" };
                    for (int i = 0; i < knownKeys.Length; i++)
                    {
                        if (key == knownKeys[i] && value.Length > 0)
                        {
                            shared[metaKeys[i]] = value;
                            break;
                        }
                    }
                }
                else if (blockKind == 30 && size >= 120)
                {
                    ParseRaw4Source(data, offset, source);
                }
                offset += size;
            }
            if (scans.Count == 0) throw new InvalidOperationException(path + ": RAW4 measurement range is missing");

            for (int i = 0; i < scans.Count; i++)
            {
                scans[i].SourceFile = path;
                scans[i].Label = scans.Count == 1
                    ? Path.GetFileNameWithoutExtension(path)
                    : Path.GetFileNameWithoutExtension(path) + " (range " + (i + 1) + ")";
                foreach (KeyValuePair<string, string> pair in shared)
                {
                    scans[i].Metadata[pair.Key] = pair.Value;
                }
            }
            return scans;
        }

        private static List<XrdScan> ParseRaw1(string path, byte[] data)
        {
            const int headerSize = 712;
            if (data.Length < headerSize) throw new InvalidOperationException(path + ": truncated RAW1.01 header");
            int rangeCount = (int)BitConverter.ToUInt32(data, 12);
            if (rangeCount <= 0 || rangeCount > 4096)
            {
                throw new InvalidOperationException(path + ": invalid RAW1.01 range count");
            }
            Dictionary<string, string> shared = new Dictionary<string, string>();
            shared["raw_version"] = "RAW1.01";
            string date = RawText(data, 0x10, 0x1A);
            string time = RawText(data, 0x1A, 0x24);
            if (date.Length > 0) shared["date"] = date;
            if (time.Length > 0) shared["time"] = time;

            List<XrdScan> scans = new List<XrdScan>();
            int offset = headerSize;
            for (int rangeIndex = 0; rangeIndex < rangeCount; rangeIndex++)
            {
                if (offset + 260 > data.Length)
                {
                    throw new InvalidOperationException(path + ": truncated RAW1.01 range header " + (rangeIndex + 1));
                }
                int rangeHeaderSize = (int)BitConverter.ToUInt32(data, offset);
                if (rangeHeaderSize < 260 || offset + rangeHeaderSize > data.Length)
                {
                    throw new InvalidOperationException(path + ": invalid RAW1.01 range header size");
                }
                int count = (int)BitConverter.ToUInt32(data, offset + 4);
                double startTwoTheta = BitConverter.ToDouble(data, offset + 16);
                double step = BitConverter.ToDouble(data, offset + 176);
                float stepTime = BitConverter.ToSingle(data, offset + 192);
                uint scanType = BitConverter.ToUInt32(data, offset + 196);
                uint voltage = BitConverter.ToUInt32(data, offset + 224);
                uint current = BitConverter.ToUInt32(data, offset + 228);
                double wavelength = BitConverter.ToDouble(data, offset + 240);
                uint varying = BitConverter.ToUInt32(data, offset + 248);
                int recordSize = (int)BitConverter.ToUInt32(data, offset + 252);
                int extraSize = (int)BitConverter.ToUInt32(data, offset + 256);

                if (count <= 0 || double.IsNaN(startTwoTheta) || double.IsInfinity(startTwoTheta)
                    || double.IsNaN(step) || double.IsInfinity(step) || step == 0)
                {
                    throw new InvalidOperationException(path + ": invalid RAW1.01 scan coordinates");
                }
                if (recordSize < 4) throw new InvalidOperationException(path + ": RAW1.01 record size is too small");
                bool hasMeasuredAngle = (varying & 1) != 0;
                if (hasMeasuredAngle && recordSize < 12)
                {
                    throw new InvalidOperationException(path + ": RAW1.01 measured 2theta record is too small");
                }
                int dataStart = offset + rangeHeaderSize + extraSize;
                int dataEnd = dataStart + count * recordSize;
                if (dataEnd > data.Length) throw new InvalidOperationException(path + ": truncated RAW1.01 intensity data");

                double[] x = new double[count];
                double[] y = new double[count];
                for (int i = 0; i < count; i++)
                {
                    int record = dataStart + i * recordSize;
                    y[i] = BitConverter.ToSingle(data, record);
                    if (hasMeasuredAngle)
                    {
                        x[i] = BitConverter.ToDouble(data, record + 4);
                    }
                    else
                    {
                        x[i] = startTwoTheta + i * step;
                    }
                }

                XrdScan scan = new XrdScan();
                scan.X = x;
                scan.Y = y;
                scan.SourceFile = path;
                scan.Label = rangeCount == 1
                    ? Path.GetFileNameWithoutExtension(path)
                    : Path.GetFileNameWithoutExtension(path) + " (range " + (rangeIndex + 1) + ")";
                scan.Metadata["raw_version"] = "RAW1.01";
                scan.Metadata["points"] = count.ToString(CultureInfo.InvariantCulture);
                scan.Metadata["start_deg"] = FormatInvariant(startTwoTheta);
                scan.Metadata["step_deg"] = FormatInvariant(step);
                if (!float.IsNaN(stepTime) && !float.IsInfinity(stepTime))
                {
                    scan.Metadata["time_per_step_s"] = FormatInvariant(stepTime);
                }
                if (scanType != 0) scan.Metadata["scan_type_code"] = scanType.ToString(CultureInfo.InvariantCulture);
                if (voltage != 0) scan.Metadata["voltage_kv"] = voltage.ToString(CultureInfo.InvariantCulture);
                if (current != 0) scan.Metadata["current_ma"] = current.ToString(CultureInfo.InvariantCulture);
                if (!double.IsNaN(wavelength) && !double.IsInfinity(wavelength) && wavelength > 0)
                {
                    scan.Metadata["wavelength_angstrom"] = FormatInvariant(wavelength);
                }
                foreach (KeyValuePair<string, string> pair in shared)
                {
                    scan.Metadata[pair.Key] = pair.Value;
                }
                scans.Add(scan);
                offset = dataEnd;
            }
            return scans;
        }

        // ------------------------------------------------------------------
        // PANalytical .xrdml
        // ------------------------------------------------------------------

        private static List<double> XrdmlPositions(XElement positionElement, int pointCount, string axis)
        {
            XElement listed = Child(positionElement, "listPositions");
            if (listed != null)
            {
                List<double> values = ParseFloatList(TextOf(listed), "positions[" + axis + "]");
                if (values.Count != pointCount)
                {
                    throw new InvalidOperationException(
                        "positions[" + axis + "] has " + values.Count + " values but " + pointCount + " intensities");
                }
                return values;
            }
            XElement startElement = Child(positionElement, "startPosition");
            XElement endElement = Child(positionElement, "endPosition");
            if (startElement != null && endElement != null)
            {
                double start = ParseDouble(TextOf(startElement), "positions[" + axis + "]");
                double end = ParseDouble(TextOf(endElement), "positions[" + axis + "]");
                List<double> values = new List<double>(pointCount);
                if (pointCount == 1)
                {
                    values.Add(start);
                }
                else
                {
                    for (int i = 0; i < pointCount; i++)
                    {
                        values.Add(start + (end - start) * i / (pointCount - 1));
                    }
                }
                return values;
            }
            XElement common = Child(positionElement, "commonPosition");
            if (common != null)
            {
                double value = ParseDouble(TextOf(common), "positions[" + axis + "]");
                List<double> values = new List<double>(pointCount);
                for (int i = 0; i < pointCount; i++) values.Add(value);
                return values;
            }
            return null;
        }

        private static List<double> XrdmlTwoTheta(XElement dataPoints, int pointCount, string fileName, int scanNumber)
        {
            List<XElement> positions = Children(dataPoints, "positions").ToList();
            for (int i = 0; i < positions.Count; i++)
            {
                string axis = Attr(positions[i], "axis");
                string lower = axis.ToLowerInvariant();
                if (lower == "2theta" || lower == "twotheta" || lower.Contains("2theta"))
                {
                    List<double> values = XrdmlPositions(positions[i], pointCount, axis);
                    if (values != null) return values;
                }
            }
            for (int i = 0; i < positions.Count; i++)
            {
                string axis = Attr(positions[i], "axis");
                if (Child(positions[i], "commonPosition") == null)
                {
                    List<double> values = XrdmlPositions(positions[i], pointCount, axis);
                    if (values != null) return values;
                }
            }
            throw new InvalidOperationException(fileName + ": " + L.F("scan {0} has no usable 2Theta positions", scanNumber));
        }

        private static List<XrdScan> ReadXrdml(string path)
        {
            XDocument doc;
            try
            {
                doc = XDocument.Load(path);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(path + ": " + L.F("invalid xrdml XML ({0})", ex.Message));
            }
            string fileName = Path.GetFileName(path);
            XElement root = doc.Root;
            if (root == null) throw new InvalidOperationException(path + ": " + L.T("empty xrdml XML"));
            XElement measurement = FirstDesc(root, "xrdMeasurement");
            if (measurement == null)
            {
                throw new InvalidOperationException(path + ": " + L.T("no xrdMeasurement element found"));
            }
            List<XElement> scanElements = Desc(measurement, "scan").ToList();
            if (scanElements.Count == 0)
            {
                throw new InvalidOperationException(path + ": " + L.T("no scan element found"));
            }

            Dictionary<string, string> shared = new Dictionary<string, string>();
            XElement sample = FirstDesc(root, "sample");
            if (sample != null)
            {
                string sampleId = TextOf(Child(sample, "id"));
                string sampleName = TextOf(Child(sample, "name"));
                if (sampleId.Length > 0) shared["sample_id"] = sampleId;
                if (sampleName.Length > 0) shared["sample_name"] = sampleName;
            }
            XElement wavelength = FirstDesc(measurement, "usedWavelength");
            if (wavelength != null)
            {
                string[] tags = { "kAlpha1", "kAlpha2", "kBeta", "ratioKAlpha2KAlpha1" };
                string[] keys = { "kalpha1_angstrom", "kalpha2_angstrom", "kbeta_angstrom", "kalpha2_kalpha1_ratio" };
                for (int i = 0; i < tags.Length; i++)
                {
                    double? value = TryDouble(TextOf(Child(wavelength, tags[i])));
                    if (value.HasValue) shared[keys[i]] = FormatInvariant(value.Value);
                }
            }
            XElement tube = FirstDesc(measurement, "xRayTube");
            if (tube != null)
            {
                string material = TextOf(Child(tube, "anodeMaterial"));
                if (material.Length > 0) shared["anode_material"] = material;
                double? tension = TryDouble(TextOf(Child(tube, "tension")));
                double? current = TryDouble(TextOf(Child(tube, "current")));
                if (tension.HasValue) shared["voltage_kv"] = FormatInvariant(tension.Value);
                if (current.HasValue) shared["current_ma"] = FormatInvariant(current.Value);
            }

            List<XrdScan> scans = new List<XrdScan>();
            for (int scanIndex = 0; scanIndex < scanElements.Count; scanIndex++)
            {
                XElement scanElement = scanElements[scanIndex];
                int scanNumber = scanIndex + 1;
                XElement dataPoints = Child(scanElement, "dataPoints");
                if (dataPoints == null)
                {
                    throw new InvalidOperationException(fileName + ": " + L.F("scan {0} has no dataPoints", scanNumber));
                }
                XElement intensitiesElement = Child(dataPoints, "intensities");
                XElement countsElement = Child(dataPoints, "counts");
                XElement attenuationElement = Child(dataPoints, "beamAttenuationFactors");
                List<double> intensities;
                string signalSource;
                bool hasCounts = false;
                if (intensitiesElement != null)
                {
                    intensities = ParseFloatList(TextOf(intensitiesElement), "scan " + scanNumber + " intensities");
                    signalSource = "intensities";
                }
                else if (countsElement != null)
                {
                    List<double> counts = ParseFloatList(TextOf(countsElement), "scan " + scanNumber + " counts");
                    hasCounts = true;
                    signalSource = "counts";
                    if (attenuationElement != null)
                    {
                        List<double> attenuation = ParseFloatList(
                            TextOf(attenuationElement), "scan " + scanNumber + " beamAttenuationFactors");
                        if (attenuation.Count != counts.Count)
                        {
                            throw new InvalidOperationException(
                                fileName + ": scan " + scanNumber +
                                " beamAttenuationFactors length does not match counts");
                        }
                        intensities = new List<double>(counts.Count);
                        for (int i = 0; i < counts.Count; i++) intensities.Add(counts[i] * attenuation[i]);
                    }
                    else
                    {
                        intensities = counts;
                    }
                }
                else
                {
                    throw new InvalidOperationException(
                        fileName + ": " + L.F("scan {0} has neither intensities nor counts", scanNumber));
                }
                if (intensities.Count == 0)
                {
                    throw new InvalidOperationException(
                        fileName + ": " + L.F("scan {0} contains no data points", scanNumber));
                }
                List<double> twoTheta = XrdmlTwoTheta(dataPoints, intensities.Count, fileName, scanNumber);

                XrdScan scan = new XrdScan();
                scan.X = twoTheta.ToArray();
                scan.Y = intensities.ToArray();
                scan.SourceFile = path;
                scan.Label = scanElements.Count == 1
                    ? Path.GetFileNameWithoutExtension(path)
                    : Path.GetFileNameWithoutExtension(path) + " (scan " + scanNumber + ")";
                foreach (KeyValuePair<string, string> pair in shared)
                {
                    scan.Metadata[pair.Key] = pair.Value;
                }
                scan.Metadata["points"] = intensities.Count.ToString(CultureInfo.InvariantCulture);
                scan.Metadata["signal_source"] = signalSource;
                if (hasCounts) scan.Metadata["has_counts"] = "true";
                if (attenuationElement != null && intensitiesElement == null)
                {
                    scan.Metadata["beam_attenuation_applied"] = "true";
                }
                string scanAxis = Attr(scanElement, "scanAxis");
                if (scanAxis.Length > 0) scan.Metadata["scan_axis"] = scanAxis;
                string scanMode = Attr(scanElement, "mode");
                if (scanMode.Length > 0) scan.Metadata["scan_mode"] = scanMode;
                XElement header = Child(scanElement, "header");
                if (header != null)
                {
                    string started = TextOf(Child(header, "startTimeStamp"));
                    string finished = TextOf(Child(header, "endTimeStamp"));
                    if (started.Length > 0) scan.Metadata["started"] = started;
                    if (finished.Length > 0) scan.Metadata["finished"] = finished;
                }
                double? counting = TryDouble(TextOf(Child(dataPoints, "commonCountingTime")));
                if (counting.HasValue) scan.Metadata["counting_time_s"] = FormatInvariant(counting.Value);
                scans.Add(scan);
            }
            return scans;
        }

        // ------------------------------------------------------------------
        // CSV / XY input and output
        // ------------------------------------------------------------------

        private static string[] SplitCsvLine(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (c == ',' && !quoted)
                {
                    fields.Add(current.ToString());
                    current.Length = 0;
                }
                else
                {
                    current.Append(c);
                }
            }
            fields.Add(current.ToString());
            return fields.ToArray();
        }

        private static string DecodeTextFile(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            int offset = 0;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) offset = 3;
            try
            {
                UTF8Encoding strictUtf8 = new UTF8Encoding(false, true);
                return strictUtf8.GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException)
            {
                return Latin1.GetString(bytes, offset, bytes.Length - offset);
            }
        }

        private static XrdScan ReadCsvScan(string path)
        {
            string text = DecodeTextFile(path);
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int firstLine = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length > 0)
                {
                    firstLine = i;
                    break;
                }
            }
            if (firstLine < 0) throw new InvalidOperationException(path + ": " + L.T("empty file"));

            string[] headerFields = SplitCsvLine(lines[firstLine]);
            string[] normalized = new string[headerFields.Length];
            for (int i = 0; i < headerFields.Length; i++)
            {
                normalized[i] = headerFields[i].Trim().TrimStart('\uFEFF').ToLowerInvariant();
            }
            int xIndex = -1;
            int yIndex = -1;
            string[] xNames = { "2theta_deg", "2theta", "two_theta" };
            string[] yNames = { "intensity", "intensity_original" };
            for (int n = 0; n < xNames.Length && xIndex < 0; n++)
            {
                for (int i = 0; i < normalized.Length; i++)
                {
                    if (normalized[i] == xNames[n]) { xIndex = i; break; }
                }
            }
            for (int n = 0; n < yNames.Length && yIndex < 0; n++)
            {
                for (int i = 0; i < normalized.Length; i++)
                {
                    if (normalized[i] == yNames[n]) { yIndex = i; break; }
                }
            }

            List<double> xs = new List<double>();
            List<double> ys = new List<double>();
            if (xIndex >= 0 && yIndex >= 0)
            {
                for (int lineIndex = firstLine + 1; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex];
                    if (line.Trim().Length == 0) continue;
                    string[] fields = SplitCsvLine(line);
                    if (fields.Length <= Math.Max(xIndex, yIndex)) continue;
                    string xText = fields[xIndex].Trim();
                    string yText = fields[yIndex].Trim();
                    if (xText.Length == 0 && yText.Length == 0) continue;
                    xs.Add(ParseDouble(xText, path + " line " + (lineIndex + 1)));
                    ys.Add(ParseDouble(yText, path + " line " + (lineIndex + 1)));
                }
            }
            else
            {
                // Fallback for headerless / comment-header two-column CSV or XY exports.
                for (int lineIndex = firstLine; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex].Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//")) continue;
                    string[] tokens = line.Replace(",", " ").Replace(";", " ").Replace("\t", " ").Split(
                        new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 2) continue;
                    double x;
                    double y;
                    if (!double.TryParse(tokens[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) continue;
                    if (!double.TryParse(tokens[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) continue;
                    if (double.IsNaN(x) || double.IsInfinity(x) || double.IsNaN(y) || double.IsInfinity(y)) continue;
                    xs.Add(x);
                    ys.Add(y);
                }
                if (xs.Count == 0)
                {
                    throw new InvalidOperationException(path + ": " + L.T("expected columns 2theta_deg,intensity"));
                }
            }

            if (xs.Count < 3 || xs.Count != ys.Count)
            {
                throw new InvalidOperationException(path + ": " + L.T("at least three valid data points are required"));
            }
            double[] xArray = xs.ToArray();
            double[] yArray = ys.ToArray();
            Array.Sort(xArray, yArray);

            XrdScan scan = new XrdScan();
            scan.X = xArray;
            scan.Y = yArray;
            scan.Label = Path.GetFileNameWithoutExtension(path);
            scan.SourceFile = path;
            scan.Metadata["raw_version"] = "csv";
            scan.Metadata["points"] = xArray.Length.ToString(CultureInfo.InvariantCulture);
            return scan;
        }

        public static void WriteTwoColumnCsv(string path, double[] x, double[] y)
        {
            using (StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine("2theta_deg,intensity");
                for (int i = 0; i < x.Length; i++)
                {
                    writer.WriteLine(FormatInvariant(x[i]) + "," + FormatInvariant(y[i]));
                }
            }
        }

        public static void WriteCorrectedCsv(string path, double[] x, BaselineResult result)
        {
            using (StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true)))
            {
                writer.WriteLine("2theta_deg,intensity_original,intensity_baseline,intensity_corrected,intensity_smoothed");
                for (int i = 0; i < x.Length; i++)
                {
                    writer.WriteLine(
                        FormatInvariant(x[i]) + "," +
                        FormatInvariant(result.Original[i]) + "," +
                        FormatInvariant(result.Baseline[i]) + "," +
                        FormatInvariant(result.Corrected[i]) + "," +
                        FormatInvariant(result.Smoothed[i]));
                }
            }
        }

        private static string JsonEscape(string text)
        {
            if (text == null) return "";
            StringBuilder sb = new StringBuilder(text.Length + 8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"') sb.Append("\\\"");
                else if (c == '\\') sb.Append("\\\\");
                else if (c == '\n') sb.Append("\\n");
                else if (c == '\r') sb.Append("\\r");
                else if (c == '\t') sb.Append("\\t");
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            return sb.ToString();
        }

        public static void WriteMetadataJson(string path, XrdScan scan, int scanNumber, int scanCount)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            bool first = true;
            foreach (KeyValuePair<string, string> pair in scan.Metadata)
            {
                if (!first) sb.AppendLine(",");
                first = false;
                sb.Append("  \"").Append(JsonEscape(pair.Key)).Append("\": \"")
                  .Append(JsonEscape(pair.Value)).Append("\"");
            }
            if (!first) sb.AppendLine(",");
            sb.Append("  \"source_file\": \"").Append(JsonEscape(Path.GetFileName(scan.SourceFile))).AppendLine("\",");
            sb.Append("  \"scan_number\": ").Append(scanNumber.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("  \"scan_count\": ").Append(scanCount.ToString(CultureInfo.InvariantCulture)).AppendLine();
            sb.AppendLine("}");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        // ------------------------------------------------------------------
        // Batch conversion
        // ------------------------------------------------------------------

        private static string MakeRelative(string rootDir, string filePath)
        {
            string root = Path.GetFullPath(rootDir);
            if (!root.EndsWith(Path.DirectorySeparatorChar.ToString())) root += Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(filePath);
            if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                return full.Substring(root.Length);
            }
            return Path.GetFileName(full);
        }

        public static List<string> FindInputFiles(string inputDir, bool recursive)
        {
            SearchOption option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            string[] all = Directory.GetFiles(inputDir, "*.*", option);
            Dictionary<string, string> bestByKey = new Dictionary<string, string>();
            foreach (string file in all)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (!SuffixPriority.ContainsKey(ext)) continue;
                string key = Path.GetDirectoryName(file).ToLowerInvariant() + "|" +
                             Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                string existing;
                if (!bestByKey.TryGetValue(key, out existing)
                    || SuffixPriority[ext] < SuffixPriority[Path.GetExtension(existing).ToLowerInvariant()])
                {
                    bestByKey[key] = file;
                }
            }
            List<string> selected = bestByKey.Values.ToList();
            selected.Sort(StringComparer.OrdinalIgnoreCase);
            return selected;
        }

        public static XrdConvertSummary ConvertDirectory(
            string inputDir,
            string outputDir,
            bool recursive,
            bool writeMetadata,
            Action<string> log)
        {
            string inputFull = Path.GetFullPath(inputDir);
            string outputFull = Path.GetFullPath(outputDir);
            if (!Directory.Exists(inputFull))
            {
                throw new InvalidOperationException(L.T("Input folder does not exist: ") + inputFull);
            }
            Directory.CreateDirectory(outputFull);
            List<string> files = FindInputFiles(inputFull, recursive);
            XrdConvertSummary summary = new XrdConvertSummary();
            if (files.Count == 0)
            {
                if (log != null) log(L.F("No .brml/.raw/.xrdml files found in: {0}", inputFull));
                return summary;
            }
            foreach (string file in files)
            {
                try
                {
                    List<XrdScan> scans = ReadScans(file);
                    string relative = MakeRelative(inputFull, file);
                    string relativeDir = recursive ? Path.GetDirectoryName(relative) : "";
                    string targetDir = string.IsNullOrEmpty(relativeDir)
                        ? outputFull
                        : Path.Combine(outputFull, relativeDir);
                    Directory.CreateDirectory(targetDir);
                    string stem = Path.GetFileNameWithoutExtension(file);
                    for (int i = 0; i < scans.Count; i++)
                    {
                        string name = scans.Count == 1 ? stem : stem + "_scan" + (i + 1).ToString(CultureInfo.InvariantCulture);
                        string csvPath = Path.Combine(targetDir, name + ".csv");
                        WriteTwoColumnCsv(csvPath, scans[i].X, scans[i].Y);
                        summary.CsvCount++;
                        if (log != null)
                        {
                            log(L.F("{0} -> {1}: {2} points",
                                Path.GetFileName(file), name + ".csv", scans[i].X.Length));
                        }
                        if (writeMetadata)
                        {
                            string jsonPath = Path.Combine(targetDir, name + ".metadata.json");
                            WriteMetadataJson(jsonPath, scans[i], i + 1, scans.Count);
                        }
                    }
                }
                catch (Exception ex)
                {
                    summary.Failures.Add(new KeyValuePair<string, string>(Path.GetFileName(file), ex.Message));
                    if (log != null) log(L.F("[error] {0}: {1}", Path.GetFileName(file), ex.Message));
                }
            }
            return summary;
        }
    }
}
