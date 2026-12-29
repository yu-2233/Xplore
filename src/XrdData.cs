using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Xml;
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

    internal sealed class StagedFileWrite
    {
        public string TargetPath;
        public string TempPath;
        public string BackupPath;
        public bool Existed;
        public bool Installed;
    }

    internal static class AtomicFileUtility
    {
        private static string NewTempPath(string path)
        {
            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory)) directory = ".";
            return Path.Combine(
                directory,
                "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        }

        public static void WriteAllText(string path, string contents, Encoding encoding)
        {
            WriteText(path, encoding, delegate(StreamWriter writer)
            {
                writer.Write(contents);
            });
        }

        public static void WriteText(string path, Encoding encoding, Action<StreamWriter> writeAction)
        {
            string tempPath = StageText(path, encoding, writeAction);
            try
            {
                CommitStagedFile(tempPath, path);
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        public static string StageText(string path, Encoding encoding, Action<StreamWriter> writeAction)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException(L.T("File path is required."));
            if (writeAction == null) throw new ArgumentNullException("writeAction");
            string tempPath = NewTempPath(path);
            try
            {
                using (StreamWriter writer = new StreamWriter(tempPath, false, encoding ?? new UTF8Encoding(false)))
                {
                    writeAction(writer);
                }
                return tempPath;
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }
        }

        private static void CommitStagedFile(string tempPath, string fullPath)
        {
            if (File.Exists(fullPath))
            {
                File.Replace(tempPath, fullPath, null);
            }
            else
            {
                File.Move(tempPath, fullPath);
            }
        }

        public static void CommitPair(StagedFileWrite first, StagedFileWrite second)
        {
            StagedFileWrite[] writes = second == null ? new StagedFileWrite[] { first } : new StagedFileWrite[] { first, second };
            bool committed = false;
            try
            {
                for (int i = 0; i < writes.Length; i++)
                {
                    StagedFileWrite write = writes[i];
                    write.Existed = File.Exists(write.TargetPath);
                    if (write.Existed) File.Copy(write.TargetPath, write.BackupPath, false);
                    CommitStagedFile(write.TempPath, write.TargetPath);
                    write.Installed = true;
                }
                committed = true;
            }
            catch
            {
                for (int i = writes.Length - 1; i >= 0; i--)
                {
                    StagedFileWrite write = writes[i];
                    if (!write.Installed) continue;
                    try
                    {
                        if (write.Existed) File.Replace(write.BackupPath, write.TargetPath, null);
                        else File.Delete(write.TargetPath);
                        write.Installed = false;
                    }
                    catch (Exception rollbackError)
                    {
                        XrdLog.Error("Failed to roll back converted output " + write.TargetPath, rollbackError);
                    }
                }
                throw;
            }
            finally
            {
                for (int i = 0; i < writes.Length; i++)
                {
                    TryDelete(writes[i].TempPath);
                    // Keep the only surviving original if rollback itself failed.
                    if (committed || !writes[i].Installed) TryDelete(writes[i].BackupPath);
                }
            }
        }

        public static void DeleteStagingFiles(StagedFileWrite first, StagedFileWrite second)
        {
            StagedFileWrite[] writes = second == null ? new StagedFileWrite[] { first } : new StagedFileWrite[] { first, second };
            for (int i = 0; i < writes.Length; i++)
            {
                TryDelete(writes[i].TempPath);
                if (!writes[i].Installed) TryDelete(writes[i].BackupPath);
            }
        }

        private static void TryDelete(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    public static class XrdIO
    {
        private static readonly string[] XrdExtensions = { ".brml", ".raw", ".xrdml", ".csv", ".xy", ".ras", ".txt", ".xye" };
        private static readonly Dictionary<string, int> SuffixPriority = new Dictionary<string, int>
        {
            { ".brml", 0 }, { ".xrdml", 1 }, { ".raw", 2 }
        };

        private static readonly Encoding Latin1 = Encoding.GetEncoding(28591);
        private const int MaxBinaryPoints = 5000000;
        private const int MaxScansPerFile = 4096;
        private const long MaxRawTextBytes = 256L * 1024 * 1024;
        private const long MaxTextScanBytes = 64L * 1024 * 1024;
        private const long MaxXrdmlBytes = 512L * 1024 * 1024;
        private const int MaxXmlCharacters = 128 * 1024 * 1024;
        private const int MaxZipEntries = 1024;
        private const long MaxZipEntryBytes = 256L * 1024 * 1024;
        private const long MaxZipUncompressedBytes = 512L * 1024 * 1024;
        private const int MaxTotalScanPoints = 10000000;

        private static void EnsureFinite(double value, string context)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new InvalidOperationException(context + ": " + L.T("non-finite number"));
            }
        }

        private static float ReadFiniteSingle(byte[] data, long offset, string context)
        {
            if (offset < 0 || offset > (long)data.Length - 4)
            {
                throw new InvalidOperationException(context + ": " + L.T("truncated binary data"));
            }
            float value = BitConverter.ToSingle(data, (int)offset);
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new InvalidOperationException(context + ": " + L.T("non-finite number"));
            }
            return value;
        }

        private static double ReadFiniteDouble(byte[] data, long offset, string context)
        {
            if (offset < 0 || offset > (long)data.Length - 8)
            {
                throw new InvalidOperationException(context + ": " + L.T("truncated binary data"));
            }
            double value = BitConverter.ToDouble(data, (int)offset);
            EnsureFinite(value, context);
            return value;
        }

        private static uint ReadUInt32(byte[] data, long offset, string context)
        {
            if (offset < 0 || offset > (long)data.Length - 4)
            {
                throw new InvalidOperationException(context + ": " + L.T("truncated binary data"));
            }
            return BitConverter.ToUInt32(data, (int)offset);
        }

        private static double GeneratedCoordinate(double start, double step, int index, string context)
        {
            double value = start + (double)index * step;
            EnsureFinite(value, context);
            return value;
        }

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
            List<XrdScan> scans;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".brml") scans = ReadBrml(path);
            else if (ext == ".raw") scans = ReadRaw(path);
            else if (ext == ".xrdml") scans = ReadXrdml(path);
            else if (ext == ".csv" || ext == ".xy" || ext == ".xye" || ext == ".ras" || ext == ".txt") scans = new List<XrdScan> { ReadTextScan(path) };
            else throw new InvalidOperationException(L.F("Unsupported file type: {0}", ext));
            if (scans.Count > MaxScansPerFile)
            {
                throw new InvalidOperationException(path + ": " + L.T("excessive scan count"));
            }
            for (int i = 0; i < scans.Count; i++) SortScan(scans[i], path);
            return scans;
        }

        private static void SortScan(XrdScan scan, string path)
        {
            if (scan.X == null || scan.Y == null || scan.X.Length != scan.Y.Length || scan.X.Length == 0)
            {
                throw new InvalidOperationException(path + ": " + L.T("invalid or empty scan arrays"));
            }
            Array.Sort(scan.X, scan.Y);
            for (int i = 1; i < scan.X.Length; i++)
            {
                if (scan.X[i] == scan.X[i - 1])
                {
                    throw new InvalidOperationException(path + ": " + L.F("duplicate X value at point {0}", i + 1));
                }
                if (scan.X[i] < scan.X[i - 1])
                {
                    throw new InvalidOperationException(path + ": " + L.T("inconsistent X ordering"));
                }
            }
        }

        private static byte[] ReadBoundedBytes(string path, long maxBytes)
        {
            FileInfo info = new FileInfo(path);
            if (!info.Exists) throw new InvalidOperationException(path + ": " + L.T("file does not exist"));
            if (info.Length > maxBytes)
            {
                throw new InvalidOperationException(path + ": " + L.F("file exceeds the {0}-byte input limit", maxBytes));
            }
            return File.ReadAllBytes(path);
        }

        private static bool LooksLikeText(byte[] data)
        {
            if (data.Length == 0) return true;
            if (data.Length >= 2 && ((data[0] == 0xFF && data[1] == 0xFE) ||
                                     (data[0] == 0xFE && data[1] == 0xFF))) return true;
            int printable = 0;
            int controls = 0;
            for (int i = 0; i < data.Length; i++)
            {
                byte value = data[i];
                if (value == 0) return false;
                if (value == 0x09 || value == 0x0A || value == 0x0D || (value >= 0x20 && value <= 0x7E) || value >= 0xA0)
                {
                    printable++;
                }
                else
                {
                    controls++;
                }
            }
            // A few non-ASCII bytes are normal in Latin-1/UTF-8 text exports.
            return printable >= 0.95 * data.Length && controls <= 0.05 * data.Length;
        }

        private static XmlReaderSettings CreateXmlReaderSettings()
        {
            return new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxXmlCharacters
            };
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
            return ParseFloatList(text, context, MaxBinaryPoints);
        }

        private static List<double> ParseFloatList(string text, string context, int maxCount)
        {
            // Parse tokens incrementally instead of Replace(...).Split(...):
            // a large listPositions/intensities block must hit the point-count
            // limit before allocating an unbounded string array.
            List<double> result = new List<double>();
            if (string.IsNullOrEmpty(text)) return result;
            int i = 0;
            int n = text.Length;
            while (i < n)
            {
                while (i < n && IsFloatSeparator(text[i])) i++;
                if (i >= n) break;
                int start = i;
                while (i < n && !IsFloatSeparator(text[i])) i++;
                if (result.Count >= maxCount)
                {
                    throw new InvalidOperationException(context + ": " + L.T("excessive point count"));
                }
                result.Add(ParseDouble(text.Substring(start, i - start), context));
            }
            return result;
        }

        private static bool IsFloatSeparator(char c)
        {
            return c == ',' || c == ' ' || c == '\t' || c == '\r' || c == '\n';
        }

        private static string FormatInvariant(double value)
        {
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------
        // Bruker .brml
        // ------------------------------------------------------------------

        private sealed class BrmlReadContext
        {
            public long TotalBytesRead;
        }

        private sealed class BrmlEntryStream : Stream
        {
            private readonly Stream _inner;
            private readonly BrmlReadContext _context;
            private long _entryBytesRead;

            public BrmlEntryStream(Stream inner, BrmlReadContext context)
            {
                _inner = inner;
                _context = context;
            }

            public override bool CanRead { get { return true; } }
            public override bool CanSeek { get { return false; } }
            public override bool CanWrite { get { return false; } }
            public override long Length { get { throw new NotSupportedException(); } }
            public override long Position
            {
                get { throw new NotSupportedException(); }
                set { throw new NotSupportedException(); }
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                int read = _inner.Read(buffer, offset, count);
                _entryBytesRead += read;
                _context.TotalBytesRead += read;
                if (_entryBytesRead > MaxZipEntryBytes || _context.TotalBytesRead > MaxZipUncompressedBytes)
                {
                    throw new InvalidDataException(L.T("BRML uncompressed data exceeds the input limit."));
                }
                return read;
            }

            public override void Flush() { }
            public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
            public override void SetLength(long value) { throw new NotSupportedException(); }
            public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _inner.Dispose();
                base.Dispose(disposing);
            }
        }

        private static XDocument LoadZipXml(ZipArchiveEntry entry, BrmlReadContext context)
        {
            using (Stream stream = new BrmlEntryStream(entry.Open(), context))
            using (XmlReader reader = XmlReader.Create(stream, CreateXmlReaderSettings()))
            {
                return XDocument.Load(reader);
            }
        }

        private static List<XrdScan> ReadBrml(string path)
        {
            List<XrdScan> scans = new List<XrdScan>();
            FileInfo fileInfo = new FileInfo(path);
            if (fileInfo.Exists && fileInfo.Length > MaxXrdmlBytes)
            {
                throw new InvalidOperationException(path + ": " + L.T("file exceeds the input size limit"));
            }
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (ZipArchive archive = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                if (archive.Entries.Count > MaxZipEntries)
                {
                    throw new InvalidOperationException(path + ": " + L.T("BRML archive has too many members"));
                }
                List<ZipArchiveEntry> entries = archive.Entries.ToList();
                long declaredBytes = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].Length > MaxZipEntryBytes || entries[i].Length > MaxZipUncompressedBytes - declaredBytes)
                    {
                        throw new InvalidOperationException(path + ": " + L.T("BRML member exceeds the uncompressed size limit"));
                    }
                    declaredBytes += entries[i].Length;
                }
                BrmlReadContext readContext = new BrmlReadContext();
                long totalPoints = 0;
                ZipArchiveEntry container = entries.FirstOrDefault(
                    e => e.FullName.Equals("Experiment0/DataContainer.xml", StringComparison.OrdinalIgnoreCase));
                if (container == null)
                {
                    container = entries.FirstOrDefault(e => e.FullName.ToLowerInvariant().EndsWith("datacontainer.xml"));
                }

                Dictionary<string, string> shared = new Dictionary<string, string>();
                List<string> rawMembers = new List<string>();
                bool hasReferenceList = false;
                if (container != null)
                {
                    try
                    {
                        XDocument containerDoc = LoadZipXml(container, readContext);
                        shared = BrmlSharedMetadata(containerDoc);
                        rawMembers = BrmlRawMembersFromContainer(containerDoc, out hasReferenceList);
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException(path + ": " + ex.Message);
                    }
                }
                if (!hasReferenceList || rawMembers.Count == 0)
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
                    if (entry == null)
                    {
                        throw new InvalidOperationException(path + ": " +
                            L.F("BRML archive is missing referenced member {0}", member));
                    }
                    XDocument rawDoc;
                    try
                    {
                        rawDoc = LoadZipXml(entry, readContext);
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
                            totalPoints += scan.X.Length;
                            if (totalPoints > MaxTotalScanPoints || scans.Count >= MaxScansPerFile)
                            {
                                throw new InvalidOperationException(path + ": " + L.T("excessive BRML point or scan count"));
                            }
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

        private static List<string> BrmlRawMembersFromContainer(XDocument containerDoc, out bool hasReferenceList)
        {
            hasReferenceList = false;
            List<string> members = new List<string>();
            XElement root = containerDoc.Root;
            if (root == null) return members;
            XElement refList = FirstDesc(root, "RawDataReferenceList");
            if (refList == null) return members;
            hasReferenceList = true;
            // Return every referenced member, including ones that are absent
            // from the archive; the caller validates existence so an incomplete
            // manifest fails instead of silently falling back to unrelated files.
            foreach (XElement element in refList.Descendants())
            {
                string value = TextOf(element);
                if (value.Length > 0) members.Add(value);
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
                string experiment = lower.IndexOf('/') >= 0 ? lower.Substring(0, lower.IndexOf('/')) : lower;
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
            if (datums.Count > MaxBinaryPoints)
            {
                throw new InvalidOperationException(L.T("BRML route has an excessive datum count"));
            }
            if (datums.Count == 0) datums = Desc(route, "Datum").ToList();
            if (datums.Count > MaxBinaryPoints)
            {
                throw new InvalidOperationException(L.T("BRML route has an excessive datum count"));
            }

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

        private static string RawText(byte[] data, long start, long end)
        {
            if (start < 0 || end > data.Length || end <= start) return "";
            long stop = start;
            while (stop < end && data[(int)stop] != 0) stop++;
            if (stop - start > int.MaxValue) throw new InvalidOperationException(L.T("RAW text field is too large"));
            return Latin1.GetString(data, (int)start, (int)(stop - start)).Trim();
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
            byte[] data = ReadBoundedBytes(path, MaxRawTextBytes);
            if (DataStartsWith(data, "RAW2")) return ParseRaw2(path, data);
            if (DataStartsWith(data, "RAW4.00")) return ParseRaw4(path, data);
            if (DataStartsWith(data, "RAW1.01")) return ParseRaw1(path, data);
            Exception textError = null;
            if (LooksLikeText(data))
            {
                // Some vendors use .raw for plain-text exports. Prefer a
                // successful text parse, but retain known Rigaku layouts for
                // binary variants whose bytes happen to look text-like.
                try
                {
                    return new List<XrdScan> { ReadTextScan(path) };
                }
                catch (Exception ex)
                {
                    textError = ex;
                }
            }
            XrdScan rigaku = ParseRigakuRaw(path, data);
            if (rigaku != null) return new List<XrdScan> { rigaku };
            string magic = RawText(data, 0, Math.Min(data.Length, 8));
            string message = path + ": " + L.F("unsupported RAW header \"{0}\" (supported: RAW2, RAW4.00, RAW1.01, Rigaku binary, or text export)", magic);
            if (textError != null)
            {
                throw new InvalidOperationException(message + "; text parse failed: " + textError.Message, textError);
            }
            throw new InvalidOperationException(message);
        }

        private static List<XrdScan> ParseRaw2(string path, byte[] data)
        {
            // RAW2 layout (Bruker): "RAW2", int32 block count at offset 4,
            // block 0 header at offset 256. Each block starts with a uint16
            // header length and uint16 step count, followed by step (float) at
            // +12 and start 2theta (float) at +16; intensities follow the
            // block header as float32 values. Blocks may have different header
            // lengths and the next block starts right after this block's data.
            const int firstBlockOffset = 256;
            if (data.Length < firstBlockOffset + 18)
            {
                throw new InvalidOperationException(path + ": " + L.T("truncated RAW2 file"));
            }
            int blockCount = BitConverter.ToInt32(data, 4);
            if (blockCount <= 0 || blockCount > MaxScansPerFile)
            {
                throw new InvalidOperationException(path + ": " + L.T("invalid or excessive RAW2 scan count"));
            }
            List<XrdScan> scans = new List<XrdScan>(blockCount);
            long pos = firstBlockOffset;
            long totalPoints = 0;
            for (int block = 0; block < blockCount; block++)
            {
                if (pos < 0 || pos > (long)data.Length - 20)
                {
                    throw new InvalidOperationException(path + ": " + L.T("truncated RAW2 block header"));
                }
                int headLen = BitConverter.ToUInt16(data, (int)pos);
                int count = BitConverter.ToUInt16(data, (int)(pos + 2));
                if (headLen < 20 || count <= 0 || count > MaxBinaryPoints)
                {
                    throw new InvalidOperationException(path + ": " + L.T("invalid or excessive RAW2 point count"));
                }
                float start = ReadFiniteSingle(data, pos + 16, path + " RAW2 start");
                float step = ReadFiniteSingle(data, pos + 12, path + " RAW2 step");
                if (step == 0.0f)
                {
                    throw new InvalidOperationException(path + ": " + L.T("invalid RAW2 angle metadata"));
                }
                if ((long)headLen > (long)data.Length - pos ||
                    (long)count * 4 > (long)data.Length - (pos + headLen))
                {
                    throw new InvalidOperationException(path + ": " + L.T("truncated RAW2 intensity data"));
                }
                totalPoints += count;
                if (totalPoints > MaxTotalScanPoints)
                {
                    throw new InvalidOperationException(path + ": " + L.T("excessive total point count"));
                }
                long dataOffset = pos + headLen;
                double[] x = new double[count];
                double[] y = new double[count];
                for (int i = 0; i < count; i++)
                {
                    x[i] = GeneratedCoordinate(start, step, i, path + " RAW2 angle");
                    y[i] = ReadFiniteSingle(data, dataOffset + (long)i * 4, path + " RAW2 intensity");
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
                scans.Add(scan);
                pos = dataOffset + (long)count * 4;
            }
            return scans;
        }

        private static void Raw4Block(byte[] data, long offset, long limit, out uint kind, out long size)
        {
            if (offset < 0 || limit > data.Length || offset > limit - 8)
            {
                throw new InvalidOperationException(L.T("truncated RAW4 block header"));
            }
            kind = ReadUInt32(data, offset, "RAW4 block header");
            size = ReadUInt32(data, offset + 4, "RAW4 block length");
            if (size < 8 || size > limit - offset) throw new InvalidOperationException(L.T("invalid RAW4 block length"));
        }

        private static void ParseRaw4Source(byte[] data, long offset, Dictionary<string, string> source)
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
                double value = BitConverter.ToDouble(data, (int)(offset + 72 + i * 8));
                if (double.IsNaN(value) || double.IsInfinity(value) || value < 0) continue;
                if (value == 0 && keys[i] != "kalpha2_kalpha1_ratio") continue;
                source[keys[i]] = FormatInvariant(value);
            }
        }

        private static XrdScan ParseRaw4Range(byte[] data, long offset, int rangeIndex, Dictionary<string, string> source,
            ref long totalPoints, out long nextOffset)
        {
            if (offset < 0 || offset > (long)data.Length - 160) throw new InvalidOperationException(L.T("truncated RAW4 range header"));
            string mode = RawText(data, offset + 32, offset + 56);
            string normalizedMode = mode.Trim().ToLowerInvariant();
            bool coupledScan = normalizedMode.Contains("coupled");
            bool detectorScan = normalizedMode.Contains("detector");
            bool namedTwoTheta = normalizedMode.Contains("2theta") || normalizedMode.Contains("two theta") ||
                                 normalizedMode.Contains("twotheta");
            if (normalizedMode.Length > 0 && !(coupledScan || detectorScan || namedTwoTheta))
            {
                throw new InvalidOperationException(L.F(
                    "RAW4 range uses unsupported scan type '{0}'; only 2Theta scans can be imported.", mode));
            }
            double start = ReadFiniteDouble(data, offset + 72, "RAW4 range start");
            double step = ReadFiniteDouble(data, offset + 80, "RAW4 range step");
            long count = ReadUInt32(data, offset + 88, "RAW4 point count");
            float timeMs = BitConverter.ToSingle(data, (int)(offset + 92));
            float voltage = BitConverter.ToSingle(data, (int)(offset + 100));
            float current = BitConverter.ToSingle(data, (int)(offset + 104));
            long recordSize = ReadUInt32(data, offset + 136, "RAW4 record size");
            long driveSize = ReadUInt32(data, offset + 140, "RAW4 drive size");
            if (count <= 0 || count > MaxBinaryPoints || step == 0)
            {
                throw new InvalidOperationException(L.T("invalid or excessive RAW4 scan coordinates or point count"));
            }
            if (recordSize < 4) throw new InvalidOperationException(L.T("RAW4 records cannot contain an intensity value"));

            long drivesStart = offset + 160;
            if (driveSize > (long)data.Length - drivesStart) throw new InvalidOperationException(L.T("truncated RAW4 drive records"));
            long dataStart = drivesStart + driveSize;

            double? twoThetaDrive = null;
            long position = drivesStart;
            while (position < dataStart)
            {
                uint kind;
                long size;
                Raw4Block(data, position, dataStart, out kind, out size);
                if (kind == 50 && size >= 64)
                {
                    string name = RawText(data, position + 12, position + 36);
                    if (name == "2Theta")
                    {
                        double driveAngle = ReadFiniteDouble(data, position + 56, "RAW4 2Theta drive");
                        twoThetaDrive = driveAngle;
                    }
                }
                position += size;
            }
            if (coupledScan && twoThetaDrive.HasValue && Math.Abs(twoThetaDrive.Value - start) > 1e-6)
            {
                throw new InvalidOperationException(L.T("RAW4 2Theta drive contradicts the range start"));
            }

            if (recordSize > ((long)data.Length - dataStart) / count)
            {
                throw new InvalidOperationException(L.T("truncated RAW4 intensity data"));
            }
            long dataEnd = dataStart + count * recordSize;
            totalPoints += count;
            if (totalPoints > MaxTotalScanPoints)
            {
                throw new InvalidOperationException(L.T("excessive total point count"));
            }

            double[] x = new double[(int)count];
            double[] y = new double[(int)count];
            for (int i = 0; i < (int)count; i++)
            {
                x[i] = GeneratedCoordinate(start, step, i, "RAW4 angle");
                y[i] = ReadFiniteSingle(data, dataStart + (long)i * recordSize, "RAW4 intensity");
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
            if (data.Length < 61) throw new InvalidOperationException(path + ": " + L.T("truncated RAW4 header"));
            Dictionary<string, string> shared = new Dictionary<string, string>();
            shared["raw_version"] = "RAW4.00";
            string date = RawText(data, 12, 24);
            string time = RawText(data, 24, 34);
            if (date.Length > 0) shared["date"] = date;
            if (time.Length > 0) shared["time"] = time;

            Dictionary<string, string> source = new Dictionary<string, string>();
            List<XrdScan> scans = new List<XrdScan>();
            long totalPoints = 0;
            long offset = 61;
            while (offset >= 0 && offset <= (long)data.Length - 4)
            {
                uint kind = ReadUInt32(data, offset, "RAW4 header");
                if (kind == 0 || kind == 160)
                {
                    if (scans.Count >= MaxScansPerFile)
                    {
                        throw new InvalidOperationException(path + ": " + L.T("excessive scan count"));
                    }
                    long next;
                    XrdScan scan = ParseRaw4Range(data, offset, scans.Count, source, ref totalPoints, out next);
                    scans.Add(scan);
                    offset = next;
                    continue;
                }
                uint blockKind;
                long size;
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
            if (scans.Count == 0) throw new InvalidOperationException(path + ": " + L.T("RAW4 measurement range is missing"));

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
            if (data.Length < headerSize) throw new InvalidOperationException(path + ": " + L.T("truncated RAW1.01 header"));
            long rangeCountValue = ReadUInt32(data, 12, path + " RAW1 range count");
            if (rangeCountValue <= 0 || rangeCountValue > 4096)
            {
                throw new InvalidOperationException(path + ": " + L.T("invalid RAW1.01 range count"));
            }
            int rangeCount = (int)rangeCountValue;
            Dictionary<string, string> shared = new Dictionary<string, string>();
            shared["raw_version"] = "RAW1.01";
            string date = RawText(data, 0x10, 0x1A);
            string time = RawText(data, 0x1A, 0x24);
            if (date.Length > 0) shared["date"] = date;
            if (time.Length > 0) shared["time"] = time;

            List<XrdScan> scans = new List<XrdScan>();
            long totalPoints = 0;
            long offset = headerSize;
            for (int rangeIndex = 0; rangeIndex < rangeCount; rangeIndex++)
            {
                if (offset < 0 || offset > (long)data.Length - 260)
                {
                    throw new InvalidOperationException(path + ": " + L.T("truncated RAW1.01 range header") + " " + (rangeIndex + 1));
                }
                long rangeHeaderSize = ReadUInt32(data, offset, path + " RAW1 range header size");
                if (rangeHeaderSize < 260 || rangeHeaderSize > (long)data.Length - offset)
                {
                    throw new InvalidOperationException(path + ": " + L.T("invalid RAW1.01 range header size"));
                }
                long count = ReadUInt32(data, offset + 4, path + " RAW1 point count");
                double startTwoTheta = ReadFiniteDouble(data, offset + 16, path + " RAW1 start angle");
                double step = ReadFiniteDouble(data, offset + 176, path + " RAW1 angle step");
                float stepTime = BitConverter.ToSingle(data, (int)(offset + 192));
                uint scanType = ReadUInt32(data, offset + 196, path + " RAW1 scan type");
                uint voltage = ReadUInt32(data, offset + 224, path + " RAW1 voltage");
                uint current = ReadUInt32(data, offset + 228, path + " RAW1 current");
                double wavelength = BitConverter.ToDouble(data, (int)(offset + 240));
                uint varying = ReadUInt32(data, offset + 248, path + " RAW1 varying fields");
                long recordSize = ReadUInt32(data, offset + 252, path + " RAW1 record size");
                long extraSize = ReadUInt32(data, offset + 256, path + " RAW1 extra size");

                if (count <= 0 || count > MaxBinaryPoints || step == 0)
                {
                    throw new InvalidOperationException(path + ": " + L.T("invalid or excessive RAW1.01 scan coordinates"));
                }
                if (recordSize < 4) throw new InvalidOperationException(path + ": " + L.T("RAW1.01 record size is too small"));
                bool hasMeasuredAngle = (varying & 1) != 0;
                if (hasMeasuredAngle && recordSize < 12)
                {
                    throw new InvalidOperationException(path + ": " + L.T("RAW1.01 measured 2theta record is too small"));
                }
                if (extraSize > (long)data.Length - offset - rangeHeaderSize)
                {
                    throw new InvalidOperationException(path + ": " + L.T("truncated RAW1.01 extra data"));
                }
                long dataStart = offset + rangeHeaderSize + extraSize;
                if (recordSize > ((long)data.Length - dataStart) / count)
                {
                    throw new InvalidOperationException(path + ": " + L.T("truncated RAW1.01 intensity data"));
                }
                long dataEnd = dataStart + count * recordSize;
                totalPoints += count;
                if (totalPoints > MaxTotalScanPoints)
                {
                    throw new InvalidOperationException(path + ": " + L.T("excessive total point count"));
                }

                double[] x = new double[(int)count];
                double[] y = new double[(int)count];
                for (int i = 0; i < (int)count; i++)
                {
                    long record = dataStart + (long)i * recordSize;
                    y[i] = ReadFiniteSingle(data, record, path + " RAW1 intensity");
                    if (hasMeasuredAngle)
                    {
                        x[i] = ReadFiniteDouble(data, record + 4, path + " RAW1 measured angle");
                    }
                    else
                    {
                        x[i] = GeneratedCoordinate(startTwoTheta, step, i, path + " RAW1 angle");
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

        private static XrdScan ParseRigakuRaw(string path, byte[] data)
        {
            // Known Rigaku binary .raw layouts: (startAngle, endAngle, step, dataOffset).
            // Different instruments/firmware versions use slightly different headers.
            int[][] layouts =
            {
                new int[] { 0x0B92, 0x0B96, 0x0B9A, 0x0C56 },
                new int[] { 0x0B8E, 0x0B92, 0x0B96, 0x0C52 },
                new int[] { 0x0B96, 0x0B9A, 0x0B9E, 0x0C5A },
            };
            for (int l = 0; l < layouts.Length; l++)
            {
                try
                {
                    XrdScan scan = TryRigakuLayout(path, data, layouts[l][0], layouts[l][1], layouts[l][2], layouts[l][3]);
                    if (scan != null) return scan;
                }
                catch (InvalidOperationException)
                {
                    // This layout does not fit the file; try the next known layout.
                }
            }
            return null;
        }

        private static XrdScan TryRigakuLayout(string path, byte[] data, int startOff, int endOff, int stepOff, int dataOff)
        {
            if (dataOff < 0 || dataOff > data.Length - 4) return null;
            float start = ReadFiniteSingle(data, startOff, "Rigaku start angle");
            float end = ReadFiniteSingle(data, endOff, "Rigaku end angle");
            float step = ReadFiniteSingle(data, stepOff, "Rigaku angle step");
            if (end < start || step <= 0) return null;
            double pointCountValue = Math.Round((end - start) / step) + 1.0;
            if (double.IsNaN(pointCountValue) || double.IsInfinity(pointCountValue) ||
                pointCountValue < 3.0 || pointCountValue > MaxBinaryPoints) return null;
            int numPoints = (int)pointCountValue;
            if ((long)dataOff + (long)numPoints * 4 > data.Length) return null;
            return BuildRigakuScan(path, data, start, end, step, numPoints, dataOff);
        }

        private static XrdScan BuildRigakuScan(string path, byte[] data, float start, float end, float step, int numPoints, int dataOff)
        {
            if (numPoints < 3 || numPoints > MaxBinaryPoints || dataOff < 0 ||
                (long)dataOff + (long)numPoints * 4 > data.Length)
            {
                return null;
            }
            double[] x = new double[numPoints];
            double[] y = new double[numPoints];
            for (int i = 0; i < numPoints; i++)
            {
                x[i] = GeneratedCoordinate(start, step, i, "Rigaku angle");
                y[i] = ReadFiniteSingle(data, dataOff + (long)i * 4, "Rigaku intensity");
            }
            XrdScan scan = new XrdScan();
            scan.X = x;
            scan.Y = y;
            scan.Label = Path.GetFileNameWithoutExtension(path);
            scan.SourceFile = path;
            scan.Metadata["raw_version"] = "Rigaku raw";
            scan.Metadata["points"] = numPoints.ToString(System.Globalization.CultureInfo.InvariantCulture);
            scan.Metadata["start_deg"] = FormatInvariant(start);
            scan.Metadata["step_deg"] = FormatInvariant(step);
            return scan;
        }

        // ------------------------------------------------------------------
        // PANalytical .xrdml
        // ------------------------------------------------------------------

        private static List<double> XrdmlPositions(XElement positionElement, int pointCount, string axis)
        {
            if (pointCount <= 0 || pointCount > MaxBinaryPoints)
            {
                throw new InvalidOperationException(L.F("positions[{0}] has an invalid or excessive point count", axis));
            }
            XElement listed = Child(positionElement, "listPositions");
            if (listed != null)
            {
                List<double> values = ParseFloatList(TextOf(listed), "positions[" + axis + "]");
                if (values.Count != pointCount)
                {
                    throw new InvalidOperationException(
                        L.F("positions[{0}] has {1} values but {2} intensities", axis, values.Count, pointCount));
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
                        double value = start + (end - start) * i / (pointCount - 1);
                        EnsureFinite(value, "positions[" + axis + "]");
                        values.Add(value);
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

        private static bool IsTwoThetaAxisName(string axis)
        {
            string lower = (axis ?? "").Trim().ToLowerInvariant();
            return lower.Contains("2theta") || lower.Contains("twotheta");
        }

        private static List<double> XrdmlTwoTheta(XElement dataPoints, int pointCount, string fileName, int scanNumber)
        {
            List<XElement> positions = Children(dataPoints, "positions").ToList();
            for (int i = 0; i < positions.Count; i++)
            {
                string axis = Attr(positions[i], "axis");
                if (IsTwoThetaAxisName(axis))
                {
                    List<double> values = XrdmlPositions(positions[i], pointCount, axis);
                    if (values != null) return values;
                }
            }
            for (int i = 0; i < positions.Count; i++)
            {
                // Only axis-less position blocks may be used as a fallback;
                // a named non-2Theta axis (Omega, Phi, Chi, ...) must never be
                // silently reported as 2theta.
                string axis = Attr(positions[i], "axis");
                if (axis.Trim().Length == 0 && Child(positions[i], "commonPosition") == null)
                {
                    List<double> values = XrdmlPositions(positions[i], pointCount, axis);
                    if (values != null) return values;
                }
            }
            throw new InvalidOperationException(fileName + ": " + L.F("scan {0} has no usable 2Theta positions", scanNumber));
        }

        private static List<XrdScan> ReadXrdml(string path)
        {
            FileInfo fileInfo = new FileInfo(path);
            if (fileInfo.Exists && fileInfo.Length > MaxXrdmlBytes)
            {
                throw new InvalidOperationException(path + ": " + L.T("file exceeds the input size limit"));
            }
            XDocument doc;
            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (XmlReader reader = XmlReader.Create(stream, CreateXmlReaderSettings()))
                {
                    doc = XDocument.Load(reader);
                }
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
            if (scanElements.Count > MaxScansPerFile)
            {
                throw new InvalidOperationException(path + ": " + L.T("excessive scan count"));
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
            long totalPoints = 0;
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
                                fileName + ": " + L.F("scan {0} beamAttenuationFactors length does not match counts", scanNumber));
                        }
                        intensities = new List<double>(counts.Count);
                        for (int i = 0; i < counts.Count; i++)
                        {
                            double value = counts[i] * attenuation[i];
                            EnsureFinite(value, "scan " + scanNumber + " intensity");
                            intensities.Add(value);
                        }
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
                totalPoints += intensities.Count;
                if (totalPoints > MaxTotalScanPoints)
                {
                    throw new InvalidOperationException(fileName + ": " + L.T("excessive total point count"));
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
            byte[] bytes = ReadBoundedBytes(path, MaxTextScanBytes);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }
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

        private static bool IsTextComment(string line)
        {
            string trimmed = line.TrimStart();
            return trimmed.StartsWith("#") || trimmed.StartsWith("//") || trimmed.StartsWith("*") || trimmed.StartsWith(";");
        }

        private static string[] SplitTextFields(string line)
        {
            return line.Replace(",", " ").Replace(";", " ").Replace("\t", " ").Split(
                new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static XrdScan ReadTextScan(string path)
        {
            string text = DecodeTextFile(path);
            string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            int firstLine = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length > 0 && !IsTextComment(lines[i]))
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
            string[] xNames = { "2theta_deg", "2theta", "two_theta", "twotheta", "angle", "th", "2th" };
            string[] yNames = { "intensity", "intensity_original", "counts", "y", "i" };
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
                    if (line.Trim().Length == 0 || IsTextComment(line)) continue;
                    string[] fields = SplitCsvLine(line);
                    if (fields.Length <= Math.Max(xIndex, yIndex))
                    {
                        throw new InvalidOperationException(L.F("{0} line {1}: expected at least {2} columns, found {3}",
                            path, lineIndex + 1, Math.Max(xIndex, yIndex) + 1, fields.Length));
                    }
                    if (xs.Count >= MaxBinaryPoints)
                    {
                        throw new InvalidOperationException(path + ": " + L.T("excessive point count"));
                    }
                    xs.Add(ParseDouble(fields[xIndex].Trim(), path + " line " + (lineIndex + 1)));
                    ys.Add(ParseDouble(fields[yIndex].Trim(), path + " line " + (lineIndex + 1)));
                }
            }
            else
            {
                // Headerless / comment-header CSV, XY and Rigaku .ras exports.
                // Permit a bounded number of non-numeric header lines before
                // the first data row; after that every bad row is an error.
                int dataStart = firstLine;
                bool started = false;
                int headerLines = 0;
                for (int lineIndex = firstLine; lineIndex < lines.Length; lineIndex++)
                {
                    string line = lines[lineIndex];
                    if (line.Trim().Length == 0 || IsTextComment(line)) continue;
                    string[] tokens = SplitTextFields(line);
                    double firstValue;
                    bool numericFirst = tokens.Length > 0 && double.TryParse(
                        tokens[0], NumberStyles.Float, CultureInfo.InvariantCulture, out firstValue);
                    if (!started && !numericFirst)
                    {
                        if (++headerLines > 32)
                        {
                            throw new InvalidOperationException(L.F(
                                "{0} line {1}: too many non-numeric header lines before data", path, lineIndex + 1));
                        }
                        continue;
                    }
                    started = true;
                    if (tokens.Length < 2)
                    {
                        throw new InvalidOperationException(L.F("{0} line {1}: expected at least 2 columns, found {2}",
                            path, lineIndex + 1, tokens.Length));
                    }
                    if (xs.Count >= MaxBinaryPoints)
                    {
                        throw new InvalidOperationException(path + ": " + L.T("excessive point count"));
                    }
                    string context = path + " line " + (lineIndex + 1);
                    xs.Add(ParseDouble(tokens[0], context));
                    ys.Add(ParseDouble(tokens[1], context));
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
            AtomicFileUtility.WriteText(path, new UTF8Encoding(true), delegate(StreamWriter writer)
            {
                writer.WriteLine("2theta_deg,intensity");
                for (int i = 0; i < x.Length; i++)
                {
                    writer.WriteLine(FormatInvariant(x[i]) + "," + FormatInvariant(y[i]));
                }
            });
        }

        public static void WriteCorrectedCsv(string path, double[] x, BaselineResult result)
        {
            AtomicFileUtility.WriteText(path, new UTF8Encoding(true), delegate(StreamWriter writer)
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
            });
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

        private static string BuildMetadataJson(XrdScan scan, int scanNumber, int scanCount)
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
            return sb.ToString();
        }

        public static void WriteMetadataJson(string path, XrdScan scan, int scanNumber, int scanCount)
        {
            AtomicFileUtility.WriteAllText(path, BuildMetadataJson(scan, scanNumber, scanCount), new UTF8Encoding(false));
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
            return FindInputFiles(inputDir, recursive, CancellationToken.None);
        }

        private static List<string> FindInputFiles(string inputDir, bool recursive, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            SearchOption option = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            Dictionary<string, string> bestByKey = new Dictionary<string, string>();
            foreach (string file in Directory.EnumerateFiles(inputDir, "*.*", option))
            {
                token.ThrowIfCancellationRequested();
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
            token.ThrowIfCancellationRequested();
            selected.Sort(StringComparer.OrdinalIgnoreCase);
            token.ThrowIfCancellationRequested();
            return selected;
        }

        public static XrdConvertSummary ConvertDirectory(
            string inputDir,
            string outputDir,
            bool recursive,
            bool writeMetadata,
            Action<string> log)
        {
            return ConvertDirectory(inputDir, outputDir, recursive, writeMetadata, log, false, CancellationToken.None);
        }

        public static XrdConvertSummary ConvertDirectory(
            string inputDir,
            string outputDir,
            bool recursive,
            bool writeMetadata,
            Action<string> log,
            bool overwriteExisting)
        {
            return ConvertDirectory(inputDir, outputDir, recursive, writeMetadata, log, overwriteExisting, CancellationToken.None);
        }

        public static XrdConvertSummary ConvertDirectory(
            string inputDir,
            string outputDir,
            bool recursive,
            bool writeMetadata,
            Action<string> log,
            bool overwriteExisting,
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string inputFull = Path.GetFullPath(inputDir);
            string outputFull = Path.GetFullPath(outputDir);
            if (!Directory.Exists(inputFull))
            {
                throw new InvalidOperationException(L.T("Input folder does not exist: ") + inputFull);
            }
            token.ThrowIfCancellationRequested();
            Directory.CreateDirectory(outputFull);
            token.ThrowIfCancellationRequested();
            List<string> files = FindInputFiles(inputFull, recursive, token);
            XrdConvertSummary summary = new XrdConvertSummary();
            if (files.Count == 0)
            {
                token.ThrowIfCancellationRequested();
                if (log != null) log(L.F("No .brml/.raw/.xrdml files found in: {0}", inputFull));
                return summary;
            }
            HashSet<string> claimedOutputs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    token.ThrowIfCancellationRequested();
                    List<XrdScan> scans = ReadScans(file);
                    token.ThrowIfCancellationRequested();
                    string relative = MakeRelative(inputFull, file);
                    string relativeDir = recursive ? Path.GetDirectoryName(relative) : "";
                    string targetDir = string.IsNullOrEmpty(relativeDir)
                        ? outputFull
                        : Path.Combine(outputFull, relativeDir);
                    Directory.CreateDirectory(targetDir);
                    string stem = Path.GetFileNameWithoutExtension(file);
                    for (int i = 0; i < scans.Count; i++)
                    {
                        token.ThrowIfCancellationRequested();
                        string baseName = scans.Count == 1 ? stem : stem + "_scan" + (i + 1).ToString(CultureInfo.InvariantCulture);
                        string outputName = baseName;
                        string csvPath = Path.Combine(targetDir, outputName + ".csv");
                        string jsonPath = writeMetadata ? Path.Combine(targetDir, outputName + ".metadata.json") : null;
                        int collision = 1;
                        while (claimedOutputs.Contains(csvPath) || (jsonPath != null && claimedOutputs.Contains(jsonPath)))
                        {
                            // Another input in this run already claimed this output
                            // name (e.g. sample.brml scan 1 -> sample_scan1.csv and a
                            // separate sample_scan1.raw). Disambiguate instead of
                            // silently overwriting or skipping a distinct result.
                            string extTag = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
                            if (extTag.Length == 0) extTag = "alt";
                            outputName = baseName + "_" + extTag +
                                (collision == 1 ? "" : "_" + collision.ToString(CultureInfo.InvariantCulture));
                            csvPath = Path.Combine(targetDir, outputName + ".csv");
                            jsonPath = writeMetadata ? Path.Combine(targetDir, outputName + ".metadata.json") : null;
                            collision++;
                        }
                        if (!overwriteExisting && (File.Exists(csvPath) || (jsonPath != null && File.Exists(jsonPath))))
                        {
                            string existing = File.Exists(csvPath) ? csvPath : jsonPath;
                            if (log != null)
                            {
                                log(L.F("[skip] {0}: target already exists (overwrite disabled): {1}",
                                    Path.GetFileName(file), existing));
                            }
                            continue;
                        }
                        claimedOutputs.Add(csvPath);
                        if (jsonPath != null) claimedOutputs.Add(jsonPath);

                        StagedFileWrite csvWrite = NewStagedFile(csvPath);
                        StagedFileWrite jsonWrite = jsonPath == null ? null : NewStagedFile(jsonPath);
                        try
                        {
                            // Stage both outputs before touching either destination.
                            // This catches serialization/write failures without
                            // leaving a new CSV next to an old metadata JSON.
                            token.ThrowIfCancellationRequested();
                            csvWrite.TempPath = AtomicFileUtility.StageText(csvPath, new UTF8Encoding(true),
                                delegate(StreamWriter writer)
                                {
                                    writer.WriteLine("2theta_deg,intensity");
                                    for (int p = 0; p < scans[i].X.Length; p++)
                                    {
                                        writer.WriteLine(FormatInvariant(scans[i].X[p]) + "," + FormatInvariant(scans[i].Y[p]));
                                    }
                                });
                            token.ThrowIfCancellationRequested();
                            if (jsonWrite != null)
                            {
                                string metadata = BuildMetadataJson(scans[i], i + 1, scans.Count);
                                token.ThrowIfCancellationRequested();
                                jsonWrite.TempPath = AtomicFileUtility.StageText(jsonPath, new UTF8Encoding(false),
                                    delegate(StreamWriter writer) { writer.Write(metadata); });
                                token.ThrowIfCancellationRequested();
                            }
                            AtomicFileUtility.CommitPair(csvWrite, jsonWrite);
                            token.ThrowIfCancellationRequested();
                        }
                        finally
                        {
                            AtomicFileUtility.DeleteStagingFiles(csvWrite, jsonWrite);
                        }
                        summary.CsvCount++;
                        token.ThrowIfCancellationRequested();
                        if (log != null)
                        {
                            log(L.F("{0} -> {1}: {2} points",
                                Path.GetFileName(file), outputName + ".csv", scans[i].X.Length));
                        }
                    }
                    token.ThrowIfCancellationRequested();
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    summary.Failures.Add(new KeyValuePair<string, string>(Path.GetFileName(file), ex.Message));
                    if (log != null) log(L.F("[error] {0}: {1}", Path.GetFileName(file), ex.Message));
                }
                token.ThrowIfCancellationRequested();
            }
            token.ThrowIfCancellationRequested();
            return summary;
        }

        private static StagedFileWrite NewStagedFile(string path)
        {
            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory)) directory = ".";
            string suffix = "." + Guid.NewGuid().ToString("N");
            return new StagedFileWrite
            {
                TargetPath = fullPath,
                TempPath = Path.Combine(directory, "." + Path.GetFileName(fullPath) + suffix + ".tmp"),
                BackupPath = Path.Combine(directory, "." + Path.GetFileName(fullPath) + suffix + ".bak")
            };
        }
    }
}
