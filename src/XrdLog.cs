using System;
using System.IO;
using System.Text;

namespace Xplore
{
    internal static class XrdLog
    {
        private static readonly object _lock = new object();
        private static string _path;

        public static string FilePath
        {
            get
            {
                if (_path == null)
                {
                    string dir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "Xplore");
                    try { Directory.CreateDirectory(dir); } catch { }
                    _path = Path.Combine(dir, "xplore.log");
                }
                return _path;
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message, null);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", message, ex);
        }

        public static void Error(Exception ex)
        {
            Write("ERROR", ex == null ? "" : ex.Message, ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                sb.Append(" [").Append(level).Append("] ");
                if (!string.IsNullOrEmpty(message)) sb.Append(message);
                if (ex != null)
                {
                    sb.AppendLine();
                    sb.Append(ex);
                }
                sb.AppendLine();
                lock (_lock)
                {
                    File.AppendAllText(FilePath, sb.ToString(), Encoding.UTF8);
                }
            }
            catch
            {
                // Logging must never throw.
            }
        }
    }
}