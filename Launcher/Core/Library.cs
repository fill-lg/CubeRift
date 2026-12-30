using System.Text.Json;

namespace CubeRift.Launcher;

public sealed record Install(string Directory, IndexFile Index)
{
    public Release Info => Index.Info;
    public string Entry => Path.Combine(Directory, Info.Entry);
}

public sealed record Pointer(string? Current, string? Previous, bool Trial, long Highest, string Hash)
{
    public static readonly Pointer Empty = new(null,null,false,0,"");
}

/// A library contains only immutable payloads, signed receipts and a single atomic selector.
/// Never overlay an existing copy, an application support directory or an arbitrary folder.
public sealed class Library
{
    private readonly string slots, selector, target, platform;
    private readonly Trust trust;
    private readonly Func<bool> busy;
    private readonly Func<string,long> free;
    private readonly object gate = new();

    public string Root { get; }
    public Library(string root, Trust trust, string target, string platform,
                   Func<bool>? busy = null, Func<string,long>? free = null)
    {
        Release.EntryFor(target, platform);
        Root = Path.GetFullPath(root);
        this.target = target;
        this.platform = platform;
        this.trust = trust;
        this.busy = busy ?? (() => false);
        this.free = free ?? Files.FreeBytes;
        slots = Path.Combine(Root, target + "-" + platform);
        selector = Path.Combine(slots,"current.json");
    }

    private static void SlotName(string? slot)
    {
        if (slot != null && !Guid.TryParseExact(slot,"N",out _))
            throw new InvalidDataException("Недопустимый идентификатор установки.");
    }

    public Pointer Read()
    {
        string backup=selector+".bak";
        if (!File.Exists(selector) && !File.Exists(backup)) return Pointer.Empty;
        Files.NoLink(Root);
        Files.NoLink(slots);
        try { return ReadPointer(selector); }
        catch(Exception ex) when ((ex is InvalidDataException or IOException or JsonException)
                                  && File.Exists(backup))
        {
            // Recover only a previously committed selection. Never pick an arbitrary GUID on disk.
            var safe=ReadPointer(backup);
            _=Slot(safe.Current);
            return safe;
        }
    }

