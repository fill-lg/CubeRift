using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace CubeRift.Launcher;

public sealed record GameFile(string Path, long Size, string Sha256, bool Executable);

public sealed record Release(
    int Schema, string Product, string Target, string Platform, string Version,
    long Revision, string Build, string Archive, long Size, string Sha256,
    string Entry, string[] Notes, GameFile[] Files)
{
    public long Expanded => Files.Sum(f => f.Size);
    public string Label => $"{Version}  ·  {Build}";
    public string IndexName => Index(Target, Platform);
    public static string Index(string target, string platform) => $"{target}-{platform}.rift";
    public static string Runtime => OperatingSystem.IsMacOS() ? "osx-arm64" : "win-x64";
    public static string EntryFor(string target, string platform) => (target, platform) switch
    {
        ("game", "osx-arm64") => "CubeRift.app/Contents/MacOS/CubeRift",
        ("game", "win-x64") => "CubeRift.exe",
        ("launcher", "osx-arm64") => "Cube Rift.app/Contents/MacOS/RiftClient",
        ("launcher", "win-x64") => "RiftClient.exe",
        _ => throw new InvalidDataException("Пакет предназначен для другой платформы.")
    };

    // Files must be portable and unique even on case-insensitive, normalizing volumes.
    public static void ValidatePath(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > 512 || path.Any(char.IsControl)
            || path.IndexOfAny(['\\',':','*','?','"','<','>','|']) >= 0)
            throw new InvalidDataException("Недопустимый путь в архиве.");
        foreach (var part in path.Split('/'))
            if (part.Length is 0 or > 240 || part.EndsWith('.') || part.EndsWith(' ') ||
                Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³])(\.|$)",
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                throw new InvalidDataException("Недопустимое имя файла пакета.");
    }

    private static bool HashOk(string? value) =>
        value?.Length == 64 && value.All(char.IsAsciiHexDigit);
    private static bool TagOk(string? value) =>
        value?.Length is > 0 and <= 72 && char.IsAsciiLetterOrDigit(value[0]) &&
        value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' or '+');

    public void Validate(string target, string platform)
    {
        if (Schema != 1 || Product != "CubeRift" || Target != target || Platform != platform ||
            Entry != EntryFor(target, platform) || Revision <= 0 ||
            !TagOk(Version) || !TagOk(Build) || !TagOk(Archive) || !Archive.EndsWith(".zip", StringComparison.Ordinal)
            || Size is <= 0 or > 8_589_934_592 || !HashOk(Sha256) ||
            Files is not { Length: > 0 and <= 50000 } || Notes is not { Length: <= 16 } ||
            Notes.Any(n => n is null || n.Length > 600 || n.Any(char.IsControl)))
            throw new InvalidDataException("Некорректный манифест CubeRift.");
        ValidatePath(Archive);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Files)
        {
            if (file is null || file.Size is < 0 or > 8_589_934_592 || !HashOk(file.Sha256))
                throw new InvalidDataException("Некорректные данные файла в манифесте.");
            ValidatePath(file.Path);
            if (!names.Add(file.Path.Normalize()) || (target == "game" && platform == "osx-arm64" &&
                !file.Path.StartsWith("CubeRift.app/", StringComparison.Ordinal)))
                throw new InvalidDataException("Повторяющийся или посторонний файл в пакете.");
        }
        if (Expanded > 16L * 1024 * 1024 * 1024 ||
            !Files.Any(f => f.Path == Entry && f.Size > 0 && f.Executable))
            throw new InvalidDataException("В пакете нет исполняемого файла или превышен лимит размера.");
    }
}

public sealed record IndexFile(Release Info, byte[] Bytes);

public sealed class Trust
{
    private sealed record Envelope(byte[] Manifest, byte[] Signature);
    public const int Limit = 16 * 1024 * 1024;
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.General)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, IgnoreReadOnlyProperties = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 12
    };
    public static Trust Embedded()
    {
        using var key = typeof(Trust).Assembly.GetManifestResourceStream("CubeRift.ReleaseKey")
            ?? throw new InvalidOperationException("Соберите лаунчер с открытым ключом пакетов.");
        using var reader = new StreamReader(key);
        return new Trust(reader.ReadToEnd());
    }

    private readonly string publicKey;
    public Trust(string publicKey) => this.publicKey = publicKey;

    public static byte[] Sign(Release release, ECDsa key)
    {
        release.Validate(release.Target, release.Platform);
        byte[] manifest = JsonSerializer.SerializeToUtf8Bytes(release, Json);
        var signature = key.SignData(manifest, HashAlgorithmName.SHA256);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new Envelope(manifest, signature), Json);
        if (bytes.Length > Limit) throw new InvalidDataException("Манифест слишком велик.");
        return bytes;
    }

    public IndexFile Read(string file, string target, string platform)
    {
        if (new FileInfo(file).Length > Limit) throw new InvalidDataException("Манифест слишком велик.");
        return Verify(File.ReadAllBytes(file), target, platform);
    }

    public IndexFile Verify(byte[] data, string target, string platform)
    {
        const string message = "Подпись пакета недействительна. Установка отменена.";
        if (data.Length > Limit) throw new InvalidDataException("Манифест слишком велик.");
        try
        {
            var signed = JsonSerializer.Deserialize<Envelope>(data, Json);
            using var key = ECDsa.Create();
            key.ImportFromPem(publicKey);
            if (signed?.Manifest is null || signed.Signature is null ||
                !key.VerifyData(signed.Manifest, signed.Signature, HashAlgorithmName.SHA256))
                throw new InvalidDataException(message);
            var info = JsonSerializer.Deserialize<Release>(signed.Manifest, Json)
                ?? throw new InvalidDataException(message);
            info.Validate(target, platform);
            return new IndexFile(info, data);
        }
        catch (Exception ex) when (ex is JsonException or CryptographicException or FormatException)
        {
            throw new InvalidDataException(message, ex);
        }
    }
}
