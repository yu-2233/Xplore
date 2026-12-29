using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Xplore
{
    internal sealed class XrdProjectData
    {
        public string ProjectFilePath = "";
        public string DataFilePath = "";
        public XrdSettings Settings = new XrdSettings();
    }

    internal static class XrdProject
    {
        private const long MaxProjectFileBytes = 4L * 1024 * 1024;
        public static void Save(IWin32Window owner, string dataFilePath, XrdSettings settings)
        {
            if (string.IsNullOrEmpty(dataFilePath))
            {
                MessageBox.Show(owner, L.T("No XRD data loaded."), L.T("Save project"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = L.T("Save project");
                dlg.Filter = "Xplore project (*.xplore.json)|*.xplore.json|All files (*.*)|*.*";
                dlg.FileName = Path.GetFileNameWithoutExtension(dataFilePath) + ".xplore.json";
                if (dlg.ShowDialog(owner) != DialogResult.OK) return;
                try
                {
                    string targetPath = dlg.FileName;
                    if (!targetPath.EndsWith(".xplore.json", StringComparison.OrdinalIgnoreCase))
                    {
                        targetPath += ".xplore.json";
                    }
                    Save(targetPath, dataFilePath, settings);
                    MessageBox.Show(owner, L.T("Project saved."), L.T("Save project"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    XrdLog.Error("Save project failed", ex);
                    MessageBox.Show(owner, ex.Message, L.T("Save project failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        // Non-dialog overload used by callers that already know the target path.
        public static void Save(string projectFilePath, string dataFilePath, XrdSettings settings)
        {
            if (string.IsNullOrEmpty(projectFilePath)) throw new ArgumentException(L.T("Project path is required."));
            if (string.IsNullOrEmpty(dataFilePath)) throw new ArgumentException(L.T("Data file path is required."));
            string fullProjectPath = Path.GetFullPath(projectFilePath);
            string fullDataPath = Path.GetFullPath(dataFilePath);
            if (!fullProjectPath.EndsWith(".xplore.json", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(L.T("Project file name must end with .xplore.json."));
            }
            if (string.Equals(fullProjectPath, fullDataPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(L.T("Project path must not overwrite the source XRD data file."));
            }
            string validationError = XrdSettings.Validate(settings);
            if (validationError != null) throw new InvalidOperationException(validationError);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.Append("  \"dataFile\": ").Append(Json.Escape(MakePortableDataPath(fullProjectPath, fullDataPath))).AppendLine(",");
            sb.AppendLine("  \"settings\": {");
            AppendProcessingJsonFields(sb, settings);
            sb.AppendLine("  }");
            sb.AppendLine("}");
            AtomicFileUtility.WriteAllText(fullProjectPath, sb.ToString(), new UTF8Encoding(false));
        }

        // Store a path relative to the project when possible so a project folder
        // containing its data can be moved or shared. Fall back to the absolute
        // path when the data is on another volume or cannot be made relative.
        private static string MakePortableDataPath(string projectFilePath, string fullDataPath)
        {
            try
            {
                string projectDirectory = Path.GetDirectoryName(Path.GetFullPath(projectFilePath));
                if (string.IsNullOrEmpty(projectDirectory)) return fullDataPath;
                string directoryWithSeparator = projectDirectory.EndsWith(
                    Path.DirectorySeparatorChar.ToString()) ? projectDirectory : projectDirectory + Path.DirectorySeparatorChar;
                Uri directoryUri = new Uri(directoryWithSeparator);
                Uri dataUri = new Uri(fullDataPath);
                if (!directoryUri.IsFile || !dataUri.IsFile ||
                    !string.Equals(directoryUri.Host, dataUri.Host, StringComparison.OrdinalIgnoreCase))
                {
                    return fullDataPath;
                }
                Uri relative = directoryUri.MakeRelativeUri(dataUri);
                if (relative.IsAbsoluteUri) return fullDataPath;
                string relativePath = Uri.UnescapeDataString(relative.ToString())
                    .Replace('/', Path.DirectorySeparatorChar);
                return string.IsNullOrEmpty(relativePath) ? fullDataPath : relativePath;
            }
            catch (UriFormatException)
            {
                return fullDataPath;
            }
        }

        // Projects are shareable: persist only processing parameters, never
        // recent local paths, the recent-file limit, or UI language preferences.
        private static void AppendProcessingJsonFields(StringBuilder sb, XrdSettings settings)
        {
            sb.Append("    \"method\": ").Append(Json.Escape(settings.Method)).AppendLine(",");
            sb.Append("    \"lambda\": ").Append(Json.Number(settings.Lambda)).AppendLine(",");
            sb.Append("    \"diffOrder\": ").Append(settings.DiffOrder.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("    \"maxIter\": ").Append(settings.MaxIter.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("    \"tol\": ").Append(Json.Number(settings.Tol)).AppendLine(",");
            sb.Append("    \"polyOrder\": ").Append(settings.PolyOrder.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("    \"smooth\": ").Append(settings.Smooth ? "true" : "false").AppendLine(",");
            sb.Append("    \"smoothWindow\": ").Append(settings.SmoothWindow.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append("    \"smoothOrder\": ").Append(settings.SmoothOrder.ToString(CultureInfo.InvariantCulture)).AppendLine();
        }

        public static XrdProjectData LoadProject(IWin32Window owner)
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = L.T("Open project");
                dlg.Filter = "Xplore project (*.xplore.json)|*.xplore.json|All files (*.*)|*.*";
                if (dlg.ShowDialog(owner) != DialogResult.OK) return null;
                try
                {
                    return LoadProject(dlg.FileName);
                }
                catch (Exception ex)
                {
                    XrdLog.Error("Load project failed", ex);
                    MessageBox.Show(owner, ex.Message, L.T("Load project failed"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }
            }
        }

        // Parses the complete project, including all persisted settings.
        public static XrdProjectData LoadProject(string projectFilePath)
        {
            if (string.IsNullOrEmpty(projectFilePath) || !File.Exists(projectFilePath))
            {
                throw new InvalidOperationException(L.T("Project file does not exist."));
            }
            FileInfo projectInfo = new FileInfo(projectFilePath);
            if (projectInfo.Length > MaxProjectFileBytes)
            {
                throw new InvalidOperationException(L.T("Project file is too large."));
            }
            string text = File.ReadAllText(projectFilePath, Encoding.UTF8);
            JsonValue root = Json.Parse(text);
            if (root.Kind != JsonValueKind.Object)
            {
                throw new InvalidOperationException(L.T("Project JSON must contain an object at the root."));
            }

            JsonValue dataFileValue = root.GetLast("dataFile");
            if (dataFileValue == null || dataFileValue.Kind != JsonValueKind.String ||
                string.IsNullOrEmpty(dataFileValue.StringValue))
            {
                throw new InvalidOperationException(L.T("Project JSON is missing a valid dataFile string."));
            }

            string fullProjectPath = Path.GetFullPath(projectFilePath);
            string dataFilePath = dataFileValue.StringValue;
            if (!Path.IsPathRooted(dataFilePath))
            {
                string projectDirectory = Path.GetDirectoryName(fullProjectPath);
                dataFilePath = Path.Combine(projectDirectory ?? "", dataFilePath);
            }
            dataFilePath = Path.GetFullPath(dataFilePath);

            JsonValue settingsValue = root.GetLast("settings");
            JsonValue settingsObject = root;
            if (settingsValue != null)
            {
                if (settingsValue.Kind != JsonValueKind.Object)
                {
                    throw new InvalidOperationException(L.T("Project setting 'settings' must be a JSON object."));
                }
                settingsObject = settingsValue;
            }
            XrdSettings settings = XrdSettings.FromJson(settingsObject, true);
            string validationError = XrdSettings.Validate(settings);
            if (validationError != null)
            {
                throw new InvalidOperationException(L.T("Invalid project settings: ") + validationError);
            }

            return new XrdProjectData
            {
                ProjectFilePath = fullProjectPath,
                DataFilePath = dataFilePath,
                Settings = settings
            };
        }

        // Compatibility entry point for UI code that only needs the data path.
        public static string LoadDataFile(IWin32Window owner)
        {
            XrdProjectData project = LoadProject(owner);
            return project == null ? null : project.DataFilePath;
        }
    }

    internal enum JsonValueKind
    {
        Null,
        Boolean,
        Number,
        String,
        Array,
        Object
    }

    internal sealed class JsonValue
    {
        public JsonValueKind Kind = JsonValueKind.Null;
        public string StringValue = "";
        public double NumberValue;
        public bool BoolValue;
        public readonly List<JsonValue> Items = new List<JsonValue>();
        public readonly List<KeyValuePair<string, JsonValue>> Properties = new List<KeyValuePair<string, JsonValue>>();

        public JsonValue GetLast(string name)
        {
            for (int i = Properties.Count - 1; i >= 0; i--)
            {
                if (string.Equals(Properties[i].Key, name, StringComparison.OrdinalIgnoreCase))
                {
                    return Properties[i].Value;
                }
            }
            return null;
        }
    }

    // Small strict JSON parser. The project targets .NET Framework without a
    // System.Json/DataContract reference, so this keeps project/settings files
    // self-contained while still handling escapes, arrays and nested objects.
    internal static class Json
    {
        public static JsonValue Parse(string text)
        {
            if (text == null) throw new InvalidOperationException(L.T("JSON text is null."));
            Parser parser = new Parser(text);
            JsonValue value = parser.ParseValue(0);
            parser.SkipWhitespace();
            if (parser.Position != text.Length) parser.Fail(L.T("Unexpected trailing content."));
            return value;
        }

        public static string Escape(string text)
        {
            if (text == null) return "\"\"";
            StringBuilder sb = new StringBuilder(text.Length + 8);
            sb.Append('"');
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20 || c > 0x7e)
                        {
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        public static string Number(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new InvalidOperationException(L.T("JSON cannot represent a non-finite number."));
            }
            return value.ToString("G17", CultureInfo.InvariantCulture);
        }

        private sealed class Parser
        {
            private readonly string _text;
            public int Position;

            public Parser(string text)
            {
                _text = text;
            }

            public void Fail(string message)
            {
                int line = 1;
                for (int i = 0; i < Position && i < _text.Length; i++)
                {
                    if (_text[i] == '\n') line++;
                }
                throw new InvalidOperationException(L.F("Invalid JSON at line {0}, column {1}: {2}", line, Position + 1, message));
            }

            public void SkipWhitespace()
            {
                while (Position < _text.Length)
                {
                    char c = _text[Position];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n') Position++;
                    else break;
                }
            }

            public JsonValue ParseValue(int depth)
            {
                if (depth > 64) Fail(L.T("JSON nesting is too deep."));
                SkipWhitespace();
                if (Position >= _text.Length) Fail(L.T("Expected a value."));
                char c = _text[Position];
                if (c == '{') return ParseObject(depth + 1);
                if (c == '[') return ParseArray(depth + 1);
                if (c == '"') return new JsonValue { Kind = JsonValueKind.String, StringValue = ParseString() };
                if (c == 't') return ParseLiteral("true", JsonValueKind.Boolean, true);
                if (c == 'f') return ParseLiteral("false", JsonValueKind.Boolean, false);
                if (c == 'n') return ParseLiteral("null", JsonValueKind.Null, false);
                if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                Fail(L.T("Expected a value."));
                return null;
            }

            private JsonValue ParseLiteral(string literal, JsonValueKind kind, bool boolValue)
            {
                if (Position + literal.Length > _text.Length ||
                    string.CompareOrdinal(_text, Position, literal, 0, literal.Length) != 0)
                {
                    Fail(L.F("Expected '{0}'.", literal));
                }
                Position += literal.Length;
                JsonValue value = new JsonValue { Kind = kind, BoolValue = boolValue };
                return value;
            }

            private JsonValue ParseObject(int depth)
            {
                Position++; // {
                JsonValue value = new JsonValue { Kind = JsonValueKind.Object };
                SkipWhitespace();
                if (Position < _text.Length && _text[Position] == '}')
                {
                    Position++;
                    return value;
                }
                while (true)
                {
                    SkipWhitespace();
                    if (Position >= _text.Length || _text[Position] != '"') Fail(L.T("Expected an object property name."));
                    string name = ParseString();
                    SkipWhitespace();
                    if (Position >= _text.Length || _text[Position] != ':') Fail(L.T("Expected ':' after property name."));
                    Position++;
                    JsonValue child = ParseValue(depth);
                    value.Properties.Add(new KeyValuePair<string, JsonValue>(name, child));
                    SkipWhitespace();
                    if (Position >= _text.Length) Fail(L.T("Unterminated object."));
                    char c = _text[Position++];
                    if (c == '}') return value;
                    if (c != ',') Fail(L.T("Expected ',' or '}' in object."));
                }
            }

            private JsonValue ParseArray(int depth)
            {
                Position++; // [
                JsonValue value = new JsonValue { Kind = JsonValueKind.Array };
                SkipWhitespace();
                if (Position < _text.Length && _text[Position] == ']')
                {
                    Position++;
                    return value;
                }
                while (true)
                {
                    value.Items.Add(ParseValue(depth));
                    SkipWhitespace();
                    if (Position >= _text.Length) Fail(L.T("Unterminated array."));
                    char c = _text[Position++];
                    if (c == ']') return value;
                    if (c != ',') Fail(L.T("Expected ',' or ']' in array."));
                }
            }

            private string ParseString()
            {
                Position++; // opening quote
                StringBuilder sb = new StringBuilder();
                while (Position < _text.Length)
                {
                    char c = _text[Position++];
                    if (c == '"') return sb.ToString();
                    if (c < 0x20) Fail(L.T("Unescaped control character in string."));
                    if (c != '\\')
                    {
                        sb.Append(c);
                        continue;
                    }
                    if (Position >= _text.Length) Fail(L.T("Unterminated string escape."));
                    char escaped = _text[Position++];
                    switch (escaped)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (Position + 4 > _text.Length) Fail(L.T("Incomplete Unicode escape."));
                            int code = 0;
                            for (int i = 0; i < 4; i++)
                            {
                                char hex = _text[Position++];
                                int digit;
                                if (hex >= '0' && hex <= '9') digit = hex - '0';
                                else if (hex >= 'a' && hex <= 'f') digit = hex - 'a' + 10;
                                else if (hex >= 'A' && hex <= 'F') digit = hex - 'A' + 10;
                                else { Fail(L.T("Invalid Unicode escape.")); return null; }
                                code = code * 16 + digit;
                            }
                            sb.Append((char)code);
                            break;
                        default:
                            Fail(L.T("Invalid string escape."));
                            break;
                    }
                }
                Fail(L.T("Unterminated string."));
                return null;
            }

            private JsonValue ParseNumber()
            {
                int start = Position;
                if (_text[Position] == '-') Position++;
                if (Position >= _text.Length) Fail(L.T("Incomplete number."));
                if (_text[Position] == '0')
                {
                    Position++;
                    if (Position < _text.Length && _text[Position] >= '0' && _text[Position] <= '9')
                    {
                        Fail(L.T("Leading zero in number."));
                    }
                }
                else if (_text[Position] >= '1' && _text[Position] <= '9')
                {
                    while (Position < _text.Length && _text[Position] >= '0' && _text[Position] <= '9') Position++;
                }
                else
                {
                    Fail(L.T("Invalid number."));
                }
                if (Position < _text.Length && _text[Position] == '.')
                {
                    Position++;
                    int digits = Position;
                    while (Position < _text.Length && _text[Position] >= '0' && _text[Position] <= '9') Position++;
                    if (digits == Position) Fail(L.T("Expected digits after decimal point."));
                }
                if (Position < _text.Length && (_text[Position] == 'e' || _text[Position] == 'E'))
                {
                    Position++;
                    if (Position < _text.Length && (_text[Position] == '+' || _text[Position] == '-')) Position++;
                    int digits = Position;
                    while (Position < _text.Length && _text[Position] >= '0' && _text[Position] <= '9') Position++;
                    if (digits == Position) Fail(L.T("Expected exponent digits."));
                }
                string token = _text.Substring(start, Position - start);
                double number;
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out number) ||
                    double.IsNaN(number) || double.IsInfinity(number))
                {
                    Fail(L.T("Number is outside the finite JSON range."));
                }
                return new JsonValue { Kind = JsonValueKind.Number, NumberValue = number };
            }
        }
    }
}
