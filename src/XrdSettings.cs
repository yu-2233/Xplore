using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Xplore
{
    internal sealed class XrdSettings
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
        public List<string> RecentFiles = new List<string>();
        public int MaxRecent = 10;
        public string Language = "zh";

        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Xplore");
                try { Directory.CreateDirectory(dir); } catch { }
                return Path.Combine(dir, "settings.json");
            }
        }

        private const long MaxSettingsFileBytes = 4L * 1024 * 1024;

        public static XrdSettings Load()
        {
            XrdSettings settings = new XrdSettings();
            try
            {
                if (!File.Exists(FilePath)) return settings;
                FileInfo info = new FileInfo(FilePath);
                if (info.Length > MaxSettingsFileBytes)
                {
                    throw new InvalidOperationException(L.T("Settings file is too large."));
                }
                string text = File.ReadAllText(FilePath, Encoding.UTF8);
                JsonValue root = Json.Parse(text);
                if (root.Kind != JsonValueKind.Object)
                {
                    throw new InvalidOperationException(L.T("Settings JSON must contain an object at the root."));
                }
                settings = FromJson(root, false);
                string validationError = Validate(settings);
                if (validationError != null)
                {
                    throw new InvalidOperationException(validationError);
                }
            }
            catch (Exception ex)
            {
                XrdLog.Error("Failed to load settings", ex);
                QuarantineInvalidSettings();
                return new XrdSettings();
            }
            return settings;
        }

        // Keep a copy of an unreadable/invalid settings file so saving the
        // fallback defaults on exit cannot destroy the only copy of it.
        private static void QuarantineInvalidSettings()
        {
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return;
                string directory = Path.GetDirectoryName(path);
                string backup = Path.Combine(directory,
                    "settings.invalid-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture) + ".json");
                File.Copy(path, backup, true);
                XrdLog.Info("Preserved invalid settings file as " + backup);
            }
            catch (Exception ex)
            {
                XrdLog.Error("Failed to preserve invalid settings file", ex);
            }
        }

        internal static XrdSettings FromJson(JsonValue root, bool strict)
        {
            if (root == null || root.Kind != JsonValueKind.Object)
            {
                if (strict) throw new InvalidOperationException(L.T("Settings must be a JSON object."));
                return new XrdSettings();
            }

            XrdSettings settings = new XrdSettings();
            settings.Method = ReadString(root, "method", settings.Method, strict);
            settings.Lambda = ReadDouble(root, "lambda", settings.Lambda, strict);
            settings.DiffOrder = ReadInt(root, "diffOrder", settings.DiffOrder, strict);
            settings.MaxIter = ReadInt(root, "maxIter", settings.MaxIter, strict);
            settings.Tol = ReadDouble(root, "tol", settings.Tol, strict);
            settings.PolyOrder = ReadInt(root, "polyOrder", settings.PolyOrder, strict);
            settings.Smooth = ReadBool(root, "smooth", settings.Smooth, strict);
            settings.SmoothWindow = ReadInt(root, "smoothWindow", settings.SmoothWindow, strict);
            settings.SmoothOrder = ReadInt(root, "smoothOrder", settings.SmoothOrder, strict);
            settings.MaxRecent = ReadInt(root, "maxRecent", settings.MaxRecent, strict);
            settings.Language = ReadString(root, "language", settings.Language, strict);

            List<string> recent = new List<string>();
            for (int i = 0; i < root.Properties.Count; i++)
            {
                string key = root.Properties[i].Key;
                JsonValue value = root.Properties[i].Value;
                if (key.Equals("recentFile", StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Kind != JsonValueKind.String)
                    {
                        if (strict) throw new InvalidOperationException(L.T("Setting 'recentFile' must be a string."));
                        continue;
                    }
                    AddRecentValue(recent, value.StringValue);
                }
                else if (key.Equals("recentFiles", StringComparison.OrdinalIgnoreCase))
                {
                    if (value.Kind != JsonValueKind.Array)
                    {
                        if (strict) throw new InvalidOperationException(L.T("Setting 'recentFiles' must be an array."));
                        continue;
                    }
                    for (int j = 0; j < value.Items.Count; j++)
                    {
                        if (value.Items[j].Kind != JsonValueKind.String)
                        {
                            if (strict) throw new InvalidOperationException(L.T("Every 'recentFiles' entry must be a string."));
                            continue;
                        }
                        AddRecentValue(recent, value.Items[j].StringValue);
                    }
                }
            }
            settings.RecentFiles = recent;
            int maxRecent = Math.Max(1, Math.Min(1000, settings.MaxRecent));
            while (settings.RecentFiles.Count > maxRecent) settings.RecentFiles.RemoveAt(settings.RecentFiles.Count - 1);
            return settings;
        }

        private static void AddRecentValue(List<string> recent, string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (!recent.Contains(path)) recent.Add(path);
        }

        private static JsonValue FindLast(JsonValue root, string key)
        {
            return root.GetLast(key);
        }

        private static string ReadString(JsonValue root, string key, string fallback, bool strict)
        {
            JsonValue value = FindLast(root, key);
            if (value == null) return fallback;
            if (value.Kind != JsonValueKind.String)
            {
                if (strict) throw new InvalidOperationException(L.F("Setting '{0}' must be a string.", key));
                return fallback;
            }
            return value.StringValue ?? "";
        }

        private static double ReadDouble(JsonValue root, string key, double fallback, bool strict)
        {
            JsonValue value = FindLast(root, key);
            if (value == null) return fallback;
            if (value.Kind != JsonValueKind.Number || double.IsNaN(value.NumberValue) || double.IsInfinity(value.NumberValue))
            {
                if (strict) throw new InvalidOperationException(L.F("Setting '{0}' must be a finite number.", key));
                return fallback;
            }
            return value.NumberValue;
        }

        private static int ReadInt(JsonValue root, string key, int fallback, bool strict)
        {
            JsonValue value = FindLast(root, key);
            if (value == null) return fallback;
            if (value.Kind != JsonValueKind.Number || double.IsNaN(value.NumberValue) ||
                double.IsInfinity(value.NumberValue) || value.NumberValue != Math.Floor(value.NumberValue) ||
                value.NumberValue < int.MinValue || value.NumberValue > int.MaxValue)
            {
                if (strict) throw new InvalidOperationException(L.F("Setting '{0}' must be a 32-bit integer.", key));
                return fallback;
            }
            return (int)value.NumberValue;
        }

        private static bool ReadBool(JsonValue root, string key, bool fallback, bool strict)
        {
            JsonValue value = FindLast(root, key);
            if (value == null) return fallback;
            if (value.Kind != JsonValueKind.Boolean)
            {
                if (strict) throw new InvalidOperationException(L.F("Setting '{0}' must be true or false.", key));
                return fallback;
            }
            return value.BoolValue;
        }

        // Returns null when valid, otherwise a user-facing validation error.
        internal static string Validate(XrdSettings settings)
        {
            if (settings == null) return L.T("Settings are missing.");
            if (string.IsNullOrEmpty(settings.Method) || !IsKnownMethod(settings.Method))
            {
                return L.F("Invalid baseline method: {0}", settings.Method ?? "");
            }
            if (double.IsNaN(settings.Lambda) || double.IsInfinity(settings.Lambda) ||
                settings.Lambda < 1e-12 || settings.Lambda > 1e100)
            {
                return L.T("Lambda must be a finite number between 1e-12 and 1e100.");
            }
            if (settings.DiffOrder < 1 || settings.DiffOrder > 3)
            {
                return L.T("Difference order must be 1, 2 or 3.");
            }
            if (settings.MaxIter < 1 || settings.MaxIter > XrdBaseline.MaxIterationCount)
            {
                return L.F("Max iterations must be between 1 and {0}.", XrdBaseline.MaxIterationCount);
            }
            if (double.IsNaN(settings.Tol) || double.IsInfinity(settings.Tol) ||
                settings.Tol < 1e-15 || settings.Tol > 1.0)
            {
                return L.T("Tolerance must be a finite number between 1e-15 and 1.");
            }
            if (settings.PolyOrder < 0 || settings.PolyOrder > XrdBaseline.MaxPolynomialOrder)
            {
                return L.F("Polynomial order must be between 0 and {0}.", XrdBaseline.MaxPolynomialOrder);
            }
            if (settings.SmoothWindow < 5 || settings.SmoothWindow > XrdBaseline.MaxSmoothWindow || settings.SmoothWindow % 2 == 0)
            {
                return L.F("Smooth window must be an odd integer between 5 and {0}.", XrdBaseline.MaxSmoothWindow);
            }
            if (settings.SmoothOrder < 1 || settings.SmoothOrder > XrdBaseline.MaxPolynomialOrder || settings.SmoothOrder >= settings.SmoothWindow)
            {
                return L.F("Smooth polynomial order must be between 1 and {0}, and smaller than the window.",
                    XrdBaseline.MaxPolynomialOrder);
            }
            if (settings.MaxRecent < 1 || settings.MaxRecent > 1000)
            {
                return L.T("Maximum recent-file count must be between 1 and 1000.");
            }
            if (settings.RecentFiles == null || settings.RecentFiles.Count > 1000 ||
                settings.RecentFiles.Count > settings.MaxRecent)
            {
                return L.T("Recent-file list is invalid or too large.");
            }
            for (int i = 0; i < settings.RecentFiles.Count; i++)
            {
                if (string.IsNullOrEmpty(settings.RecentFiles[i]))
                {
                    return L.T("Recent-file list contains an empty path.");
                }
            }
            if (string.IsNullOrEmpty(settings.Language) ||
                (!settings.Language.Equals("zh", StringComparison.OrdinalIgnoreCase) &&
                 !settings.Language.Equals("en", StringComparison.OrdinalIgnoreCase)))
            {
                return L.T("Language must be zh or en.");
            }
            return null;
        }

        private static bool IsKnownMethod(string method)
        {
            for (int i = 0; i < XrdBaseline.Methods.Length; i++)
            {
                if (string.Equals(method, XrdBaseline.Methods[i], StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public void Save()
        {
            try
            {
                string validationError = Validate(this);
                if (validationError != null) throw new InvalidOperationException(validationError);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                AppendJsonFields(sb, this, "  ", false);
                sb.AppendLine("}");
                AtomicFileUtility.WriteAllText(FilePath, sb.ToString(), new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                XrdLog.Error("Failed to save settings", ex);
            }
        }

        internal static void AppendJsonFields(StringBuilder sb, XrdSettings settings, string indent, bool trailingComma)
        {
            string validationError = Validate(settings);
            if (validationError != null) throw new InvalidOperationException(validationError);

            sb.Append(indent).Append("\"method\": ").Append(Json.Escape(settings.Method)).AppendLine(",");
            sb.Append(indent).Append("\"lambda\": ").Append(Json.Number(settings.Lambda)).AppendLine(",");
            sb.Append(indent).Append("\"diffOrder\": ").Append(settings.DiffOrder.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"maxIter\": ").Append(settings.MaxIter.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"tol\": ").Append(Json.Number(settings.Tol)).AppendLine(",");
            sb.Append(indent).Append("\"polyOrder\": ").Append(settings.PolyOrder.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"smooth\": ").Append(settings.Smooth ? "true" : "false").AppendLine(",");
            sb.Append(indent).Append("\"smoothWindow\": ").Append(settings.SmoothWindow.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"smoothOrder\": ").Append(settings.SmoothOrder.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"maxRecent\": ").Append(settings.MaxRecent.ToString(CultureInfo.InvariantCulture)).AppendLine(",");
            sb.Append(indent).Append("\"language\": ").Append(Json.Escape(settings.Language)).AppendLine(",");
            sb.Append(indent).Append("\"recentFiles\": [");
            for (int i = 0; i < settings.RecentFiles.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Json.Escape(settings.RecentFiles[i]));
            }
            sb.Append(']');
            if (trailingComma) sb.Append(',');
            sb.AppendLine();
        }

        public void AddRecent(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            if (RecentFiles == null) RecentFiles = new List<string>();
            RecentFiles.Remove(path);
            RecentFiles.Insert(0, path);
            int maxRecent = Math.Max(1, Math.Min(1000, MaxRecent));
            while (RecentFiles.Count > maxRecent) RecentFiles.RemoveAt(RecentFiles.Count - 1);
            // Drop missing files.
            for (int i = RecentFiles.Count - 1; i >= 0; i--)
            {
                if (!File.Exists(RecentFiles[i])) RecentFiles.RemoveAt(i);
            }
        }
    }
}
