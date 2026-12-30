using System.Net;
using System.Xml;
using System.Xml.Linq;
using System.Security.Cryptography;

namespace CubeRift.Launcher;

public sealed record Step(string Name, long Current, long Total)
{
    public double Fraction => Total == 0 ? 0 : Math.Clamp((double)Current / Total, 0, 1);
}

/// A signed feed in a local directory or at an HTTPS release URL.
public sealed class Source
{
    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        UseCookies = false
    }) { Timeout = TimeSpan.FromSeconds(30) };

    private readonly string? directory;
    private readonly Uri? url;
    public string Location => directory ?? url!.AbsoluteUri;
    public bool Remote => url != null;

    public Source(string location)
    {
        if (Path.IsPathFullyQualified(location))
            directory = Path.GetFullPath(location);
        else if (Uri.TryCreate(location.TrimEnd('/') + "/", UriKind.Absolute, out var u)
                 && u.Scheme == "https" && u.UserInfo == "" && u.Fragment == "" && u.Query == "")
            url = u;
        else
            throw new InvalidDataException("Выберите локальную папку пакетов или адрес HTTPS.");
    }

    // GitHub release assets use temporary, signed CDN URLs. Never persist these URLs
    // or forward a request to an arbitrary redirect target supplied by a feed.
    private static async Task<HttpResponseMessage> Get(Uri start, CancellationToken token)
    {
        Uri current = start;
        for (int hops = 0; ; ++hops)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, current);
            request.Headers.UserAgent.ParseAdd("CubeRift-Launcher/1.1");
            var result = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if ((int)result.StatusCode is not (301 or 302 or 303 or 307 or 308)) return result;
            using (result)
            {
                if (hops >= 4 || result.Headers.Location is not Uri location ||
                    !Uri.TryCreate(current, location, out var next) || next.Scheme != "https" ||
                    next.UserInfo != "" || next.Fragment != "")
                    throw new InvalidDataException("Недопустимое перенаправление при загрузке.");
                bool ownHost = next.IdnHost == start.IdnHost && next.Port == start.Port;
                bool releaseAsset = start.IdnHost == "github.com" && start.IsDefaultPort && next.IsDefaultPort &&
                    next.IdnHost is "release-assets.githubusercontent.com" or "objects.githubusercontent.com" or "github-releases.githubusercontent.com";
                if (!ownHost && !releaseAsset)
                    throw new InvalidDataException("Сервер перенаправил загрузку на другой сайт.");
                current = next;
            }
        }
    }

    // GitHub's public Atom feed includes prereleases and does not use a shared
    // unauthenticated REST quota. Only tag names are read from this document.
    public static async Task<IReadOnlyList<Source>> Published(CancellationToken token)
    {
        const string repository = "https://github.com/fill-lg/CubeRift";
        const string tagPrefix = repository + "/releases/tag/";
        using var response = await Get(new Uri(repository + "/releases.atom"), token);
        response.EnsureSuccessStatusCode();
        const int limit = 2 * 1024 * 1024;
        await response.Content.LoadIntoBufferAsync(limit, token);
        await using var input = await response.Content.ReadAsStreamAsync(token);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = limit
        });
        XDocument document;
        try { document = XDocument.Load(reader); }
        catch (XmlException ex) { throw new InvalidDataException("Не удалось прочитать список выпусков.", ex); }
        XNamespace atom = "http://www.w3.org/2005/Atom";
        if (document.Root?.Name != atom + "feed")
            throw new InvalidDataException("Не удалось прочитать список выпусков.");
        var feeds = new List<Source>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in document.Root.Elements(atom + "entry").Take(20))
        {
            var href = entry.Elements(atom + "link")
                .FirstOrDefault(link => (string?)link.Attribute("rel") == "alternate")?.Attribute("href")?.Value;
            if (href == null || !href.StartsWith(tagPrefix, StringComparison.Ordinal)) continue;
            var tag = href[tagPrefix.Length..];
            if (tag.Length is 0 or > 96 || !char.IsAsciiLetterOrDigit(tag[0]) ||
                !tag.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_') || !seen.Add(tag)) continue;
            feeds.Add(new Source($"{repository}/releases/download/{tag}/"));
        }
        return feeds;
    }

    private async Task Transfer(string name, long? expected, Stream output,
        IProgress<Step>? progress, CancellationToken token)
    {
        if (Path.GetFileName(name) != name || name.Contains('\\')) throw new InvalidDataException();
        Release.ValidatePath(name);
        HttpResponseMessage? response = null;
        try
        {
            if (url != null)
            {
                response = await Get(new Uri(url, name), token);
                if (response.StatusCode == HttpStatusCode.NotFound) throw new FileNotFoundException(name);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength is long length &&
                    (expected != null ? length != expected : length > Trust.Limit))
                    throw new InvalidDataException("Размер ответа не совпал с описанием пакета.");
            }
            await using Stream input = response == null
                ? new FileStream(Path.Combine(directory!, name), FileMode.Open, FileAccess.Read, FileShare.Read, 131072, true)
                : await response.Content.ReadAsStreamAsync(token);
            byte[] buffer = new byte[131072];
            long count = 0;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            while (true)
            {
                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                int n;
                try { n = await input.ReadAsync(buffer, timeout.Token); }
                catch (OperationCanceledException ex) when (!token.IsCancellationRequested)
                { throw new IOException("Сервер долго не отвечает. Повторите загрузку.", ex); }
                if (n == 0) break;
                count += n;
                if (count > (expected ?? Trust.Limit))
                    throw new InvalidDataException("Превышен размер пакета.");
                await output.WriteAsync(buffer.AsMemory(0,n), token);
                if (expected is long total)
                    progress?.Report(new Step(url == null ? "Копирование" : "Загрузка", count, total));
            }
            if (expected != null && count != expected)
                throw new EndOfStreamException("Загрузка прервалась. Повторите попытку.");
        }
        finally { response?.Dispose(); }
    }

    public async Task<IndexFile> Fetch(Trust trust, string target, string platform, CancellationToken token)
    {
        using var buffer = new MemoryStream();
        // An unavailable remote channel must not hold up offline play for a full download timeout.
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(token);
        if (Remote) limit.CancelAfter(TimeSpan.FromSeconds(7));
        await Transfer(Release.Index(target, platform), null, buffer, null, limit.Token);
        return trust.Verify(buffer.ToArray(), target, platform);
    }

    internal async Task<FileStream> Download(Release info, string path,
        IProgress<Step>? progress, CancellationToken token)
    {
        var file = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 131072, true);
        try
        {
            await Transfer(info.Archive, info.Size, file, progress, token);
            file.Position = 0;
            progress?.Report(new Step("Проверка пакета", 0, info.Size));
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(file, token));
            if (!string.Equals(info.Sha256, hash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Архив повреждён. Исходная версия сохранена.");
            file.Position = 0;
            return file;
        }
        catch { await file.DisposeAsync(); throw; }
    }
}