    private static Pointer ReadPointer(string path)
    {
        Files.NoLink(path);
        var pointer = Files.Load<Pointer>(path);
        if (pointer.Highest<=0 || pointer.Hash?.Length!=64 ||
            !pointer.Hash.All(char.IsAsciiHexDigit) || pointer.Trial && pointer.Current==null)
            throw new InvalidDataException("Повреждена запись установки.");
        SlotName(pointer.Current);
        SlotName(pointer.Previous);
        if (pointer.Current != null && string.Equals(pointer.Current,pointer.Previous,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Неверное состояние установки.");
        return pointer;
    }

    private void Select(Pointer pointer)
    {
        Files.Save(selector,pointer);
        // From this point the new files are live. A backup I/O failure cannot undo the commit.
        try { Files.Save(selector+".bak",pointer); }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private Install? Slot(string? name)
    {
        if (name == null) return null;
        SlotName(name);
        string folder = Path.Combine(slots,name);
        string index = Files.SafeFile(folder,"receipt.rift");
        return new Install(Path.Combine(folder,"app"), trust.Read(index,target,platform));
    }

    public Install? Installed() => Slot(Read().Current);
    public Install? Previous() => Slot(Read().Previous);
    public static long Required(Release info) => checked(info.Size + info.Expanded + 32*1024*1024);

    private FileStream Lock()
    {
        Directory.CreateDirectory(slots);
        Files.NoLink(Root);
        Files.NoLink(slots);
        try
        {
            return new FileStream(Path.Combine(slots,"operation.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException ex)
        { throw new IOException("Операция уже выполняется в другом окне.", ex); }
    }

    private void CheckBusy()
    {
        if (busy()) throw new InvalidOperationException("Сначала выйдите из игры.");
    }

    private void CheckRevision(Pointer old, Release next)
    {
        if (old.Highest > next.Revision ||
            old.Highest == next.Revision && old.Hash != next.Sha256)
            throw new InvalidDataException("Сборка старее установленной или номер сборки уже использован.");
    }

    public async Task<Install> Apply(Source source, IndexFile selection, IProgress<Step>? progress, CancellationToken token)
    {
        // Re-read the original signed bytes even if a caller modified its parsed copy.
        IndexFile verified = trust.Verify(selection.Bytes, target, platform);
        var info = verified.Info;
        CheckBusy();
        await using var mutex = Lock();
        var old = Read();
        CheckRevision(old,info);
        if (free(slots) < Required(info))
            throw new IOException($"Недостаточно места. Нужно {Required(info)/1048576 + 1} МБ свободного пространства.");
        token.ThrowIfCancellationRequested();
        string id = Guid.NewGuid().ToString("N");
        string scratch = Path.Combine(slots,".download-" + id);
        string pending = Path.Combine(scratch,"ready");
        string content = Path.Combine(pending,"app");
        string final = Path.Combine(slots,id);
        bool moved = false, committed = false;
        try
        {
            Directory.CreateDirectory(content);
            await using (var file = await source.Download(info, Path.Combine(scratch,"archive.part"),progress,token))
                await Files.Extract(file,content,info,progress,token);
            await Files.Verify(content,info,progress,token,true);
            Files.AtomicWrite(Path.Combine(pending,"receipt.rift"),verified.Bytes);
            token.ThrowIfCancellationRequested();
            progress?.Report(new Step("Установка",0,1));
            // Installing several updates without launching must keep the last known working copy.
            var keepBackup=old.Trial && old.Previous!=null;
            if (!keepBackup && old.Previous!=null && old.Current!=null)
            {
                try
                {
                    var current=Slot(old.Current)!;
                    await Files.Verify(current.Directory,current.Info,null,token,true);
                }
                catch(Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
                { keepBackup=true; }
            }
            Install ready;
            string? retired;
            lock (gate)
            {
                CheckBusy();
                token.ThrowIfCancellationRequested();
                Directory.Move(pending,final);
                moved = true;
                ready = Slot(id)!;
                // A failed repair should never make a corrupt copy the rollback target.
                bool repair = false;
                try
                {
                    var current=Slot(old.Current)?.Info;
                    repair = current?.Revision==info.Revision && current.Sha256==info.Sha256;
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException) { repair = true; }
                var previous = repair || keepBackup ? old.Previous : old.Current;
                Select(new Pointer(id,previous, true,info.Revision,info.Sha256));
                committed = true;
                retired=repair || keepBackup ? old.Current : old.Previous;
            }
            await Retire(retired);
            return ready;
        }
        finally
        {
            RemoveScratch(scratch);
            if (moved && !committed) RemoveScratch(final);
        }
    }

    public void Confirm(string hash)
    {
        using var mutex = Lock();
        var p = Read();
        if (p.Trial && Slot(p.Current)?.Info.Sha256 == hash)
            Select(p with { Trial = false });
    }

    public void ReturnToStandalone(CancellationToken token)
    {
        using var mutex=Lock();
        var p=Read();
        if (target!="game" || p.Previous!=null || p.Current==null)
            throw new InvalidOperationException("Установка изменилась. Проверьте версии снова.");
        CheckBusy();
        token.ThrowIfCancellationRequested();
        Select(p with { Current=null, Previous=p.Current, Trial=false });
    }

    public async Task<Install?> Rollback(bool failedTrial, CancellationToken token)
    {
        await using var mutex = Lock();
        CheckBusy();
        var p = Read();
        if (failedTrial && (p.Current==null || !p.Trial))
            throw new InvalidOperationException("Нет неподтверждённой версии.");
        if (target=="launcher" && p.Current==null)
            throw new InvalidOperationException("Уже используется встроенный лаунчер.");
        var backup = Slot(p.Previous);
        if (backup != null) await Files.Verify(backup.Directory,backup.Info,null,token,true);
        else if (!failedTrial && target!="launcher")
            throw new InvalidOperationException("Нет предыдущей версии.");
        token.ThrowIfCancellationRequested();
        CheckBusy();
        Select(p with { Current = p.Previous, Previous = failedTrial || target=="launcher" ? null : p.Current, Trial = false });
        return backup;
    }

    private async Task Retire(string? id)
    {
        // Only collect a superseded, signed slot if it contains no user additions.
        if (id == null) return;
        try
        {
            var install = Slot(id)!;
            // Preserve any modified files, even if they reuse a known name.
            await Files.Verify(install.Directory,install.Info,null,CancellationToken.None,true);
            var folder = Path.Combine(slots,id);
            if (Directory.EnumerateFileSystemEntries(folder).Count() != 2) return;
            RemoveScratch(folder);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { }
    }

    private static void RemoveScratch(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path,recursive:true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
