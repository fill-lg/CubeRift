using System.Diagnostics;
using System.Text.Json;

namespace CubeRift.Launcher;

public sealed class GameHub
{
    private readonly Trust trust;
    private readonly long clientRevision;
    public Runtime App { get; }
    public Preferences Paths { get; private set; }
    public Library Games => App.Game(trust,Paths);
    public Install? Installed { get; private set; }
    public Standalone? Original { get; private set; }
    public IndexFile? Available { get; private set; }
    public IndexFile? Client { get; private set; }
    public bool CanRollback { get; private set; }
    public bool CanRestoreOriginal { get; private set; }
    string? OriginalLocation => Paths.ExistingFolder ?? (Paths.LibraryRoot == null ? App.Neighbor : null);
    public bool Damaged { get; private set; }
    public string? Warning { get; private set; }
    public bool Match { get; private set; }
    public bool HasCopy => Installed != null || Original != null;
    public bool CanUpdate => Available != null && !Match && (Installed == null ||
        Installed.Info.Revision < Available.Info.Revision);
    public string Target => Paths.LibraryRoot ?? App.DefaultGameHome;
    public string Folder => Installed?.Directory ?? Original?.Folder ?? Target;
    public const string Offline = "embedded";
    public string Feed => Paths.Feed is null or Offline ? App.LocalFeed : Paths.Feed;
    public bool CheckedGitHub { get; private set; }
    private Source? gameSource, clientSource;
    public string? Current => Installed?.Info.Label ?? (Match ? Available?.Info.Label : Original?.Description);
    public string LastAction { get; private set; } = "";
    private int playing;
    public bool IsPlaying => Volatile.Read(ref playing)!=0 || Runtime.Running();

    public GameHub(Runtime runtime, Trust trust, long revision)
    {
        App=runtime;
        this.trust=trust;
        clientRevision=revision;
        Paths=App.ReadPreferences();
    }

    private void Save(Preferences next)
    {
        Files.Save(App.PreferencesPath,next);
        Paths=next;
    }

    public void ChooseFolder(string path)
    {
        if (IsPlaying) throw new InvalidOperationException("Выйдите из игры перед сменой папки.");
        path=Path.GetFullPath(path);
        string root=Path.GetFileName(path)=="CubeRift Library" ? path : Path.Combine(path,"CubeRift Library");
        var existing=Standalone.Find(path);
        if (existing!=null && string.Equals(path,existing.Folder,StringComparison.OrdinalIgnoreCase))
            root=App.DefaultGameHome;
        if (path.EndsWith(".app",StringComparison.OrdinalIgnoreCase) && existing==null)
            throw new InvalidDataException("Выберите CubeRift.app или папку установки.");
        Save(Paths with {LibraryRoot=root,ExistingFolder=existing?.Folder});
        App.Log("Выбрана папка "+root);
    }

    public async Task UseFeed(string? value,CancellationToken token)
    {
        if (IsPlaying) throw new InvalidOperationException("Сначала выйдите из игры.");
        if (value is not (null or Offline))
        {
            var source = new Source(value);
            await source.Fetch(trust,"game",App.Platform,token);
            value = source.Location;
        }
        Save(Paths with {Feed=value});
        Available=Client=null;
        gameSource=clientSource=null;
    }

    // A package must be downloaded from the same feed that supplied its verified
    // index. Prefer the bundled archive when it is identical to the remote one.
    private async Task ReadChannel(Source source, CancellationToken token)
    {
        var game=await source.Fetch(trust,"game",App.Platform,token);
        if (Available==null || game.Info.Revision>Available.Info.Revision)
        {
            Available=game;
            gameSource=source;
        }
        else if (game.Info.Revision==Available.Info.Revision && game.Info.Sha256!=Available.Info.Sha256)
            throw new InvalidDataException("Содержимое пакета изменилось без смены номера сборки.");
        try
        {
            var client=await source.Fetch(trust,"launcher",App.Platform,token);
            if (client.Info.Revision>clientRevision)
            {
                Client=client;
                clientSource=source;
            }
        }
        catch(FileNotFoundException) { /* A game-only channel is valid. */ }
    }

