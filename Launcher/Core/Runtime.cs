using System.Diagnostics;
using System.Text;
using System.Xml.Linq;

namespace CubeRift.Launcher;

public sealed record Preferences(string? LibraryRoot = null, string? ExistingFolder = null, string? Feed = null);

public sealed class Runtime
{
    public const int Restart = 42;
    public string Data { get; }
    public string Bundle { get; }
    public string Neighbor { get; }
    public bool Isolated { get; }
    public string PreferencesPath => Path.Combine(Data,"library.json");
    public string LogPath => Path.Combine(Data,"launcher.log");
    public string LocalFeed => Path.Combine(Bundle,"Packages");
    public string DefaultGameHome => Path.Combine(Data,"Games");
    public string LauncherHome => Path.Combine(Data,"Runtime");
    public string DefaultClient => Path.Combine(Bundle,"Default");
    public string Platform => Release.Runtime;

    public Runtime(string bundle, string neighbor, string? isolated = null)
    {
        Bundle = Path.GetFullPath(bundle);
        Neighbor = Path.GetFullPath(neighbor);
        Isolated = isolated != null;
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!Isolated && string.IsNullOrEmpty(local)) throw new IOException("Не найдена папка приложений пользователя.");
        Data = Path.GetFullPath(isolated ?? Path.Combine(local,"CubeRift Launcher"));
        Directory.CreateDirectory(Data);
    }

    public static string? Value(string[] args, string flag)
    {
        int i = Array.IndexOf(args,flag);
        return i >= 0 && i < args.Length - 1 ? args[i+1] : null;
    }

    public static Runtime AtBoot(string[] args)
    {
        var root = Path.GetFullPath(AppContext.BaseDirectory);
        string bundle = Path.GetFullPath(Path.Combine(root,OperatingSystem.IsMacOS()?"../Resources":"Resources"));
        string neighbor = OperatingSystem.IsMacOS() ? Path.GetFullPath(Path.Combine(root,"../../..")) : root;
        return new Runtime(bundle, neighbor, Value(args,"--isolated"));
    }

    public void Log(string text)
    {
        try
        {
            if (File.Exists(LogPath) && new FileInfo(LogPath).Length >= 1024*1024)
                File.Move(LogPath,LogPath+".old",true);
            File.AppendAllText(LogPath,$"{DateTimeOffset.Now:O}  {text}\n",Encoding.UTF8);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    public Preferences ReadPreferences()
    {
        if (!File.Exists(PreferencesPath)) return new();
        try { return Files.Load<Preferences>(PreferencesPath); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException)
        { Log("Не удалось прочитать путь установки. "+ex.Message); return new(); }
    }

    public static bool Running()
    {
        var games = Process.GetProcessesByName("CubeRift");
        try { return games.Length > 0; }
        finally { foreach(var game in games) game.Dispose(); }
    }

    public Library Client(Trust trust) => new(LauncherHome,trust,"launcher",Platform,Running);
    public Library Game(Trust trust,Preferences paths) =>
        new(paths.LibraryRoot ?? DefaultGameHome,trust,"game",Platform,Running);

    public static Process Spawn(string entry, params string[] arguments)
    {
        var start = new ProcessStartInfo(Path.GetFullPath(entry))
        { WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(entry))!, UseShellExecute=false };
        foreach (var a in arguments) start.ArgumentList.Add(a);
        return Process.Start(start) ?? throw new IOException("Не удалось запустить приложение.");
    }
}

public sealed record Standalone(string Folder, string Entry, string Version)
{
    public string Description => Version == "" ? "Найдена на диске" : Version;

    public static IEnumerable<string> Locations(string root)
    {
        if (OperatingSystem.IsMacOS())
        {
            if (root.EndsWith(".app",StringComparison.OrdinalIgnoreCase)) yield return root;
            foreach (string prefix in new[]{"","Builds/macOS"})
                foreach (string name in new[]{"CubeRift.app","CubeRift-Checkpoint.app","CubeRift-Candidate.app"})
                    yield return Path.Combine(root,prefix,name);
        }
        else
        {
            yield return root;
            yield return Path.Combine(root,"Builds","Windows");
            var directory=new DirectoryInfo(root);
            if (directory.Name.Equals("CubeRift Launcher",StringComparison.OrdinalIgnoreCase) && directory.Parent!=null)
                yield return directory.Parent.FullName;
        }
    }

    public static Standalone? Find(string? folder)
    {
        if (folder == null || !Path.IsPathFullyQualified(folder)) return null;
        foreach (var root in Locations(folder))
        {
            string entry = OperatingSystem.IsMacOS() ? "Contents/MacOS/CubeRift" : "CubeRift.exe";
            if (!File.Exists(Path.Combine(root,entry))) continue;
            try
            {
                string exe = Files.SafeFile(root,entry);
                string version;
                if (OperatingSystem.IsMacOS())
                {
                    Files.SafeFile(root,"Contents/Frameworks/UnityPlayer.dylib");
                    Files.SafeFile(root,"Contents/Resources/Data/Managed/CubeRift.Runtime.dll");
                    var plist = XDocument.Load(Files.SafeFile(root,"Contents/Info.plist"));
                    version = plist.Descendants("key").FirstOrDefault(k => k.Value=="CFBundleShortVersionString")
                        ?.ElementsAfterSelf("string").FirstOrDefault()?.Value ?? "";
                }
                else
                {
                    Files.SafeFile(root,"UnityPlayer.dll");
                    Files.SafeFile(root,"CubeRift_Data/Managed/CubeRift.Runtime.dll");
                    version = FileVersionInfo.GetVersionInfo(exe).ProductVersion ?? "";
                }
                return new Standalone(root,exe,version.Length>32?"":version);
            }
            catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or System.Xml.XmlException) { }
        }
        return null;
    }

    public string RootFor(Release info) => info.Platform == "osx-arm64" ? Path.GetDirectoryName(Folder)! : Folder;
    public bool Canonical(Release info) => Path.GetFullPath(Entry)==Path.GetFullPath(Path.Combine(RootFor(info),info.Entry));
}
