// Exercises the game's filesystem code directly, without a Unity license or test packages.
using System;
using System.IO;
using CubeRift;

static class SaveSmoke
{
    static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException(description);
        Console.WriteLine("PASS " + description);
    }

    static string Parse(string json) => json switch
    {
        "newer" => throw new NotSupportedException("unknown version"),
        "bad" => null,
        _ => json
    };

    static void Main()
    {
        string directory = Directory.CreateTempSubdirectory("cube-save-").FullName;
        try
        {
            string path = Path.Combine(directory, "run.json");
            var file = new SaveFile(path, Console.WriteLine);
            file.Write("first");
            file.Write("second");
            Check(File.ReadAllText(path + ".bak") == "first", "previous checkpoint retained");

            File.WriteAllText(path, "bad");
            Check(file.Load(Parse) == "first" && File.ReadAllText(path) == "first" &&
                  File.ReadAllText(path + ".corrupt") == "bad", "damaged primary restored from backup");

            File.Delete(path + ".bak");
            Directory.CreateDirectory(path + ".bak");
            try { file.Write("third"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
            Check(File.ReadAllText(path) == "first", "failed replace keeps primary");
            Check(Directory.GetFiles(directory, "*.tmp").Length == 0, "temporary file cleaned");

            Directory.Delete(path + ".bak");
            file.Write("final");
            File.Delete(path);
            Check(file.Load(Parse) == "first" && File.Exists(path), "missing primary restored");
            file.Delete();
            Check(file.Load(Parse) == null && !File.Exists(path + ".bak"), "ended run stays deleted");

            // The validated backup must remain usable even when its installation fails.
            File.WriteAllText(path + ".bak", "previous");
            var blocked = new SaveFile(path, Console.WriteLine);
            string restored = blocked.Load(json =>
            {
                Directory.CreateDirectory(path); // A conflicting entry appears before the move.
                return Parse(json);
            });
            Check(restored == "previous" && !blocked.CanWrite && File.ReadAllText(path + ".bak") == "previous",
                "failed restore leaves backup on disk and validated progress in memory");
            Check(blocked.Load(Parse) == "previous", "Continue can re-read the menu's recovery candidate");
            Directory.Delete(path);

            File.WriteAllText(path, "newer");
            Check(file.Load(Parse) == null && !file.CanWrite, "unsupported version protected");
            file.Write("reset");
            file.Delete();
            Check(File.ReadAllText(path) == "newer", "read-only state survives later rewards and restart");
        }
        finally { Directory.Delete(directory, true); }
    }
}
