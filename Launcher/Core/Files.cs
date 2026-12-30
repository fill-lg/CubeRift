using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CubeRift.Launcher;

public static class Files
{
    internal static readonly UnixFileMode Execute = UnixFileMode.UserExecute |
        UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    public static void AtomicWrite(string path, ReadOnlySpan<byte> bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }

    public static void Save<T>(string path, T data) => AtomicWrite(path, JsonSerializer.SerializeToUtf8Bytes(data, Trust.Json));
    public static T Load<T>(string path)
    {
        if (new FileInfo(path).Length > 262144) throw new InvalidDataException("Слишком большой файл состояния.");
        return JsonSerializer.Deserialize<T>(File.ReadAllBytes(path), Trust.Json)
            ?? throw new InvalidDataException("Не удалось прочитать состояние установки.");
    }

    public static void NoLink(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("В папке пакета обнаружена ссылка.");
    }

    public static string SafeFile(string root, string relative)
    {
        Release.ValidatePath(relative);
        NoLink(root);
        string path = root;
        foreach (var part in relative.Split('/'))
        {
            path = Path.Combine(path, part);
            NoLink(path);
        }
        return path;
    }

    public static long FreeBytes(string folder)
    {
        string path = Path.GetFullPath(folder);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var drive = DriveInfo.GetDrives().Where(d => d.IsReady &&
            (path + Path.DirectorySeparatorChar).StartsWith(d.RootDirectory.FullName, comparison))
            .OrderByDescending(d => d.Name.Length).FirstOrDefault();
        return (drive ?? new DriveInfo(Path.GetPathRoot(path)!)).AvailableFreeSpace;
    }

    internal static async Task Extract(FileStream file, string dest, Release release,
        IProgress<Step>? progress, CancellationToken token)
    {
        using var zip = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen:true, Encoding.UTF8);
        var remaining = release.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        if (zip.Entries.Count != remaining.Count) throw new InvalidDataException("Состав архива изменён.");
        long total = release.Expanded;
        long done = 0;
        var buffer = new byte[131072];
        foreach (var item in zip.Entries)
        {
            token.ThrowIfCancellationRequested();
            // The archive cannot introduce paths, links or modes absent from the signed index.
            if (!remaining.Remove(item.FullName, out var expected) || item.Length != expected.Size ||
                ((item.ExternalAttributes >> 16) & 0xF000) is not (0 or 0x8000) ||
                (item.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Посторонний файл или ссылка в архиве.");
            string name = Path.Combine(dest, expected.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(name)!);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var input = item.Open();
            long count = 0;
            await using (var output = new FileStream(name,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true))
            {
                int n;
                while ((n = await input.ReadAsync(buffer,token)) > 0)
                {
                    if ((count += n) > expected.Size) throw new InvalidDataException("Превышен размер файла.");
                    hash.AppendData(buffer,0,n);
                    await output.WriteAsync(buffer.AsMemory(0,n),token);
                    done += n;
                    progress?.Report(new Step("Распаковка", done, total));
                }
            }
            if (count != expected.Size ||
                !Convert.ToHexString(hash.GetHashAndReset()).Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Повреждён файл " + expected.Path);
            if (!OperatingSystem.IsWindows() && expected.Executable)
                File.SetUnixFileMode(name, File.GetUnixFileMode(name) | Execute);
        }
        if (remaining.Count != 0 || done != total) throw new InvalidDataException("В архиве отсутствуют файлы.");
    }

    public static async Task Verify(string root, Release info, IProgress<Step>? progress,
        CancellationToken token, bool exact = false)
    {
        long done = 0, total = info.Expanded;
        foreach (var spec in info.Files)
        {
            token.ThrowIfCancellationRequested();
            string path;
            try { path = SafeFile(root, spec.Path); }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            { throw new InvalidDataException("Отсутствует " + spec.Path, ex); }
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true);
            if (stream.Length != spec.Size ||
                (!OperatingSystem.IsWindows() && spec.Executable && (File.GetUnixFileMode(path) & UnixFileMode.UserExecute)==0) ||
                !Convert.ToHexString(await SHA256.HashDataAsync(stream,token)).Equals(spec.Sha256,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Проверка не пройдена. Файл " + spec.Path);
            done += spec.Size;
            progress?.Report(new Step("Проверка файлов",done,total));
        }
        if (!exact) return;
        var paths = info.Files.Select(f => f.Path.Normalize()).ToHashSet(StringComparer.Ordinal);
        foreach (string file in Enumerate(root))
        {
            token.ThrowIfCancellationRequested();
            string path = Path.GetRelativePath(root,file).Replace('\\','/').Normalize();
            if (!paths.Contains(path) && Path.GetFileName(path)!=".DS_Store")
                throw new InvalidDataException("Посторонний файл " + path);
        }
    }

    public static IEnumerable<string> Enumerate(string root)
    {
        NoLink(root);
        foreach (var name in Directory.EnumerateFileSystemEntries(root))
        {
            NoLink(name);
            if (!Directory.Exists(name)) yield return name;
            else foreach (string child in Enumerate(name)) yield return child;
        }
    }
}
