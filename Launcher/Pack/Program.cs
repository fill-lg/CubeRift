using CubeRift.Launcher;
using System.Security.Cryptography;
using System.Reflection.PortableExecutable;

try
{
    switch(args)
    {
        case ["key",var path]:
        {
            string root = Path.GetFullPath(path);
            Directory.CreateDirectory(root);
            string key = Path.Combine(root,"release.pem");
            string pub = Path.Combine(root,"release.pub");
            if (File.Exists(key) || File.Exists(pub))
                throw new IOException("Оставлен существующий ключ. Выберите пустую папку для новой пары.");
            using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            using (var stream = new FileStream(key,options))
            using (var writer = new StreamWriter(stream)) writer.Write(ecdsa.ExportPkcs8PrivateKeyPem());
            File.WriteAllText(pub,ecdsa.ExportSubjectPublicKeyInfoPem());
            Console.WriteLine("Ключ создан. Закрытая часть должна остаться вне дистрибутива.");
            break;
        }
        case ["pack",var target,var platform,var version,var revision,var build,var source,var output,var privateKey,var notes]:
        {
            if (platform=="win-x64") InspectWindows(target,source);
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(File.ReadAllText(privateKey));
            var info = await Packer.Create(source,output,target,platform,version,long.Parse(revision),build,
                File.ReadAllLines(notes).Where(l => !string.IsNullOrWhiteSpace(l)).ToArray(),ecdsa);
            Console.WriteLine($"{info.IndexName}  {info.Label}  {info.Files.Length} файлов, {info.Size} байт");
            break;
        }
        case ["inspect-windows",var target,var directory]:
        {
            InspectWindows(target,directory);
            break;
        }
        case ["check",var target,var platform,var feed,var pub]:
        {
            var source = new Source(Path.GetFullPath(feed));
            var trusted = new Trust(File.ReadAllText(pub));
            var signed = await source.Fetch(trusted,target,platform,CancellationToken.None);
            var temp = Directory.CreateTempSubdirectory("rift-check-").FullName;
            try
            {
                var store = new Library(temp,trusted,target,platform);
                var installed = await store.Apply(source,signed,null,CancellationToken.None);
                Console.WriteLine($"{installed.Info.Label}  {installed.Info.Sha256}  OK");
            }
            finally { Directory.Delete(temp,true); }
            break;
        }
        default:
            Console.Error.WriteLine("RiftPack key folder | pack target platform version revision build folder output signingKey notes | inspect-windows target folder | check target platform feed publicKey");
            return 2;
    }
    return 0;
}
catch (Exception ex) { Console.Error.WriteLine(ex.Message); return 1; }

// Unity's StandaloneWindows64 also accepts ARM64 on an Apple Silicon editor.
// Validate the actual executable before producing or signing a Windows x64 index.
static void InspectWindows(string target, string source)
{
    string entry=Release.EntryFor(target,"win-x64");
    var required=new HashSet<string>(StringComparer.OrdinalIgnoreCase) { entry };
    if(target=="game")
    {
        required.Add("UnityPlayer.dll");
        required.Add("UnityCrashHandler64.exe");
    }
    int native=0,managed=0;
    foreach (var path in Files.Enumerate(source))
    {
        if (!path.EndsWith(".dll",StringComparison.OrdinalIgnoreCase) &&
            !path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)) continue;
        var name=Path.GetRelativePath(source,path).Replace(Path.DirectorySeparatorChar,'/');
        required.Remove(name);
        using var stream=File.OpenRead(path);
        using var image=new PEReader(stream);
        var headers=image.PEHeaders;
        // Unity ships portable C# assemblies with PE32 headers, even in an x64 build.
        if (target=="game" && name.StartsWith("CubeRift_Data/Managed/",StringComparison.Ordinal) &&
            headers.CoffHeader.Machine==Machine.I386 && headers.CorHeader is { } cli &&
            cli.Flags.HasFlag(CorFlags.ILOnly) && !cli.Flags.HasFlag(CorFlags.Requires32Bit))
        {
            managed++;
            continue;
        }
        if (headers.CoffHeader.Machine!=Machine.Amd64 || headers.PEHeader?.Magic!=PEMagic.PE32Plus)
            throw new InvalidDataException($"Ожидался файл Windows x64. {name} — {headers.CoffHeader.Machine}.");
        native++;
    }
    if(required.Count>0) throw new InvalidDataException("Нет обязательных файлов Windows. "+string.Join(", ",required));
    Console.WriteLine($"Windows {target} — x64 {native}, AnyCPU {managed}");
}
