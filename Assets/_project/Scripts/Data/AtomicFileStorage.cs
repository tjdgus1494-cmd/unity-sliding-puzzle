using System;
using System.IO;
using System.Text;

namespace TilePuzzle
{
    /// <summary>
    /// Writes a UTF-8 text file without exposing a partially written destination.
    /// </summary>
    public static class AtomicFileStorage
    {
        public static void WriteAllText(string path, string contents)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("A destination path is required.", nameof(path));
            }

            string directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory) == false)
            {
                Directory.CreateDirectory(directory);
            }

            string temporaryPath = path + ".tmp";
            string backupPath = path + ".bak";
            try
            {
                byte[] bytes = new UTF8Encoding(false).GetBytes(contents ?? string.Empty);
                using (FileStream stream = new FileStream(
                           temporaryPath,
                           FileMode.Create,
                           FileAccess.Write,
                           FileShare.None,
                           4096,
                           FileOptions.WriteThrough))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                if (File.Exists(path))
                {
                    ReplaceExistingFile(temporaryPath, path, backupPath);
                }
                else
                {
                    File.Move(temporaryPath, path);
                }
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }

        private static void ReplaceExistingFile(
            string temporaryPath,
            string destinationPath,
            string backupPath)
        {
            try
            {
                File.Replace(temporaryPath, destinationPath, backupPath, true);
            }
            catch (PlatformNotSupportedException)
            {
                SafeFallbackReplace(temporaryPath, destinationPath, backupPath);
            }
            catch (IOException)
            {
                SafeFallbackReplace(temporaryPath, destinationPath, backupPath);
            }
        }

        private static void SafeFallbackReplace(
            string temporaryPath,
            string destinationPath,
            string backupPath)
        {
            if (File.Exists(backupPath))
            {
                File.Delete(backupPath);
            }
            File.Move(destinationPath, backupPath);
            try
            {
                File.Move(temporaryPath, destinationPath);
            }
            catch
            {
                if (!File.Exists(destinationPath) && File.Exists(backupPath))
                {
                    File.Move(backupPath, destinationPath);
                }
                throw;
            }
        }
    }
}
