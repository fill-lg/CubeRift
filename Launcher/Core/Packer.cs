using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace CubeRift.Launcher;

public static class Packer
{
    // One deterministic ZIP per architecture. The private key is supplied only to this tool.
    public static async Task<Release> Create(string source, string destination, string target,
        string platform, string version, long revision, string build, string[] notes, ECDsa signer)
    {
        source = Path.GetFullPath(source);
        destination = Path.GetFullPath(destination);
        string entry = Release.EntryFor(target,platform);
        string payload = platform == "osx-arm64" && target == "game"
            ? Path.Combine(source,"CubeRift.app") : source;
        if (destination.StartsWith(payload + Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) ||
            destination.Equals(payload,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Пакет должен храниться отдельно от исходных файлов.");
        string fileName = $"{target}-{platform}-{revision}.zip";
        Directory.CreateDirectory(destination);
        string archive = Path.Combine(destination,fileName);
        string temp = archive + "." + Guid.NewGuid().ToString("N") + ".part";
        var files = new List<GameFile>();
        try
        {
            using (var zip = new ZipArchive(File.Open(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None),
                       ZipArchiveMode.Create,false,Encoding.UTF8))
            {
                foreach (string file in Files.Enumerate(payload).Order(StringComparer.Ordinal))
                {
                    string path = Path.GetRelativePath(source,file).Replace('\\','/');
                    if (Path.GetFileName(file) == ".DS_Store" ||
                        path.Contains("_BackUpThisFolder_ButDontShipItWithYourGame/",StringComparison.Ordinal) ||
                        path.Contains("_BurstDebugInformation_DoNotShip/",StringComparison.Ordinal)) continue;
                    Release.ValidatePath(path);
                    if (path.EndsWith(".pem",StringComparison.OrdinalIgnoreCase) ||
                        path.EndsWith(".key",StringComparison.OrdinalIgnoreCase) ||
                        Path.GetFileName(file) is "settings.json" or "run-save.json" or "meta-progression.json")
                        throw new InvalidDataException("Ключи и данные игрока не входят в пакет.");
                    bool executable = path == entry || (platform == "osx-arm64" && !OperatingSystem.IsWindows() &&
                        (File.GetUnixFileMode(file) & UnixFileMode.UserExecute) != 0);
                    var item = zip.CreateEntry(path,CompressionLevel.Fastest);
                    item.LastWriteTime = new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
                    item.ExternalAttributes = (executable ? 0x81ED : 0x81A4) << 16;
                    await using var input = File.OpenRead(file);
                    var hash = Convert.ToHexString(await SHA256.HashDataAsync(input));
                    files.Add(new GameFile(path, input.Length,hash,executable));
                    input.Position = 0;
                    await using var output = item.Open();
                    await input.CopyToAsync(output);
                }
            }
            string checksum;
            await using (var input = File.OpenRead(temp))
                checksum = Convert.ToHexString(await SHA256.HashDataAsync(input));
            var release = new Release(1,"CubeRift",target,platform,version,revision,build,fileName,
                new FileInfo(temp).Length,checksum,entry,notes,files.ToArray());
            byte[] signed = Trust.Sign(release,signer);
            if (File.Exists(archive))
            {
                await using var original = File.OpenRead(archive);
                if (Convert.ToHexString(await SHA256.HashDataAsync(original)) != checksum)
                    throw new IOException("Номер сборки уже использован для другого архива.");
            }
            else File.Move(temp,archive);
            Files.AtomicWrite(Path.Combine(destination, release.IndexName), signed);
            return release;
        }
        finally { File.Delete(temp); }
    }
}