    private static bool SourceError(Exception ex, CancellationToken token) =>
        ex is IOException or HttpRequestException or UnauthorizedAccessException or InvalidDataException or JsonException ||
        ex is OperationCanceledException && !token.IsCancellationRequested;

    public async Task Scan(CancellationToken token)
    {
        Warning=null;
        CheckedGitHub=false;
        gameSource=clientSource=null;
        Installed=null;
        Original=null;
        Match=false;
        CanRollback=false;
        CanRestoreOriginal=false;
        Available=null;
        Client=null;
        Damaged=false;
        var store=Games;
        Pointer selection = Pointer.Empty;
        try
        {
            selection=store.Read();
            CanRollback=selection.Previous != null;
            Installed=store.Installed();
            if (Installed != null && !File.Exists(Installed.Entry)) Damaged=true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException)
        {
            Warning="Не удалось проверить запись об установке.";
            App.Log(Warning+" "+ex.Message);
            Damaged=true;
        }
        var found=Standalone.Find(OriginalLocation);
        if (Installed == null && !Damaged) Original=found;
        CanRestoreOriginal=Installed!=null && !CanRollback && found!=null;
        try
        {
            await ReadChannel(new Source(Feed),token);
        }
        catch(Exception ex) when (SourceError(ex,token))
        {
            Warning=ex is InvalidDataException ? ex.Message : "Источник обновлений недоступен.";
            App.Log("Проверка пакетов. "+ex.Message);
        }
        if (Paths.Feed==null)
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(8));
            try
            {
                Source? github=null;
                foreach (var release in await Source.Published(timeout.Token))
                {
                    // Older standalone builds and releases for another platform have no index.
                    try { await ReadChannel(release,timeout.Token); }
                    catch (FileNotFoundException) { continue; }
                    github=release;
                    break;
                }
                CheckedGitHub=true;
                App.Log(github==null ? "На GitHub пока нет подписанных пакетов." : "Проверен выпуск "+github.Location);
            }
            catch(Exception ex) when (SourceError(ex,token))
            {
                App.Log("Проверка GitHub. "+ex.Message);
                Warning=ex is InvalidDataException ? ex.Message : "Не удалось проверить обновления на GitHub.";
            }
        }
        if (Available!=null)
        {
            var candidate=Available.Info;
            if (candidate.Revision < selection.Highest ||
                candidate.Revision == selection.Highest && candidate.Sha256 != selection.Hash)
            {
                Available=null;
                gameSource=null;
                Warning??="В источнике нет подходящей сборки. Выберите более новый пакет.";
            }
            else if (Installed!=null) Match = candidate.Revision == Installed.Info.Revision &&
                candidate.Sha256 == Installed.Info.Sha256;
            else if (Original!=null && Original.Canonical(candidate))
            {
                try { await Files.Verify(Original.RootFor(candidate),candidate,null,token); Match=true; }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
                { App.Log("Найдена другая локальная копия. "+ex.Message); }
            }
        }
        token.ThrowIfCancellationRequested();
        App.Log($"Игра {Current ?? "не установлена"}. Пакет {Available?.Info.Label ?? "недоступен"}.");
    }

    public async Task Verify(IProgress<Step>? progress, CancellationToken token)
    {
        if (IsPlaying) throw new InvalidOperationException("Сначала выйдите из игры.");
        try
        {
            if (Installed!=null)
                await Files.Verify(Installed.Directory,Installed.Info,progress,token,true);
            else if (Original!=null && Available!=null && Original.Canonical(Available.Info))
                await Files.Verify(Original.RootFor(Available.Info),Available.Info,progress,token);
            else throw new InvalidOperationException("Для проверки выберите пакет этой версии игры.");
            Damaged=false;
            LastAction="Все файлы проверены";
            App.Log(LastAction);
        }
        catch (Exception ex) when (ex is InvalidDataException or FileNotFoundException or DirectoryNotFoundException)
        { Damaged=true; throw; }
    }

    public async Task Apply(bool launcher,IProgress<Step>? progress,CancellationToken token)
    {
        if (IsPlaying) throw new InvalidOperationException("Сначала выйдите из игры.");
        var selected=(launcher?Client:Available) ?? throw new InvalidOperationException("Нет проверенного пакета.");
        var target = launcher ? App.Client(trust) : Games;
        App.Log("Установка "+selected.Info.IndexName+" "+selected.Info.Label);
        var source=(launcher?clientSource:gameSource) ?? throw new InvalidOperationException("Проверьте обновления ещё раз.");
        await target.Apply(source,selected,progress,token);
        LastAction = launcher ? "Перезапуск лаунчера" : "Игра установлена";
        App.Log(LastAction);
        if (!launcher)
        {
            Installed=target.Installed();
            Original=null;
            Damaged=false;
            Match=true;
            CanRollback=target.Read().Previous != null;
            CanRestoreOriginal=!CanRollback && Standalone.Find(OriginalLocation)!=null;
        }
    }

    public async Task Rollback(CancellationToken token)
    {
        if (IsPlaying) throw new InvalidOperationException("Сначала выйдите из игры.");
        var store=Games;
        if (CanRestoreOriginal)
        {
            if (Standalone.Find(OriginalLocation)==null) throw new IOException("Исходная копия игры не найдена.");
            store.ReturnToStandalone(token);
            LastAction="Возвращена исходная копия";
        }
        else
        {
            var restored=await store.Rollback(false,token);
            LastAction="Возвращена сборка "+restored!.Info.Label;
        }
        App.Log(LastAction);
        await Scan(CancellationToken.None);
    }

    public async Task<int> Play(IProgress<Step>? progress, Action? started=null,bool allowOriginal=false)
    {
        if (Interlocked.CompareExchange(ref playing,1,0)!=0)
            throw new InvalidOperationException("Игра уже запущена.");
        try
        {
            using var guard=new FileStream(Path.Combine(App.Data,"player.lock"),FileMode.OpenOrCreate,
                FileAccess.ReadWrite,FileShare.None);
            if (Runtime.Running()) throw new InvalidOperationException("Игра уже запущена.");
            if (!HasCopy || Damaged) throw new InvalidOperationException("Сначала восстановите файлы игры.");
            if (Installed==null && !Match && !allowOriginal)
                throw new InvalidOperationException("Подтвердите запуск найденной копии.");
            var store=Games;
            bool pending=Installed!=null && store.Read().Trial;
            var timer=new Stopwatch();
            int exit;
            try
            {
                if (Installed!=null || Match)
                {
                    if (Installed!=null) await Files.Verify(Installed.Directory,Installed.Info,progress,CancellationToken.None,true);
                    else await Files.Verify(Original!.RootFor(Available!.Info),Available.Info,progress,CancellationToken.None);
                }
                string exe=Installed?.Entry ?? Original!.Entry;
                if (Runtime.Running()) throw new InvalidOperationException("Игра уже запущена.");
                timer.Start();
                using var process=Runtime.Spawn(exe);
                App.Log($"Игра запущена, PID {process.Id}. {exe}");
                started?.Invoke();
                await process.WaitForExitAsync();
                exit=process.ExitCode;
                App.Log($"Игра закрыта. Код {exit}, время {timer.Elapsed.TotalSeconds:F1} с.");
                if (exit!=0 && timer.Elapsed < TimeSpan.FromSeconds(20))
                    throw new IOException("Игра завершилась с ошибкой при запуске.");
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.ComponentModel.Win32Exception or UnauthorizedAccessException)
            {
                if (pending && !Runtime.Running())
                {
                    var previous=await store.Rollback(true,CancellationToken.None);
                    await Scan(CancellationToken.None);
                    throw new IOException(previous==null && Original==null?"Запуск не удался. Повторите установку.":
                        "Запуск не удался. Возвращена предыдущая версия.", ex);
                }
                if (ex is InvalidDataException || ex is FileNotFoundException) Damaged=true;
                throw;
            }
            if (pending && (exit==0 || timer.Elapsed>=TimeSpan.FromSeconds(20)))
                store.Confirm(Installed!.Info.Sha256);
            return exit;
        }
        finally { Volatile.Write(ref playing,0); }
    }
}
