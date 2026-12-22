using System;
using System.IO;
using System.Text;

namespace CubeRift
{
    /// <summary>
    /// Single-writer JSON storage for a run or profile. A read or quarantine failure
    /// leaves the slot read-only for this session, including later rewards and restart.
    /// </summary>
    internal sealed class SaveFile
    {
        private readonly string path;
        private readonly Action<string> warn;
        private string recoveryJson;
        private string Backup => path + ".bak";
        internal bool CanWrite { get; private set; } = true;

        internal SaveFile(string path, Action<string> warn)
        {
            this.path = path;
            this.warn = warn;
        }

        // The decoder returns null for incomplete data, or throws NotSupportedException
        // for another format version. Only proven corruption may be quarantined.
        internal T Load<T>(Func<string, T> decode) where T : class
        {
            // The menu probes the slot first. Continue then asks for the data again.
            if (!CanWrite) return recoveryJson == null ? null : decode(recoveryJson);
            T previous = null;
            try
            {
                T primary = Read(path, decode, out _);
                if (primary != null) return primary;

                previous = Read(Backup, decode, out string json);
                if (previous != null)
                {
                    recoveryJson = json;
                    Write(json);
                    recoveryJson = null;
                    warn("RECOVERED from " + Backup);
                }
                return previous;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException ||
                                      e is NotSupportedException || e is System.Security.SecurityException)
            {
                CanWrite = false;
                warn($"READ ONLY: {e.Message}");
                // A failed attempt to install a validated backup must not reset the profile.
                return previous;
            }
        }

        private T Read<T>(string source, Func<string, T> decode, out string json) where T : class
        {
            json = null;
            try { json = File.ReadAllText(source, Encoding.UTF8); }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }

            T data;
            try { data = decode(json); }
            catch (ArgumentException) { data = null; } // JsonUtility rejects malformed input.
            if (data != null) return data;

            string quarantine = source + ".corrupt";
            if (File.Exists(quarantine)) quarantine += "-" + Guid.NewGuid().ToString("N");
            File.Move(source, quarantine);
            warn("CORRUPT file preserved at " + quarantine);
            return null;
        }

        internal void Write(string json)
        {
            if (!CanWrite) return;
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                // Never delete the destination to emulate a failed/unsupported replace.
                if (File.Exists(path)) File.Replace(temporary, path, Backup);
                else File.Move(temporary, path);
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (Exception e) { warn("TEMP CLEANUP FAILED: " + e.Message); }
            }
        }

        internal void Delete()
        {
            if (!CanWrite) return;
            // Do not resurrect a completed run on the next launch.
            File.Delete(Backup);
            File.Delete(path);
        }
    }
}
