using System;
using System.IO;
using System.Text;

namespace Xplore
{
    internal static class XrdAtomicIO
    {
        public static void WriteAtomic(string path, Action<string> write)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException(L.T("A non-empty output path is required."), "path");
            if (write == null) throw new ArgumentNullException("write");
            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory)) throw new ArgumentException(L.T("The output path has no directory."), "path");
            Directory.CreateDirectory(directory);
            string tempPath = Path.Combine(directory,
                Path.GetFileNameWithoutExtension(fullPath) + "." + Guid.NewGuid().ToString("N") + Path.GetExtension(fullPath));
            try
            {
                write(tempPath);
                if (File.Exists(fullPath))
                {
                    File.Replace(tempPath, fullPath, null);
                }
                else
                {
                    File.Move(tempPath, fullPath);
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath)) File.Delete(tempPath);
                }
                catch
                {
                    // Preserve the primary write/replace exception.
                }
            }
        }

        public static void WriteTextAtomic(string path, string text)
        {
            AtomicFileUtility.WriteAllText(path, text, new UTF8Encoding(true));
        }
    }
}
